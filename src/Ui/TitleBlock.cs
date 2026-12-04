using Godot;
using ActSelector.Ui.Kit;
using Trans = Godot.Tween.TransitionType;

namespace ActSelector.Ui;

internal sealed class TitleBlock
{
	private static readonly Vector2 Home = new(128f, 150f);
	private const float RuleWidth = 380f;
	private const int MinNameSize = 64;

	private readonly VBoxContainer _block;
	private readonly Label _slot;
	private readonly Label _source;
	private readonly Label _name;
	private readonly TextureRect _rule;
	private readonly HBoxContainer _bossLine;
	private readonly Label _bosses;
	private readonly Control _parent;
	private readonly float _rightMargin;

	private readonly TweenSlot _slide;

	public TitleBlock(Control parent, float rightMargin)
	{
		_parent = parent;
		_rightMargin = rightMargin;
		_block = parent.Add(Nodes.Column(0, "Title"));
		_block.Position = Home;
		_block.CustomMinimumSize = new Vector2(900f, 0f);

		HBoxContainer eyebrow = _block.Add(Nodes.Row(0));
		_slot = eyebrow.Add(Styles.Eyebrow.NewLabel());
		_source = eyebrow.Add(Styles.Source.NewLabel());
		_name = _block.Add(Styles.ActTitle.NewLabel());
		_block.Add(Nodes.Spacer(height: 18f));
		_rule = _block.Add(Nodes.Gradient(Vector2.Zero, Vector2.Right, (0f, Palette.Gold), (0.7f, Palette.Gold.WithAlpha(0.45f)), (1f, Palette.Gold.WithAlpha(0f))));
		_rule.CustomMinimumSize = new Vector2(RuleWidth, 2f);
		_rule.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
		_block.Add(Nodes.Spacer(height: 22f));

		_bossLine = _block.Add(Nodes.Row(26));
		_bossLine.Add(Styles.FactKey.NewLabel(Texts.Bosses));
		_bosses = _bossLine.Add(Styles.FactValue.NewLabel());
		_bosses.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		_bosses.CustomMinimumSize = new Vector2(700f, 0f);

		_slide = new TweenSlot(_block);
		parent.Resized += FitName;
	}

	public void Bind(ActInfo info)
	{
		_slot.Text = $"{Texts.Slot(info.Slot)}  ·  ";
		_source.Text = info.SourceTitle;
		_name.Text = info.Name;
		FitName();
		_bosses.Text = string.Join("  ·  ", info.Bosses);
		_bossLine.Visible = info.Bosses.Count > 0;
	}

	public void Snap(ActInfo info)
	{
		Bind(info);
		ResetPose();
	}

	public void SlideTo(ActInfo info, int direction)
	{
		float dx = 34f * direction;
		Tween slide = _slide.Restart();
		slide.TweenProperty(_block, Prop.X, Home.X - dx, 0.1f).In(Trans.Cubic);
		slide.Parallel().TweenProperty(_block, Prop.Alpha, 0f, 0.1f);
		slide.Then(() =>
		{
			Bind(info);
			_block.Position = Home + new Vector2(dx, 0f);
			_rule.Scale = new Vector2(0f, 1f);
		});
		slide.TweenProperty(_block, Prop.X, Home.X, 0.42f).Out(Trans.Expo);
		slide.Parallel().TweenProperty(_block, Prop.Alpha, 1f, 0.24f);
		slide.Parallel().TweenProperty(_rule, Prop.ScaleX, 1f, 0.55f).Out(Trans.Cubic);
	}

	public void Enter()
	{
		_block.Position = Home - new Vector2(44f, 0f);
		_rule.Scale = new Vector2(0f, 1f);
		Tween tween = _slide.Restart(parallel: true);
		tween.TweenProperty(_block, Prop.X, Home.X, 0.6f).SetDelay(0.08f).Out(Trans.Expo);
		tween.FadeIn(_block, delay: 0.08f);
		tween.TweenProperty(_rule, Prop.ScaleX, 1f, 0.7f).SetDelay(0.22f).Out(Trans.Expo);
	}

	public void Exit()
	{
		_slide.Restart().TweenProperty(_block, Prop.X, Home.X - 30f, 0.22f).In(Trans.Cubic);
	}

	public void ResetPose()
	{
		_slide.Stop();
		_block.Position = Home;
		_block.Modulate = Colors.White;
		_rule.Scale = Vector2.One;
	}

	private void FitName()
	{
		int size = Styles.ActTitle.Size;
		float available = _parent.Size.X - Home.X - _rightMargin;
		if (available > 0f && _name.GetThemeFont("font") is { } font)
		{
			float width = font.GetStringSize(_name.Text, HorizontalAlignment.Left, -1f, size).X + Styles.ActTitle.Outline * 2;
			if (width > available)
			{
				size = Math.Max(MinNameSize, (int)(size * available / width));
			}
		}

		_name.AddThemeFontSizeOverride("font_size", size);
	}
}
