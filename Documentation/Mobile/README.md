# Planet Defender — mobile release kit

Everything the Google Play and App Store submissions need that lives in the repository. Roadmap:
https://claude.ai/artifact/Qre3PQDnZFgCAbse3gHpz7 (phase 5).

| File | What it is |
|---|---|
| `STORE_LISTING.md` | Store texts in EN, TR, RU, ES: titles, short/full descriptions, App Store subtitle, promo text, keywords, "What's new", screenshot captions, categories. Every limited field has its length checked. |
| `privacy-policy.html` | The privacy policy page (English and Turkish), self-contained. Host it at a public HTTPS URL. |
| `STORE_PRIVACY_FORMS.md` | Ready answers for Play Data safety, Advertising ID, Ads, Target audience, IARC rating, Apple App Privacy, Apple age rating and export compliance, plus what to fix or confirm before release. |
| `StoreArt/play_feature_graphic_1024x500.png` | Google Play feature graphic. |

The app icon lives in `Assets/PlanetDefender/Art/AppIcon/` and is already assigned in Player Settings (iOS, Android
adaptive, round and legacy) together with the launch screens.

## Rendering the art again

All art is rendered from the real game in the Unity editor (no paint-overs), so it can be redone after visual changes:

- **Planet Defender > Store Art > Render App Icon and Feature Graphic** — icon (applied to Player Settings
  automatically) and the Play feature graphic.
- **Planet Defender > Store Art > Render Store Screenshots** — six scenes in four languages at App Store 6.7" iPhone
  (1290×2796), 13" iPad (2064×2752) and Google Play phone (1080×1920) sizes, into `Builds/StoreScreenshots/`
  (not committed). It plays the game with a staged mid-game save and restores the editor's own save afterwards.
  `Builds/StoreScreenshots/_qa/` holds settings and credits frames for checking the layout; do not upload those.

Both also run from the command line with the editor closed, for example:

```bash
/Applications/Unity/Hub/Editor/6000.4.8f1/Unity.app/Contents/MacOS/Unity -batchmode -projectPath . -executeMethod PlanetDefender.EditorTools.MobileStoreArt.RunScreenshots -logFile Builds/shots.log
```

## Store builds

1. Once: `Tools/create-upload-key.sh` creates the Play upload key in `Keystore/` (ignored by git). Keep the file and
   its passwords in a password manager.
2. Android: `PD_KEYSTORE_PASS=... Tools/build-release.sh android` → signed `.aab` in `Builds/Android/`.
3. iOS: `PD_APPLE_TEAM_ID=... Tools/build-release.sh ios` → Xcode project in `Builds/iOS/PlanetDefender`; archive
   and upload from Xcode.

The same builds are in the editor menu: Planet Defender > Release Build Android (AAB) / Release Build iOS.

## Still needed from the developer

- Real AdMob app and ad unit ids (`MobileBuildSetup.cs`, `game_config.json` → `mobile`).
- `google-services.json` and `GoogleService-Info.plist` from the Firebase console.
- Play Games app id, Android leaderboard and achievement ids; Game Center ids for iOS.
- The hosted privacy policy URL in `game_config.json` → `mobile.privacyUrl` (the in-game link appears once it is set),
  and the placeholders listed at the top of `STORE_PRIVACY_FORMS.md`.
