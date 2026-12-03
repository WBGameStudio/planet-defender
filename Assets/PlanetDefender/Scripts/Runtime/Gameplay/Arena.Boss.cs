using System;
using DG.Tweening;
using UnityEngine;

namespace PlanetDefender
{
    // The boss (roadmap phase 2): a piece of the comet's core. It drifts in from the top, slowly, with glowing weak
    // points on its rim that take triple damage, and sheds shards at the planet while it lives. Normal spawning thins
    // out during the fight. Destroyed: a big payout. Reaching the planet: two lives and nothing paid.
    public sealed partial class Arena
    {
        public Meteor Boss { get; private set; }
        public int BossIndex { get; private set; }
        public float BossFraction => Boss != null && Boss.alive ? Mathf.Clamp01(Boss.hp / Boss.maxHp) : 0f;
        public bool BossIncoming => bossWarnLeft > 0;

        public event Action<int> BossArrived;
        public event Action<Vector3, int> BossDefeated;   // where, which boss (0-based)
        public event Action BossCrashed;

        float bossWarnLeft, bossShardTimer, bossWeakAngle, lastCritText;
        SpriteRenderer[] weakCores;

        // Called at a boss sector: the fight starts after the warning so the banner and radio land first.
        public void QueueBoss(int index)
        {
            if (Boss != null || bossWarnLeft > 0) return;
            BossIndex = index;
            bossWarnLeft = config.boss.warnSeconds;
        }

        void TickBoss(float dt)
        {
            if (bossWarnLeft > 0)
            {
                bossWarnLeft -= dt;
                if (bossWarnLeft <= 0) SpawnBoss();
                return;
            }
            if (Boss == null) return;
            if (!Boss.alive) { EndBoss(); return; }
            // It sweeps in fast until it is fully on screen, then crawls: the fight happens where it can be seen.
            float entered = ViewRect().yMax - Boss.radius * 1.15f;
            Boss.speed = Boss.position.y > entered ? config.boss.speed * 5f : config.boss.speed;
            bossWeakAngle += dt * config.boss.spin;
            PlaceWeakCores();
            bossShardTimer -= dt;
            if (bossShardTimer <= 0)
            {
                bossShardTimer = config.boss.ShardInterval(BossIndex);
                ShedShard();
            }
        }

        void SpawnBoss()
        {
            var cfg = config.Meteor("boss");
            var view = ViewRect();
            Vector2 at = new Vector2(director.Range(-0.35f, 0.35f) * view.width * 0.5f, view.yMax + config.boss.radius * 0.9f);
            SpawnMeteor(cfg, at, null);
            var m = meteors[meteors.Count - 1];
            m.hp = m.maxHp = config.boss.Hp(BossIndex);
            m.radius = config.boss.radius;
            m.speed = config.boss.speed;
            m.body.transform.localScale = Vector3.one * (m.radius * 2f * 1.25f);
            ConfigureTrail(m);
            m.Apply();
            Boss = m;
            Run.bossesSeen = Mathf.Max(Run.bossesSeen, BossIndex + 1);
            bossShardTimer = config.boss.ShardInterval(BossIndex) * 1.4f;
            bossWeakAngle = director.Range(0f, Mathf.PI * 2f);
            director.IntervalScale = config.boss.spawnSlowdown;
            EnsureWeakCores();
            for (int i = 0; i < weakCores.Length; i++)
            {
                weakCores[i].gameObject.SetActive(i < config.boss.weakPoints);
                weakCores[i].transform.localScale = Vector3.zero;
                weakCores[i].transform.DOScale(WeakScale, 0.5f).SetEase(Ease.OutBack).SetDelay(0.2f + i * 0.12f);
            }
            PlaceWeakCores();
            juice.Shake(0.25f, 0.6f);
            juice.Chroma(0.45f, 0.5f);
            AudioService.Instance?.Play(Sfx.BigExplosion, 0.5f, 0.55f);
            HapticsService.Play(Haptic.Heavy);
            BossArrived?.Invoke(BossIndex);
        }

        float WeakScale => config.boss.weakRadius * 2.4f;

        void EnsureWeakCores()
        {
            if (weakCores != null) return;
            weakCores = new SpriteRenderer[Mathf.Max(1, config.boss.weakPoints)];
            for (int i = 0; i < weakCores.Length; i++)
            {
                var core = MakeSprite(transform, "BossWeakPoint", assets.softCircle, assets.glow, 11);
                core.color = new Color(1f, 0.32f, 0.18f).Hdr(2.2f);
                var spark = MakeSprite(core.transform, "Spark", assets.star4, assets.glow, 12);
                spark.color = new Color(1f, 0.85f, 0.55f).Hdr(1.6f);
                spark.transform.localScale = Vector3.one * 0.55f;
                core.gameObject.SetActive(false);
                weakCores[i] = core;
            }
        }

        Vector2 WeakPoint(int i)
        {
            float a = bossWeakAngle + i * Mathf.PI * 2f / Mathf.Max(1, config.boss.weakPoints);
            return Boss.position + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (Boss.radius * 0.8f);
        }

