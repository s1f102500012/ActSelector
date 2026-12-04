using Godot;
using MegaCrit.Sts2.Core.Localization.Fonts;

namespace ActSelector.Ui.Kit;

internal static class Fonts
{
	private static readonly Dictionary<(Face Face, int Spacing), Font?> Cache = new();
	private static string? _language;

	public static Font? Get(Face face, int spacing = 0)
	{
		string language = Texts.Language;
		if (_language != language)
		{
			Cache.Clear();
			_language = language;
		}

		if (!Cache.TryGetValue((face, spacing), out Font? font))
		{
			font = Resolve(face, language);
			if (font != null && spacing != 0)
			{
				font = new FontVariation { BaseFont = font, SpacingGlyph = spacing };
			}

			Cache[(face, spacing)] = font;
		}

		return font;
	}

	private static Font? Resolve(Face face, string language)
	{
		FontType type = face switch
		{
			Face.Bold => FontType.Bold,
			Face.Medium when language is "zhs" or "zht" or "jpn" => FontType.Italic,
			_ => FontType.Regular
		};
		try
		{
			if (FontManager.GetSubstituteFont(language, type) is { } font)
			{
				return font;
			}
		}
		catch (Exception ex)
		{
			ModLog.Warn($"Failed to resolve the {type} font for {language}: {ex}");
		}

		return Assets.Font(face == Face.Bold ? Assets.KreonBold : Assets.KreonRegular);
	}
}
