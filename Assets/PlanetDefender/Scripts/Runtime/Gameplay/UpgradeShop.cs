using System.Collections.Generic;
using UnityEngine;

namespace PlanetDefender
{
    public sealed class UpgradeOffer
    {
        public UpgradeConfig upgrade;
        public int index, currentLevel, price;
        public EvolutionConfig evolution;   // set on an evolution card; index then points at its first ingredient's icon
        public int index2;                  // the second ingredient's icon (evolutions only)
        public bool IsEvolution => evolution != null;
        public bool Affordable(RunState run) => run.sessionGold >= price;
    }

    // Level-up cards (GDD §7–8): three random upgrades that are not maxed, trying to include one the player can
    // afford. At most one purchase per level-up; Skip always works. Once two upgrades are both at their top tier,
    // their evolution takes the first card until it is bought.
    public static class UpgradeShop
    {
        public static List<UpgradeOffer> Roll(GameConfig config, RunState run, System.Random rng, int count = 3, bool free = false)
        {
            var pool = new List<UpgradeOffer>();
            for (int i = 0; i < config.upgrades.Length; i++)
            {
                var up = config.upgrades[i];
                int level = run.Level(up.id);
                if (level >= up.maxLevel) continue;
                pool.Add(new UpgradeOffer { upgrade = up, index = i, currentLevel = level, price = config.UpgradePrice(up, level) });
            }
            for (int i = pool.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (pool[i], pool[j]) = (pool[j], pool[i]); }

            var ready = ReadyEvolutions(config, run);
            UpgradeOffer evo = ready.Count > 0 ? ready[rng.Next(ready.Count)] : null;
            int regular = Mathf.Min(evo != null ? count - 1 : count, pool.Count);
            var picked = pool.GetRange(0, regular);
            bool anyAffordable = picked.Exists(o => o.Affordable(run)) || (evo != null && evo.Affordable(run));
            if (!anyAffordable && picked.Count > 0)
            {
                var cheap = pool.Find(o => o.Affordable(run) && !picked.Contains(o));
                if (cheap != null) picked[picked.Count - 1] = cheap;
            }
            picked.Sort((a, b) => a.price.CompareTo(b.price));
            if (evo != null) picked.Insert(0, evo);
            if (free) foreach (var o in picked) o.price = 0;   // first-run gift: the first reward must never be out of reach
            return picked;
        }

        // Evolutions whose two ingredients are both at their top tier and that this run does not own yet.
        public static List<UpgradeOffer> ReadyEvolutions(GameConfig config, RunState run)
        {
            var list = new List<UpgradeOffer>();
            foreach (var e in config.evolutions)
            {
                if (run.Level(e.id) > 0) continue;
                var a = config.Upgrade(e.a);
                var b = config.Upgrade(e.b);
                if (a == null || b == null || run.Level(a.id) < a.maxLevel || run.Level(b.id) < b.maxLevel) continue;
                list.Add(new UpgradeOffer
                {
                    upgrade = new UpgradeConfig { id = e.id, basePrice = e.price, maxLevel = 1 },
                    evolution = e, index = config.UpgradeIndex(e.a), index2 = config.UpgradeIndex(e.b), currentLevel = 0, price = e.price,
                });
            }
            return list;
        }

        public static bool Buy(RunState run, UpgradeOffer offer)
        {
            if (offer == null || !offer.Affordable(run) || run.Level(offer.upgrade.id) != offer.currentLevel) return false;
            run.sessionGold -= offer.price;
            run.goldSpent += offer.price;
            run.upgrades[offer.upgrade.id] = offer.currentLevel + 1;
            if (offer.IsEvolution) SaveService.Data.stats.evolutions++;
            PlaygamaBridgeAdapter.Analytics(offer.IsEvolution ? "evolution_buy" : "upgrade_buy", new Dictionary<string, object>
                { { "upgrade", offer.upgrade.id }, { "tier", offer.currentLevel + 1 }, { "price", offer.price }, { "level", run.level } });
            return true;
        }
    }
}
