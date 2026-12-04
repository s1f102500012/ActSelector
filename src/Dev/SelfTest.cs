using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Unlocks;
using ActSelector.Catalog;
using ActSelector.Rolling;
using ActSelector.Toggles;
using ActSelector.Ui;
using ActSelector.Ui.Art;
using ActSelector.Ui.Kit;

namespace ActSelector.Dev;

internal static class SelfTest
{
	private static readonly string[] ExpectedPatches =
	[
		"ActModel.GetRandomList postfix",
		"NCharacterSelectScreen.InitializeMultiplayerAsClient postfix",
		"NCharacterSelectScreen.InitializeMultiplayerAsHost postfix",
		"NCharacterSelectScreen.InitializeSingleplayer postfix",
		"NCharacterSelectScreen.OnEmbarkPressed postfix",
		"NCharacterSelectScreen.OnSubmenuClosed prefix",
		"NCharacterSelectScreen.OnUnreadyPressed postfix",
		"NCharacterSelectScreen.PlayerConnected postfix",
		"NCharacterSelectScreen.RemotePlayerDisconnected postfix",
		"SaveManager.DeleteProfile postfix",
		"SaveManager.InitProfileId postfix",
		"StartRunLobby.BeginRunLocally finalizer",
		"StartRunLobby.BeginRunLocally prefix",
		"StartRunLobby.CleanUp postfix"
	];

	private const int Runs = 300;

	private static int _failures;

	public static void Run(SceneTree tree)
	{
		_failures = 0;
		Check("patches", PatchList);
		Check("slots", ListSlots);
		Check("backgrounds", BuildBackgrounds);
		Check("filter", SimulateFilter);
		Check("extras", SimulateExtras);
		Check("declarations", Declarations);
		Check("settings", SettingsFile);
		Check("message", MessageRoundTrip);
		Check("overlay", () => BuildOverlay(tree));
		Report(_failures == 0 ? "PASS" : $"FAIL ({_failures})");
	}

	private static void Check(string name, Func<string> body)
	{
		try
		{
			Report($"ok   {name}: {body()}");
		}
		catch (Exception ex)
		{
			_failures++;
			Log.Error($"{DevHooks.LogTag} FAIL {name}: {ex}");
		}
	}

	private static void Report(string line) => Log.Info($"{DevHooks.LogTag} {line}");

	private static void Require(bool condition, string message)
	{
		if (!condition)
		{
			throw new InvalidOperationException(message);
		}
	}

	private static string PatchList()
	{
		List<string> actual = Harmony.GetAllPatchedMethods()
			.SelectMany(method => Describe(method, Harmony.GetPatchInfo(method)))
			.Order(StringComparer.Ordinal)
			.ToList();
		Require(actual.SequenceEqual(ExpectedPatches), $"patch list drifted: [{string.Join("; ", actual)}]");
		return $"{actual.Count} patches match the snapshot";
	}

	private static IEnumerable<string> Describe(MethodBase method, HarmonyLib.Patches info)
	{
		string target = $"{method.DeclaringType?.Name}.{method.Name}";
		return Ours(info.Prefixes, target, "prefix")
			.Concat(Ours(info.Postfixes, target, "postfix"))
			.Concat(Ours(info.Finalizers, target, "finalizer"));
	}

	private static IEnumerable<string> Ours(IEnumerable<Patch> patches, string target, string kind)
	{
		return patches.Where(patch => patch.owner == ModInfo.HarmonyId).Select(_ => $"{target} {kind}");
	}

	private static string ListSlots()
	{
		IReadOnlyList<IReadOnlyList<ActInfo>> slots = ActInfo.CollectSlots();
		Require(slots.Count >= 3, $"only {slots.Count} slots");
		foreach (ActCandidate candidate in ActCatalog.Slots.SelectMany(slot => slot))
		{
			ActInfo? info = slots[candidate.Slot].FirstOrDefault(item => item.Candidate == candidate);
			Report($"  slot {candidate.Slot + 1}: {candidate.Key} {(candidate.InPool ? "pool" : "declared")} default={(candidate.EnabledByDefault ? "on" : "off")}"
				+ $"{(candidate.Hidden ? " hidden" : "")} name={info?.Name ?? "-"} source={info?.SourceTag ?? "-"}"
				+ $"{(candidate.Declaration is { } declaration ? $" by={declaration.Origin}" : "")}{ArtStatus(candidate, info)} bosses=[{string.Join(" / ", info?.Bosses ?? [])}]");
		}

		return string.Join(", ", slots.Select((slot, i) => $"{i + 1}:{slot.Count}"));
	}

