using Godot;
using ActSelector.Catalog;

namespace ActSelector.Ui.Art;

internal static class CustomArt
{
	private static readonly Dictionary<string, Texture2D?> Cache = new(StringComparer.Ordinal);

	public static Texture2D? Load(ActDeclaration? declaration)
	{
		if (declaration?.Image is not { Length: > 0 } image)
		{
			return null;
		}

		bool resource = image.StartsWith("res://", StringComparison.Ordinal) || image.StartsWith("user://", StringComparison.Ordinal);
		string path = image;
		Texture2D? texture = null;
		try
		{
			if (!resource && !Path.IsPathRooted(image))
			{
				path = declaration.BaseDir is { } baseDir ? Path.GetFullPath(Path.Combine(baseDir, image)) : $"(no base folder)/{image}";
			}

			if (Cache.TryGetValue(path, out Texture2D? cached))
			{
				return cached;
			}

			if (resource)
			{
				texture = ResourceLoader.Exists(path) ? ResourceLoader.Load<Texture2D>(path) : null;
			}
			else if (declaration.BaseDir != null || Path.IsPathRooted(image))
			{
				texture = File.Exists(path) && Image.LoadFromFile(path) is { } picture && !picture.IsEmpty() ? ImageTexture.CreateFromImage(picture) : null;
			}
		}
		catch (Exception ex)
		{
			ModLog.Warn($"Failed to load {path}: {ex.Message}");
		}

		if (texture == null)
		{
			ModLog.Warn($"Image for {declaration.ActId} not found: {path}");
		}

		Cache[path] = texture;
		return texture;
	}
}
