using System.Reflection;

namespace ActSelector;

internal static class ModInfo
{
	public const string Id = "ActSelector";
	public const string HarmonyId = "Natsuki.ActSelector";

	public static readonly string TargetGameVersion = typeof(ModInfo).Assembly
		.GetCustomAttributes<AssemblyMetadataAttribute>()
		.FirstOrDefault(attribute => attribute.Key == nameof(TargetGameVersion))?.Value ?? "unknown";
}
