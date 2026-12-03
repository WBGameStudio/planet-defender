# Planet Defender — Google Play and App Store listing (mobile 1.0)

Copy-ready store texts in English, Turkish, Russian and Spanish. Every length-limited field carries its count
(characters; App Store keywords in UTF-8 bytes). The counts were computed by a script, not by eye, and every field
is within its limit. Tone and some phrasing come from `Documentation/Playgama/PLAYGAMA_STORE_LISTING.md`; every
feature named below was checked against `Assets/PlanetDefender/Resources/Config/game_config.json` and the code
(see *Verified facts*). In-game names of upgrades, evolutions, planets, research branches and challenge rules are
the ones in `Loc.cs`, `LocMeta.cs` and `LocStory.cs` for each language. The game name "Planet Defender" is never
translated.

## Store setup

| Item | Recommendation | Why |
|---|---|---|
| Google Play category | **Arcade** | A one-input, short-run score chase with endless waves and leaderboards is what Arcade holds; Action is crowded with big-budget shooters and RPGs, where the game would rank deeper. |
| App Store primary category | **Games › Arcade** (category Games, first game subcategory Arcade) | Same reason: players browsing Arcade expect quick runs and high scores. |
| App Store secondary category | **Games › Action** (second game subcategory) | Boss fights, weapon builds and constant shooting fit Action too, so the game can surface there as well. |
| Attribution (last line of every full description) | Planet surface maps by Solar System Scope (solarsystemscope.com), CC BY 4.0, based on NASA imagery. | Required by CC BY 4.0. `CREDITS.md` asks to confirm the texture source before release; Uranus's map is generated in the editor, the other seven are the 2k maps. |
| Spelling | English is en-US ("defense", "colors", "armored"). Spanish avoids regional forms (no *vosotros*, *móvil* or *celular*), so it serves es-ES, es-419 and es-MX. | The game's own English uses British spelling; for an en-GB listing swap to "defence", "colours", "armoured". |
| Platform names | Play texts name Google Play Games (localized: Google Play Oyunlar, Google Play Игры, Google Play Juegos); App Store texts name Game Center and iCloud. | Each store rejects references to the other platform. |

## Verified facts

| Claim in the listing | Where it was checked |
|---|---|
| Satellite orbits the planet on the aim, and upgrades show on it (second barrel, laser lens, hotter barrel, bigger core) | `PlanetView.cs` (`SetLoadout`) |
| 8 planets with own lives and passive; Earth has none | `game_config.json` `planets`; `Loc.cs` `passive_*` |
| Planet mastery up to level 5, strengthens the passive | `ProgressionService.cs` `MasteryService.MaxLevel = 5`, `mastery.passivePerLevel` |
| 8 run upgrades, three cards per level-up, Skip | `game_config.json` `upgrades`; `UpgradeShop.Roll(count = 3)` |
| 4 evolutions from two maxed upgrades | `game_config.json` `evolutions`; `UpgradeShop.ReadyEvolutions` |
| Comet-core boss every 3rd sector, HP ×1.7 each time, 3 weak points with ×3 damage | `game_config.json` `boss` (`firstSector 3`, `every 3`, `hpGrowth 1.7`, `weakPoints 3`, `weakMultiplier 3`); `Arena.Boss.cs` |
| 5 meteor types, combo up to x3 that breaks on a hit | `game_config.json` `meteors`, `combo.max 3`; `RunState.BreakCombo` |
| Radio story, per-planet briefings, evacuation counter | `LocStory.cs`; `GameManager.Story.cs`; `story.evacPerSecond` |
| Research lab: 6 branches × 5 levels | `game_config.json` `research` (6 entries, 5 values each) |
| 38 achievements; gold rewards; satellite/bolt colours unlocked by achievement count | `game_config.json` `achievements` (38), `skins` (6 schemes); `SkinService`; `Arena.cs` bolt colour |
| Reroll: a new hand of level-up cards, free once per run (then a rewarded ad once per level-up, then gold) | `game_config.json` `reroll`; `GameManager.Rewards.cs` `NextReroll` |
| Core crystals: one of three run-long powers after every boss (fire rate, damage, pierce, slow, +1 life, shield, gold, XP) | `game_config.json` `crystals` (8); `GameManager.Rewards.cs` `RollCrystals`; `RunState.Compute` |
| Planet rescue goal: reach the planet's evacuation target in one normal run to save it | `game_config.json` `planets[].rescue`, `rescue`; `GameManager.Rewards.cs` `TickRescue` |
| 3 daily missions + all-done bonus | `dailyMissions.count 3`, `allDoneBonus` |
| Daily challenge: same seed for everyone, one of 5 rules | `ChallengeService.Seed` (date-based); `Arena.cs` seeds `SpawnDirector` with it; `challenges.rules` |
| Daily challenge leaderboard; daily/weekly/all-time ranking of best score | `SocialService.ReportDaily` / `ReportBest`; the time tabs are the platform leaderboard UI's own |
| Offline gold up to 4 hours | `offline.maxMinutes 240`; `OfflineService` |
| 7-day daily reward | `daily.rewards` (7 values) |
| Achievements on Game Center / Play Games; cloud save via Play Games Saved Games / iCloud key-value store | `SocialService.cs`; `CloudSaveService.cs`; `MobileBuildSetup.cs` adds the iCloud capability |
| Portrait, one-handed | `GameManager.ApplyOrientation` locks phones to portrait (tablets may rotate); hold-and-drag input |
| Plays without a connection | Saves are local (`SaveService`); nothing gates play on network |
| Free with ads; one optional Remove Ads purchase that stops interstitials; rewarded ads stay optional | `mobile.removeAdsProduct`; `StoreService`; `MobileAdsService.InterstitialReady` checks `adsRemoved` |
| 4 languages | `Loc.Languages` |

