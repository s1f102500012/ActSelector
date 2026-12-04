using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using ActSelector.Ui;

namespace ActSelector;

[HarmonyPatch(typeof(NCharacterSelectScreen))]
internal static class ReadyStatePatches
{
	[HarmonyPostfix]
	[HarmonyPatch("OnEmbarkPressed")]
	private static void AfterEmbark(NCharacterSelectScreen __instance) => PatchGuard.Run(() => CharacterSelectOverlay.SyncReadyState(__instance));

	[HarmonyPostfix]
	[HarmonyPatch("OnUnreadyPressed")]
	private static void AfterUnready(NCharacterSelectScreen __instance) => PatchGuard.Run(() => CharacterSelectOverlay.SyncReadyState(__instance));
}
