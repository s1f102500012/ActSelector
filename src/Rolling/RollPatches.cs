using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Unlocks;
using ActSelector.Toggles;

namespace ActSelector.Rolling;

[HarmonyPatch]
internal static class RollPatches
{
	private static ActRoll.Filter? _pending;

	[HarmonyPrefix]
	[HarmonyPatch(typeof(StartRunLobby), "BeginRunLocally")]
	private static void PrepareFilter(StartRunLobby __instance, string seed)
	{
		_pending = PatchGuard.Run(() => FilterFor(__instance, seed), fallback: null);
	}

	[HarmonyFinalizer]
	[HarmonyPatch(typeof(StartRunLobby), "BeginRunLocally")]
	private static Exception? ClearFilter(Exception? __exception)
	{
		_pending = null;
		return __exception;
	}

	[HarmonyPostfix]
	[HarmonyPatch(typeof(ActModel), nameof(ActModel.GetRandomList))]
	private static void ApplyFilter(ref IEnumerable<ActModel> __result, UnlockState unlockState)
	{
		if (_pending is not { } filter)
		{
			return;
		}

		_pending = null;
		IEnumerable<ActModel> vanilla = __result;
		__result = PatchGuard.Run(() => ActRoll.Apply(vanilla, filter, unlockState), fallback: vanilla);
	}

	private static ActRoll.Filter? FilterFor(StartRunLobby lobby, string seed)
	{
		if (lobby.LobbyListener is not NCharacterSelectScreen)
		{
			return null;
		}

		NetGameType gameType = lobby.NetService.Type;
		if (gameType == NetGameType.Client && !ActToggles.HasHostList)
		{
			ModLog.Warn("Run is starting but the host's act settings never arrived; using the defaults.");
		}

		IReadOnlySet<string> enabled = ActToggles.EnabledIn(gameType);
		return ActRoll.IsVanilla(enabled) ? null : new ActRoll.Filter(seed, enabled.ToHashSet(StringComparer.Ordinal));
	}
}
