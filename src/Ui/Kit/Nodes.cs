using Godot;

namespace ActSelector.Ui.Kit;

internal static class Nodes
{
	public static T Passive<T>(string? name = null) where T : Control, new()
	{
		T control = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
		if (name != null)
		{
			control.Name = name;
		}

		return control;
	}

	public static HBoxContainer Row(int separation, string? name = null) => WithSeparation(Passive<HBoxContainer>(name), separation);

	public static VBoxContainer Column(int separation, string? name = null) => WithSeparation(Passive<VBoxContainer>(name), separation);

	public static Control Spacer(float width = 0f, float height = 0f)
	{
		Control spacer = Passive<Control>();
		spacer.CustomMinimumSize = new Vector2(width, height);
		return spacer;
	}

	public static TextureRect Icon(Texture2D? texture, Vector2 size)
	{
		TextureRect icon = Passive<TextureRect>();
		icon.Texture = texture;
		icon.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
		icon.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
		icon.CustomMinimumSize = size;
		icon.Size = size;
		return icon;
	}

	public static TextureRect Cover(string? name = null)
	{
		TextureRect cover = Passive<TextureRect>(name);
		cover.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
		cover.StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered;
		return cover;
	}

	public static TextureRect Gradient(Vector2 from, Vector2 to, params (float Offset, Color Color)[] stops)
	{
		const int samples = 256;
		TextureRect rect = Passive<TextureRect>();
		rect.Texture = new GradientTexture2D
		{
			Gradient = new Gradient
			{
				Offsets = stops.Select(stop => stop.Offset).ToArray(),
				Colors = stops.Select(stop => stop.Color).ToArray()
			},
			FillFrom = from,
			FillTo = to,
			Width = from.X == to.X ? 1 : samples,
			Height = from.Y == to.Y ? 1 : samples
		};
		rect.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
		rect.StretchMode = TextureRect.StretchModeEnum.Scale;
		return rect;
	}

	public static StyleBoxFlat Box(Color background, int radius, float margin = 0f)
	{
		StyleBoxFlat box = new() { BgColor = background };
		box.SetCornerRadiusAll(radius);
		box.SetContentMarginAll(margin);
		return box;
	}

	public static StyleBoxFlat WithMargins(this StyleBoxFlat box, float left, float top, float right, float bottom)
	{
		box.ContentMarginLeft = left;
		box.ContentMarginTop = top;
		box.ContentMarginRight = right;
		box.ContentMarginBottom = bottom;
		return box;
	}

	public static StyleBoxFlat WithBorder(this StyleBoxFlat box, Color color, int width)
	{
		box.BorderColor = color;
		box.SetBorderWidthAll(width);
		return box;
	}

	public static T Styled<T>(this T panel, StyleBox style) where T : Control
	{
		panel.AddThemeStyleboxOverride("panel", style);
		return panel;
	}

	public static T Add<T>(this Node parent, T child) where T : Node
	{
		parent.AddChild(child);
		return child;
	}

	public static T Fill<T>(this Control parent, T child) where T : Control
	{
		parent.AddChild(child);
		child.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		return child;
	}

	public static T Place<T>(this T control, (float Left, float Top, float Right, float Bottom) anchors, (float Left, float Top, float Right, float Bottom) offsets)
		where T : Control
	{
		control.AnchorLeft = anchors.Left;
		control.AnchorTop = anchors.Top;
		control.AnchorRight = anchors.Right;
		control.AnchorBottom = anchors.Bottom;
		control.OffsetLeft = offsets.Left;
		control.OffsetTop = offsets.Top;
		control.OffsetRight = offsets.Right;
		control.OffsetBottom = offsets.Bottom;
		return control;
	}

	public static T Clickable<T>(this T control) where T : Control
	{
		control.MouseFilter = Control.MouseFilterEnum.Stop;
		control.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
		return control;
	}

	public static void OnLeftClick(this Control control, Action action)
	{
		control.GuiInput += input =>
		{
			if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
			{
				action();
			}
		};
	}

	public static void OnHover(this Control control, Action enter, Action exit)
	{
		control.MouseEntered += enter;
		control.MouseExited += exit;
	}

	private static T WithSeparation<T>(T box, int separation) where T : BoxContainer
	{
		box.AddThemeConstantOverride("separation", separation);
		return box;
	}
}
