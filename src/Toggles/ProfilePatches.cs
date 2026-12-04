using HarmonyLib;
using MegaCrit.Sts2.Core.Saves;

namespace ActSelector.Toggles;

[HarmonyPatch(typeof(SaveManager))]
internal static class ProfilePatches
{
	[HarmonyPostfix]
	[HarmonyPatch(nameof(SaveManager.InitProfileId))]
	private static void AfterInit() => PatchGuard.Run(ToggleStore.Load);

	[HarmonyPostfix]
	[HarmonyPatch(nameof(SaveManager.DeleteProfile))]
	private static void AfterDelete(int profileId) => PatchGuard.Run(() =>
	{
		SaveManager saves = SaveManager.Instance;
		if (saves.IsProfileInitialized && saves.CurrentProfileId == profileId)
		{
			ToggleStore.Load();
		}
	});
}