Left out on purpose: auto-fire (desktop only, Space key), the comeback gift and the first-upgrade-free gift (minor),
score sharing (exists, not a selling point). The roadmap's "weekly leaderboard" is not a separate board in the
game: it is the weekly tab of the platform leaderboard UI, and the listing words it that way.

## Before publishing

- **Android Play Games IDs are empty** in `game_config.json`: `mobile.androidLeaderboard`, `mobile.androidDailyLeaderboard`
  and every `achievements[].android`. Until they are filled from the Play Console, Android reports no scores or
  achievements, and the Play listing's "Achievements and leaderboards on Google Play Games" line would not be true.
- The daily challenge board is reached through the platform leaderboard list; no in-game button opens it directly
  (`ShowLeaderboard(daily: true)` has no caller).
- Confirm the Solar System Scope texture source (`CREDITS.md`) and keep the attribution line.
- Apple app names must be unique; "Planet Defender" alone is likely taken, the suffixed names below are not
  guaranteed free either. Reserve the name in App Store Connect early.

## English (en-US)

### Google Play

| Field | Text | Count |
|---|---|---|
| Title | Planet Defender: Meteor Storm | 29/30 |
| Short description | Aim your satellite, blast meteors, evolve weapons and defend 8 real planets. | 76/80 |

**Full description** (3139/4000 characters)

```text
A shattered comet is raining debris on the Solar System, and only your defense satellite stands between the falling rock and our cities. Keep the sky clear while the shuttles get everyone out.

Hold and drag to swing the satellite around the planet and fire. Destroy meteors before they hit: every impact costs a life. Gold stars are different. Let them land and they are yours; shoot one and it is gone.

Hold the line
• One-thumb play in portrait: hold, drag, fire
• 5 meteor types: plain rocks, fast darts, armored rocks, splitters and giants
• Endless sectors that keep getting harder, and a combo multiplier up to x3 for streaks without a hit
• Every third sector a comet-core boss drifts in, tougher each time. Hit its glowing weak points for triple damage

Build your weapon
• Every level-up stops time and deals three upgrade cards: Rapid Fire, Double Shot, Piercing, Damage Boost, Explosion, Freeze Pulse, Orbital Drone and Laser Beam
• Max out the right pair to unlock 4 weapon evolutions: Storm Cannon, Trident Lance, Cryo Blast and Sentinel Grid
• Watch the satellite change as you upgrade: a second barrel, a laser lens, a glowing-hot barrel, a bigger core
• Not the cards you wanted? Deal a new hand, free once per run
• After every boss, pick one of three core crystals: faster fire, more damage, an extra life, a shield and more, for the rest of the run
• Pay with the gold you let through, or keep it: unspent gold goes to your bank

8 real planets
• Earth, Mercury, Venus, Mars, Jupiter, Saturn, Uranus and Neptune, each with its own lives and passive power
• Saturn's shield blocks a hit, Neptune's pulse slows the rocks, Uranus makes gold worth more, and there is more to find
• Play a planet to raise its mastery (up to level 5) and make its power stronger

A story over the radio
• Command talks to you over the radio, with a briefing for every planet
• The evacuation counter shows how many people get out. Reach a planet's rescue goal in one run to save it

Grow stronger between runs
• Research lab: 6 branches with 5 levels each (Hull Plating, Gold Magnet, Cannon Core, Reactor, Scanner and Salvage Drones)
• Your satellite keeps collecting gold while you are away, for up to 4 hours
• 38 achievements that pay out gold and unlock new colors for your satellite and its shots

Come back every day
• 3 daily missions, with a bonus for clearing all of them
• Daily challenge: the same waves for every player and one rule change (Swarm, Glass Planet, Gold Rush, Titans or Overdrive)
• A daily challenge leaderboard, plus daily, weekly and all-time rankings for your best score
• A daily reward that grows over a 7-day streak

Play anywhere
• No connection needed to play
• Achievements and leaderboards on Google Play Games
• Cloud save with Google Play Games: your progress follows you to a new device
• English, Turkish, Russian and Spanish

Free to play with ads. One optional purchase, Remove Ads, switches off the ads that play on their own; reward videos stay your choice. No gold packs and nothing pay-to-win.

Planet surface maps by Solar System Scope (solarsystemscope.com), CC BY 4.0, based on NASA imagery.
```

### App Store

| Field | Text | Count |
|---|---|---|
| Name | Planet Defender: Meteor Storm | 29/30 |
| Subtitle | One-thumb space shooter | 23/30 |
| Promotional text | A shattered comet is raining debris on the Solar System. Aim your orbiting satellite, evolve your weapons and smash the comet core while the shuttles get everyone out. | 167/170 |
| Keywords | `asteroid,comet,arcade,roguelite,galaxy,satellite,boss,defense,offline,laser,earth,mars,endless` | 94/100 bytes |

**Description** (3122/4000 characters; same as the Play text except the two platform lines)

