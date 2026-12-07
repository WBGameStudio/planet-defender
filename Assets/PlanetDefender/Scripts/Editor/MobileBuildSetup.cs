using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Callbacks;
using UnityEngine;

namespace PlanetDefender.EditorTools
{
    // Store build settings for Android and iOS (roadmap phase 4). Menu: Planet Defender → Configure Mobile Builds.
    // Safe to run again. Leaves the web (Playgama) settings alone; signing keys and store ids stay with the developer.
    public static class MobileBuildSetup
    {
        public const string BundleId = "games.whitebeard.planetdefender";
        // Google's public AdMob test app ids; replace with the real ones from the AdMob console before release.
        const string AdMobAndroidAppId = "ca-app-pub-3940256099942544~3347511713";
        const string AdMobIosAppId = "ca-app-pub-3940256099942544~1458002511";
        const string TrackingText = "Your data is used to show ads that are more relevant to you.";
        // The same prompt text in every game language (InfoPlist.strings per .lproj, written at iOS post-build).
        static readonly System.Collections.Generic.Dictionary<string, string> TrackingTexts = new System.Collections.Generic.Dictionary<string, string>
        {
            { "en", TrackingText },
            { "tr", "Verileriniz, size daha ilgili reklamlar göstermek için kullanılır." },
            { "ru", "Ваши данные используются, чтобы показывать более подходящую вам рекламу." },
            { "es", "Tus datos se usan para mostrarte anuncios más relevantes para ti." },
        };
        const string GradleTemplates = "/PlaybackEngines/AndroidPlayer/Tools/GradleTemplates/";

        [MenuItem("Planet Defender/Configure Mobile Builds")]
        public static void Configure()
        {
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BundleId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BundleId);
            if (string.IsNullOrEmpty(PlayerSettings.bundleVersion) || PlayerSettings.bundleVersion == "0.1") PlayerSettings.bundleVersion = "1.0.0";
            if (PlayerSettings.Android.bundleVersionCode < 1) PlayerSettings.Android.bundleVersionCode = 1;
            if (string.IsNullOrEmpty(PlayerSettings.iOS.buildNumber) || PlayerSettings.iOS.buildNumber == "0") PlayerSettings.iOS.buildNumber = "1";

            // Android: IL2CPP + ARM64 (Play's 64-bit rule), App Bundle, newest installed SDK, Android 7.1+.
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            EditorUserBuildSettings.buildAppBundle = true;
            PlayerSettings.Android.splitApplicationBinary = false;

            // iOS 15+, IL2CPP is the only backend there.
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);

