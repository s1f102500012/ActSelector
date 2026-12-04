using MegaCrit.Sts2.Core.Logging;

namespace ActSelector;

internal static class ModLog
{
	private const string Prefix = "[" + ModInfo.Id + "] ";

	private static readonly HashSet<string> Warned = new(StringComparer.Ordinal);

	public static void Debug(string message) => Log.Debug(Prefix + message);

	public static void Info(string message) => Log.Info(Prefix + message);

	public static void Warn(string message) => Log.Warn(Prefix + message);

	public static void WarnOnce(string message)
	{
		if (Warned.Add(message))
		{
			Warn(message);
		}
	}

	public static void Error(string message) => Log.Error(Prefix + message);
}
