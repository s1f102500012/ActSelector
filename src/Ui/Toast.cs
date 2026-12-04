using Godot;
using ActSelector.Ui.Kit;
using Trans = Godot.Tween.TransitionType;

namespace ActSelector.Ui;

internal sealed class Toast
{
	private const float Top = -24f;

	private readonly Control _parent;
	private readonly PanelContainer _panel;
	private readonly Label _label;
	private readonly TweenSlot _motion;

	public Toast(Control parent)
	{
		_parent = parent;
		StyleBoxFlat plate = Nodes.Box(Palette.PanelBase.WithAlpha(0.82f), 10)
			.WithMargins(36f, 16f, 36f, 16f)
			.WithBorder(Palette.Gold.WithAlpha(0.35f), 1);
		_panel = parent.Add(Nodes.Passive<PanelContainer>("Toast").Styled(plate))
			.Place(anchors: (0.5f, 0.5f, 0.5f, 0.5f), offsets: (0f, Top, 0f, 0f));
		_panel.GrowHorizontal = Control.GrowDirection.Both;
		_panel.Modulate = Palette.Opacity(0f);
		_label = _panel.Add(Styles.Toast.NewLabel());
		_motion = new TweenSlot(_panel);
	}

	public void Show(string text)
	{
		_label.Text = text;
		_panel.Size = Vector2.Zero;
		float restY = _parent.Size.Y / 2f + Top;
		_panel.Modulate = Palette.Opacity(0f);
		_panel.Position = new Vector2(_panel.Position.X, restY + 16f);

		Tween tween = _motion.Restart(parallel: true);
		tween.TweenProperty(_panel, Prop.Alpha, 1f, 0.16f);
		tween.TweenProperty(_panel, Prop.Y, restY, 0.26f).Out(Trans.Back);
		tween.Chain().TweenInterval(1.1f);
		tween.Chain().TweenProperty(_panel, Prop.Alpha, 0f, 0.25f);
	}
}
