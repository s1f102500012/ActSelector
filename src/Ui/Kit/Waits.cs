using Godot;

namespace ActSelector.Ui.Kit;

internal static class Waits
{
	public static async Task NextFrame(this SceneTree tree) => await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

	public static async Task Frames(this SceneTree tree, int count)
	{
		for (int i = 0; i < count; i++)
		{
			await tree.NextFrame();
		}
	}

	public static async Task Seconds(this SceneTree tree, double seconds) =>
		await tree.ToSignal(tree.CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

	public static async Task FrameDrawn(this SceneTree tree) =>
		await tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
}