	private static string ArtStatus(ActCandidate candidate, ActInfo? info)
	{
		if (candidate.Declaration?.Image is not { } image)
		{
			return "";
		}

		Texture2D? art = info?.DeclaredArt;
		return art == null ? $" image={image}:missing" : $" image={image}:{art.GetWidth()}x{art.GetHeight()}";
	}

	private static string BuildBackgrounds()
	{
		List<string> results = [];
		foreach (ActModel act in ModelDb.ActsByIndex.SelectMany(slot => slot))
		{
			Control? root = CombatBackdrop.Build(act);
			Require(root != null, $"no background for {act.Id.Entry}");
			int layers = root!.GetChildren().Count(child => child.Name.ToString().StartsWith("Layer_", StringComparison.Ordinal) && child.GetChildCount() > 0);
			bool foreground = root.GetNodeOrNull("Foreground")?.GetChildCount() > 0;
			results.Add($"{act.Id.Entry}={layers}{(foreground ? "+fg" : "")}");
			root.Free();
		}

		return string.Join(" ", results);
	}

	private static string SimulateFilter()
	{
		IReadOnlyList<IReadOnlyList<ActModel>> pool = ModelDb.ActsByIndex;
		HashSet<string> all = pool.SelectMany(slot => slot).Select(act => act.Key()).ToHashSet(StringComparer.Ordinal);
		Require(ActRoll.IsVanilla(all), "all pool acts enabled is not treated as vanilla");
		List<string> summary = [];
		for (int slot = 0; slot < pool.Count; slot++)
		{
			List<ActModel> candidates = pool[slot].Where(act => act.IsUnlocked(UnlockState.all)).ToList();
			if (candidates.Count < 2)
			{
				continue;
			}

			ActModel disabled = candidates[0];
			HashSet<string> enabled = Without(all, disabled.Key());
			Dictionary<string, int> counts = Count(enabled, slot, pool);
			Require(!counts.ContainsKey(disabled.Key()), $"slot {slot + 1} picked disabled {disabled.Key()}");
			RequireEven(counts, candidates.Count - 1, $"slot {slot + 1}");
			summary.Add($"slot {slot + 1} off={disabled.Id.Entry} -> {Format(counts)}");
		}

		HashSet<string> firstSlotOff = all.Except(pool[0].Select(act => act.Key())).ToHashSet(StringComparer.Ordinal);
		List<ActModel> vanilla = ActModel.GetRandomList(new Rng(7uL, "act_selection"), UnlockState.all, isMultiplayer: true).ToList();
		List<ActModel> kept = ActRoll.Apply(vanilla, new ActRoll.Filter("SELFTEST_ALL", firstSlotOff), UnlockState.all);
		Require(kept[0] == vanilla[0], "an all-disabled slot did not keep the vanilla act");
		summary.Add("all-off slot keeps vanilla");
		return string.Join("; ", summary);
	}

	private static string SimulateExtras()
	{
		IReadOnlyList<IReadOnlyList<ActModel>> pool = ModelDb.ActsByIndex;
		int slot = Enumerable.Range(0, pool.Count).FirstOrDefault(index => pool[index].Count(act => act.IsUnlocked(UnlockState.all)) >= 2, -1);
		Require(slot >= 0, "no slot with two acts to test with");
		ActModel extra = pool[slot].Last(act => act.IsUnlocked(UnlockState.all));
		List<IReadOnlyList<ActModel>> fakePool = pool.Select(acts => (IReadOnlyList<ActModel>)acts.Where(act => act != extra).ToList()).ToList();
		HashSet<string> poolKeys = fakePool.SelectMany(acts => acts).Select(act => act.Key()).ToHashSet(StringComparer.Ordinal);

		Require(ActRoll.IsVanilla(poolKeys, fakePool), "the fake pool without extras is not vanilla");
		Dictionary<string, int> off = Count(poolKeys, slot, fakePool);
		Require(!off.ContainsKey(extra.Key()), $"{extra.Key()} was rolled while not enabled");

		HashSet<string> withExtra = [.. poolKeys, extra.Key()];
		Require(!ActRoll.IsVanilla(withExtra, fakePool), "an enabled extra act is treated as vanilla");
		Dictionary<string, int> on = Count(withExtra, slot, fakePool);
		RequireEven(on, fakePool[slot].Count(act => act.IsUnlocked(UnlockState.all)) + 1, $"slot {slot + 1} with {extra.Key()}");

		HashSet<string> onlyExtra = poolKeys.Except(fakePool[slot].Select(act => act.Key())).Append(extra.Key()).ToHashSet(StringComparer.Ordinal);
		Dictionary<string, int> only = Count(onlyExtra, slot, fakePool);
		Require(only.Keys.SequenceEqual([extra.Key()]), $"only {extra.Key()} enabled but got {Format(only)}");
		return $"slot {slot + 1} extra={extra.Id.Entry}: off -> {Format(off)}; on -> {Format(on)}; only -> {Format(only)}";
	}

