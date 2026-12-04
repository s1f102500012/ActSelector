namespace ActSelector.Toggles;

internal sealed record ToggleOverrides(IReadOnlyList<string> Disabled, IReadOnlyList<string> Enabled)
{
	public static readonly ToggleOverrides None = new([], []);

	public override string ToString() => $"disabled=[{string.Join(", ", Disabled)}] enabled=[{string.Join(", ", Enabled)}]";
}