            // Phones are locked to portrait at run time (GameManager.ApplyOrientation); tablets may rotate.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = true;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            CopyGradleTemplates();
            ConfigureAdMob();
            AssetDatabase.SaveAssets();
            Debug.Log("PD_MOBILE_CONFIGURED " + BundleId);
        }

        // The External Dependency Manager writes AdMob / Play Games / Firebase libraries into these templates.
        static void CopyGradleTemplates()
        {
            string from = EditorApplication.applicationContentsPath + GradleTemplates;
            if (!Directory.Exists(from)) from = Path.GetDirectoryName(EditorApplication.applicationPath) + GradleTemplates;
            const string to = "Assets/Plugins/Android/";
            Directory.CreateDirectory(to);
            foreach (var name in new[] { "mainTemplate.gradle", "gradleTemplate.properties", "settingsTemplate.gradle" })
            {
                string src = Path.Combine(from, name), dst = to + name;
                if (!File.Exists(dst) && File.Exists(src)) File.Copy(src, dst);
            }
            AssetDatabase.Refresh();
        }

        // GoogleMobileAdsSettings is internal to the plugin, so it is set through reflection.
        static void ConfigureAdMob()
        {
            var type = Type.GetType("GoogleMobileAds.Editor.GoogleMobileAdsSettings, GoogleMobileAds.Editor");
            var load = type?.GetMethod("LoadInstance", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (load == null) { Debug.LogWarning("AdMob settings type not found; set the app ids in Assets > Google Mobile Ads > Settings."); return; }
            var settings = load.Invoke(null, null) as ScriptableObject;
            if (settings == null) return;
            void Set(string property, string value)
            {
                var p = type.GetProperty(property, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (p == null) return;
                if (string.IsNullOrEmpty(p.GetValue(settings) as string)) p.SetValue(settings, value);
            }
            Set("GoogleMobileAdsAndroidAppId", AdMobAndroidAppId);
            Set("GoogleMobileAdsIOSAppId", AdMobIosAppId);
            Set("UserTrackingUsageDescription", TrackingText);
            // The plugin's own pre-build step re-runs the dependency resolver synchronously and can stall the editor
            // build; the Gradle templates above already carry the resolved libraries, so it is switched off.
            var pre = type.GetProperty("EnableGradleBuildPreProcessor", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (pre != null && pre.CanWrite) pre.SetValue(settings, false);
            EditorUtility.SetDirty(settings);
        }

        // Test builds on demand (Planet Defender → Test Build Android). Release builds go through File → Build Profiles.
        // Plugins compile their Android build steps (AdMob's manifest processor among them) only while Android is the
        // active platform, so a test build first switches and resumes after the script reload.
        const string BuildAfterSwitch = "pd_build_android_after_switch";

        [InitializeOnLoadMethod]
        static void ResumeAfterSwitch()
        {
            if (!SessionState.GetBool(BuildAfterSwitch, false) || EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android) return;
            SessionState.SetBool(BuildAfterSwitch, false);
            EditorApplication.delayCall += TestBuildAndroid;
        }

        [MenuItem("Planet Defender/Test Build Android (APK)")]
        public static void TestBuildAndroid()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                SessionState.SetBool(BuildAfterSwitch, true);
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
                return;
            }
            bool bundle = EditorUserBuildSettings.buildAppBundle;
            EditorUserBuildSettings.buildAppBundle = false;
            try
            {
                Directory.CreateDirectory("Builds/Android");
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { PlanetDefenderBuilder.ScenePath },
                    locationPathName = "Builds/Android/PlanetDefender-test.apk",
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.None,
                });
                lastResult = report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded;
                Debug.Log($"PD_ANDROID_BUILD {report.summary.result} size={report.summary.totalSize} errors={report.summary.totalErrors}");
            }
            finally { EditorUserBuildSettings.buildAppBundle = bundle; }
        }

        [MenuItem("Planet Defender/Test Build iOS (Xcode project)")]
        public static void TestBuildIos()
        {
            Directory.CreateDirectory("Builds/iOS");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { PlanetDefenderBuilder.ScenePath },
                locationPathName = "Builds/iOS/PlanetDefender",
                target = BuildTarget.iOS,
                targetGroup = BuildTargetGroup.iOS,
                options = BuildOptions.None,
            });
            lastResult = report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded;
            if (lastResult) SkipCrashlyticsWithoutConfig("Builds/iOS/PlanetDefender");
            Debug.Log($"PD_IOS_BUILD {report.summary.result} errors={report.summary.totalErrors}");
        }

        // Firebase adds a Crashlytics run script that fails the Xcode archive when GoogleService-Info.plist is missing.
        // Without the file Firebase stays off at run time anyway, so the script is told to skip instead of failing.
        static void SkipCrashlyticsWithoutConfig(string path)
        {
            if (File.Exists(Path.Combine(path, "GoogleService-Info.plist"))) return;
            string projectPath = Path.Combine(path, "Unity-iPhone.xcodeproj/project.pbxproj");
            if (!File.Exists(projectPath)) return;
            const string start = "shellScript = \"\\n# Define Pods path";
            const string skip = "shellScript = \"\\nif [ ! -f \\\"${PROJECT_DIR}/GoogleService-Info.plist\\\" ]; then echo \\\"warning: GoogleService-Info.plist missing, Crashlytics step skipped\\\"; exit 0; fi\\n# Define Pods path";
            string text = File.ReadAllText(projectPath);
            if (!text.Contains(start)) return;
            File.WriteAllText(projectPath, text.Replace(start, skip));
            Debug.Log("PD_IOS_BUILD no GoogleService-Info.plist: Crashlytics run script set to skip");
        }

        // Store build for Google Play: a signed App Bundle. The upload key comes from Tools/create-upload-key.sh and its
        // passwords from the environment (PD_KEYSTORE_PASS, PD_KEY_PASS), so nothing secret lands in ProjectSettings.
        // PD_KEYSTORE and PD_KEY_ALIAS override the default path and alias; PD_VERSION_CODE sets the Play version code.
        public const string DefaultKeystore = "Keystore/planetdefender-upload.keystore";

        [MenuItem("Planet Defender/Release Build Android (AAB)")]
        public static void ReleaseBuildAndroid()
        {
            lastResult = false;
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                Debug.LogError("PD_ANDROID_RELEASE switch the active platform to Android first (File > Build Profiles).");
                return;
            }
            string keystore = Env("PD_KEYSTORE", DefaultKeystore), storePass = Env("PD_KEYSTORE_PASS", "");
            string alias = Env("PD_KEY_ALIAS", "upload"), keyPass = Env("PD_KEY_PASS", storePass);
            if (!File.Exists(keystore) || storePass.Length == 0)
            {
                Debug.LogError($"PD_ANDROID_RELEASE needs the upload key at {keystore} (Tools/create-upload-key.sh) and PD_KEYSTORE_PASS in the environment.");
                return;
            }
            if (int.TryParse(Env("PD_VERSION_CODE", ""), out int code) && code > 0) PlayerSettings.Android.bundleVersionCode = code;

            bool bundle = EditorUserBuildSettings.buildAppBundle, custom = PlayerSettings.Android.useCustomKeystore;
            string oldStore = PlayerSettings.Android.keystoreName, oldAlias = PlayerSettings.Android.keyaliasName;
            try
            {
                EditorUserBuildSettings.buildAppBundle = true;
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = Path.GetFullPath(keystore);
                PlayerSettings.Android.keystorePass = storePass;
                PlayerSettings.Android.keyaliasName = alias;
                PlayerSettings.Android.keyaliasPass = keyPass;
                Directory.CreateDirectory("Builds/Android");
                string output = $"Builds/Android/PlanetDefender-{PlayerSettings.bundleVersion}-{PlayerSettings.Android.bundleVersionCode}.aab";
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { PlanetDefenderBuilder.ScenePath },
                    locationPathName = output,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.None,
                });
                lastResult = report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded;
                Debug.Log($"PD_ANDROID_RELEASE {report.summary.result} {output} size={report.summary.totalSize} errors={report.summary.totalErrors}");
            }
            finally
            {
                // The passwords live only in memory for this build; the project keeps its previous signing settings.
                PlayerSettings.Android.keystorePass = "";
                PlayerSettings.Android.keyaliasPass = "";
                PlayerSettings.Android.keystoreName = oldStore;
                PlayerSettings.Android.keyaliasName = oldAlias;
                PlayerSettings.Android.useCustomKeystore = custom;
                EditorUserBuildSettings.buildAppBundle = bundle;
            }
        }

        // iOS store build: an Xcode project with automatic signing for the team in PD_APPLE_TEAM_ID; archive and upload
        // from Xcode (Product > Archive). PD_BUILD_NUMBER sets the App Store build number.
        [MenuItem("Planet Defender/Release Build iOS (Xcode project)")]
        public static void ReleaseBuildIos()
        {
            string team = Env("PD_APPLE_TEAM_ID", PlayerSettings.iOS.appleDeveloperTeamID);
            if (!string.IsNullOrEmpty(team))
            {
                PlayerSettings.iOS.appleDeveloperTeamID = team;
                PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            }
            else Debug.LogWarning("PD_IOS_RELEASE no Apple team id (PD_APPLE_TEAM_ID); choose the team in Xcode before archiving.");
            string build = Env("PD_BUILD_NUMBER", "");
            if (build.Length > 0) PlayerSettings.iOS.buildNumber = build;
            TestBuildIos();
        }

        static string Env(string name, string fallback)
        {
            string value = Environment.GetEnvironmentVariable(name);
            return string.IsNullOrEmpty(value) ? fallback : value;
        }

        // Command line (no dialogs): Unity -batchmode -projectPath . -buildTarget Android -executeMethod
        // PlanetDefender.EditorTools.MobileBuildSetup.BatchAndroid   (BatchIos with -buildTarget iOS;
        // BatchAndroidRelease / BatchIosRelease for store builds, see Tools/build-release.sh)
        public static void BatchAndroid() => Batch(BuildTarget.Android, TestBuildAndroid);
        public static void BatchIos() => Batch(BuildTarget.iOS, TestBuildIos);
        public static void BatchAndroidRelease() => Batch(BuildTarget.Android, ReleaseBuildAndroid);
        public static void BatchIosRelease() => Batch(BuildTarget.iOS, ReleaseBuildIos);

        static void Batch(BuildTarget target, Action build)
        {
            int code = 1;
            try
            {
                Configure();
                if (EditorUserBuildSettings.activeBuildTarget != target) throw new InvalidOperationException("Start Unity with -buildTarget " + target);
                build();
                code = lastResult ? 0 : 1;
            }
            catch (Exception e) { Debug.LogException(e); }
            EditorApplication.Exit(code);
        }

        static bool lastResult;