	private static Dictionary<string, int> Count(IReadOnlySet<string> enabled, int slot, IReadOnlyList<IReadOnlyList<ActModel>> pool)
	{
		Dictionary<string, int> counts = new(StringComparer.Ordinal);
		for (int i = 0; i < Runs; i++)
		{
			string seed = $"SELFTEST{i}";
			List<ActModel> picked = Roll(seed, enabled, pool);
			Require(picked.Select(act => act.Key()).SequenceEqual(Roll(seed, enabled, pool).Select(act => act.Key())), $"seed {seed} not deterministic");
			string key = picked[slot].Key();
			counts[key] = counts.GetValueOrDefault(key) + 1;
		}

		return counts;
	}

	private static List<ActModel> Roll(string seed, IReadOnlySet<string> enabled, IReadOnlyList<IReadOnlyList<ActModel>> pool)
	{
		Rng rng = new(StringHelper.GetDeterministicHashCode(seed), "act_selection");
		IEnumerable<ActModel> vanilla = ActModel.GetRandomList(rng, UnlockState.all, isMultiplayer: true);
		return ActRoll.Apply(vanilla, new ActRoll.Filter(seed, enabled), UnlockState.all, pool);
	}

	private static void RequireEven(Dictionary<string, int> counts, int expectedKinds, string what)
	{
		Require(counts.Count == expectedKinds, $"{what}: expected {expectedKinds} acts, got {Format(counts)}");
		double expected = Runs / (double)expectedKinds;
		Require(counts.Values.All(count => count > expected * 0.6 && count < expected * 1.4), $"{what} uneven: {Format(counts)}");
	}

	private static HashSet<string> Without(IEnumerable<string> keys, string key) => keys.Where(other => other != key).ToHashSet(StringComparer.Ordinal);

