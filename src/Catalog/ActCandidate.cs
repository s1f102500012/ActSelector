using MegaCrit.Sts2.Core.Models;

namespace ActSelector.Catalog;

internal sealed record ActCandidate(ActModel Act, bool InPool, bool EnabledByDefault, bool Hidden, ActDeclaration? Declaration)
{
	public string Key => Act.Key();

	public int Slot => Act.Index;
}