#if UNITY_IOS
        // Some Google pods still declare iOS 12, which current Xcode refuses to build. The External Dependency Manager
        // writes the Podfile at order 40 and runs "pod install" at 50, so the hook goes in between.
        [PostProcessBuild(45)]
        public static void RaisePodsDeploymentTarget(BuildTarget target, string path)
        {
            string podfile = Path.Combine(path, "Podfile");
            if (target != BuildTarget.iOS || !File.Exists(podfile) || File.ReadAllText(podfile).Contains("post_install")) return;
            File.AppendAllText(podfile,
                "\npost_install do |installer|\n" +
                "  installer.pods_project.targets.each do |t|\n" +
                "    t.build_configurations.each do |c|\n" +
                "      c.build_settings['IPHONEOS_DEPLOYMENT_TARGET'] = '15.0' if c.build_settings['IPHONEOS_DEPLOYMENT_TARGET'].to_f < 15.0\n" +
                "    end\n" +
                "  end\n" +
                "end\n");
        }

        // Xcode project: iCloud key-value storage (cloud save), Game Center, In-App Purchase, the frameworks PDNative.mm
        // uses, the export-compliance flag (the game uses no encryption beyond the system's HTTPS), and Analytics off at
        // launch until consent.
        [PostProcessBuild(900)]
        public static void OnPostprocessIos(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            string projectPath = UnityEditor.iOS.Xcode.PBXProject.GetPBXProjectPath(path);
            var project = new UnityEditor.iOS.Xcode.PBXProject();
            project.ReadFromFile(projectPath);
            string main = project.GetUnityMainTargetGuid(), framework = project.GetUnityFrameworkTargetGuid();
            project.AddFrameworkToProject(framework, "AppTrackingTransparency.framework", true);
            project.AddFrameworkToProject(framework, "StoreKit.framework", false);
            project.WriteToFile(projectPath);

            var caps = new UnityEditor.iOS.Xcode.ProjectCapabilityManager(projectPath, "Unity-iPhone/PlanetDefender.entitlements", null, main);
            caps.AddiCloud(true, false, false, false, null);
            caps.AddGameCenter();
            caps.AddInAppPurchase();
            caps.WriteToFile();

            string plistPath = Path.Combine(path, "Info.plist");
            var plist = new UnityEditor.iOS.Xcode.PlistDocument();
            plist.ReadFromFile(plistPath);
            plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            // Firebase Analytics stays off until the consent form has an answer (FirebaseService.ApplyConsent).
            plist.root.SetBoolean("FIREBASE_ANALYTICS_COLLECTION_ENABLED", false);
            // The game's languages, so iOS shows the tracking prompt (and other system texts) in the player's language.
            var langs = plist.root.CreateArray("CFBundleLocalizations");
            foreach (var l in TrackingTexts.Keys) langs.AddString(l);
            plist.WriteToFile(plistPath);
            project.ReadFromFile(projectPath);
            foreach (var pair in TrackingTexts)
            {
                string folder = pair.Key + ".lproj", file = Path.Combine(folder, "InfoPlist.strings");
                Directory.CreateDirectory(Path.Combine(path, folder));
                File.WriteAllText(Path.Combine(path, file), $"\"NSUserTrackingUsageDescription\" = \"{pair.Value}\";\n");
                string guid = project.AddFile(file, file);
                project.AddFileToBuild(main, guid);
            }
            project.WriteToFile(projectPath);
        }
#endif
    }
}