	private static string Format(Dictionary<string, int> counts) => string.Join(",", counts.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => $"{pair.Key}={pair.Value}"));

	private static string Declarations()
	{
		List<ActDeclaration> parsed = ActDeclaration.Parse("""
			// 注释与结尾逗号都可以
			{ "acts": [
				{ "id": "A", "default": "off", "hidden": false, "name": { "zhs": "甲", "eng": "Alpha" }, "image": "art/a.png" },
				{ "name": "no id" },
				{ "id": "B", "default": true, "source": "Mod B" },
			] }
			""", "selftest", "/tmp");
		Require(parsed.Count == 2 && parsed[0] is { ActId: "A", EnabledByDefault: false, Hidden: false, Image: "art/a.png" } && parsed[0].Name!["eng"] == "Alpha", "document form parsed wrong");
		Require(parsed[1] is { ActId: "B", EnabledByDefault: true } && parsed[1].Source![""] == "Mod B", "second entry parsed wrong");
		Require(ActDeclaration.Parse("""{ "id": "C" }""", "selftest", null).Single() is { ActId: "C", EnabledByDefault: null }, "single form parsed wrong");
		Require(ActDeclaration.Parse("""[{ "id": "D" }, { "id": "E" }]""", "selftest", null).Count == 2, "array form parsed wrong");
		Require(parsed[1].Over(parsed[0]) is { ActId: "B", EnabledByDefault: true, Image: "art/a.png" }, "merging did not keep unset fields");

		List<ActDeclaration> edge = ActDeclaration.Parse("""
			[{ "id": "DUP", "name": { "zhs": "甲", "ZHS": "乙", "eng": 1 } }, { "id": "   " }, { "id": "EMPTY", "name": {}, "source": " " }, { "id": "OK" }]
			""", "selftest", null);
		Require(edge.Select(item => item.ActId).SequenceEqual(["DUP", "EMPTY", "OK"]), $"edge cases parsed wrong: [{string.Join(", ", edge.Select(item => item.ActId))}]");
		Require(edge[0].Name is { Count: 1 } name && name["zhs"] == "乙" && edge[1] is { Name: null, Source: null }, "duplicate or empty texts handled wrong");
		Require(edge[1].Over(parsed[0]).Name?["eng"] == "Alpha", "an empty name wiped an earlier one");

		Require(CustomArt.Load(new ActDeclaration("SELFTEST_ART", null, null, null, null, "art/none.png", "selftest", null)) == null, "a relative image without a base folder was looked up");
		Require(CustomArt.Load(new ActDeclaration("SELFTEST_ART", null, null, null, null, "bad\0path.png", "selftest", "/tmp")) == null, "a bad image path was loaded");

		IReadOnlyList<ActModel> firstSlot = ModelDb.ActsByIndex[0];
		Require(firstSlot.Count >= 2, "slot 1 needs two acts to test with");
		string renamed = firstSlot[0].Key();
		string hidden = firstSlot[1].Key();
		using IDisposable scratch = DevHooks.ScratchToggles();
		List<ActDeclaration> previous = ActDeclarations.ReplaceRuntime([]);
		try
		{
			ActSelectorBridge.Declare($$"""{ "id": "{{renamed}}", "default": "off", "name": "SELFTEST NAME" }""", null);
			ActCandidate candidate = ActCatalog.Find(renamed) ?? throw new InvalidOperationException("declared act missing from the catalog");
			Require(candidate is { InPool: true, EnabledByDefault: false, Hidden: false }, $"declared defaults not applied: {candidate}");
			Require(ActInfo.CollectSlots()[0].Single(info => info.Candidate == candidate).Name == "SELFTEST NAME", "declared name not shown");
			Require(ActSelectorApi.IsCandidate(renamed) && !ActSelectorApi.IsEnabled(renamed) && ActSelectorBridge.IsEnabled(renamed) == false, "API query wrong while off by default");

			Require(ActToggles.Toggle(candidate) == ActToggles.ToggleResult.Changed && ActToggles.IsEnabled(candidate), "could not enable a default-off act");
			Require(ActToggles.LocalOverrides.Enabled.SequenceEqual([renamed]) && ActToggles.LocalOverrides.Disabled.Count == 0, $"overrides wrong after enabling: {ActToggles.LocalOverrides}");
			Require(ActSelectorApi.IsEnabled(renamed) && ActSelectorBridge.IsEnabled(renamed) == true, "API query wrong after enabling");
			Require(ActToggles.Toggle(candidate) == ActToggles.ToggleResult.Changed && ActToggles.LocalOverrides.ToString() == ToggleOverrides.None.ToString(), "toggling back did not clear the override");

			Require(ActSelectorApi.Declare($$"""[{ "id": "{{hidden}}", "hidden": true }, { "id": "SELFTEST_NO_SUCH_ACT" }]""", null) == 2, "API declare of two failed");
			Require(ActCatalog.Find("SELFTEST_NO_SUCH_ACT") == null, "an unknown act was added");
			Require(ActCatalog.Visible(0).All(item => item.Key != hidden) && ActToggles.LocalEnabledKeys.Contains(hidden), "hidden act is listed or not enabled");

			ActToggles.Toggle(candidate);
			List<ActCandidate> listedOn = ActCatalog.Visible(0).Where(ActToggles.IsEnabled).ToList();
			List<ActToggles.ToggleResult> results = listedOn.Select(ActToggles.Toggle).ToList();
			Require(results[^1] == ActToggles.ToggleResult.LastInSlot, $"a hidden act let the last listed act be switched off: {string.Join(",", results)}");
			foreach (ActCandidate item in listedOn.SkipLast(1))
			{
				ActToggles.Toggle(item);
			}

			return $"parsed 3 forms + edge cases; {renamed} default off + renamed via the bridge, {hidden} hidden ({string.Join(",", results)}), unknown ignored; file declarations: {ActDeclarations.Merged().Count - 3}";
		}
		finally
		{
			ActDeclarations.ReplaceRuntime(previous);
		}
	}

	private static string SettingsFile()
	{
		(ToggleOverrides v1, int schema1) = ToggleStore.Parse("""{ "schema_version": 1, "disabled_acts": ["OVERGROWTH"] }""");
		Require(schema1 == 1 && v1.Disabled.SequenceEqual(["OVERGROWTH"]) && v1.Enabled.Count == 0, $"schema 1 read wrong: {v1}");
		(ToggleOverrides v2, int schema2) = ToggleStore.Parse("""{ "schema_version": 2, "disabled_acts": ["A"], "enabled_acts": ["B"] }""");
		Require(schema2 == 2 && v2.Disabled.SequenceEqual(["A"]) && v2.Enabled.SequenceEqual(["B"]), $"schema 2 read wrong: {v2}");
		return "schema 1 and 2 read";
	}

	private static string MessageRoundTrip()
	{
		ActSelectorSettingsMessage sent = ActSelectorSettingsMessage.WithEnabledActs(["OVERGROWTH", "测试幕"]);
		PacketWriter writer = new();
		sent.Serialize(writer);
		PacketReader reader = new();
		reader.Reset(writer.Buffer);
		ActSelectorSettingsMessage received = new();
		received.Deserialize(reader);
		Require(!received.IsRequest && received.EnabledActs.SequenceEqual(sent.EnabledActs), $"message changed: [{string.Join(", ", received.EnabledActs)}]");

		writer = new PacketWriter();
		ActSelectorSettingsMessage.Request().Serialize(writer);
		reader.Reset(writer.Buffer);
		received = new ActSelectorSettingsMessage();
		received.Deserialize(reader);
		Require(received.IsRequest && received.EnabledActs.Count == 0, "request changed");
		return $"{writer.BytePosition} bytes for a request, list of {sent.EnabledActs.Count} survives";
	}

	private static string BuildOverlay(SceneTree tree)
	{
		using IDisposable scratch = DevHooks.ScratchToggles();
		Control host = tree.Root.Add(new Control { Name = "ActSelectorSelfTestHost", Size = new Vector2(1920f, 1080f) });
		try
		{
			ActMenu menu = new(host, ActInfo.CollectSlots(), () => UnlockState.all);
			menu.SetOpen(true, animate: false);
			Node? root = host.GetNodeOrNull(ActMenu.RootName);
			Require(root != null, "overlay root missing");
			Require(Assets.Texture(Assets.RightArrow) != null, "arrow texture missing");
			Require(Assets.Tick(enabled: true) != null && Assets.Tick(enabled: false) != null, "tick texture missing");

			List<ActCandidate> firstSlot = ActCatalog.Visible(0).Where(ActToggles.IsEnabled).ToList();
			List<ActToggles.ToggleResult> results = firstSlot.Select(ActToggles.Toggle).ToList();
			Require(results[^1] == ActToggles.ToggleResult.LastInSlot, $"the last act in a slot was not protected: {string.Join(",", results)}");
			foreach (ActCandidate candidate in firstSlot.SkipLast(1))
			{
				ActToggles.Toggle(candidate);
			}

			Require(firstSlot.All(ActToggles.IsEnabled), "toggles did not restore");

			Node sheet = root!.GetNode("Sheet");
			Require(HotkeysBlockedBy(sheet), "the open menu does not block hotkeys");
			int nodes = CountNodes(root);
			menu.SetOpen(false, animate: false);
			Require(!HotkeysBlockedBy(sheet), "the closed menu still blocks hotkeys");

			menu.Remove();
			Require(host.GetNodeOrNull(ActMenu.RootName) == null && !menu.IsAlive, "the menu was not removed");
			return $"{nodes} nodes, toggles {string.Join(",", results)}, hotkeys scoped";
		}
		finally
		{
			host.QueueFree();
		}
	}

	private static bool HotkeysBlockedBy(Node sheet) =>
		NHotkeyManager.Instance is { } hotkeys && hotkeys.Call(NHotkeyManager.MethodName.HasBlockingScreen, sheet).AsBool();

	private static int CountNodes(Node node) => 1 + node.GetChildren().Sum(CountNodes);
}
