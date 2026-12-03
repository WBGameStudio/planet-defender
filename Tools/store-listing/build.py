# -*- coding: utf-8 -*-
# Writes STORE_LISTING.md from texts.py, with every count computed here (characters = Unicode code points,
# App Store keywords = UTF-8 bytes). Fails if any field is over its limit.
import sys
sys.path.insert(0, sys.argv[1])
out_path = sys.argv[2]
from texts import LANGS, DESCRIPTION, PLATFORM, ATTRIBUTION

def desc(lang, store):
    return DESCRIPTION[lang].format(platform=PLATFORM[lang][store], attribution=ATTRIBUTION[lang])

def c(s, lim):
    n = len(s)
    assert n <= lim, (s, n, lim)
    return f"{n}/{lim}"

def b(s, lim):
    n = len(s.encode("utf-8"))
    assert n <= lim, (s, n, lim)
    return f"{n}/{lim} bytes"

SHOTS = [
    "Aiming the satellite at incoming meteors",
    "Comet-core boss with its health bar",
    "Level-up cards showing a weapon evolution and the reroll button",
    "Planet selection with the planet's rescue goal",
    "Research lab",
    "Main menu with daily goal and daily challenge",
]

L = []
w = L.append
w("# Planet Defender — Google Play and App Store listing (mobile 1.0)")
w("")
w("Copy-ready store texts in English, Turkish, Russian and Spanish. Every length-limited field carries its count")
w("(characters; App Store keywords in UTF-8 bytes). The counts were computed by a script, not by eye, and every field")
w("is within its limit. Tone and some phrasing come from `Documentation/Playgama/PLAYGAMA_STORE_LISTING.md`; every")
w("feature named below was checked against `Assets/PlanetDefender/Resources/Config/game_config.json` and the code")
w("(see *Verified facts*). In-game names of upgrades, evolutions, planets, research branches and challenge rules are")
w("the ones in `Loc.cs`, `LocMeta.cs` and `LocStory.cs` for each language. The game name \"Planet Defender\" is never")
w("translated.")
w("")
w("## Store setup")
w("")
w("| Item | Recommendation | Why |")
w("|---|---|---|")
w("| Google Play category | **Arcade** | A one-input, short-run score chase with endless waves and leaderboards is what Arcade holds; Action is crowded with big-budget shooters and RPGs, where the game would rank deeper. |")
w("| App Store primary category | **Games › Arcade** (category Games, first game subcategory Arcade) | Same reason: players browsing Arcade expect quick runs and high scores. |")
w("| App Store secondary category | **Games › Action** (second game subcategory) | Boss fights, weapon builds and constant shooting fit Action too, so the game can surface there as well. |")
w(f"| Attribution (last line of every full description) | {ATTRIBUTION['en']} | Required by CC BY 4.0. `CREDITS.md` asks to confirm the texture source before release; Uranus's map is generated in the editor, the other seven are the 2k maps. |")
w("| Spelling | English is en-US (\"defense\", \"colors\", \"armored\"). Spanish avoids regional forms (no *vosotros*, *móvil* or *celular*), so it serves es-ES, es-419 and es-MX. | The game's own English uses British spelling; for an en-GB listing swap to \"defence\", \"colours\", \"armoured\". |")
w("| Platform names | Play texts name Google Play Games (localized: Google Play Oyunlar, Google Play Игры, Google Play Juegos); App Store texts name Game Center and iCloud. | Each store rejects references to the other platform. |")
w("")
w("## Verified facts")
w("")
w("| Claim in the listing | Where it was checked |")
w("|---|---|")
w("| Satellite orbits the planet on the aim, and upgrades show on it (second barrel, laser lens, hotter barrel, bigger core) | `PlanetView.cs` (`SetLoadout`) |")
w("| 8 planets with own lives and passive; Earth has none | `game_config.json` `planets`; `Loc.cs` `passive_*` |")
w("| Planet mastery up to level 5, strengthens the passive | `ProgressionService.cs` `MasteryService.MaxLevel = 5`, `mastery.passivePerLevel` |")
w("| 8 run upgrades, three cards per level-up, Skip | `game_config.json` `upgrades`; `UpgradeShop.Roll(count = 3)` |")
w("| 4 evolutions from two maxed upgrades | `game_config.json` `evolutions`; `UpgradeShop.ReadyEvolutions` |")
w("| Comet-core boss every 3rd sector, HP ×1.7 each time, 3 weak points with ×3 damage | `game_config.json` `boss` (`firstSector 3`, `every 3`, `hpGrowth 1.7`, `weakPoints 3`, `weakMultiplier 3`); `Arena.Boss.cs` |")
w("| 5 meteor types, combo up to x3 that breaks on a hit | `game_config.json` `meteors`, `combo.max 3`; `RunState.BreakCombo` |")
w("| Radio story, per-planet briefings, evacuation counter | `LocStory.cs`; `GameManager.Story.cs`; `story.evacPerSecond` |")
w("| Research lab: 6 branches × 5 levels | `game_config.json` `research` (6 entries, 5 values each) |")
w("| 38 achievements; gold rewards; satellite/bolt colours unlocked by achievement count | `game_config.json` `achievements` (38), `skins` (6 schemes); `SkinService`; `Arena.cs` bolt colour |")
w("| Reroll: a new hand of level-up cards, free once per run (then a rewarded ad once per level-up, then gold) | `game_config.json` `reroll`; `GameManager.Rewards.cs` `NextReroll` |")
w("| Core crystals: one of three run-long powers after every boss (fire rate, damage, pierce, slow, +1 life, shield, gold, XP) | `game_config.json` `crystals` (8); `GameManager.Rewards.cs` `RollCrystals`; `RunState.Compute` |")
w("| Planet rescue goal: reach the planet's evacuation target in one normal run to save it | `game_config.json` `planets[].rescue`, `rescue`; `GameManager.Rewards.cs` `TickRescue` |")
w("| 3 daily missions + all-done bonus | `dailyMissions.count 3`, `allDoneBonus` |")
w("| Daily challenge: same seed for everyone, one of 5 rules | `ChallengeService.Seed` (date-based); `Arena.cs` seeds `SpawnDirector` with it; `challenges.rules` |")
w("| Daily challenge leaderboard; daily/weekly/all-time ranking of best score | `SocialService.ReportDaily` / `ReportBest`; the time tabs are the platform leaderboard UI's own |")
w("| Offline gold up to 4 hours | `offline.maxMinutes 240`; `OfflineService` |")
w("| 7-day daily reward | `daily.rewards` (7 values) |")
w("| Achievements on Game Center / Play Games; cloud save via Play Games Saved Games / iCloud key-value store | `SocialService.cs`; `CloudSaveService.cs`; `MobileBuildSetup.cs` adds the iCloud capability |")
w("| Portrait, one-handed | `GameManager.ApplyOrientation` locks phones to portrait (tablets may rotate); hold-and-drag input |")
w("| Plays without a connection | Saves are local (`SaveService`); nothing gates play on network |")
w("| Free with ads; one optional Remove Ads purchase that stops interstitials; rewarded ads stay optional | `mobile.removeAdsProduct`; `StoreService`; `MobileAdsService.InterstitialReady` checks `adsRemoved` |")
w("| 4 languages | `Loc.Languages` |")
w("")
w("Left out on purpose: auto-fire (desktop only, Space key), the comeback gift and the first-upgrade-free gift (minor),")
w("score sharing (exists, not a selling point). The roadmap's \"weekly leaderboard\" is not a separate board in the")
w("game: it is the weekly tab of the platform leaderboard UI, and the listing words it that way.")
w("")
w("## Before publishing")
w("")
w("- **Android Play Games IDs are empty** in `game_config.json`: `mobile.androidLeaderboard`, `mobile.androidDailyLeaderboard`")
w("  and every `achievements[].android`. Until they are filled from the Play Console, Android reports no scores or")
w("  achievements, and the Play listing's \"Achievements and leaderboards on Google Play Games\" line would not be true.")
w("- The daily challenge board is reached through the platform leaderboard list; no in-game button opens it directly")
w("  (`ShowLeaderboard(daily: true)` has no caller).")
w("- Confirm the Solar System Scope texture source (`CREDITS.md`) and keep the attribution line.")
w("- Apple app names must be unique; \"Planet Defender\" alone is likely taken, the suffixed names below are not")
w("  guaranteed free either. Reserve the name in App Store Connect early.")
w("")

