using MegaCrit.Sts2.Core.Models;

namespace ActSelector;

internal static class ActKeys
{
	public static string Key(this ActModel act) => act.Id.Entry;
}
