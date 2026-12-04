using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Unlocks;
using ActSelector.Catalog;

namespace ActSelector.Rolling;

internal static class ActRoll
{
	public sealed record Filter(string Seed, IReadOnlySet<string> Enabled);

	public static bool IsVanilla(IReadOnlySet<string> enabled, IReadOnlyList<IReadOnlyList<ActModel>>? pool = null)
	{
		pool ??= ModelDb.ActsByIndex;
		return Enumerable.Range(0, pool.Count).All(slot => CandidatesFor(slot, enabled, pool).SequenceEqual(pool[slot]));
	}

	public static List<ActModel> CandidatesFor(int slot, IReadOnlySet<string> enabled, IReadOnlyList<IReadOnlyList<ActModel>> pool)
	{
		IReadOnlyList<ActModel> pooled = pool[slot];
		IEnumerable<ActModel> extras = enabled
			.Where(key => pooled.All(act => act.Key() != key))
			.Order(StringComparer.Ordinal)
			.Select(ActCatalog.ResolveAct)
			.OfType<ActModel>()
			.Where(act => act.Index == slot);
		return pooled.Where(act => enabled.Contains(act.Key())).Concat(extras).ToList();
	}

	public static List<ActModel> Apply(IEnumerable<ActModel> rolled, Filter filter, UnlockState unlocks, IReadOnlyList<IReadOnlyList<ActModel>>? pool = null)
	{
		pool ??= ModelDb.ActsByIndex;
		List<ActModel> acts = rolled.ToList();
		Rng rng = new(StringHelper.GetDeterministicHashCode(filter.Seed), "act_selector");
		for (int slot = 0; slot < acts.Count && slot < pool.Count; slot++)
		{
			ActModel picked = acts[slot];
			List<ActModel> enabled = CandidatesFor(slot, filter.Enabled, pool);
			bool withExtras = enabled.Any(act => !pool[slot].Contains(act));
			if (!withExtras && enabled.Contains(picked))
			{
				continue;
			}

			List<ActModel> candidates = enabled.Where(act => act.IsUnlocked(unlocks)).OrderBy(act => act.Key(), StringComparer.Ordinal).ToList();
			if (candidates.Count == 0)
			{
				ModLog.Warn($"Act {slot + 1}: no enabled unlocked act; keeping {picked.Id.Entry}.");
				continue;
			}

			acts[slot] = rng.NextItem(candidates)!;
			ModLog.Info($"Act {slot + 1}: {picked.Id.Entry} -> {acts[slot].Id.Entry} from {candidates.Count} candidates.");
		}

		return acts;
	}
}