```text
A shattered comet is raining debris on the Solar System, and only your defense satellite stands between the falling rock and our cities. Keep the sky clear while the shuttles get everyone out.

Hold and drag to swing the satellite around the planet and fire. Destroy meteors before they hit: every impact costs a life. Gold stars are different. Let them land and they are yours; shoot one and it is gone.

Hold the line
• One-thumb play in portrait: hold, drag, fire
• 5 meteor types: plain rocks, fast darts, armored rocks, splitters and giants
• Endless sectors that keep getting harder, and a combo multiplier up to x3 for streaks without a hit
• Every third sector a comet-core boss drifts in, tougher each time. Hit its glowing weak points for triple damage

Build your weapon
• Every level-up stops time and deals three upgrade cards: Rapid Fire, Double Shot, Piercing, Damage Boost, Explosion, Freeze Pulse, Orbital Drone and Laser Beam
• Max out the right pair to unlock 4 weapon evolutions: Storm Cannon, Trident Lance, Cryo Blast and Sentinel Grid
• Watch the satellite change as you upgrade: a second barrel, a laser lens, a glowing-hot barrel, a bigger core
• Not the cards you wanted? Deal a new hand, free once per run
• After every boss, pick one of three core crystals: faster fire, more damage, an extra life, a shield and more, for the rest of the run
• Pay with the gold you let through, or keep it: unspent gold goes to your bank

8 real planets
• Earth, Mercury, Venus, Mars, Jupiter, Saturn, Uranus and Neptune, each with its own lives and passive power
• Saturn's shield blocks a hit, Neptune's pulse slows the rocks, Uranus makes gold worth more, and there is more to find
• Play a planet to raise its mastery (up to level 5) and make its power stronger

A story over the radio
• Command talks to you over the radio, with a briefing for every planet
• The evacuation counter shows how many people get out. Reach a planet's rescue goal in one run to save it

Grow stronger between runs
• Research lab: 6 branches with 5 levels each (Hull Plating, Gold Magnet, Cannon Core, Reactor, Scanner and Salvage Drones)
• Your satellite keeps collecting gold while you are away, for up to 4 hours
• 38 achievements that pay out gold and unlock new colors for your satellite and its shots

Come back every day
• 3 daily missions, with a bonus for clearing all of them
• Daily challenge: the same waves for every player and one rule change (Swarm, Glass Planet, Gold Rush, Titans or Overdrive)
• A daily challenge leaderboard, plus daily, weekly and all-time rankings for your best score
• A daily reward that grows over a 7-day streak

Play anywhere
• No connection needed to play
• Achievements and leaderboards in Game Center
• Cloud save with iCloud: your progress follows you to a new device
• English, Turkish, Russian and Spanish

Free to play with ads. One optional purchase, Remove Ads, switches off the ads that play on their own; reward videos stay your choice. No gold packs and nothing pay-to-win.

Planet surface maps by Solar System Scope (solarsystemscope.com), CC BY 4.0, based on NASA imagery.
```

### What's new in 1.0 (both stores)

| Text | Count |
|---|---|
| Welcome, Commander! Version 1.0 brings 8 planets to save, comet-core bosses and crystals, 4 weapon evolutions, the research lab, daily challenges and 38 achievements. | 166/170 |

### Screenshot captions

| # | Shot | Caption | Count |
|---|---|---|---|
| 1 | Aiming the satellite at incoming meteors | Aim, fire, save the planet | 26/26 |
| 2 | Comet-core boss with its health bar | Shatter the comet core | 22/26 |
| 3 | Level-up cards showing a weapon evolution and the reroll button | Evolve your weapons | 19/26 |
| 4 | Planet selection with the planet's rescue goal | Save 8 real planets | 19/26 |
| 5 | Research lab | Research permanent boosts | 25/26 |
| 6 | Main menu with daily goal and daily challenge | A new challenge every day | 25/26 |

## Türkçe (tr-TR)

### Google Play

| Field | Text | Count |
|---|---|---|
| Title | Planet Defender: Meteor Avı | 27/30 |
| Short description | Uydunla nişan al, meteorları vur, silahını evrimleştir ve 8 gezegeni koru. | 74/80 |

**Full description** (3314/4000 characters)

