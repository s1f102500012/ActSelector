using ActSelector.Catalog;
using ActSelector.Toggles;

namespace ActSelector;

public static class ActSelectorApi
{
	public const int Version = 1;

	public static int Declare(string json, string? imageBaseDir)
	{
		try
		{
			List<ActDeclaration> declarations = ActDeclaration.Parse(json, "api", imageBaseDir);
			ActDeclarations.Add(declarations);
			ModLog.Info($"Registered {declarations.Count} act declaration(s) through the API.");
			return declarations.Count;
		}
		catch (Exception ex)
		{
			ModLog.Warn($"ActSelectorApi.Declare failed: {ex.Message}");
			return 0;
		}
	}

	public static bool IsCandidate(string actId) => Guard(() => ActCatalog.Find(actId) != null);

	public static bool IsEnabled(string actId) => Guard(() => ActCatalog.Find(actId) is { } candidate && ActToggles.IsEnabled(candidate));

	private static bool Guard(Func<bool> query)
	{
		try
		{
			return query();
		}
		catch (Exception ex)
		{
			ModLog.Warn($"ActSelectorApi query failed: {ex.Message}");
			return false;
		}
	}
}
