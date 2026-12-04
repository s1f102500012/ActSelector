using Godot;
using ActSelector.Ui.Kit;
using Trans = Godot.Tween.TransitionType;

namespace ActSelector.Ui;

internal sealed class ActCard
{
	public static readonly Vector2 Size = new(216f, 124f);

	private const float MaxTagWidth = 140f;

	private const string GrayUniform = "gray";
	private const string BrightnessUniform = "bright";
	private const string GrayParam = "shader_parameter/" + GrayUniform;
	private const string BrightnessParam = "shader_parameter/" + BrightnessUniform;

	private static readonly float[] ShakeOffsets = [-10f, 9f, -6f, 4f, 0f];
	private static Shader? _grayscale;

	private readonly Control _card;
	private readonly Panel _glow;
	private readonly TextureRect _art;
	private readonly ShaderMaterial _artShade;
	private readonly StyleBoxFlat _frame;
	private readonly TextureRect _tick;
	private readonly Label _name;

	private readonly TweenSlot _pose;

	private readonly TweenSlot _state;

	private readonly TweenSlot _tickPop;
	private bool _focused;
	private bool _hovered;

	private bool _sinking;
	private bool? _enabled;

	public ActCard(Control cell, ActInfo info, int index)
	{
		Info = info;
		Index = index;

		_card = cell.Add(new Control { Name = "Card", Size = ActCard.Size, PivotOffset = new Vector2(ActCard.Size.X / 2f, ActCard.Size.Y) }.Clickable());
		_glow = _card.Fill(Nodes.Passive<Panel>("Glow").Styled(GlowStyle()));
		_glow.Modulate = Palette.Opacity(0f);

		Panel clip = _card.Fill(Nodes.Passive<Panel>("Clip").Styled(Nodes.Box(Palette.CardBase, 6)));
		clip.ClipChildren = CanvasItem.ClipChildrenMode.AndDraw;
		_artShade = new ShaderMaterial { Shader = Grayscale };
		_art = clip.Fill(Nodes.Cover("Art"));
		_art.TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps;
		_art.Material = _artShade;
		_art.PivotOffset = Size / 2f;
		clip.Fill(Nodes.Gradient(Vector2.Zero, Vector2.Down,
			(0f, Palette.Black(0.35f)), (0.3f, Palette.Black(0f)), (0.5f, Palette.Black(0f)), (1f, Palette.Black(0.88f))));

		_frame = new StyleBoxFlat { DrawCenter = false };
		_frame.SetCornerRadiusAll(6);
		_card.Fill(Nodes.Passive<Panel>("Frame").Styled(_frame));

		_card.Add(SourceTag(info));

		_tick = _card.Add(Nodes.Icon(Assets.Tick(enabled: true), new Vector2(40f, 40f)).Clickable());
		_tick.Position = new Vector2(Size.X - 46f, 6f);
		_tick.PivotOffset = new Vector2(20f, 20f);

		_name = _card.Add(Styles.CardName.NewLabel(info.Name));
		_name.VerticalAlignment = VerticalAlignment.Bottom;
		_name.ClipText = true;
		_name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
		_name.Place(anchors: (0f, 1f, 0f, 1f), offsets: (12f, -54f, Size.X - 10f, -6f));

		_pose = new TweenSlot(_card);
		_state = new TweenSlot(_card);
		_tickPop = new TweenSlot(_tick);

		_card.OnLeftClick(() => Pressed?.Invoke());
		_tick.OnLeftClick(() => TickPressed?.Invoke());
		_card.OnHover(() => SetHovered(true), () => SetHovered(false));
	}

	public event Action? Pressed;

	public event Action? TickPressed;

	public ActInfo Info { get; }

	public int Index { get; }

	public void SetArt(Texture2D? texture)
	{
		_art.Texture = texture;
		_art.Modulate = Palette.Opacity(0f);
		_art.CreateTween().TweenProperty(_art, Prop.Alpha, 1f, 0.3f);
	}

	public void Render(bool focused, bool enabled, bool animate)
	{
		bool flipped = _enabled.HasValue && _enabled != enabled;
		_focused = focused;
		_enabled = enabled;

		_tick.Texture = Assets.Tick(enabled);
		_frame.BorderColor = focused ? Palette.Cream : Palette.Cream.WithAlpha(0.22f);
		_frame.SetBorderWidthAll(focused ? 3 : 2);
		_card.ZIndex = focused ? 2 : 0;

		float gray = enabled ? 0f : 0.9f;
		float brightness = enabled ? 1f : focused ? 0.66f : 0.46f;
		Color nameTint = enabled ? Colors.White : Palette.Muted;
		if (animate)
		{
			Tween fade = _state.Restart(parallel: true);
			fade.TweenProperty(_artShade, GrayParam, gray, 0.3f);
			fade.TweenProperty(_artShade, BrightnessParam, brightness, 0.3f);
			fade.TweenProperty(_name, Prop.Modulate, nameTint, 0.3f);
			if (flipped)
			{
				_tickPop.Pop(_tick);
			}
		}
		else
		{
			_state.Stop();
			_artShade.SetShaderParameter(GrayUniform, gray);
			_artShade.SetShaderParameter(BrightnessUniform, brightness);
			_name.Modulate = nameTint;
		}

		Settle(animate);
	}

