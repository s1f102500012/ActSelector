using MegaCrit.Sts2.Core.Models;

namespace ActSelector.Catalog;

internal static class ActCatalog
{
	private static IReadOnlyList<IReadOnlyList<ActCandidate>>? _slots;
	private static Dictionary<string, ActCandidate>? _byKey;
	private static Dictionary<string, ActModel>? _actsByKey;

	static ActCatalog() => ActDeclarations.Changed += Invalidate;

	public static IReadOnlyList<IReadOnlyList<ActCandidate>> Slots => _slots ??= Build();

	public static IReadOnlyList<ActCandidate> Visible(int slot) => Slots.ElementAtOrDefault(slot)?.Where(candidate => !candidate.Hidden).ToList() ?? [];

	public static ActCandidate? Find(string key)
	{
		_ = Slots;
		return _byKey!.GetValueOrDefault(key);
	}

	public static ActCandidate? Find(ActModel act) => Find(act.Key());

	public static ActModel? ResolveAct(string key)
	{
		_actsByKey ??= ModelDb.All.OfType<ActModel>()
			.Concat(ModelDb.Acts)
			.GroupBy(act => act.Key(), StringComparer.Ordinal)
			.ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
		return _actsByKey.GetValueOrDefault(key);
	}

	public static void Invalidate()
	{
		_slots = null;
		_byKey = null;
		_actsByKey = null;
	}

	private static IReadOnlyList<IReadOnlyList<ActCandidate>> Build()
	{
		IReadOnlyList<IReadOnlyList<ActModel>> pool = ModelDb.ActsByIndex;
		IReadOnlyDictionary<string, ActDeclaration> declarations = ActDeclarations.Merged();
		List<List<ActCandidate>> slots = pool
			.Select(acts => acts.Select(act => Candidate(act, inPool: true, declarations.GetValueOrDefault(act.Key()))).ToList())
			.ToList();

		HashSet<string> pooled = pool.SelectMany(acts => acts).Select(act => act.Key()).ToHashSet(StringComparer.Ordinal);
		foreach (ActDeclaration declaration in declarations.Values.Where(declaration => !pooled.Contains(declaration.ActId)).OrderBy(declaration => declaration.ActId, StringComparer.Ordinal))
		{
			if (ResolveAct(declaration.ActId) is not { } act)
			{
				ModLog.WarnOnce($"Act declaration from {declaration.Origin}: no act named {declaration.ActId}; ignored.");
				continue;
			}

			if (act.Index < 0 || act.Index >= slots.Count)
			{
				ModLog.WarnOnce($"Act declaration from {declaration.Origin}: {declaration.ActId} is act {act.Index + 1}, outside the {slots.Count} rolled acts; ignored.");
				continue;
			}

			if (declaration.Hidden == true)
			{
				continue;
			}

			slots[act.Index].Add(Candidate(act, inPool: false, declaration));
		}

		_byKey = slots.SelectMany(slot => slot).ToDictionary(candidate => candidate.Key, StringComparer.Ordinal);
		ModLog.Info("Candidates: " + string.Join("; ", slots.Select((slot, i) => $"act {i + 1} [{string.Join(", ", slot.Select(Describe))}]")));
		return slots;
	}

	private static string Describe(ActCandidate candidate)
	{
		string[] notes = new[] { candidate.InPool ? null : "added", candidate.EnabledByDefault ? null : "off", candidate.Hidden ? "hidden" : null }
			.OfType<string>()
			.ToArray();
		return notes.Length == 0 ? candidate.Key : $"{candidate.Key} ({string.Join(", ", notes)})";
	}

	private static ActCandidate Candidate(ActModel act, bool inPool, ActDeclaration? declaration) =>
		new(act, inPool, declaration?.EnabledByDefault ?? inPool, declaration?.Hidden ?? false, declaration);
}
