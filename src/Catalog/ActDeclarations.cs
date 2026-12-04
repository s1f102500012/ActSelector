using Godot;
using MegaCrit.Sts2.Core.Modding;

namespace ActSelector.Catalog;

internal static class ActDeclarations
{
	private static readonly List<ActDeclaration> Runtime = [];
	private static List<ActDeclaration>? _fromFiles;

	public static event Action? Changed;

	public static IReadOnlyDictionary<string, ActDeclaration> Merged()
	{
		Dictionary<string, ActDeclaration> merged = new(StringComparer.Ordinal);
		foreach (ActDeclaration declaration in FromFiles().Concat(Runtime))
		{
			merged[declaration.ActId] = merged.TryGetValue(declaration.ActId, out ActDeclaration? earlier)
				? declaration.Over(earlier)
				: declaration;
		}

		return merged;
	}

	public static void Add(IEnumerable<ActDeclaration> declarations)
	{
		Runtime.AddRange(declarations);
		Changed?.Invoke();
	}

	internal static List<ActDeclaration> ReplaceRuntime(IEnumerable<ActDeclaration> declarations)
	{
		List<ActDeclaration> previous = [.. Runtime];
		Runtime.Clear();
		Runtime.AddRange(declarations);
		Changed?.Invoke();
		return previous;
	}

	private static List<ActDeclaration> FromFiles()
	{
		if (_fromFiles != null)
		{
			return _fromFiles;
		}

		_fromFiles = [];
		foreach (Mod mod in LoadedMods())
		{
			string folder = ProjectSettings.GlobalizePath(mod.path);
			string file = Path.Combine(folder, ActDeclaration.FileName);
			if (!File.Exists(file))
			{
				continue;
			}

			string origin = mod.manifest?.id ?? Path.GetFileName(folder);
			try
			{
				List<ActDeclaration> declarations = ActDeclaration.Parse(File.ReadAllText(file), origin, folder);
				_fromFiles.AddRange(declarations);
				ModLog.Info($"Read {declarations.Count} act declaration(s) from {origin}.");
			}
			catch (Exception ex)
			{
				ModLog.Warn($"Failed to read {file}: {ex.Message}");
			}
		}

		return _fromFiles;
	}

	private static IEnumerable<Mod> LoadedMods()
	{
		try
		{
			return ModManager.GetLoadedMods().ToList();
		}
		catch (Exception ex)
		{
			ModLog.Warn($"Could not list the loaded mods: {ex.Message}");
			return [];
		}
	}
}
