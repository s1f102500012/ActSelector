using Godot;
using ActSelector.Ui.Kit;
using Trans = Godot.Tween.TransitionType;

namespace ActSelector.Ui;

internal sealed class ArrowTab
{
	private const float PointUp = -Mathf.Pi / 2f;
	private const float PointDown = Mathf.Pi / 2f;
	private static readonly Vector2 ArrowSize = new(30f, 44f);

	private readonly Control _tab;
	private readonly Panel _plate;
	private readonly TextureRect _arrow;
	private readonly TweenSlot _turn;
	private readonly TweenSlot _highlight;
	private readonly TweenSlot _visibility;

	public ArrowTab(Control parent)
	{
		_tab = parent.Add(new Control { Name = "ArrowTab", TooltipText = Texts.TabTooltip }.Clickable())
			.Place(anchors: (0.5f, 1f, 0.5f, 1f), offsets: (-44f, -48f, 44f, 0f));
		StyleBoxFlat plate = Nodes.Box(Palette.Black(0.5f), 0);
		plate.CornerRadiusTopLeft = 18;
		plate.CornerRadiusTopRight = 18;
		_plate = _tab.Fill(Nodes.Passive<Panel>("Plate").Styled(plate));

		_arrow = _tab.Add(Nodes.Icon(Assets.Texture(Assets.RightArrow), ArrowSize));
		_arrow.Position = new Vector2(29f, 3f);
		_arrow.PivotOffset = ArrowSize / 2f;
		_arrow.Rotation = PointUp;

		_turn = new TweenSlot(_arrow);
		_highlight = new TweenSlot(_tab);
		_visibility = new TweenSlot(_tab);

		_tab.OnLeftClick(() => Pressed?.Invoke());
		_tab.OnHover(
			() =>
			{
				Sfx.Hover();
				Highlight(true);
			},
			() => Highlight(false));
		StartBobbing();
	}

	public event Action? Pressed;

	public void PointTo(bool open, bool animate)
	{
		float rotation = open ? PointDown : PointUp;
		if (animate)
		{
			_turn.Restart().TweenProperty(_arrow, Prop.Rotation, rotation, 0.22f).Out(Trans.Back);
		}
		else
		{
			_turn.Stop();
			_arrow.Rotation = rotation;
		}
	}

	public void SetLocked(bool locked)
	{
		_tab.MouseFilter = locked ? Control.MouseFilterEnum.Ignore : Control.MouseFilterEnum.Stop;
		_visibility.Restart().TweenProperty(_tab, Prop.Alpha, locked ? 0f : 1f, 0.2f);
	}

	private void Highlight(bool on)
	{
		float duration = on ? 0.12f : 0.15f;
		Tween tween = _highlight.Restart(parallel: true);
		tween.TweenProperty(_arrow, Prop.Scale, Vector2.One * (on ? 1.15f : 1f), duration);
		tween.TweenProperty(_plate, Prop.Modulate, on ? new Color(1.6f, 1.6f, 1.6f) : Colors.White, duration);
	}

	private void StartBobbing()
	{
		Tween bob = _arrow.CreateTween().SetLoops();
		bob.TweenProperty(_arrow, Prop.Y, 0f, 0.9f).InOut(Trans.Sine);
		bob.TweenProperty(_arrow, Prop.Y, 5f, 0.9f).InOut(Trans.Sine);
	}
}
