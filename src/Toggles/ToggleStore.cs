using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;
using MegaCrit.Sts2.Core.Saves;

namespace ActSelector.Toggles;

internal static class ToggleStore
{
	private const int CurrentSchema = 2;
	private const string FileName = "settings.json";

	private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

	private static bool _readOnly;

	public static void Load()
	{
		if (!TryResolvePath(out string path))
		{
			return;
		}

		try
		{
			(ToggleOverrides overrides, int schema) = File.Exists(path) ? Parse(File.ReadAllText(path)) : (ToggleOverrides.None, CurrentSchema);
			_readOnly = schema > CurrentSchema;
			ActToggles.LoadLocal(overrides);
			ModLog.Info($"Loaded {path}: {overrides}{(_readOnly ? " (newer schema, read-only)" : "")}.");
		}
		catch (Exception ex)
		{
			_readOnly = true;
			ActToggles.LoadLocal(ToggleOverrides.None);
			ModLog.Warn($"Failed to load {path}; using the defaults and leaving the file untouched: {ex}");
		}
	}

	public static void Save()
	{
		if (_readOnly)
		{
			ModLog.Warn("Settings file is newer or unreadable; not overwriting it.");
			return;
		}

		if (!TryResolvePath(out string path))
		{
			return;
		}

		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			ToggleOverrides overrides = ActToggles.LocalOverrides;
			Document document = new() { SchemaVersion = CurrentSchema, DisabledActs = [.. overrides.Disabled], EnabledActs = [.. overrides.Enabled] };
			string temp = path + ".tmp";
			File.WriteAllText(temp, JsonSerializer.Serialize(document, Json));
			File.Move(temp, path, overwrite: true);
			ModLog.Debug($"Saved {path}.");
		}
		catch (Exception ex)
		{
			ModLog.Warn($"Failed to save {path}: {ex}");
		}
	}

	internal static (ToggleOverrides Overrides, int Schema) Parse(string json)
	{
		Document document = JsonSerializer.Deserialize<Document>(json, Json) ?? new Document();
		return (new ToggleOverrides(document.DisabledActs ?? [], document.EnabledActs ?? []), document.SchemaVersion);
	}

	private static bool TryResolvePath(out string path)
	{
		path = string.Empty;
		try
		{
			SaveManager saves = SaveManager.Instance;
			if (!saves.IsProfileInitialized)
			{
				return false;
			}

			string scoped = UserDataPathProvider.GetProfileScopedPath(saves.CurrentProfileId, $"{ModInfo.Id}/{FileName}");
			path = ProjectSettings.GlobalizePath(scoped);
			return !string.IsNullOrWhiteSpace(path);
		}
		catch (Exception ex)
		{
			ModLog.Warn($"Failed to resolve the settings path: {ex}");
			return false;
		}
	}

	private sealed class Document
	{
		[JsonPropertyName("schema_version")]
		public int SchemaVersion { get; init; } = CurrentSchema;

		[JsonPropertyName("disabled_acts")]
		public List<string>? DisabledActs { get; init; } = [];

		[JsonPropertyName("enabled_acts")]
		public List<string>? EnabledActs { get; init; } = [];
	}
}