```text
Parçalanan bir kuyruklu yıldız Güneş Sistemi'ne enkaz yağdırıyor ve düşen kayalarla şehirlerimiz arasında yalnızca senin savunma uydun duruyor. Mekikler herkesi tahliye edene kadar hattı tut!

Ekrana basılı tut ve sürükle: uydu gezegenin çevresinde dönerek nişan aldığın yöne ateş eder. Meteorları gezegene çarpmadan yok et; her çarpma bir can götürür. Altın yıldızlar ise farklı: gezegene ulaşırlarsa senindir, vurursan yok olurlar.

Gezegeni savun
• Dikey ekranda tek parmakla oyna: basılı tut, sürükle, ateş et
• 5 meteor türü: sıradan kayalar, hızlı oklar, zırhlı kayalar, bölünen meteorlar ve devler
• Giderek zorlaşan sonsuz sektörler ve hasar almadan sürdürdüğün seriler için x3'e kadar kombo çarpanı
• Her üç sektörde bir kuyruklu yıldız çekirdeği gelir ve her seferinde daha güçlüdür. Parlayan zayıf noktalarını vur, üç kat hasar ver

Silahını kur
• Her seviye atlayışta zaman durur ve üç yükseltme kartı açılır: Hızlı Ateş, Çift Atış, Delici, Hasar Artışı, Patlama, Dondurma Darbesi, Yörünge Dronu ve Lazer Işını
• Doğru ikiliyi son kademeye çıkar ve 4 silah evriminin kilidini aç: Fırtına Topu, Üçlü Mızrak, Buz Patlaması ve Nöbetçi Ağı
• Her yükseltme uydunun üstünde görünür: ikinci namlu, lazer merceği, kızgın namlu, daha büyük çekirdek
• Kartları beğenmedin mi? Yenilerini çek: her oyunda bir kez bedava
• Her boss'tan sonra 3 çekirdek kristalinden birini seç: daha hızlı ateş, daha çok hasar, fazladan can, kalkan ve dahası, oyun sonuna kadar senin
• Gezegene ulaşan altınla öde ya da biriktir: harcanmayan altın bankana gider

8 gerçek gezegen
• Dünya, Merkür, Venüs, Mars, Jüpiter, Satürn, Uranüs ve Neptün; her birinin kendi can sayısı ve pasif gücü var
• Satürn'ün kalkanı bir darbeyi engeller, Neptün'ün darbesi meteorları yavaşlatır, Uranüs altını daha değerli kılar ve dahası var
• Bir gezegenle oynadıkça ustalığı artar (5. seviyeye kadar) ve gücü büyür

Telsizden gelen hikâye
• Komuta merkezi telsizden seninle konuşur; her gezegenin kendi brifingi var
• Tahliye sayacı kaç kişinin kurtulduğunu gösterir; tek oyunda gezegenin kurtarma hedefine ulaşırsan gezegeni kurtarırsın

Oyunlar arasında güçlen
• Araştırma laboratuvarı: her biri 5 seviyeli 6 dal (Gövde Zırhı, Altın Mıknatısı, Top Çekirdeği, Reaktör, Tarayıcı ve Toplayıcı Dronlar)
• Sen yokken uydun 4 saate kadar altın toplamaya devam eder
• Altın kazandıran, uyduna ve mermilerine yeni renkler açan 38 başarım

Her gün yeni bir sebep
• Her gün 3 görev; üçünü de bitirince ek ödül
• Günün meydan okuması: tüm oyuncular için aynı dalgalar ve tek bir kural değişikliği (Sürü, Cam Gezegen, Altın Akını, Titanlar ya da Aşırı Yük)
• Meydan okumanın günlük sıralaması; en iyi skorun için günlük, haftalık ve tüm zamanlar sıralamaları
• 7 günlük seri boyunca büyüyen günlük ödül

İstediğin yerde oyna
• Oynamak için internet bağlantısı gerekmez
• Google Play Oyunlar'da başarımlar ve sıralamalar
• Google Play Oyunlar ile bulut kaydı: ilerlemen yeni cihazına taşınır
• Türkçe, İngilizce, Rusça ve İspanyolca

Ücretsiz oyun, reklam içerir. Tek ve isteğe bağlı satın alma olan Reklamları Kaldır, kendiliğinden açılan reklamları kapatır; ödüllü videoları izleyip izlememek yine sana kalmış. Altın paketi yok, parayla üstünlük yok.

Gezegen yüzey haritaları: Solar System Scope (solarsystemscope.com), CC BY 4.0, NASA görüntülerine dayanır.
```

### App Store

| Field | Text | Count |
|---|---|---|
| Name | Planet Defender: Meteor Avı | 27/30 |
| Subtitle | Tek parmakla uzay savunması | 27/30 |
| Promotional text | Parçalanan bir kuyruklu yıldız Güneş Sistemi'ne enkaz yağdırıyor. Uydunla nişan al, silahını evrimleştir, çekirdeği parçala ve herkesi tahliye et! | 146/170 |
| Keywords | `kuyruklu yıldız,asteroit,gezegen,uydu,nişancı,oyunu,arcade,galaksi,lazer,internetsiz,dünya` | 95/100 bytes |

**Description** (3293/4000 characters; same as the Play text except the two platform lines)

```text
Parçalanan bir kuyruklu yıldız Güneş Sistemi'ne enkaz yağdırıyor ve düşen kayalarla şehirlerimiz arasında yalnızca senin savunma uydun duruyor. Mekikler herkesi tahliye edene kadar hattı tut!

Ekrana basılı tut ve sürükle: uydu gezegenin çevresinde dönerek nişan aldığın yöne ateş eder. Meteorları gezegene çarpmadan yok et; her çarpma bir can götürür. Altın yıldızlar ise farklı: gezegene ulaşırlarsa senindir, vurursan yok olurlar.

Gezegeni savun
• Dikey ekranda tek parmakla oyna: basılı tut, sürükle, ateş et
• 5 meteor türü: sıradan kayalar, hızlı oklar, zırhlı kayalar, bölünen meteorlar ve devler
• Giderek zorlaşan sonsuz sektörler ve hasar almadan sürdürdüğün seriler için x3'e kadar kombo çarpanı
• Her üç sektörde bir kuyruklu yıldız çekirdeği gelir ve her seferinde daha güçlüdür. Parlayan zayıf noktalarını vur, üç kat hasar ver

Silahını kur
• Her seviye atlayışta zaman durur ve üç yükseltme kartı açılır: Hızlı Ateş, Çift Atış, Delici, Hasar Artışı, Patlama, Dondurma Darbesi, Yörünge Dronu ve Lazer Işını
• Doğru ikiliyi son kademeye çıkar ve 4 silah evriminin kilidini aç: Fırtına Topu, Üçlü Mızrak, Buz Patlaması ve Nöbetçi Ağı
• Her yükseltme uydunun üstünde görünür: ikinci namlu, lazer merceği, kızgın namlu, daha büyük çekirdek
• Kartları beğenmedin mi? Yenilerini çek: her oyunda bir kez bedava
• Her boss'tan sonra 3 çekirdek kristalinden birini seç: daha hızlı ateş, daha çok hasar, fazladan can, kalkan ve dahası, oyun sonuna kadar senin
• Gezegene ulaşan altınla öde ya da biriktir: harcanmayan altın bankana gider

8 gerçek gezegen
• Dünya, Merkür, Venüs, Mars, Jüpiter, Satürn, Uranüs ve Neptün; her birinin kendi can sayısı ve pasif gücü var
• Satürn'ün kalkanı bir darbeyi engeller, Neptün'ün darbesi meteorları yavaşlatır, Uranüs altını daha değerli kılar ve dahası var
• Bir gezegenle oynadıkça ustalığı artar (5. seviyeye kadar) ve gücü büyür

Telsizden gelen hikâye
• Komuta merkezi telsizden seninle konuşur; her gezegenin kendi brifingi var
• Tahliye sayacı kaç kişinin kurtulduğunu gösterir; tek oyunda gezegenin kurtarma hedefine ulaşırsan gezegeni kurtarırsın

Oyunlar arasında güçlen
• Araştırma laboratuvarı: her biri 5 seviyeli 6 dal (Gövde Zırhı, Altın Mıknatısı, Top Çekirdeği, Reaktör, Tarayıcı ve Toplayıcı Dronlar)
• Sen yokken uydun 4 saate kadar altın toplamaya devam eder
• Altın kazandıran, uyduna ve mermilerine yeni renkler açan 38 başarım

Her gün yeni bir sebep
• Her gün 3 görev; üçünü de bitirince ek ödül
• Günün meydan okuması: tüm oyuncular için aynı dalgalar ve tek bir kural değişikliği (Sürü, Cam Gezegen, Altın Akını, Titanlar ya da Aşırı Yük)
• Meydan okumanın günlük sıralaması; en iyi skorun için günlük, haftalık ve tüm zamanlar sıralamaları
• 7 günlük seri boyunca büyüyen günlük ödül

İstediğin yerde oyna
• Oynamak için internet bağlantısı gerekmez
• Game Center'da başarımlar ve sıralamalar
• iCloud ile bulut kaydı: ilerlemen yeni cihazına taşınır
• Türkçe, İngilizce, Rusça ve İspanyolca

Ücretsiz oyun, reklam içerir. Tek ve isteğe bağlı satın alma olan Reklamları Kaldır, kendiliğinden açılan reklamları kapatır; ödüllü videoları izleyip izlememek yine sana kalmış. Altın paketi yok, parayla üstünlük yok.

Gezegen yüzey haritaları: Solar System Scope (solarsystemscope.com), CC BY 4.0, NASA görüntülerine dayanır.
```

