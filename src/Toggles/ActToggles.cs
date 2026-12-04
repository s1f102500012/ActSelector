using MegaCrit.Sts2.Core.Multiplayer.Game;
using ActSelector.Catalog;

namespace ActSelector.Toggles;

internal static class ActToggles
{
	public enum ToggleResult
	{
		Changed,

		NotAllowed,

		LastInSlot
	}

	private static readonly HashSet<string> LocalDisabled = new(StringComparer.Ordinal);
	private static readonly HashSet<string> LocalEnabled = new(StringComparer.Ordinal);
	private static HashSet<string>? _hostEnabled;

	public static event Action? Changed;

	public static event Action? LocalEdited;

	public static NetGameType SessionType { get; private set; } = NetGameType.None;

	public static bool CanEdit => SessionType is NetGameType.None or NetGameType.Singleplayer or NetGameType.Host;

	public static bool HasHostList => _hostEnabled != null;

	public static ToggleOverrides LocalOverrides => new(Sorted(LocalDisabled), Sorted(LocalEnabled));

	public static IReadOnlyList<string> LocalEnabledKeys => Sorted(EnabledLocally());

	public static IReadOnlySet<string> EnabledIn(NetGameType gameType) =>
		gameType == NetGameType.Client ? _hostEnabled ?? EnabledByDefault() : EnabledLocally();

	public static bool IsEnabled(ActCandidate candidate) => SessionType == NetGameType.Client
		? _hostEnabled?.Contains(candidate.Key) ?? candidate.EnabledByDefault
		: IsEnabledLocally(candidate);

	public static (int Enabled, int Total) CountSlot(int slot)
	{
		IReadOnlyList<ActCandidate> visible = ActCatalog.Visible(slot);
		return (visible.Count(IsEnabled), visible.Count);
	}

	public static ToggleResult Toggle(ActCandidate candidate)
	{
		candidate = ActCatalog.Find(candidate.Key) ?? candidate;
		if (!CanEdit || candidate.Hidden)
		{
			return ToggleResult.NotAllowed;
		}

		bool enabling = !IsEnabledLocally(candidate);
		if (!enabling && !ActCatalog.Visible(candidate.Slot).Any(other => other.Key != candidate.Key && IsEnabledLocally(other)))
		{
			return ToggleResult.LastInSlot;
		}

		LocalDisabled.Remove(candidate.Key);
		LocalEnabled.Remove(candidate.Key);
		if (enabling != candidate.EnabledByDefault)
		{
			(enabling ? LocalEnabled : LocalDisabled).Add(candidate.Key);
		}

		ModLog.Info($"{candidate.Key} -> {(enabling ? "enabled" : "disabled")}.");
		Raise(LocalEdited, nameof(LocalEdited));
		Raise(Changed, nameof(Changed));
		return ToggleResult.Changed;
	}

	public static void LoadLocal(ToggleOverrides overrides)
	{
		LocalDisabled.Clear();
		LocalEnabled.Clear();
		LocalDisabled.UnionWith(Valid(overrides.Disabled));
		LocalEnabled.UnionWith(Valid(overrides.Enabled).Where(key => !LocalDisabled.Contains(key)));
		Raise(Changed, nameof(Changed));
	}

	public static void ReceiveHost(IEnumerable<string> enabled)
	{
		_hostEnabled = Valid(enabled).ToHashSet(StringComparer.Ordinal);
		Raise(Changed, nameof(Changed));
	}

	public static void EnterSession(NetGameType gameType)
	{
		SessionType = gameType;
		Raise(Changed, nameof(Changed));
	}

	public static void LeaveSession()
	{
		SessionType = NetGameType.None;
		_hostEnabled = null;
		Raise(Changed, nameof(Changed));
	}

	private static bool IsEnabledLocally(ActCandidate candidate)
	{
		if (candidate.Hidden)
		{
			return candidate.EnabledByDefault;
		}

		return candidate.EnabledByDefault ? !LocalDisabled.Contains(candidate.Key) : LocalEnabled.Contains(candidate.Key);
	}

	private static HashSet<string> EnabledLocally() => Keys(IsEnabledLocally);

	private static HashSet<string> EnabledByDefault() => Keys(candidate => candidate.EnabledByDefault);

	private static HashSet<string> Keys(Func<ActCandidate, bool> enabled) =>
		ActCatalog.Slots.SelectMany(slot => slot).Where(enabled).Select(candidate => candidate.Key).ToHashSet(StringComparer.Ordinal);

	private static IEnumerable<string> Valid(IEnumerable<string> keys) => keys.Where(key => !string.IsNullOrWhiteSpace(key));

	private static List<string> Sorted(IEnumerable<string> keys) => keys.Order(StringComparer.Ordinal).ToList();

	private static void Raise(Action? handlers, string eventName)
	{
		foreach (Action handler in handlers?.GetInvocationList().Cast<Action>() ?? [])
		{
			try
			{
				handler();
			}
			catch (Exception ex)
			{
				ModLog.Warn($"{eventName} listener failed: {ex}");
			}
		}
	}
}
