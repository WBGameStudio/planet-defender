using System.Collections.Generic;
using UnityEngine;

namespace PlanetDefender
{
    // Roadmap phase 2 on the game loop: the comet story over the radio and the boss fight's beats.
    public sealed partial class GameManager
    {
        // A new player hears the three-line opening; later runs open with the planet's one-line briefing, once per
        // planet per session (a retry on the same planet goes straight to the action).
        void TellStory(RunState run, bool resumed)
        {
            lastLifeTold = false;
            if (resumed || run.IsChallenge) return;
            if (firstRun)
            {
                UI.Hud.Radio(Loc.T("intro_1"));
                UI.Hud.Radio(Loc.T("intro_2"));
                UI.Hud.Radio(Loc.T("intro_3"));
                briefedPlanet = run.planet.id;
                return;
            }
            if (briefedPlanet == run.planet.id) return;
            briefedPlanet = run.planet.id;
            UI.Hud.Radio(Loc.T("brief_" + run.planet.id));
        }

        void OnBossArrived(int index)
        {
            PlaygamaBridgeAdapter.Analytics("boss_spawn", new Dictionary<string, object> { { "boss", index + 1 }, { "elapsed", Mathf.RoundToInt(Run.elapsed) }, { "level", Run.level } });
        }

        void OnBossDefeated(Vector3 at, int index)
        {
            int gold = Mathf.RoundToInt(Config.boss.Gold(index) * Arena.Stats.goldMultiplier);
            UI.FlyCoin(at, UI.Hud.PunchGold);
            UI.Hud.Announce(Loc.T("boss_down"), "+" + UIKit.Num(gold), Palette.Gold);
            UI.Hud.Radio(Loc.T("radio_boss_down"));
            AudioService.Instance?.Play(Sfx.NewBest, 0.8f);
            QueueCrystal();
            SaveSnapshot();
            PlaygamaBridgeAdapter.Analytics("boss_defeated", new Dictionary<string, object> { { "boss", index + 1 }, { "elapsed", Mathf.RoundToInt(Run.elapsed) }, { "level", Run.level } });
        }

        void OnBossCrashed()
        {
            UI.Hud.Announce(Loc.T("boss_crash"), "", Palette.Danger);
            if (Run.hp > 0) UI.Hud.Radio(Loc.T("radio_boss_crash"));
            PlaygamaBridgeAdapter.Analytics("boss_crash", new Dictionary<string, object> { { "boss", Arena.BossIndex + 1 }, { "elapsed", Mathf.RoundToInt(Run.elapsed) } });
        }
    }
}