### What's new in 1.0 (both stores)

| Text | Count |
|---|---|
| Hoş geldin, komutan! 1.0 sürümünde kurtarılacak 8 gezegen, boss'lar ve çekirdek kristalleri, 4 silah evrimi, laboratuvar, günlük meydan okumalar ve 38 başarım var. | 163/170 |

### Screenshot captions

| # | Shot | Caption | Count |
|---|---|---|---|
| 1 | Aiming the satellite at incoming meteors | Sürükle, nişan al, vur! | 23/26 |
| 2 | Comet-core boss with its health bar | Kuyruklu yıldızı parçala | 24/26 |
| 3 | Level-up cards showing a weapon evolution and the reroll button | Silahını evrimleştir | 20/26 |
| 4 | Planet selection with the planet's rescue goal | 8 gerçek gezegeni kurtar | 24/26 |
| 5 | Research lab | Kalıcı yükseltmeler | 19/26 |
| 6 | Main menu with daily goal and daily challenge | Her gün yeni meydan okuma | 25/26 |

## Русский (ru-RU)

### Google Play

| Field | Text | Count |
|---|---|---|
| Title | Planet Defender: Град метеоров | 30/30 |
| Short description | Наводи спутник, сбивай метеоры, развивай оружие и защищай 8 настоящих планет. | 77/80 |

**Full description** (3259/4000 characters)

```text
Распавшаяся комета засыпает Солнечную систему обломками, и между падающими камнями и нашими городами стоит только твой спутник обороны. Держись, пока шаттлы эвакуируют всех!

Зажми палец и веди: спутник облетает планету и стреляет туда, куда ты целишься. Сбивай метеоры до удара: каждое попадание отнимает жизнь. Золотые звёзды — другое дело: долетят до планеты — они твои, выстрелишь — пропадут.

Держи оборону
• Игра одной рукой в портретном режиме: зажми, веди, стреляй
• 5 типов метеоров: обычные, быстрые, бронированные, раскалывающиеся и гигантские
• Бесконечные секторы, которые становятся всё сложнее, и множитель комбо до x3 за серии без пропущенных ударов
• Каждый третий сектор прилетает босс — осколок ядра кометы, и каждый следующий сильнее. Бей по светящимся слабым точкам: урон втрое выше

Собери своё оружие
• Каждый новый уровень останавливает время и выдаёт три карты улучшений: Скорострел, Двойной выстрел, Пробитие, Усиление урона, Взрыв, Ледяной импульс, Орбитальный дрон и Лазерный луч
• Прокачай нужную пару до максимума и открой 4 эволюции оружия: Грозовая пушка, Трезубец, Криовзрыв и Сеть стражей
• Улучшения видны прямо на спутнике: второй ствол, лазерная линза, раскалённый ствол, ядро побольше
• Карты не нравятся? Сдай новые: раз за забег бесплатно
• После каждого босса выбирай один из трёх кристаллов ядра: быстрее огонь, больше урона, лишняя жизнь, щит и не только — до конца забега
• Плати золотом, которое пропустил к планете, или копи: непотраченное золото уходит в банк

8 настоящих планет
• Земля, Меркурий, Венера, Марс, Юпитер, Сатурн, Уран и Нептун — у каждой свой запас жизней и пассивная способность
• Щит Сатурна блокирует удар, импульс Нептуна замедляет метеоры, Уран делает золото дороже — и это не всё
• Играй на планете, чтобы поднять её мастерство (до 5 уровня) и усилить способность

История по радио
• Штаб выходит на связь по радио, для каждой планеты есть свой брифинг
• Счётчик эвакуации показывает, сколько людей спасено. Достигни цели спасения планеты за один забег — и она спасена

Становись сильнее между забегами
• Лаборатория: 6 веток исследований по 5 уровней (Броня корпуса, Золотой магнит, Ядро пушки, Реактор, Сканер и Дроны-сборщики)
• Пока тебя нет, спутник собирает золото — до 4 часов
• 38 достижений, которые приносят золото и открывают новые цвета для спутника и его выстрелов

Каждый день
• 3 ежедневных задания и бонус за выполнение всех трёх
• Испытание дня: одинаковые волны для всех игроков и одно изменённое правило (Рой, Стеклянная планета, Золотая лихорадка, Титаны или Форсаж)
• Рейтинг испытания дня, а также дневной, недельный и общий рейтинг лучших результатов
• Ежедневная награда растёт с каждым днём 7-дневной серии

Играй где угодно
• Для игры не нужен интернет
• Достижения и рейтинги в Google Play Играх
• Облачное сохранение через Google Play Игры: прогресс переедет на новое устройство
• Русский, английский, турецкий и испанский языки

Игра бесплатная, есть реклама. Единственная покупка, «Убрать рекламу», необязательна: она отключает рекламу, которая запускается сама. Видео за награду смотришь только по желанию. Никаких наборов золота и преимуществ за деньги.

Карты поверхности планет: Solar System Scope (solarsystemscope.com), CC BY 4.0, на основе снимков NASA.
```

