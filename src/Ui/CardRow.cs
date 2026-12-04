using Godot;
using ActSelector.Ui.Kit;
using Trans = Godot.Tween.TransitionType;

namespace ActSelector.Ui;

internal sealed class CardRow
{
	private const float HeaderHeight = 34f;
	private const int HeaderGap = 22;
	private const int CardGap = 14;
	private const int GroupGap = 46;
	private const float ArrowCellWidth = 60f;
	private static readonly Vector2 ArrowSize = new(38f, 69f);

	private readonly Control _wrap;
	private readonly HBoxContainer _row;
	private readonly List<ActCard> _cards = [];
	private readonly List<Control> _headers = [];
	private readonly List<Control> _arrows = [];
	private readonly Dictionary<int, Action> _arrowPress = [];

	private readonly TweenSlot _fade;

	public CardRow(Control parent, IReadOnlyList<IReadOnlyList<ActInfo>> slots)
	{
		_wrap = parent.Add(Nodes.Passive<Control>("RowWrap")).Place(anchors: (0f, 1f, 1f, 1f), offsets: (0f, -330f, 0f, -100f));
		_row = _wrap.Fill(Nodes.Row(GroupGap, "Row"));
		_row.Alignment = BoxContainer.AlignmentMode.Center;
		_row.Add(Arrow(Assets.LeftArrow, -1));
		for (int slot = 0; slot < slots.Count; slot++)
		{
			if (slots[slot].Count > 0)
			{
				_row.Add(Group(slot, slots[slot]));
			}
		}

		_row.Add(Arrow(Assets.RightArrow, +1));
		_fade = new TweenSlot(_wrap);

		_wrap.Resized += Fit;
		Fit();
	}

	public event Action<int>? Stepped;

	public IReadOnlyList<ActCard> Cards => _cards;

	public void Enter()
	{
		Tween tween = _fade.Restart(parallel: true);
		for (int i = 0; i < _headers.Count; i++)
		{
			tween.FadeIn(_headers[i], delay: 0.2f + i * 0.06f);
		}

		foreach (Control arrow in _arrows)
		{
			tween.FadeIn(arrow, delay: 0.38f);
		}

		foreach (ActCard card in _cards)
		{
			card.Rise(delay: 0.16f + card.Index * 0.045f);
		}
	}

	public void Exit()
	{
		_fade.Stop();
		foreach (ActCard card in _cards)
		{
			card.Sink();
		}
	}

	public void ResetPose()
	{
		_fade.Stop();
		foreach (Control item in _headers.Concat(_arrows))
		{
			item.Modulate = Colors.White;
		}

		foreach (ActCard card in _cards)
		{
			card.ResetPose();
		}
	}

	public void Step(int direction) => _arrowPress[direction]();

	private VBoxContainer Group(int slot, IReadOnlyList<ActInfo> acts)
	{
		VBoxContainer group = Nodes.Column(HeaderGap);
		_headers.Add(group.Add(Header(slot)));
		HBoxContainer cards = group.Add(Nodes.Row(CardGap));
		foreach (ActInfo act in acts)
		{
			Control cell = cards.Add(Nodes.Spacer(ActCard.Size.X, ActCard.Size.Y));
			_cards.Add(new ActCard(cell, act, _cards.Count));
		}

		return group;
	}

	private static HBoxContainer Header(int slot)
	{
		HBoxContainer header = Nodes.Row(12);
		header.CustomMinimumSize = new Vector2(0f, HeaderHeight);
		header.Add(Nodes.Spacer(width: 4f));
		Label title = header.Add(Styles.SlotHeader.NewLabel(Texts.Slot(slot)));
		title.VerticalAlignment = VerticalAlignment.Center;
		TextureRect rule = header.Add(Nodes.Gradient(Vector2.Zero, Vector2.Right, (0f, Palette.Gold.WithAlpha(0.7f)), (1f, Palette.Gold.WithAlpha(0f))));
		rule.CustomMinimumSize = new Vector2(0f, 1f);
		rule.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		rule.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
		return header;
	}

	private Control Arrow(string texturePath, int direction)
	{
		Control cell = Nodes.Spacer(ArrowCellWidth, HeaderHeight + HeaderGap + ActCard.Size.Y);
		TextureRect arrow = cell.Add(Nodes.Icon(Assets.Texture(texturePath), ArrowSize).Clickable());
		Vector2 home = new((ArrowCellWidth - ArrowSize.X) / 2f, HeaderHeight + HeaderGap + (ActCard.Size.Y - ArrowSize.Y) / 2f);
		arrow.Position = home;
		arrow.PivotOffset = ArrowSize / 2f;

		TweenSlot nudge = new(arrow);
		TweenSlot zoom = new(arrow);
		void Press()
		{
			Sfx.Click();
			Stepped?.Invoke(direction);
			Tween tween = nudge.Restart();
			tween.TweenProperty(arrow, Prop.X, home.X + 8f * direction, 0.07f).Out(Trans.Cubic);
			tween.TweenProperty(arrow, Prop.X, home.X, 0.18f).Out(Trans.Back);
		}

		_arrowPress[direction] = Press;
		arrow.OnLeftClick(Press);
		arrow.OnHover(
			() =>
			{
				Sfx.Hover();
				zoom.ScaleTo(arrow, 1.15f, 0.12f);
			},
			() => zoom.ScaleTo(arrow, 1f, 0.15f));
		_arrows.Add(cell);
		return cell;
	}

	private void Fit()
	{
		if (_wrap.Size.X <= 0f)
		{
			return;
		}

		float needed = Math.Max(1f, _row.GetCombinedMinimumSize().X);
		float available = Math.Max(400f, _wrap.Size.X - 80f);
		_wrap.PivotOffset = new Vector2(_wrap.Size.X / 2f, _wrap.Size.Y);
		_wrap.Scale = Vector2.One * Math.Min(1f, available / needed);
	}
}
