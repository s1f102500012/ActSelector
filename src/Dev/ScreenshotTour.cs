using Godot;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Unlocks;
using ActSelector.Ui;
using ActSelector.Ui.Art;
using ActSelector.Ui.Kit;

namespace ActSelector.Dev;

internal static class ScreenshotTour
{
	public static async Task RunAsync(SceneTree tree, string dir)
	{
		try
		{
			Directory.CreateDirectory(dir);
			CanvasLayer layer = tree.Root.Add(new CanvasLayer { Layer = 100 });
			Control host = layer.Add(new Control { Name = "ActSelectorShotHost" });
			host.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
			await tree.Frames(5);

			using IDisposable scratch = DevHooks.ScratchToggles();
			IReadOnlyList<IReadOnlyList<ActInfo>> slots = ActInfo.CollectSlots();
			ActMenu menu = new(host, slots, () => new UnlockState(SaveManager.Instance.Progress));
			await tree.Frames(30);
			await Shot(tree, dir, "00_closed");

			menu.SetOpen(true, animate: true);
			await tree.Seconds(0.18);
			await Shot(tree, dir, "01_opening");
			await tree.Seconds(3.0);
			await Shot(tree, dir, "02_open");

			menu.FocusCard(0);
			await tree.Seconds(0.2);
			await Shot(tree, dir, "03_switching");
			await tree.Seconds(2.5);
			await Shot(tree, dir, "04_switched");

			menu.ToggleFocused();
			await tree.Seconds(0.6);
			await Shot(tree, dir, "05_disabled");

			menu.ToggleFocused();
			int declared = slots.SelectMany(slot => slot).ToList().FindIndex(info => info.Candidate.Declaration?.Image != null);
			menu.FocusCard(declared >= 0 ? declared : menu.CardCount - 1);
			await tree.Seconds(2.5);
			await Shot(tree, dir, declared >= 0 ? "06_declared" : "06_last");

			foreach (ActModel act in ModelDb.ActsByIndex.SelectMany(slot => slot))
			{
				CardArt.Cached(act)?.GetImage()?.SavePng(Path.Combine(dir, $"card_{act.Id.Entry}.png"));
			}

			menu.SetOpen(false, animate: true);
			await tree.Seconds(0.1);
			await Shot(tree, dir, "07_closing");
			Log.Info($"{DevHooks.LogTag} shots saved to {dir}");
		}
		catch (Exception ex)
		{
			Log.Error($"{DevHooks.LogTag} shots failed: {ex}");
		}

		await tree.Frames(10);
		tree.Quit();
	}

	private static async Task Shot(SceneTree tree, string dir, string name)
	{
		await tree.FrameDrawn();
		Image image = tree.Root.GetTexture().GetImage();
		image.SavePng(Path.Combine(dir, name + ".png"));
		Log.Info($"{DevHooks.LogTag} shot {name} {image.GetWidth()}x{image.GetHeight()}");
	}
}