for lang, d in LANGS.items():
    w(f"## {d['label']}")
    w("")
    w("### Google Play")
    w("")
    w("| Field | Text | Count |")
    w("|---|---|---|")
    w(f"| Title | {d['play_title']} | {c(d['play_title'], 30)} |")
    w(f"| Short description | {d['play_short']} | {c(d['play_short'], 80)} |")
    w("")
    t = desc(lang, "play")
    w(f"**Full description** ({c(t, 4000)} characters)")
    w("")
    w("```text")
    w(t)
    w("```")
    w("")
    w("### App Store")
    w("")
    w("| Field | Text | Count |")
    w("|---|---|---|")
    w(f"| Name | {d['ios_name']} | {c(d['ios_name'], 30)} |")
    w(f"| Subtitle | {d['ios_subtitle']} | {c(d['ios_subtitle'], 30)} |")
    w(f"| Promotional text | {d['ios_promo']} | {c(d['ios_promo'], 170)} |")
    w(f"| Keywords | `{d['ios_keywords']}` | {b(d['ios_keywords'], 100)} |")
    w("")
    t = desc(lang, "ios")
    w(f"**Description** ({c(t, 4000)} characters; same as the Play text except the two platform lines)")
    w("")
    w("```text")
    w(t)
    w("```")
    w("")
    w("### What's new in 1.0 (both stores)")
    w("")
    w("| Text | Count |")
    w("|---|---|")
    w(f"| {d['whats_new']} | {c(d['whats_new'], 170)} |")
    w("")
    w("### Screenshot captions")
    w("")
    w("| # | Shot | Caption | Count |")
    w("|---|---|---|---|")
    for i, (shot, cap) in enumerate(zip(SHOTS, d["captions"]), 1):
        w(f"| {i} | {shot} | {cap} | {c(cap, 26)} |")
    w("")

w("## How the counts were made")
w("")
w("Characters are Unicode code points (Python `len`), line breaks included in the full descriptions; App Store keywords")
w("are UTF-8 bytes (Turkish ı, ş, ğ, ü, ö, ç and Cyrillic letters take 2 bytes each). Keywords have no spaces after")
w("commas and repeat no word from that language's App Store name or subtitle.")

text = "\n".join(L) + "\n"
open(out_path, "w", encoding="utf-8").write(text)
print("wrote", out_path, len(text), "chars")
