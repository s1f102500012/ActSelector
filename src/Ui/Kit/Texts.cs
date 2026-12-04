using MegaCrit.Sts2.Core.Localization;

namespace ActSelector.Ui.Kit;

internal static class Texts
{
	public static string Language
	{
		get
		{
			try
			{
				return LocManager.Instance?.Language ?? "eng";
			}
			catch (Exception)
			{
				return "eng";
			}
		}
	}

	public static string Slot(int index) => Chinese ? $"第{index + 1}阶段" : $"Act {index + 1}";

	public static string SlotSummary(int enabled, int total) => Chinese
		? $"本阶段已开启 {enabled}/{total} 个，开局随机一个。"
		: $"{enabled}/{total} enabled in this act; one is picked at random each run.";

	public static string TabTooltip => Pick("阶段", "Acts");

	public static string BaseGame => Pick("原版", "Base Game");

	public static string BaseGameTitle => Pick("《杀戮尖塔2》原版", "Slay the Spire 2");

	public static string Bosses => Pick("首领", "Bosses");

	public static string Enabled => Pick("已开启", "Enabled");

	public static string Disabled => Pick("已关闭", "Disabled");

	public static string SetByHost => Pick("联机时由房主设置。", "Set by the host in multiplayer.");

	public static string WaitingForHost => Pick("等待房主同步…", "Waiting for the host…");

	public static string Locked => Pick("尚未解锁，开局不会出现。", "Not unlocked yet; it won't appear.");

	public static string KeepOnePerSlot => Pick("每个阶段至少保留一个", "Keep at least one enabled in each act");

	public static string HostDecides => Pick("联机时由房主设置", "Set by the host in multiplayer");

	public static string OptIn => Pick("这一幕不在原版随机池里，开启后才会被抽到。", "Not in the base game's random pool; it can only be rolled while enabled.");

	public static string? Localized(IReadOnlyDictionary<string, string>? texts)
	{
		if (texts == null || texts.Count == 0)
		{
			return null;
		}

		foreach (string language in new[] { Language, "", "eng" })
		{
			if (texts.TryGetValue(language, out string? text) && !string.IsNullOrWhiteSpace(text))
			{
				return text;
			}
		}

		return texts.Values.FirstOrDefault(text => !string.IsNullOrWhiteSpace(text));
	}

	private static bool Chinese => Language is "zhs" or "zht";

	private static string Pick(string chinese, string english) => Chinese ? chinese : english;
}
