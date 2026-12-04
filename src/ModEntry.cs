using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Saves;
using ActSelector.Dev;
using ActSelector.Toggles;

namespace ActSelector;

[ModInitializer(nameof(Initialize))]
public static class ModEntry
{
	private static bool _initialized;

	public static void Initialize()
	{
		if (_initialized)
		{
			return;
		}

		_initialized = true;
		ApplyPatches(new Harmony(ModInfo.HarmonyId));

		ActToggles.LocalEdited += ToggleStore.Save;
		ActToggles.LocalEdited += HostSync.Broadcast;
		SaveManager.Instance.ProfileIdChanged += _ => ToggleStore.Load();
		ToggleStore.Load();

		DevHooks.ScheduleIfRequested();
		ModLog.Info($"Loaded for Slay the Spire 2 {ModInfo.TargetGameVersion}.");
	}

	private static void ApplyPatches(Harmony harmony)
	{
		Type[] patchClasses = AccessTools.GetTypesFromAssembly(typeof(ModEntry).Assembly)
			.Where(type => type.IsDefined(typeof(HarmonyPatch), inherit: false))
			.ToArray();
		int applied = 0;
		foreach (Type patchClass in patchClasses)
		{
			try
			{
				harmony.CreateClassProcessor(patchClass).Patch();
				applied++;
			}
			catch (Exception ex)
			{
				ModLog.Error($"{patchClass.Name} failed to apply: {ex}");
			}
		}

		ModLog.Info($"Applied {applied}/{patchClasses.Length} patch classes.");
	}
}
