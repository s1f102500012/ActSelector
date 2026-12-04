using Godot;
using Trans = Godot.Tween.TransitionType;

namespace ActSelector.Ui.Kit;

internal static class Motion
{
	public static PropertyTweener Out(this PropertyTweener tweener, Trans transition) =>
		tweener.SetTrans(transition).SetEase(Tween.EaseType.Out);

	public static PropertyTweener In(this PropertyTweener tweener, Trans transition) =>
		tweener.SetTrans(transition).SetEase(Tween.EaseType.In);

	public static PropertyTweener InOut(this PropertyTweener tweener, Trans transition) =>
		tweener.SetTrans(transition).SetEase(Tween.EaseType.InOut);

	public static CallbackTweener Then(this Tween tween, Action action) => tween.TweenCallback(Callable.From(action));

	public static void FadeIn(this Tween tween, CanvasItem item, float delay, float duration = 0.35f)
	{
		item.Modulate = Palette.Opacity(0f);
		tween.TweenProperty(item, Prop.Alpha, 1f, duration).SetDelay(delay);
	}

	public static void ScaleTo(this TweenSlot slot, Control control, float scale, float duration) =>
		slot.Restart().TweenProperty(control, Prop.Scale, Vector2.One * scale, duration).Out(Trans.Cubic);

	public static void Pop(this TweenSlot slot, Control control, float from = 1.35f)
	{
		control.Scale = Vector2.One * from;
		slot.Restart().TweenProperty(control, Prop.Scale, Vector2.One, 0.35f).Out(Trans.Back);
	}
}
