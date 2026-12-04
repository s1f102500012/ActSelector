using System.Runtime.CompilerServices;

namespace ActSelector;

internal static class PatchGuard
{
	public static void Run(Action body, [CallerMemberName] string patch = "")
	{
		try
		{
			body();
		}
		catch (Exception ex)
		{
			Report(patch, ex);
		}
	}

	public static T Run<T>(Func<T> body, T fallback, [CallerMemberName] string patch = "")
	{
		try
		{
			return body();
		}
		catch (Exception ex)
		{
			Report(patch, ex);
			return fallback;
		}
	}

	private static void Report(string patch, Exception ex) => ModLog.Error($"{patch} failed; the game carries on without it: {ex}");
}