	public void Settle(bool animate)
	{
		if (_sinking)
		{
			return;
		}

		(Vector2 position, Vector2 scale) = Pose;
		float glow = _focused ? 1f : 0f;
		Vector2 artZoom = Vector2.One * (_focused || _hovered ? 1.06f : 1f);
		if (!animate)
		{
			_pose.Stop();
			_card.Position = position;
			_card.Scale = scale;
			_card.Modulate = Colors.White;
			_glow.Modulate = Palette.Opacity(glow);
			_art.Scale = artZoom;
			return;
		}

		Trans transition = _focused ? Trans.Back : Trans.Cubic;
		float duration = _focused ? 0.32f : 0.2f;
		Tween motion = _pose.Restart(parallel: true);
		motion.TweenProperty(_card, Prop.Position, position, duration).Out(transition);
		motion.TweenProperty(_card, Prop.Scale, scale, duration).Out(transition);
		motion.TweenProperty(_card, Prop.Alpha, 1f, 0.15f);
		motion.TweenProperty(_glow, Prop.Alpha, glow, 0.25f);
		motion.TweenProperty(_art, Prop.Scale, artZoom, 0.5f).Out(Trans.Cubic);
	}

	public void Rise(float delay)
	{
		_sinking = false;
		(Vector2 position, Vector2 scale) = Pose;
		Tween motion = _pose.Restart(parallel: true);
		_card.Position = position + new Vector2(0f, 56f);
		_card.Scale = scale;
		_card.Modulate = Palette.Opacity(0f);
		_glow.Modulate = Palette.Opacity(0f);
		motion.TweenProperty(_card, Prop.Position, position, 0.5f).SetDelay(delay).Out(Trans.Back);
		motion.TweenProperty(_card, Prop.Alpha, 1f, 0.3f).SetDelay(delay);
		motion.TweenProperty(_glow, Prop.Alpha, _focused ? 1f : 0f, 0.4f).SetDelay(delay + 0.2f);
	}

	public void Sink()
	{
		_sinking = true;
		_pose.Restart().TweenProperty(_card, Prop.Y, 30f, 0.22f).In(Trans.Cubic);
	}

	public void ResetPose()
	{
		_sinking = false;
		Settle(animate: false);
	}

	public void Shake()
	{
		(Vector2 position, Vector2 scale) = Pose;
		Tween shake = _pose.Restart();
		_card.Position = position;
		_card.Scale = scale;
		foreach (float dx in ShakeOffsets)
		{
			shake.TweenProperty(_card, Prop.X, position.X + dx, 0.06f);
		}
	}

	private (Vector2 Position, Vector2 Scale) Pose
	{
		get
		{
			(float lift, float scale) = _focused ? (-8f, 1.06f) : _hovered ? (-5f, 1.03f) : (0f, 1f);
			return (new Vector2(0f, lift), Vector2.One * scale);
		}
	}

	private void SetHovered(bool hovered)
	{
		_hovered = hovered;
		if (hovered)
		{
			Sfx.Hover();
		}

		Settle(animate: true);
	}

	private static PanelContainer SourceTag(ActInfo info)
	{
		PanelContainer tag = Nodes.Passive<PanelContainer>("Tag").Styled(Nodes.Box(Palette.Black(0.6f), 4).WithMargins(8f, 1f, 8f, 2f));
		tag.Position = new Vector2(8f, 8f);
		Label label = tag.Add((info.IsModded ? Styles.ModdedCardTag : Styles.CardTag).NewLabel(info.SourceTag));
		if (label.GetMinimumSize().X > MaxTagWidth)
		{
			label.ClipText = true;
			label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
			label.CustomMinimumSize = new Vector2(MaxTagWidth, 0f);
		}

		return tag;
	}

	private static StyleBoxFlat GlowStyle()
	{
		StyleBoxFlat glow = Nodes.Box(Palette.Gold.WithAlpha(0.35f), 8);
		glow.ShadowColor = Palette.Gold.WithAlpha(0.4f);
		glow.ShadowSize = 16;
		return glow;
	}

	private static Shader Grayscale => _grayscale ??= new Shader
	{
		Code = """
			shader_type canvas_item;
			uniform float gray = 0.0;
			uniform float bright = 1.0;
			void fragment() {
				vec4 c = COLOR;
				float l = dot(c.rgb, vec3(0.299, 0.587, 0.114));
				COLOR = vec4(mix(c.rgb, vec3(l), gray) * bright, c.a);
			}
			"""
	};
}
