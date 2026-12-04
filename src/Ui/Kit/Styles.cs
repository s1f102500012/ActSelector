namespace ActSelector.Ui.Kit;

internal static class Styles
{
	public static readonly TextStyle Eyebrow = new(Face.Medium, 30, Palette.Cream, Spacing: 2);

	public static readonly TextStyle Source = Eyebrow with { Color = Palette.Gold };

	public static readonly TextStyle ActTitle = new(Face.Bold, 132, Palette.Cream, Spacing: 6, Outline: 10, OutlineAlpha: 0.4f, Shadow: 5);

	public static readonly TextStyle FactKey = new(Face.Bold, 26, Palette.Gold, Spacing: 2);

	public static readonly TextStyle FactValue = new(Face.Medium, 26, Palette.Cream);

	public static readonly TextStyle State = new(Face.Bold, 42, Palette.Green, Spacing: 3);

	public static readonly TextStyle Hint = new(Face.Medium, 22, Palette.Cream.WithAlpha(0.86f));

	public static readonly TextStyle SlotHeader = new(Face.Bold, 23, Palette.Gold, Spacing: 3);

	public static readonly TextStyle CardTag = new(Face.Medium, 17, Palette.Cream.WithAlpha(0.82f), Shadow: 0);

	public static readonly TextStyle ModdedCardTag = CardTag with { Color = Palette.Gold };

	public static readonly TextStyle CardName = new(Face.Bold, 29, Palette.Cream, Spacing: 2, Outline: 7, OutlineAlpha: 0.75f, Shadow: 0);

	public static readonly TextStyle Toast = new(Face.Bold, 28, Palette.Cream, Spacing: 2);
}
