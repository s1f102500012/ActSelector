using Godot;
using MegaCrit.Sts2.Core.Models;
using ActSelector.Ui.Kit;
using Trans = Godot.Tween.TransitionType;

namespace ActSelector.Ui;

internal sealed class StatusPanel
{
	public const float ReservedRight = 560f;

	private const float RightMargin = 120f;

	private readonly PanelContainer _panel;
	private readonly TextureRect _tick;
	private readonly Label _state;
	private readonly Label _hint;

	private readonly TweenSlot _tickScale;

	private readonly TweenSlot _statePop;

	private readonly TweenSlot _slide;

	private ActModel? _shownAct;
	private bool _shownEnabled;

	public StatusPanel(Control parent)
	{
		Control anchor = parent.Add(Nodes.Passive<Control>("StatusAnchor")).Place(anchors: (1f, 0f, 1f, 0f), offsets: (-ReservedRight, 168f, -RightMargin, 168f));
		StyleBoxFlat plate = Nodes.Box(Palette.PanelBase.WithAlpha(0.62f), 10, 28f).WithBorder(Palette.Cream.WithAlpha(0.1f), 1);
		_panel = anchor.Add(Nodes.Passive<PanelContainer>("Status").Styled(plate));
		_panel.CustomMinimumSize = new Vector2(440f, 0f);
		VBoxContainer lines = _panel.Add(Nodes.Column(14));

		HBoxContainer toggle = lines.Add(Nodes.Row(18).Clickable());
		_tick = toggle.Add(Nodes.Icon(Assets.Tick(enabled: true), new Vector2(64f, 64f)));
		_tick.PivotOffset = new Vector2(32f, 32f);
		_state = toggle.Add(Styles.State.NewLabel());
		_state.VerticalAlignment = VerticalAlignment.Center;

		_hint = lines.Add(Styles.Hint.NewLabel());
		_hint.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		_hint.CustomMinimumSize = new Vector2(384f, 0f);

		_tickScale = new TweenSlot(_tick);
		_statePop = new TweenSlot(_state);
		_slide = new TweenSlot(_panel);

		toggle.OnLeftClick(() => TogglePressed?.Invoke());
		toggle.OnHover(
			() =>
			{
				Sfx.Hover();
				_tickScale.ScaleTo(_tick, 1.1f, 0.12f);
			},
			() => _tickScale.ScaleTo(_tick, 1f, 0.12f));
	}

	public event Action? TogglePressed;

	public void Show(ActInfo info, bool enabled, string hint, bool animate)
	{
		bool flipped = _shownAct == info.Act && _shownEnabled != enabled;
		_shownAct = info.Act;
		_shownEnabled = enabled;

		_tick.Texture = Assets.Tick(enabled);
		_state.Text = enabled ? Texts.Enabled : Texts.Disabled;
		_state.AddThemeColorOverride("font_color", enabled ? Palette.Green : Palette.Red);
		_hint.Text = hint;
		_panel.Size = Vector2.Zero;
		if (animate && flipped)
		{
			_tickScale.Pop(_tick);
			_state.PivotOffset = new Vector2(0f, _state.Size.Y / 2f);
			_statePop.Pop(_state, from: 1.15f);
		}
	}

	public void Enter()
	{
		_panel.Position = new Vector2(44f, 0f);
		Tween tween = _slide.Restart(parallel: true);
		tween.TweenProperty(_panel, Prop.X, 0f, 0.6f).SetDelay(0.14f).Out(Trans.Expo);
		tween.FadeIn(_panel, delay: 0.14f);
	}

	public void Exit()
	{
		_slide.Restart().TweenProperty(_panel, Prop.X, 30f, 0.22f).In(Trans.Cubic);
	}

	public void ResetPose()
	{
		_slide.Stop();
		_panel.Position = Vector2.Zero;
		_panel.Modulate = Colors.White;
	}
}
