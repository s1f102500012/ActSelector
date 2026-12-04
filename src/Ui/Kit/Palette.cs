using Godot;

namespace ActSelector.Ui.Kit;

internal static class Palette
{
	public static readonly Color Cream = new("fff6e2");
	public static readonly Color Gold = new("efc851");
	public static readonly Color Red = new("ff6b5b");
	public static readonly Color Green = new("9be36b");

	public static readonly Color CardBase = new("1b1a17");

	public static readonly Color PanelBase = new(0.03f, 0.03f, 0.03f);

	public static readonly Color Ink = new(0.05f, 0.04f, 0.03f);

	public static readonly Color Muted = new(0.72f, 0.72f, 0.72f);

	public static readonly Color Dimmed = new(0.42f, 0.42f, 0.42f);

	public static Color WithAlpha(this Color color, float alpha) => new(color, alpha);

	public static Color Black(float alpha) => new(0f, 0f, 0f, alpha);

	public static Color Opacity(float alpha) => new(1f, 1f, 1f, alpha);
}