### App Store

| Field | Text | Count |
|---|---|---|
| Name | Planet Defender: Град метеоров | 30/30 |
| Subtitle | Космический шутер одной рукой | 29/30 |
| Promotional text | Распавшаяся комета засыпает Солнечную систему обломками. Наводи спутник, развивай оружие, разбей ядро кометы и помоги эвакуировать всех! | 136/170 |
| Keywords | `метеорит,комета,астероид,планета,космос,аркада,земля` | 98/100 bytes |

**Description** (3243/4000 characters; same as the Play text except the two platform lines)

```text
Распавшаяся комета засыпает Солнечную систему обломками, и между падающими камнями и нашими городами стоит только твой спутник обороны. Держись, пока шаттлы эвакуируют всех!

Зажми палец и веди: спутник облетает планету и стреляет туда, куда ты целишься. Сбивай метеоры до удара: каждое попадание отнимает жизнь. Золотые звёзды — другое дело: долетят до планеты — они твои, выстрелишь — пропадут.

Держи оборону
• Игра одной рукой в портретном режиме: зажми, веди, стреляй
• 5 типов метеоров: обычные, быстрые, бронированные, раскалывающиеся и гигантские
• Бесконечные секторы, которые становятся всё сложнее, и множитель комбо до x3 за серии без пропущенных ударов
• Каждый третий сектор прилетает босс — осколок ядра кометы, и каждый следующий сильнее. Бей по светящимся слабым точкам: урон втрое выше

Собери своё оружие
• Каждый новый уровень останавливает время и выдаёт три карты улучшений: Скорострел, Двойной выстрел, Пробитие, Усиление урона, Взрыв, Ледяной импульс, Орбитальный дрон и Лазерный луч
• Прокачай нужную пару до максимума и открой 4 эволюции оружия: Грозовая пушка, Трезубец, Криовзрыв и Сеть стражей
• Улучшения видны прямо на спутнике: второй ствол, лазерная линза, раскалённый ствол, ядро побольше
• Карты не нравятся? Сдай новые: раз за забег бесплатно
• После каждого босса выбирай один из трёх кристаллов ядра: быстрее огонь, больше урона, лишняя жизнь, щит и не только — до конца забега
• Плати золотом, которое пропустил к планете, или копи: непотраченное золото уходит в банк

8 настоящих планет
• Земля, Меркурий, Венера, Марс, Юпитер, Сатурн, Уран и Нептун — у каждой свой запас жизней и пассивная способность
• Щит Сатурна блокирует удар, импульс Нептуна замедляет метеоры, Уран делает золото дороже — и это не всё
• Играй на планете, чтобы поднять её мастерство (до 5 уровня) и усилить способность

История по радио
• Штаб выходит на связь по радио, для каждой планеты есть свой брифинг
• Счётчик эвакуации показывает, сколько людей спасено. Достигни цели спасения планеты за один забег — и она спасена

Становись сильнее между забегами
• Лаборатория: 6 веток исследований по 5 уровней (Броня корпуса, Золотой магнит, Ядро пушки, Реактор, Сканер и Дроны-сборщики)
• Пока тебя нет, спутник собирает золото — до 4 часов
• 38 достижений, которые приносят золото и открывают новые цвета для спутника и его выстрелов

Каждый день
• 3 ежедневных задания и бонус за выполнение всех трёх
• Испытание дня: одинаковые волны для всех игроков и одно изменённое правило (Рой, Стеклянная планета, Золотая лихорадка, Титаны или Форсаж)
• Рейтинг испытания дня, а также дневной, недельный и общий рейтинг лучших результатов
• Ежедневная награда растёт с каждым днём 7-дневной серии

Играй где угодно
• Для игры не нужен интернет
• Достижения и рейтинги в Game Center
• Облачное сохранение через iCloud: прогресс переедет на новое устройство
• Русский, английский, турецкий и испанский языки

Игра бесплатная, есть реклама. Единственная покупка, «Убрать рекламу», необязательна: она отключает рекламу, которая запускается сама. Видео за награду смотришь только по желанию. Никаких наборов золота и преимуществ за деньги.

Карты поверхности планет: Solar System Scope (solarsystemscope.com), CC BY 4.0, на основе снимков NASA.
```

