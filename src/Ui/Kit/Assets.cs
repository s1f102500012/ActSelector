using Godot;

namespace ActSelector.Ui.Kit;

internal static class Assets
{
	public const string LeftArrow = "res://images/atlases/ui_atlas.sprites/settings_tiny_left_arrow.tres";
	public const string RightArrow = "res://images/atlases/ui_atlas.sprites/settings_tiny_right_arrow.tres";
	public const string TickOn = "res://images/atlases/ui_atlas.sprites/checkbox_ticked.tres";
	public const string TickOff = "res://images/atlases/ui_atlas.sprites/checkbox_unticked.tres";
	public const string KreonBold = "res://themes/kreon_bold_shared.tres";
	public const string KreonRegular = "res://themes/kreon_regular_shared.tres";

	private static readonly Dictionary<string, Resource?> Cache = new(StringComparer.Ordinal);

	public static Texture2D? Texture(string path) => Load<Texture2D>(path);

	public static Font? Font(string path) => Load<Font>(path);

	public static Texture2D? Tick(bool enabled) => Texture(enabled ? TickOn : TickOff);

	private static T? Load<T>(string path) where T : Resource
	{
		if (!Cache.TryGetValue(path, out Resource? resource))
		{
			try
			{
				resource = ResourceLoader.Exists(path) ? ResourceLoader.Load<T>(path) : null;
			}
			catch (Exception ex)
			{
				ModLog.Warn($"Failed to load {path}: {ex}");
				resource = null;
			}

			Cache[path] = resource;
		}

		return resource as T;
	}
}
