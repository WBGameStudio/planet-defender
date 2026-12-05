using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PlanetDefender.EditorTools
{
    // Store art for the mobile release (roadmap phase 5).
    // - App icon: rendered from the game by PlaygamaCoverCapture.RunMobile, then ApplyIcons assigns it to iOS and Android
    //   (adaptive, round and legacy) and sets the launch screens.
    // - Store screenshots: Planet Defender > Store Art > Render Store Screenshots plays the real game with a staged save
    //   and captures six scenes per language at the App Store (6.7" iPhone, 13" iPad) and Google Play sizes into
    //   Builds/StoreScreenshots (not committed; render again for every release). The editor's own save is restored after.
    [InitializeOnLoad]
    public static class MobileStoreArt
    {
        public const string IconDir = "Assets/PlanetDefender/Art/AppIcon";
        public const string IconName = "app_icon_1024";
        public const string AdaptiveBackName = "app_icon_adaptive_back";
        const string AdaptiveForeName = "app_icon_adaptive_fore";
        const string RoundName = "app_icon_round";
        const string RoundedName = "app_icon_rounded";
        public const string StoreArtDir = "Documentation/Mobile/StoreArt";
        public const string ShotDir = "Builds/StoreScreenshots";
        const string QaDir = "Builds/StoreScreenshots/_qa";

        // Same deep-space tone as the game's camera clear colour, so the launch screen fades straight into the menu.
        static Color LaunchBackground => Palette.Void;

        // ------------------------------------------------------------------ icons

        [MenuItem("Planet Defender/Store Art/Apply App Icons")]
        public static void ApplyIcons()
        {
            string icon = Png(IconName), back = Png(AdaptiveBackName), fore = Png(AdaptiveForeName);
            string round = Png(RoundName), rounded = Png(RoundedName);
            if (!File.Exists(icon) || !File.Exists(back))
            {
                Debug.LogError("PD_ICONS missing renders; run Planet Defender > Store Art > Render App Icon and Feature Graphic first.");
                return;
            }
            var source = new Texture2D(2, 2);
            source.LoadImage(File.ReadAllBytes(icon));
            File.WriteAllBytes(round, Masked(source, 0.5f).EncodeToPNG());        // circle (Android 7.1 round icon)
            File.WriteAllBytes(rounded, Masked(source, 0.2237f).EncodeToPNG());   // rounded square (legacy launchers, iOS launch screen)
            if (!File.Exists(fore))
            {
                // The adaptive foreground stays empty: the whole scene is the background layer, masked by the launcher.
                var clear = new Texture2D(1024, 1024, TextureFormat.RGBA32, false);
                clear.SetPixels32(new Color32[1024 * 1024]);
                File.WriteAllBytes(fore, clear.EncodeToPNG());
            }
            AssetDatabase.Refresh();
            foreach (var path in new[] { icon, back, fore, round, rounded }) Import(path, path != icon && path != back);

            Texture2D Load(string p) => AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            var iconTex = Load(icon);
            // The default icon fills every iOS slot (including the 1024 App Store icon, which must have no alpha) and
            // any Android slot not set below.
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { iconTex }, IconKind.Any);

            var android = NamedBuildTarget.Android;
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(android))
            {
                string name = kind.ToString();
                var icons = PlayerSettings.GetPlatformIcons(android, kind);
                foreach (var i in icons)
                {
                    if (i.maxLayerCount >= 2)
                    {
                        i.SetTexture(Load(back), 0);
                        i.SetTexture(Load(fore), 1);
                    }
                    else i.SetTexture(name.IndexOf("Round", StringComparison.OrdinalIgnoreCase) >= 0 ? Load(round) : Load(rounded));
                }
                PlayerSettings.SetPlatformIcons(android, kind, icons);
            }

            // Splash: Unity's own logo stays off; Android 12+ shows the app icon on this colour, iOS a launch storyboard
            // with the rounded icon at a fixed size on the same colour.
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.backgroundColor = LaunchBackground;
            var settings = new SerializedObject(Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings"));
            void SetInt(string p, int v) { var sp = settings.FindProperty(p); if (sp != null) sp.intValue = v; else Debug.LogWarning("PD_ICONS no " + p); }
            void SetColor(string p, Color v) { var sp = settings.FindProperty(p); if (sp != null) sp.colorValue = v; else Debug.LogWarning("PD_ICONS no " + p); }
            void SetObject(string p, UnityEngine.Object v) { var sp = settings.FindProperty(p); if (sp != null) sp.objectReferenceValue = v; else Debug.LogWarning("PD_ICONS no " + p); }
            const int ImageAndBackgroundConstant = 4;   // iOSLaunchScreenType
            SetInt("iOSLaunchScreenType", ImageAndBackgroundConstant);
            SetInt("iOSLaunchScreeniPadType", ImageAndBackgroundConstant);
            SetObject("iOSLaunchScreenPortrait", Load(rounded));
            SetObject("iOSLaunchScreenLandscape", Load(rounded));
            SetObject("iOSLaunchScreeniPadImage", Load(rounded));
            SetColor("iOSLaunchScreenBackgroundColor", LaunchBackground);
            SetColor("iOSLaunchScreeniPadBackgroundColor", LaunchBackground);
            SetInt("iOSLaunchScreenSize", 120);
            SetInt("iOSLaunchScreeniPadSize", 160);
            settings.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log("PD_ICONS_APPLIED");
        }

        static string Png(string name) => $"{IconDir}/{name}.png";

        static void Import(string path, bool alpha)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 1024;
            importer.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            importer.alphaIsTransparency = alpha;
            importer.SaveAndReimport();
        }

        // Cuts the icon to a rounded square (corner = radius × size) or, at 0.5, a circle, with a one-pixel soft edge.
        static Texture2D Masked(Texture2D source, float radius)
        {
            int n = source.width;
            var pixels = source.GetPixels32();
            float r = radius * n, half = n * 0.5f;
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float qx = Mathf.Abs(x + 0.5f - half) - (half - r), qy = Mathf.Abs(y + 0.5f - half) - (half - r);
                float outside = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
                var c = pixels[y * n + x];
                c.a = (byte)(255 * Mathf.Clamp01(0.5f - outside));
                pixels[y * n + x] = c;
            }
            var result = new Texture2D(n, n, TextureFormat.RGBA32, false);
            result.SetPixels32(pixels);
            result.Apply();
            return result;
        }

        // ------------------------------------------------------------------ store screenshots

        const string ShotsKey = "PD.Shots.Active";
        // The editor's own save is parked here while the staged one is in use; a file, so a killed run can still restore it.
        const string BackupFile = "Library/PlanetDefender/editor-save-backup.json";
        static readonly string BridgeKey = "bridge_storage_data_" + SaveService.Key;

        // App Store: 6.7" iPhone 1290×2796 and 13" iPad 2064×2752 (the app runs on iPad). Google Play: 1080×1920 (9:16).
        static readonly (string folder, int width, int height)[] Sizes =
        {
            ("appstore_iphone_6.7", 1290, 2796),
            ("appstore_ipad_13", 2064, 2752),
            ("googleplay_phone", 1080, 1920),
        };

        // Steps run as nested coroutines on the editor update: yield a double to wait that many seconds, or an
        // IEnumerator to run it to completion first.
        static readonly Stack<IEnumerator> shots = new Stack<IEnumerator>();
        static double resumeAt;

        static MobileStoreArt()
        {
            EditorApplication.update += TickShots;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredEditMode) RestoreSave();
            };
            // A run that died mid-way left the staged save in place: put the editor's own back.
            if (!SessionState.GetBool(ShotsKey, false) && !EditorApplication.isPlayingOrWillChangePlaymode) EditorApplication.delayCall += RestoreSave;
        }

        [MenuItem("Planet Defender/Store Art/Render Store Screenshots")]
        public static void RunScreenshots()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("PD_SHOTS stop play mode first."); return; }
            EditorSceneManager.OpenScene(PlanetDefenderBuilder.ScenePath);
            // Back up the editor's test save once; RestoreSave puts it back when play mode ends (or on the next editor
            // start, if the run was killed).
            if (!File.Exists(BackupFile))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(BackupFile));
                var backup = new SaveBackup { main = PlayerPrefs.GetString(SaveService.Key, null), bridge = PlayerPrefs.GetString(BridgeKey, null) };
                backup.hadMain = backup.main != null; backup.hadBridge = backup.bridge != null;
                File.WriteAllText(BackupFile, JsonUtility.ToJson(backup));
            }
            string staged = JsonUtility.ToJson(StagedSave());
            PlayerPrefs.SetString(SaveService.Key, staged);
            PlayerPrefs.SetString(BridgeKey, staged);
            PlayerPrefs.Save();
            SessionState.SetBool(ShotsKey, true);
            EditorApplication.isPlaying = true;
        }

        [Serializable] sealed class SaveBackup { public string main, bridge; public bool hadMain, hadBridge; }

        static void RestoreSave()
        {
            SessionState.SetBool(ShotsKey, false);
            if (!File.Exists(BackupFile)) return;
            var backup = JsonUtility.FromJson<SaveBackup>(File.ReadAllText(BackupFile));
            if (backup.hadMain) PlayerPrefs.SetString(SaveService.Key, backup.main); else PlayerPrefs.DeleteKey(SaveService.Key);
            if (backup.hadBridge) PlayerPrefs.SetString(BridgeKey, backup.bridge); else PlayerPrefs.DeleteKey(BridgeKey);
            PlayerPrefs.Save();
            File.Delete(BackupFile);
            Debug.Log("PD_SHOTS editor save restored");
        }

        // A mid-game player: a few planets, some research, a best score, no first-run tutorial or story intro.
        static PlayerSave StagedSave()
        {
            int today = DailyService.Today;
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var d = new PlayerSave
            {
                bankGold = 2480,
                unlockedPlanets = new List<string> { "earth", "mercury", "mars", "saturn" },
                selectedPlanet = "earth",
                bestScore = 48200,          // above the staged runs: no "new best" banner in the frames
                bestSeconds = 412,
                lastSettledRunId = "store-shots",
                tutorialDone = true,
                dailyStreak = 3,
                dailyDay = today,          // today's daily reward already taken: no popup over the menu
                lastSeenUtc = now,
                offlineFromUtc = now,
                lastPlayDay = today,
                notificationsAsked = true,
                reviewAskedDay = today,
                runsFinished = 12,
            };
            foreach (var (id, level) in new[] { ("hull", 2), ("magnet", 2), ("cannon", 3), ("reactor", 1), ("scanner", 1) })
                d.research.Add(new UpgradeLevel { id = id, level = level });
            d.achievements.AddRange(new[] { "kills_100", "kills_1000", "score_5000", "survive_120", "sector_5", "level_5" });
            d.stats.kills = 1650; d.stats.gold = 5200; d.stats.bestSector = 6; d.stats.bestLevel = 11; d.stats.bossKills = 1;
            return d;
        }

        static void TickShots()
        {
            if (!SessionState.GetBool(ShotsKey, false) || !EditorApplication.isPlaying) { shots.Clear(); return; }
            if (EditorApplication.timeSinceStartup < resumeAt) return;
            try
            {
                if (shots.Count == 0) shots.Push(Shots());
                var top = shots.Peek();
                if (!top.MoveNext())
                {
                    shots.Pop();
                    if (shots.Count == 0) Finish(0);
                    return;
                }
                if (top.Current is IEnumerator inner) shots.Push(inner);
                else resumeAt = EditorApplication.timeSinceStartup + (top.Current is double wait ? wait : 0);
            }
            catch (Exception e) { Debug.LogException(e); shots.Clear(); Finish(1); }
        }

        static void Finish(int code)
        {
            PlaygamaBridgeAdapter.SkipAdsForTests = false;
            EditorApplication.isPlaying = false;   // RestoreSave runs when edit mode is back
            if (Application.isBatchMode) { RestoreSave(); EditorApplication.Exit(code); }
        }

        static IEnumerator Shots()
        {
            GameManager game = null;
            while ((game = UnityEngine.Object.FindAnyObjectByType<GameManager>()) == null || (game.State != GameState.Menu && game.State != GameState.Title)) yield return 0.2;
            if (game.State == GameState.Title) { game.UI.Title.Hide(true); game.EnterMenu(); yield return 0.8; }
            PlaygamaBridgeAdapter.SkipAdsForTests = true;
            yield return 1.0;
            int done = 0;
            // QA frames of the settings footer need the privacy link visible even before the real URL is set.
            if (string.IsNullOrEmpty(game.Config.mobile.privacyUrl)) game.Config.mobile.privacyUrl = "https://example.invalid/privacy";

            foreach (string language in Loc.Languages)
            {
                SaveService.Data.settings.language = language;
                Loc.SetLanguage(language);
                yield return 0.6;

                // 1 — the satellite firing into a meteor shower, mid-run.
                SaveService.Data.selectedPlanet = "earth";
                game.Play();
                yield return 1.2;
                // The staged clock, gold and kills would complete missions mid-frame; their banner is muted until scene 3 ends.
                var missionBanner = typeof(MissionService).GetField("Completed", BindingFlags.Static | BindingFlags.NonPublic);
                var missionHandlers = missionBanner?.GetValue(null);
                missionBanner?.SetValue(null, null);
                var a = game.Arena;
                var run = game.Run;
                run.level = 7; run.score = 14260; run.sessionGold = 186; run.kills = 6;   // few kills: no "mission complete" banner
                JumpTo(game, run, 75f);
                run.evacuated = run.RescueTarget * 0.38;   // the rescue line under the HUD shows real progress
                run.xp = Mathf.RoundToInt(run.XpNeeded * 0.6f);
                run.upgrades["double_shot"] = 2; run.upgrades["rapid_fire"] = 2; run.upgrades["piercing"] = 1;
                a.RecomputeStats();
                a.GrantInvulnerability(600f);
                a.Planet.SetShield(false, Color.white, false);   // keep the staged invulnerability, hide its hex shield
                int calm = Mathf.RoundToInt(run.XpNeeded * 0.6f);
                for (int i = 0; i < 12; i++) { run.xp = calm; yield return 0.1; }
                a.ClearField();
                Stage(a, ("big", new Vector2(-1.7f, 3.3f)), ("fast", new Vector2(2.1f, 2.4f)), ("normal", new Vector2(1.2f, 2.2f)),
                    ("armored", new Vector2(-2.2f, 0.9f)), ("splitter", new Vector2(2.2f, -2.1f)), ("normal", new Vector2(-1.8f, -2.7f)));
                a.DebugSpawnGold(new Vector2(2.4f, 0.4f) + new Vector2(2.4f, 0.95f).normalized * 1.25f);
                a.DebugAim = new Vector2(0.44f, 1f);   // at the near meteor; the big one up left stays whole
                int xp = Mathf.RoundToInt(run.XpNeeded * 0.6f);
                for (int i = 0; i < 9; i++) { run.xp = xp; yield return 0.1; }   // kills must not open a level-up here
                game.Vfx.Play(game.Assets.explosionSmall, new Vector2(1.0f, 1.5f), 1.6f);
                yield return 0.08;
                yield return Capture(game, language, "1_action", () => { run.xp = xp; });
                done++;

                // 2 — the comet-core boss with its health bar, weak points lit.
                TimeController.ResetAll();
                a.ClearField();
                JumpTo(game, run, 182f);
                run.score = 26480;
                run.evacuated = run.RescueTarget * 0.72;
                a.QueueBoss(0);
                while (a.Boss == null) { run.xp = 0; yield return 0.1; }
                Vector2 bossAt = Arena.PlanetCenter + new Vector2(0.25f, 5.0f);
                Stage(a, ("normal", new Vector2(2.3f, 1.2f)), ("fast", new Vector2(-2.2f, 1.9f)));
                a.DebugAim = new Vector2(0.05f, 1f);
                // Held in place while the sector banner fades; the boss keeps shedding shards and taking hits.
                for (int i = 0; i < 45; i++)
                {
                    run.xp = 0;
                    if (a.Boss != null) { a.Boss.position = bossAt; a.Boss.hp = Mathf.Max(a.Boss.hp, a.Boss.maxHp * 0.62f); a.Boss.Apply(); }
                    yield return 0.1;
                }
                yield return Capture(game, language, "2_boss", () => { run.xp = 0; if (a.Boss != null) a.Boss.hp = Mathf.Max(a.Boss.hp, a.Boss.maxHp * 0.62f); });
                done++;

                // 3 — level-up cards with a weapon evolution ready (rapid fire + damage at max → Storm Cannon).
                TimeController.ResetAll();
                a.DebugAim = null;
                a.ClearField();
                run.upgrades.Clear();
                run.upgrades["rapid_fire"] = MaxLevel(game, "rapid_fire"); run.upgrades["damage_boost"] = MaxLevel(game, "damage_boost");
                run.upgrades["double_shot"] = 1;
                a.RecomputeStats();
                run.sessionGold = 420;
                run.xp = run.XpNeeded;
                for (int i = 0; i < 30 && !game.UI.LevelUp.Visible; i++) yield return 0.1;
                yield return 1.4;
                yield return Capture(game, language, "3_evolution", null);
                done++;

                // 4 — the planet hangar on Saturn; 5 — the research lab; 6 — the main menu with goal and challenge cards.
                // The staged run is dropped, not settled, so the menu shows no "continue" offer.
                TimeController.ResetAll();
                game.SkipUpgrade();
                missionBanner?.SetValue(null, missionHandlers);
                yield return 0.3;
                SaveService.Data.hasSnapshot = false;
                game.UI.HideAll(true);
                game.EnterMenu();
                yield return 0.8;
                game.UI.HideAll(true, game.UI.Menu);
                SaveService.Data.selectedPlanet = "saturn";
                game.Arena.ShowPlanet(game.Config.Planet("saturn"), true, idle: true);
                game.OpenShop();
                yield return 1.3;
                yield return Capture(game, language, "4_planets", null);
                done++;

                game.UI.HideAll(true);
                SaveService.Data.selectedPlanet = "earth";
                game.EnterMenu();
                yield return 0.8;
                game.UI.HideAll(true, game.UI.Menu);
                game.OpenLab();
                yield return 1.2;
                yield return Capture(game, language, "5_lab", null);
                done++;

                game.UI.HideAll(true);
                game.EnterMenu();
                yield return 0.8;
                game.UI.HideAll(true, game.UI.Menu);
                yield return 1.2;
                yield return Capture(game, language, "6_menu", null);
                done++;

                // Not for the stores: the settings footer and the credits card, for checking the layout in every language.
                game.OpenSettings();
                yield return 1.0;
                yield return Capture(game, language, "settings", null, QaDir);
                game.UI.Credits.Show();
                yield return 1.0;
                yield return Capture(game, language, "credits", null, QaDir);
                game.UI.HideAll(true);
            }
            Debug.Log($"PD_SHOTS_OK {done} scenes x {Sizes.Length} sizes -> {Path.GetFullPath(ShotDir)}");
        }

        // Moves the run clock forward with the sectors already counted, so the jump fires no sector banners or bonuses.
        static void JumpTo(GameManager game, RunState run, float seconds)
        {
            run.elapsed = seconds;
            int passed = 0;
            while (game.Config.SectorTime(passed) <= seconds) passed++;
            run.sectorsPassed = passed;
        }

        static int MaxLevel(GameManager game, string id) => game.Config.upgrades[game.Config.UpgradeIndex(id)].maxLevel;

        // Meteors start a little further out so their trails have formed by the time the frame is taken.
        static void Stage(Arena a, params (string type, Vector2 at)[] meteors)
        {
            foreach (var (type, at) in meteors)
                a.DebugSpawn(type, at + (at - Arena.PlanetCenter).normalized * 1.1f);
        }

        // Freezes the frame, then renders it at every store size. Each size gets its own render target; the game re-frames
        // its camera and the canvas re-lays out for the new aspect before the pixels are read.
        static IEnumerator Capture(GameManager game, string language, string scene, Action hold, string root = ShotDir)
        {
            TimeController.Freeze();
            game.Arena.DebugCalm();
            game.Juice.ResetEffects();
            var cam = game.Juice.Camera;
            foreach (var (folder, width, height) in Sizes)
            {
                var old = cam.targetTexture;
                cam.targetTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
                if (old != null) { old.Release(); UnityEngine.Object.DestroyImmediate(old); }
                for (int i = 0; i < 5; i++) { hold?.Invoke(); yield return 0.12; }
                var rt = cam.targetTexture;
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var img = new Texture2D(width, height, TextureFormat.RGB24, false);
                img.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                img.Apply();
                RenderTexture.active = prev;
                string dir = Path.Combine(root, language, folder);
                Directory.CreateDirectory(dir);
                File.WriteAllBytes(Path.Combine(dir, scene + ".png"), img.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(img);
            }
            var last = cam.targetTexture;
            cam.targetTexture = null;
            if (last != null) { last.Release(); UnityEngine.Object.DestroyImmediate(last); }
            Debug.Log($"PD_SHOT {language} {scene}");
            yield return 0.2;
        }
    }
}