### What's new in 1.0 (both stores)

| Text | Count |
|---|---|
| Добро пожаловать, командир! В версии 1.0: 8 планет для спасения, боссы и кристаллы ядра кометы, 4 эволюции оружия, лаборатория, испытания дня и 38 достижений. | 158/170 |

### Screenshot captions

| # | Shot | Caption | Count |
|---|---|---|---|
| 1 | Aiming the satellite at incoming meteors | Целься и сбивай метеоры | 23/26 |
| 2 | Comet-core boss with its health bar | Разбей ядро кометы | 18/26 |
| 3 | Level-up cards showing a weapon evolution and the reroll button | Эволюция оружия | 15/26 |
| 4 | Planet selection with the planet's rescue goal | Спаси 8 настоящих планет | 24/26 |
| 5 | Research lab | Постоянные улучшения | 20/26 |
| 6 | Main menu with daily goal and daily challenge | Испытание каждый день | 21/26 |

## Español (es-ES y es-419)

### Google Play

| Field | Text | Count |
|---|---|---|
| Title | Planet Defender: Meteoros | 25/30 |
| Short description | Apunta tu satélite, destruye meteoros, evoluciona armas y defiende 8 planetas. | 78/80 |

**Full description** (3531/4000 characters)

```text
Un cometa hecho pedazos bombardea el Sistema Solar con escombros, y lo único que se interpone entre las rocas y nuestras ciudades es tu satélite de defensa. ¡Resiste mientras las lanzaderas evacúan a todos!

Mantén el dedo y arrastra: el satélite gira alrededor del planeta y dispara hacia donde apuntas. Destruye los meteoros antes de que impacten: cada golpe cuesta una vida. Las estrellas de oro son otra historia: si llegan al planeta son tuyas, pero si les disparas desaparecen.

Defiende el planeta
• Juega con un solo dedo y en vertical: mantén, arrastra y dispara
• 5 tipos de meteoros: normales, rápidos, blindados, divisibles y gigantes
• Sectores infinitos cada vez más difíciles y un multiplicador de combo de hasta x3 por rachas sin recibir daño
• Cada tres sectores llega un jefe, el núcleo del cometa, y cada vez es más duro. Dispara a sus puntos débiles brillantes para hacer el triple de daño

Construye tu arma
• Cada subida de nivel detiene el tiempo y te ofrece tres cartas de mejora: Fuego Rápido, Disparo Doble, Perforante, Más Daño, Explosión, Pulso Helado, Dron Orbital y Rayo Láser
• Lleva al máximo la pareja adecuada y desbloquea 4 evoluciones de arma: Cañón Tormenta, Lanza Tridente, Crioexplosión y Red Centinela
• Cada mejora se ve en el propio satélite: un segundo cañón, una lente láser, un cañón al rojo vivo, un núcleo más grande
• ¿No te gustan las cartas? Pide otras: una vez por partida, gratis
• Tras cada jefe, elige uno de tres cristales del núcleo: disparo más rápido, más daño, una vida extra, un escudo y más, para toda la partida
• Paga con el oro que dejaste pasar o guárdalo: el oro que no gastes va a tu banco

8 planetas reales
• Tierra, Mercurio, Venus, Marte, Júpiter, Saturno, Urano y Neptuno, cada uno con sus vidas y su poder pasivo
• El escudo de Saturno bloquea un impacto, el pulso de Neptuno frena los meteoros, Urano hace que el oro valga más, y hay mucho más por descubrir
• Juega con un planeta para subir su maestría (hasta el nivel 5) y potenciar su poder

Una historia por radio
• El mando te habla por radio, con un informe para cada planeta
• El contador de evacuación muestra cuántas personas se salvan. Alcanza la meta de rescate de un planeta en una partida y lo salvarás

Hazte más fuerte entre partidas
• Laboratorio: 6 ramas de investigación con 5 niveles cada una (Blindaje, Imán de oro, Núcleo del cañón, Reactor, Escáner y Drones recolectores)
• Tu satélite sigue recogiendo oro mientras no estás, hasta 4 horas
• 38 logros que dan oro y desbloquean nuevos colores para tu satélite y sus disparos

Vuelve cada día
• 3 misiones diarias, con premio extra si completas las tres
• Desafío diario: las mismas oleadas para todos los jugadores y una regla distinta (Enjambre, Planeta de cristal, Fiebre del oro, Titanes o Sobrecarga)
• Clasificación del desafío diario, además de clasificaciones diaria, semanal y de siempre para tu mejor puntuación
• Un premio diario que crece durante una racha de 7 días

Juega donde quieras
• No necesitas conexión para jugar
• Logros y clasificaciones en Google Play Juegos
• Guardado en la nube con Google Play Juegos: tu progreso te acompaña a un nuevo dispositivo
• Español, inglés, turco y ruso

Gratis con anuncios. Una única compra opcional, Quitar anuncios, desactiva los anuncios que aparecen solos; ver vídeos con recompensa sigue siendo decisión tuya. Sin packs de oro y sin pagar para ganar.

Mapas de superficie de los planetas: Solar System Scope (solarsystemscope.com), CC BY 4.0, basados en imágenes de la NASA.
```

### App Store

