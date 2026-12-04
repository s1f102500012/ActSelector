using Godot;
using ActSelector.Toggles;
using ActSelector.Ui.Kit;

namespace ActSelector.Dev;

internal static class DevHooks
{
	public const string LogTag = "[ActSelector][SelfTest]";

	private const int StartupFrames = 300;

	public static IDisposable ScratchToggles()
	{
		ToggleOverrides saved = ActToggles.LocalOverrides;
		ActToggles.LoadLocal(ToggleOverrides.None);
		return new Restore(() =>
		{
			ActToggles.LoadLocal(saved);
			ToggleStore.Save();
		});
	}

	public static void ScheduleIfRequested()
	{
		string? shotDir = System.Environment.GetEnvironmentVariable("ACTSELECTOR_SHOT");
		bool selfTest = System.Environment.GetEnvironmentVariable("ACTSELECTOR_SELFTEST") == "1";
		if (!selfTest && string.IsNullOrEmpty(shotDir))
		{
			return;
		}

		if (Engine.GetMainLoop() is not SceneTree tree)
		{
			ModLog.Warn("Dev hooks skipped: no SceneTree.");
			return;
		}

		_ = RunAfterStartupAsync(tree, shotDir);
	}

	private static async Task RunAfterStartupAsync(SceneTree tree, string? shotDir)
	{
		try
		{
			await tree.Frames(StartupFrames);
			if (string.IsNullOrEmpty(shotDir))
			{
				SelfTest.Run(tree);
			}
			else
			{
				await ScreenshotTour.RunAsync(tree, shotDir);
			}
		}
		catch (Exception ex)
		{
			ModLog.Error($"Dev hook failed: {ex}");
		}
	}

	private sealed class Restore(Action restore) : IDisposable
	{
		public void Dispose() => restore();
	}
}
