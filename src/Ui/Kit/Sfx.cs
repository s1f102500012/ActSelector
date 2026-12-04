using MegaCrit.Sts2.Core.Commands;

namespace ActSelector.Ui.Kit;

internal static class Sfx
{
	public static void Click() => Play("event:/sfx/ui/clicks/ui_click");

	public static void Hover() => Play("event:/sfx/ui/clicks/ui_hover");

	private static void Play(string sfx)
	{
		try
		{
			SfxCmd.Play(sfx);
		}
		catch (Exception ex)
		{
			ModLog.Debug($"Failed to play {sfx}: {ex.Message}");
		}
	}
}
