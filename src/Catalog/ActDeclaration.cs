using System.Text.Json;

namespace ActSelector.Catalog;

internal sealed record ActDeclaration(
	string ActId,
	bool? EnabledByDefault,
	bool? Hidden,
	IReadOnlyDictionary<string, string>? Name,
	IReadOnlyDictionary<string, string>? Source,
	string? Image,
	string Origin,
	string? BaseDir)
{
	public const string FileName = "act_selector.jsonc";

	public ActDeclaration Over(ActDeclaration earlier) => new(
		ActId,
		EnabledByDefault ?? earlier.EnabledByDefault,
		Hidden ?? earlier.Hidden,
		Name ?? earlier.Name,
		Source ?? earlier.Source,
		Image ?? earlier.Image,
		$"{earlier.Origin} < {Origin}",
		Image != null ? BaseDir : earlier.BaseDir);

	public static List<ActDeclaration> Parse(string json, string origin, string? baseDir)
	{
		List<ActDeclaration> declarations = [];
		using JsonDocument document = JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
		JsonElement root = document.RootElement;
		IEnumerable<JsonElement> entries = root.ValueKind switch
		{
			JsonValueKind.Array => root.EnumerateArray(),
			JsonValueKind.Object when root.TryGetProperty("acts", out JsonElement acts) && acts.ValueKind == JsonValueKind.Array => acts.EnumerateArray(),
			JsonValueKind.Object => [root],
			_ => throw new FormatException("expected an object or an array")
		};

		foreach (JsonElement entry in entries)
		{
			try
			{
				declarations.Add(ParseEntry(entry, origin, baseDir));
			}
			catch (Exception ex) when (ex is FormatException or InvalidOperationException)
			{
				ModLog.Warn($"Skipped an act declaration from {origin}: {ex.Message}");
			}
		}

		return declarations;
	}

	private static ActDeclaration ParseEntry(JsonElement entry, string origin, string? baseDir)
	{
		if (entry.ValueKind != JsonValueKind.Object)
		{
			throw new FormatException("each act must be an object");
		}

		string id = entry.TryGetProperty("id", out JsonElement idElement) && idElement.GetString()?.Trim() is { Length: > 0 } text
			? text
			: throw new FormatException("missing \"id\"");
		return new ActDeclaration(
			id,
			ReadDefault(entry),
			entry.TryGetProperty("hidden", out JsonElement hidden) ? hidden.GetBoolean() : null,
			ReadLocalized(entry, "name"),
			ReadLocalized(entry, "source"),
			entry.TryGetProperty("image", out JsonElement image) ? image.GetString() : null,
			origin,
			baseDir);
	}

	private static bool? ReadDefault(JsonElement entry)
	{
		if (!entry.TryGetProperty("default", out JsonElement value))
		{
			return null;
		}

		return value.ValueKind switch
		{
			JsonValueKind.True => true,
			JsonValueKind.False => false,
			JsonValueKind.String when value.GetString() is "on" => true,
			JsonValueKind.String when value.GetString() is "off" => false,
			_ => throw new FormatException("\"default\" must be \"on\" or \"off\"")
		};
	}

	private static IReadOnlyDictionary<string, string>? ReadLocalized(JsonElement entry, string property)
	{
		if (!entry.TryGetProperty(property, out JsonElement value))
		{
			return null;
		}

		Dictionary<string, string> texts = new(StringComparer.OrdinalIgnoreCase);
		switch (value.ValueKind)
		{
			case JsonValueKind.String:
				Put(texts, "", value);
				break;
			case JsonValueKind.Object:
				foreach (JsonProperty pair in value.EnumerateObject())
				{
					Put(texts, pair.Name, pair.Value);
				}

				break;
			default:
				throw new FormatException($"\"{property}\" must be a string or an object of language codes");
		}

		return texts.Count > 0 ? texts : null;
	}

	private static void Put(Dictionary<string, string> texts, string language, JsonElement value)
	{
		if (value.ValueKind == JsonValueKind.String && value.GetString() is { } text && !string.IsNullOrWhiteSpace(text))
		{
			texts[language] = text;
		}
	}
}
