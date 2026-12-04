using Godot;
using MegaCrit.Sts2.Core.Models;
using ActSelector.Ui.Kit;

namespace ActSelector.Ui.Art;

internal static class CardArt
{
	private static readonly Vector2I RenderSize = new(768, 432);

	private const int WarmupFrames = 4;

	private static readonly Dictionary<string, Task<Texture2D?>> Renders = new(StringComparer.Ordinal);
	private static Task _queueTail = Task.CompletedTask;

	public static Texture2D? Cached(ActModel act)
	{
		return Renders.TryGetValue(act.Key(), out Task<Texture2D?>? render) && render.IsCompletedSuccessfully ? render.Result : null;
	}

	public static Task<Texture2D?> GetAsync(ActModel act, SceneTree tree)
	{
		string key = act.Key();
		if (!Renders.TryGetValue(key, out Task<Texture2D?>? render))
		{
			render = RenderAfterAsync(_queueTail, act, tree);
			Renders[key] = render;
			_queueTail = render;
		}

		return render;
	}

	private static async Task<Texture2D?> RenderAfterAsync(Task previous, ActModel act, SceneTree tree)
	{
		await previous;
		try
		{
			return await RenderAsync(act, tree) ?? Fallback(act);
		}
		catch (Exception ex)
		{
			ModLog.Warn($"Failed to render the card art of {act.Id.Entry}: {ex}");
			return Fallback(act);
		}
	}

	private static async Task<Texture2D?> RenderAsync(ActModel act, SceneTree tree)
	{
		if (await CombatBackdrop.RenderAsync(act, tree, RenderSize) is not { } viewport)
		{
			return null;
		}

		try
		{
			tree.Root.AddChild(viewport);
			await tree.Frames(WarmupFrames);
			await tree.FrameDrawn();
			if (viewport.GetTexture().GetImage() is not { } image || image.IsEmpty())
			{
				return null;
			}

			image.GenerateMipmaps();
			return ImageTexture.CreateFromImage(image);
		}
		finally
		{
			if (GodotObject.IsInstanceValid(viewport))
			{
				viewport.QueueFree();
			}
		}
	}

	private static Texture2D? Fallback(ActModel act)
	{
		try
		{
			return Assets.Texture(act.MapTopBgPath);
		}
		catch (Exception ex)
		{
			ModLog.Debug($"No fallback art for {act.Id.Entry}: {ex.Message}");
			return null;
		}
	}
}
