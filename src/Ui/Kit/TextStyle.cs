using Godot;

namespace ActSelector.Ui.Kit;

internal enum Face
{
	Bold,

	Medium
}

internal sealed record TextStyle(Face Face, int Size, Color Color, int Spacing = 0, int Outline = 0, float OutlineAlpha = 0.55f, int Shadow = 3)
{
	private static readonly Color ShadowColor = Palette.Black(0.45f);

	public Label NewLabel(string text = "")
	{
		Label label = new() { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
		if (Fonts.Get(Face, Spacing) is { } font)
		{
			label.AddThemeFontOverride("font", font);
		}

		label.AddThemeFontSizeOverride("font_size", Size);
		label.AddThemeColorOverride("font_color", Color);
		if (Outline > 0)
		{
			label.AddThemeColorOverride("font_outline_color", Palette.Ink.WithAlpha(OutlineAlpha));
			label.AddThemeConstantOverride("outline_size", Outline);
		}

		if (Shadow > 0)
		{
			label.AddThemeColorOverride("font_shadow_color", ShadowColor);
			label.AddThemeConstantOverride("shadow_offset_x", Shadow);
			label.AddThemeConstantOverride("shadow_offset_y", Shadow);
		}

		return label;
	}
}