| Field | Text | Count |
|---|---|---|
| Name | Planet Defender: Meteoros | 25/30 |
| Subtitle | Arcade espacial a una mano | 26/30 |
| Promotional text | Un cometa hecho pedazos bombardea el Sistema Solar con escombros. Apunta tu satélite, evoluciona tus armas y rompe el núcleo del cometa para salvar a todos. | 156/170 |
| Keywords | `meteorito,cometa,asteroide,planeta,galaxia,espacio,disparos,defensa,tierra,roguelite,láser,jefe` | 96/100 bytes |

**Description** (3512/4000 characters; same as the Play text except the two platform lines)

```text
Un cometa hecho pedazos bombardea el Sistema Solar con escombros, y lo único que se interpone entre las rocas y nuestras ciudades es tu satélite de defensa. ¡Resiste mientras las lanzaderas evacúan a todos!

Mantén el dedo y arrastra: el satélite gira alrededor del planeta y dispara hacia donde apuntas. Destruye los meteoros antes de que impacten: cada golpe cuesta una vida. Las estrellas de oro son otra historia: si llegan al planeta son tuyas, pero si les disparas desaparecen.

Defiende el planeta
• Juega con un solo dedo y en vertical: mantén, arrastra y dispara
• 5 tipos de meteoros: normales, rápidos, blindados, divisibles y gigantes
• Sectores infinitos cada vez más difíciles y un multiplicador de combo de hasta x3 por rachas sin recibir daño
• Cada tres sectores llega un jefe, el núcleo del cometa, y cada vez es más duro. Dispara a sus puntos débiles brillantes para hacer el triple de daño

Construye tu arma
• Cada subida de nivel detiene el tiempo y te ofrece tres cartas de mejora: Fuego Rápido, Disparo Doble, Perforante, Más Daño, Explosión, Pulso Helado, Dron Orbital y Rayo Láser
• Lleva al máximo la pareja adecuada y desbloquea 4 evoluciones de arma: Cañón Tormenta, Lanza Tridente, Crioexplosión y Red Centinela
• Cada mejora se ve en el propio satélite: un segundo cañón, una lente láser, un cañón al rojo vivo, un núcleo más grande
• ¿No te gustan las cartas? Pide otras: una vez por partida, gratis
• Tras cada jefe, elige uno de tres cristales del núcleo: disparo más rápido, más daño, una vida extra, un escudo y más, para toda la partida
• Paga con el oro que dejaste pasar o guárdalo: el oro que no gastes va a tu banco

8 planetas reales
• Tierra, Mercurio, Venus, Marte, Júpiter, Saturno, Urano y Neptuno, cada uno con sus vidas y su poder pasivo
• El escudo de Saturno bloquea un impacto, el pulso de Neptuno frena los meteoros, Urano hace que el oro valga más, y hay mucho más por descubrir
• Juega con un planeta para subir su maestría (hasta el nivel 5) y potenciar su poder

Una historia por radio
• El mando te habla por radio, con un informe para cada planeta
• El contador de evacuación muestra cuántas personas se salvan. Alcanza la meta de rescate de un planeta en una partida y lo salvarás

Hazte más fuerte entre partidas
• Laboratorio: 6 ramas de investigación con 5 niveles cada una (Blindaje, Imán de oro, Núcleo del cañón, Reactor, Escáner y Drones recolectores)
• Tu satélite sigue recogiendo oro mientras no estás, hasta 4 horas
• 38 logros que dan oro y desbloquean nuevos colores para tu satélite y sus disparos

Vuelve cada día
• 3 misiones diarias, con premio extra si completas las tres
• Desafío diario: las mismas oleadas para todos los jugadores y una regla distinta (Enjambre, Planeta de cristal, Fiebre del oro, Titanes o Sobrecarga)
• Clasificación del desafío diario, además de clasificaciones diaria, semanal y de siempre para tu mejor puntuación
• Un premio diario que crece durante una racha de 7 días

Juega donde quieras
• No necesitas conexión para jugar
• Logros y clasificaciones en Game Center
• Guardado en la nube con iCloud: tu progreso te acompaña a un nuevo dispositivo
• Español, inglés, turco y ruso

Gratis con anuncios. Una única compra opcional, Quitar anuncios, desactiva los anuncios que aparecen solos; ver vídeos con recompensa sigue siendo decisión tuya. Sin packs de oro y sin pagar para ganar.

Mapas de superficie de los planetas: Solar System Scope (solarsystemscope.com), CC BY 4.0, basados en imágenes de la NASA.
```

### What's new in 1.0 (both stores)

| Text | Count |
|---|---|
| ¡Bienvenido, comandante! La versión 1.0 trae 8 planetas que salvar, jefes y cristales del núcleo, 4 evoluciones de arma, el laboratorio, desafíos diarios y 38 logros. | 166/170 |

### Screenshot captions

| # | Shot | Caption | Count |
|---|---|---|---|
| 1 | Aiming the satellite at incoming meteors | Apunta, dispara y resiste | 25/26 |
| 2 | Comet-core boss with its health bar | Rompe el núcleo del cometa | 26/26 |
| 3 | Level-up cards showing a weapon evolution and the reroll button | Evoluciona tus armas | 20/26 |
| 4 | Planet selection with the planet's rescue goal | Salva 8 planetas reales | 23/26 |
| 5 | Research lab | Mejoras permanentes | 19/26 |
| 6 | Main menu with daily goal and daily challenge | Un desafío nuevo cada día | 25/26 |

## How the counts were made

Characters are Unicode code points (Python `len`), line breaks included in the full descriptions; App Store keywords
are UTF-8 bytes (Turkish ı, ş, ğ, ü, ö, ç and Cyrillic letters take 2 bytes each). Keywords have no spaces after
commas and repeat no word from that language's App Store name or subtitle.
