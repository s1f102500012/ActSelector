using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using ActSelector.Catalog;
using ActSelector.Ui.Art;
using ActSelector.Ui.Kit;

namespace ActSelector.Ui;

internal sealed record ActInfo(ActCandidate Candidate, string Name, string? ModName, bool IsModded, IReadOnlyList<string> Bosses)
{
	public ActModel Act => Candidate.Act;

	public int Slot => Candidate.Slot;

	public string SourceTag => ModName ?? Texts.BaseGame;

	public string SourceTitle => ModName ?? Texts.BaseGameTitle;

	public Texture2D? DeclaredArt => CustomArt.Load(Candidate.Declaration);

	public static IReadOnlyList<IReadOnlyList<ActInfo>> CollectSlots()
	{
		Dictionary<Assembly, string> modNames = ModNamesByAssembly();
		return Enumerable.Range(0, ActCatalog.Slots.Count)
			.Select(slot => (IReadOnlyList<ActInfo>)ActCatalog.Visible(slot).Select(candidate => From(candidate, modNames)).ToList())
			.ToList();
	}

	private static ActInfo From(ActCandidate candidate, IReadOnlyDictionary<Assembly, string> modNames)
	{
		ActModel act = candidate.Act;
		ActDeclaration? declaration = candidate.Declaration;
		Assembly assembly = act.GetType().Assembly;
		bool modded = assembly != typeof(ActModel).Assembly;
		string? source = Texts.Localized(declaration?.Source)
			?? (modded ? modNames.GetValueOrDefault(assembly) ?? assembly.GetName().Name : null);
		return new ActInfo(candidate, Texts.Localized(declaration?.Name) ?? TitleOf(act), source, modded, BossesOf(act));
	}

	private static string TitleOf(ActModel act)
	{
		try
		{
			return act.Title.GetFormattedText();
		}
		catch (Exception ex)
		{
			ModLog.Debug($"Could not read the title of {act.Id.Entry}: {ex.Message}");
			return act.Id.Entry;
		}
	}

	private static IReadOnlyList<string> BossesOf(ActModel act)
	{
		try
		{
			return act.BossDiscoveryOrder
				.Select(encounter => encounter.Title.GetFormattedText())
				.Where(title => !string.IsNullOrWhiteSpace(title))
				.Distinct()
				.ToList();
		}
		catch (Exception ex)
		{
			ModLog.Debug($"Could not read the bosses of {act.Id.Entry}: {ex.Message}");
			return [];
		}
	}

	private static Dictionary<Assembly, string> ModNamesByAssembly()
	{
		Dictionary<Assembly, string> names = new();
		try
		{
			foreach (Mod mod in ModManager.GetLoadedMods())
			{
				if (mod.manifest?.name is not { Length: > 0 } name || mod.assemblies == null)
				{
					continue;
				}

				foreach (Assembly assembly in mod.assemblies)
				{
					names.TryAdd(assembly, name);
				}
			}
		}
		catch (Exception ex)
		{
			ModLog.Debug($"Could not read the mod list: {ex.Message}");
		}

		return names;
	}
}
