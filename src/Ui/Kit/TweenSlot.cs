using Godot;

namespace ActSelector.Ui.Kit;

internal sealed class TweenSlot(Node owner)
{
	private Tween? _tween;

	public Tween Restart(bool parallel = false)
	{
		Stop();
		_tween = owner.CreateTween().SetParallel(parallel);
		return _tween;
	}

	public void Stop() => _tween?.Kill();
}