        void PlaceWeakCores()
        {
            if (weakCores == null || Boss == null) return;
            float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.12f;
            for (int i = 0; i < weakCores.Length && i < config.boss.weakPoints; i++)
            {
                var t = weakCores[i].transform;
                t.position = (Vector3)WeakPoint(i);
                t.GetChild(0).localRotation = Quaternion.Euler(0, 0, Time.time * 160f);
                if (!DOTween.IsTweening(t)) t.localScale = Vector3.one * (WeakScale * pulse);
            }
        }

        // A bolt that meets the boss near a glowing core does triple damage.
        float BossHitMultiplier(Meteor m, Vector2 boltPosition, float boltRadius)
        {
            if (m != Boss) return 1f;
            float reach = config.boss.weakRadius + boltRadius;
            for (int i = 0; i < config.boss.weakPoints; i++)
            {
                if ((WeakPoint(i) - boltPosition).sqrMagnitude > reach * reach) continue;
                if (Time.time - lastCritText > 0.18f)
                {
                    lastCritText = Time.time;
                    vfx.Text(boltPosition, "×" + config.boss.weakMultiplier.ToString("0"), Palette.Gold, 3.8f, 0.6f, 0.5f);
                }
                weakCores[i].transform.DOKill(true);
                weakCores[i].transform.DOPunchScale(Vector3.one * 0.5f, 0.2f, 6, 0.5f);
                AudioService.Instance?.Play(Sfx.MeteorHit, 0.55f, 1.45f);
                return config.boss.weakMultiplier;
            }
            return 1f;
        }

        void ShedShard()
        {
            var shard = config.Meteor("shard");
            Vector2 toPlanet = (PlanetCenter - Boss.position).normalized;
            float side = director.Range(-35f, 35f);
            Vector2 from = Boss.position + Rotate(toPlanet, side) * (Boss.radius * 0.95f);
            SpawnMeteor(shard, from, Rotate((PlanetCenter - from).normalized, director.Range(-6f, 6f)));
            Boss.Hit(0.2f, 0.06f);
            vfx.Play(assets.hitSpark, from, 1.2f, null, Mathf.Atan2(toPlanet.y, toPlanet.x) * Mathf.Rad2Deg);
        }

        // Kill() hands the boss here instead of the normal meteor payout.
        void KillBoss(Meteor m)
        {
            Vector2 pos = m.position;
            int index = BossIndex;
            Run.bossKills++;
            SaveService.Data.stats.bossKills++;
            Run.score += Mathf.RoundToInt(config.boss.Score(index) * (Run.challenge != null ? Run.challenge.scoreMultiplier : 1f));
            Run.xp += Mathf.RoundToInt(config.boss.xp * Stats.xpMultiplier);
            int gold = Mathf.RoundToInt(config.boss.Gold(index) * Stats.goldMultiplier);
            Run.sessionGold += gold;
            Run.goldEarned += gold;
            vfx.Play(assets.explosionBig, pos, 3.2f);
            vfx.Play(assets.debris, pos, 3f);
            vfx.Play(assets.shockwave, pos, 4.5f, Palette.Gold);
            DOVirtual.DelayedCall(0.12f, () => vfx.Play(assets.explosionBig, pos + new Vector2(0.6f, 0.3f), 2f), false);
            DOVirtual.DelayedCall(0.24f, () => vfx.Play(assets.explosionBig, pos + new Vector2(-0.5f, -0.4f), 2.2f), false);
            vfx.Text(pos, "+" + UIKit.Num(gold), Palette.Gold, 7f, 1.3f, 1.4f);
            AudioService.Instance?.Play(Sfx.BigExplosion, 1f, 0.8f);
            HapticsService.Play(Haptic.Success);
            TimeController.HitStop(0.14f);
            juice.Shake(0.55f, 0.7f);
            juice.Kick(0.5f, 0.5f);
            juice.Chroma(0.8f, 0.5f);
            juice.BloomPulse(1.6f, 0.9f);
            Release(m, true);
            EndBoss();
            BossDefeated?.Invoke(pos, index);
        }

        // The boss reached the planet: it breaks on impact and takes two lives (a shield or invulnerability soaks one hit).
        void CrashBoss(Meteor m, Vector2 contact)
        {
            vfx.Play(assets.explosionBig, contact, 2.6f);
            vfx.Play(assets.shockwave, contact, 3.5f, Palette.Danger);
            Release(m, true);
            EndBoss();
            BossCrashed?.Invoke();
            for (int i = 0; i < config.boss.impactDamage && Run != null && Run.hp > 0; i++) DamagePlanet(contact);
        }

        void EndBoss()
        {
            Boss = null;
            bossWarnLeft = 0;
            director.IntervalScale = 1f;
            if (weakCores == null) return;
            foreach (var core in weakCores)
            {
                core.transform.DOKill();
                core.gameObject.SetActive(false);
            }
        }
    }
}
