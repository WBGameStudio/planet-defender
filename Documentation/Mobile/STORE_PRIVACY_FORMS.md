# Planet Defender: store privacy forms (Google Play and App Store)

Ready-to-copy answers for the privacy and rating questionnaires of the Android and iOS release
(bundle id `games.whitebeard.planetdefender`, branch `mobile-phase1`, Unity 6000.4.8f1). Every answer below comes
from the code, the merged Android manifest of the last test build, and the privacy manifests inside the last iOS
build; where an answer depends on how a third-party SDK behaves, the SDK's own disclosure page is cited in
[Sources](#sources). The public privacy policy is `Documentation/Mobile/privacy-policy.html`.

You are responsible for the final answers in both consoles. Where a question is a judgement call, the
conservative answer is given and the reason is stated.

## Fill in before publishing

These placeholders appear in `privacy-policy.html` (English and Turkish) and must be replaced before the page goes up:

| Placeholder | What to put there | Where it appears |
|---|---|---|
| `[DEVELOPER_NAME]` | The legal name of the person or company publishing the game (the name on the Play Console and App Store Connect accounts). | Section 1, section 13 and the footer, in both languages |
| `[CONTACT_EMAIL]` | A monitored address for privacy and deletion requests. Use the same one in Play Console (store listing contact) and App Store Connect. | Sections 1, 9, 11 and 13 in both languages |
| `[EFFECTIVE_DATE]` | The date the policy is published, for example 15 January 2027 / 15 Ocak 2027. | Under each title |
| `[POSTAL_ADDRESS_IF_REQUIRED]` | Your postal address. Needed if you publish as a company, if you declare yourself a trader under the EU Digital Services Act on either store (both stores then show the address publicly), or if your legal advice says the GDPR/KVKK notice must carry one. Otherwise delete the line, including the "Address:" / "Adres:" label. | Sections 1 and 13 in both languages |

Also, outside the placeholders:

- Host the page at a public HTTPS URL and enter it in Play Console (App content, Privacy policy) and App Store
  Connect (App Privacy, Privacy Policy URL). Useful deep links: `#en-delete` (deletion instructions, for the Play
  Data safety deletion link) and `#en-ads` (ad choices, for Apple's optional "User Privacy Choices URL").
- Put the hosted URL in `mobile.privacyUrl` in `Assets/PlanetDefender/Resources/Config/game_config.json`: the
  in-game "Privacy policy" link (Settings footer) appears only when it is set. Both stores require it.

## Fix or confirm before release

Found in the code while preparing these answers. Items 1 to 4 affect what the forms and the policy can truthfully say.

1. **Analytics and crash reporting run before, and regardless of, consent.** `GameManager.Meta.cs:38` calls
   `FirebaseService.Start()` before `MobileAdsService.Start()` (which runs the iOS tracking prompt, then Google's UMP
   consent form). `FirebaseService.cs:34` calls `SetAnalyticsCollectionEnabled(true)` unconditionally and nothing
   calls Firebase consent mode (`SetConsent`) or reads the UMP result. So in the EEA/UK, Google Analytics for Firebase
   sends the app instance ID, the Android advertising ID (Android), the IP address (from which Google derives coarse
   location) and early events (`first_open`, the queued `session_start`/`first_input`/`run_start`) before the player
   has answered the consent form, and keeps sending after a refusal. AdMob itself is handled correctly: it starts
   only when `ConsentInformation.CanRequestAds()` is true. On iOS the IDFA is not available before the tracking
   prompt is answered (the OS enforces this), so the iOS gap is the app instance ID, IDFV and IP. The policy states
   this honestly ("does not switch analytics off") and gives legitimate interests as the legal basis; for an EEA/UK
   launch, the safer fix is to start Firebase Analytics with consent defaults set to denied and update them from the
   UMP result (or start it only after `ConsentResolved`), then revise the "Good to know" paragraph and section 6 of the
   policy. Crashlytics without user IDs is usually treated as necessary for stability, but it starts at the same time.
2. **Privacy policy link inside the game: added, needs the URL.** The Settings footer now has "Privacy policy"
   (opens `mobile.privacyUrl` with `Application.OpenURL`) and "Credits". The link is hidden while `privacyUrl` is
   empty, so fill it in before release (Google Play User Data policy, App Store Review Guideline 5.1.1(i)).
3. **Unity IAP sends purchase telemetry to Unity, and no project setting turns it off on this editor version.**
   `com.unity.purchasing` 5.6.1, `Runtime/Stores/Data/Insights/PurchaseEventEmitter.cs`, posts an event to
   `https://prd.insights.analytics.unity3d.com/v1/ingest/producer` when a purchase starts, is paid, fails or is
   fulfilled (also for a pending order picked up at launch). It carries the product, price, currency, store
   transaction ID, app version, install time, device model, OS version, language and locale list, total storage,
   system boot time, a session ID, the Unity installation ID if Unity Services can provide one, and on iOS the IDFV.
   The advertising ID and Firebase IDs are added only if Unity's own end-user consent API reports ads consent and the
   Unity Dashboard's Developer Data settings allow it; the game sets neither and has no cloud project ID, so those
   stay empty. On Unity 6000.7+ this moves into the Insights module and becomes controllable in Project Settings;
   on 6000.4 it goes straight through the gateway. The forms and the policy disclose it.
4. **No maximum ad content rating.** No `RequestConfiguration` / `MaxAdContentRating` in the code. Ads must suit the
   app's rating (App Store Review Guideline 2.5.18; Google Play's Ads policy asks for ads appropriate to the app's
   audience). Set "Maximum ad content rating" in the AdMob console under Blocking controls, separately for the Android
   and the iOS app: on iOS match the App Store result (4+ → G, 9+ → PG); on Android PG suits a low IARC rating.
5. **iOS asks for notification permission at launch, not after the first run.** `ProjectSettings/NotificationsSettings.asset`
   has `UnityNotificationRequestAuthorizationOnAppLaunch = True`, so iOS shows the notification prompt at first launch,
   next to the tracking prompt and the consent form. `NotificationService.cs` says "Permission is asked after the first
   finished run, never at launch". Turn the setting off if the code comment is the intent. Remote notifications are
   off (`UnityAddRemoteNotificationCapability = False`, `...ForRemoteNotificationsOnAppLaunch = False`), no Firebase
   Messaging, so "local notifications only" is correct.
   **Fixed:** the launch-time request is now off, so the prompt comes after the first finished run as designed.
6. **Release configuration is not in place yet**, and these forms assume it will be: AdMob app and ad unit ids are
   Google's public test ids (`MobileBuildSetup.cs`, `game_config.json`), there is no `google-services.json` or
   `GoogleService-Info.plist` (Firebase stays off without them), the Play Games app id is empty
   (`PlayGamesSettings.asset`, `GooglePlayGamesManifest.androidlib`) and the Android leaderboard ids are empty.
7. **Google Analytics retention.** The policy promises at most 14 months for installation-level data (the longest
   option of a standard Google Analytics property). Set Admin → Data collection and modification → Data retention to
   2 months unless you need longer.
8. **Tracking prompt text is English only.** `NSUserTrackingUsageDescription` ("Your data is used to show ads that
   are more relevant to you.") has no Turkish, Russian or Spanish version; the Turkish policy quotes it in English.
   Consider an `InfoPlist.strings` per language.
9. Not privacy, but found on the way: `session_start` is a reserved Firebase event name, so the game's own
   `session_start` event is rejected by Firebase on mobile. **Fixed:** `FirebaseService` sends events whose names
   Firebase reserves with a `game_` prefix (`game_session_start`); other platforms keep the original name.

## Evidence: what the code does

| Part | Code | What leaves the device |
|---|---|---|
| Save file | `SaveService.cs`: `pd_save_v1.json` + `.bak` in `Application.persistentDataPath` | Nothing by itself. Contents: progress, gold, unlocks, stats, play time, settings, `adsRemoved`, `notificationsAsked`, `reviewAskedDay`, UTC timestamps. No identifiers. |
| Ads | `MobileAdsService.cs`: ATT (`NativeBridge.RequestTrackingAuthorization`) → UMP `ConsentInformation.Update` with `TagForUnderAgeOfConsent = false` → `LoadAndShowConsentFormIfRequired` → `MobileAds.Initialize` only if `CanRequestAds()`; interstitial + rewarded | Ad requests to Google (advertising ID / IDFA if allowed, IP, device info, ad interactions, diagnostics) |
| Privacy choices | `UIScreen.cs:191`: Settings row "PRIVACY CHOICES" / "GİZLİLİK SEÇENEKLERİ" shown only when `PrivacyOptionsRequired`; calls `ConsentForm.ShowPrivacyOptionsForm`. `GameManager.Meta.cs:35` rebuilds Settings once consent resolves | — |
| Analytics, crashes | `FirebaseService.cs`: Firebase Analytics + Crashlytics (`ReportUncaughtExceptionsAsFatal = true`), collection always on, no user ID, no custom keys/logs | App instance / installation IDs, AAID (Android), IDFA only after ATT (iOS), IP-derived location, device info, automatic events incl. in-app purchases, the game events below; crash stack traces + device state |
| Purchases | `StoreService.cs`: Unity IAP 5, one non-consumable `games.whitebeard.planetdefender.removeads`; Restore in Settings | Store connection to Google Play Billing / StoreKit; Unity IAP purchase telemetry (see item 3 above) |
| Play Games / Game Center | `SocialService.cs`: sign-in attempt at boot, manual sign-in button, best + daily leaderboards, achievements. The game never reads the player name or ID | Scores, achievements, sign-in to Google/Apple |
| Cloud save | `CloudSaveService.cs`: Play Games Saved Games slot `pd_save_v1` (Android, when signed in); iCloud key-value store via `PDNative.mm` (iOS, at boot, no sign-in needed) | Copy of the save JSON to the player's Google account / iCloud |
| Notifications | `NotificationService.cs`: Unity Mobile Notifications, local schedules only (daily reward at 19:00, offline storage full) | Nothing |
| Share | `NativeBridge.ShareScreen`: screenshot to `temporaryCachePath`, OS share sheet (FileProvider on Android) | Only where the player sends it |
| Review prompt | `NativeBridge.RequestReview`: Play In-App Review / `SKStoreReviewController` | Handled by the store |
| Unity cloud features | `ProjectSettings/UnityConnectSettings.asset`: Unity Analytics, Performance Reporting, Cloud Diagnostics, Engine Diagnostics, Unity Ads all `0`; `cloudProjectId` empty; the game never calls `UnityServices.InitializeAsync` | Nothing (apart from Unity IAP's own telemetry) |
| Playgama | `PlaygamaBridgeAdapter.cs`, `SaveService.cs`, `LeaderboardService.cs`: all Bridge calls are inside `#if UNITY_WEBGL`; the package's only native part is a `.jslib` | Not in the mobile builds |
| Own networking | No `UnityWebRequest`, `OpenURL`, sockets, `deviceUniqueIdentifier`, location, camera or microphone use in `Assets/PlanetDefender` | — |

Android permissions in the merged manifest of the last build (`aapt2 dump permissions Builds/Android/PlanetDefender-test.apk`):
`INTERNET`, `ACCESS_NETWORK_STATE`, `VIBRATE`, `WAKE_LOCK`, `FOREGROUND_SERVICE`, `POST_NOTIFICATIONS`,
`com.android.vending.BILLING`, `com.google.android.gms.permission.AD_ID`, `ACCESS_ADSERVICES_AD_ID`,
`ACCESS_ADSERVICES_ATTRIBUTION`, `ACCESS_ADSERVICES_TOPICS`, `BIND_GET_INSTALL_REFERRER_SERVICE`. No location,
contacts, camera, microphone or storage permissions.

iOS privacy manifests in the last Xcode build (`Builds/iOS/PlanetDefender`): Google Mobile Ads (Coarse Location
linked; Device ID linked and **tracking**; Product Interaction and Advertising Data linked; Crash, Performance and
Other Diagnostic Data not linked), Google UMP (Coarse Location, Performance Data, Product Interaction, not linked,
App Functionality), Unity IAP inside `UnityFramework/PrivacyInfo.xcprivacy` (Purchase History, User ID, Device ID,
Other Diagnostic Data, Product Interaction, Other Usage Data, all linked, not tracking). Firebase is added through
Swift Package Manager (firebase-ios-sdk 13.2.0). Info.plist: `NSUserTrackingUsageDescription` set,
`ITSAppUsesNonExemptEncryption = false`; entitlements: Game Center and iCloud key-value store only.

### Analytics events the game sends (Firebase on mobile)

None carries a name, contact detail or free text from the player; parameters are gameplay numbers and fixed ids.

| Event | Parameters |
|---|---|
| `session_start` (sent to Firebase as `game_session_start`, see item 9) | planet, bank, new_player, mobile |
| `first_input` | seconds, mobile |
| `run_start` | planet, resumed |
| `first_kill`, `first_gold`, `first_level_up` | elapsed, first_run |
| `level_up` | level, elapsed |
| `sector_reached` | sector, elapsed, first_run, level |
| `boss_spawn`, `boss_defeated` / `boss_crash` | boss, elapsed, level / boss, elapsed |
| `upgrade_buy`, `evolution_buy` | upgrade, tier, price, level |
| `run_end` | planet, score, level, elapsed, gold_earned, gold_spent, kills, revived, sector, first_run, missions, mobile |
| `revive_decline` | level, elapsed |
| `rewarded_offer`, `rewarded_offer_taken`, `rewarded_success`, `rewarded_failed` | placement (+ level / opened) |
| `interstitial_request`, `interstitial_shown` | placement |
| `planet_buy`, `research_buy` | planet, price / branch, level, price |
| `mission_complete`, `daily_missions_paid`, `daily_claim`, `challenge_end` | mission, tier, reward, total_done / gold, done / streak, amount, doubled / rule, score, elapsed |
| `offline_claim`, `comeback` | gold, doubled / days |
| `achievement` | id, count |
| `iap_purchase` | product |
| `cloud_restore` | play_minutes |
| `share` | score |
| `quality_low` | reason |

`leaderboard_submit` exists but only fires in the web build. Firebase also logs its automatic events
(`first_open`, `session_start`, `user_engagement`, `screen_view`, `app_update`, `in_app_purchase`, ...).

---

## 1. Google Play Console: Data safety

### Overview questions

| Question | Answer | Why |
|---|---|---|
| Does your app collect or share any of the required user data types? | **Yes** | AdMob, Firebase, Play Games and Unity IAP do (table below). |
| Is all of the user data collected by your app encrypted in transit? | **Yes** | The game makes no network calls of its own; AdMob (TLS), Firebase (HTTPS), Play Games Services (HTTPS) and Unity IAP (HTTPS endpoint) encrypt in transit. |
| Account creation: which methods does your app support? | **My app does not allow users to create an account** | No account system. Play Games sign-in uses the player's existing Google Play Games profile, not an account created in or for the game. |
| Do you provide a way for users to request that their data is deleted? | **Yes** | Email request to `[CONTACT_EMAIL]`, explained in the policy's section 9. If the form offers an optional deletion link, use `<policy URL>#en-delete`. |
| Independent security review | Leave unselected | None has been done. |

### Data types

"Shared" is answered Yes wherever AdMob receives the data: Google uses ad data for its own purposes as well, so it
is not a pure service provider. Firebase (Google acting for you) and Unity IAP (Unity's guidance says not shared)
are answered as collection only. "Processed ephemerally" is No everywhere because none of the SDKs guarantees it.

| Category → data type | Collected | Shared | Ephemeral | Required or optional | Collection purposes | Sharing purposes | Comes from |
|---|---|---|---|---|---|---|---|
| Location → **Approximate location** | Yes | Yes | No | Required | App functionality, Analytics, Advertising or marketing, Fraud prevention, security and compliance | Advertising or marketing, Analytics, Fraud prevention, security and compliance | AdMob estimates location from the IP address; Firebase Analytics derives coarse location from the masked IP; UMP checks the region; Unity IAP lists it |
| Personal info → **User IDs** | Yes | No | No | Optional | App functionality, Analytics | — | Play Games player identity when the player signs in; Unity IAP lists "personal identifiers" (Unity installation ID in purchase reports). Optional because signing in and buying are the player's choice. Conservative: the game itself never reads a user ID |
| Financial info → **Purchase history** | Yes | No | No | Optional | App functionality, Analytics | — | Firebase Analytics logs in-app purchases automatically (product, price); the game's `iap_purchase` event; Unity IAP purchase reports. Only players who buy |
| App activity → **App interactions** | Yes | Yes | No | Required | Analytics, Advertising or marketing, Fraud prevention, security and compliance | Advertising or marketing, Analytics, Fraud prevention, security and compliance | Firebase automatic and game events; AdMob records ad views, taps, rewarded completions |
| App activity → **Other actions** (gameplay) | Yes | No | No | Required | Analytics, App functionality | — | Gameplay events (score, level, sector, upgrades, missions); when signed in, Play Games scores, achievements and the saved game |
| App info and performance → **Crash logs** | Yes | Yes | No | Required | Analytics, App functionality | Analytics | Firebase Crashlytics; AdMob lists crash logs among its diagnostics |
| App info and performance → **Diagnostics** | Yes | Yes | No | Required | Analytics, App functionality, Advertising or marketing, Fraud prevention, security and compliance | Advertising or marketing, Analytics, Fraud prevention, security and compliance | Crashlytics device metadata and Firebase Sessions; AdMob (launch time, hang rate, energy); Play Games SDK diagnostics; Unity IAP |
| App info and performance → **Other app performance data** | Yes | No | No | Required | Analytics, App functionality | — | Unity IAP's guidance lists it; Firebase Sessions (foreground time, network type) |
| Device or other IDs → **Device or other IDs** | Yes | Yes | No | Required | Advertising or marketing, Analytics, Fraud prevention, security and compliance, App functionality | Advertising or marketing, Analytics, Fraud prevention, security and compliance | Android advertising ID (`AD_ID` permission in the merged manifest) and app set ID via AdMob and Firebase Analytics; Firebase app instance and installation IDs; Crashlytics installation UUID; Unity installation ID |

**Not collected** (answer No): Name, Email address, Address, Phone number, Race and ethnicity, Political or religious
beliefs, Sexual orientation, Other personal info; Precise location; User payment info (Google Play handles payment),
Credit score, Other financial info; Health info, Fitness info; Emails, SMS or MMS, Other in-app messages; Photos,
Videos (the Share button hands a screenshot to the Android share sheet; the player picks the destination and the
game never uploads it); Voice or sound recordings, Music files, Other audio files; Files and docs; Calendar events;
Contacts; In-app search history, Installed apps, Other user-generated content; Web browsing history.

## 2. Google Play: Advertising ID declaration (App content → Advertising ID)

- Does your app use advertising ID? **Yes**
- Purposes: **Advertising or marketing**, **Analytics**, **Fraud prevention, security, and compliance**
- Evidence: `com.google.android.gms.permission.AD_ID` is in the merged manifest (added by the Google Mobile Ads and
  Firebase Analytics libraries); AdMob uses it for ads, Firebase Analytics collects it by default. Do not remove the
  permission while ads are in the game.

## 3. Google Play: Ads declaration (App content → Ads)

- Does your app contain ads? **Yes, my app contains ads.**
- What is shown: AdMob interstitials at natural breaks (paced by `game_config.json` "ads" through
  `PlaygamaBridgeAdapter.Interstitial`: first one after 45 s of play, then at most one per 60 s; stopped by the
  Remove Ads purchase) and opt-in rewarded videos
  (revive, double gold, free upgrade, daily double). No banners.

## 4. Google Play: Target audience and content

- Target age groups: **13–15, 16–17, 18 and over.** Do not tick 5 and under, 6–8 or 9–12.
- "Could your store listing unintentionally appeal to children?" Answer **No**, provided the icon, screenshots and
  description stay aimed at a general audience (space arcade, not a children's product). If Google decides the
  listing appeals to children anyway, it will ask for Families compliance; the points below then apply.

Why 13+ and not lower:

- Ticking any age group under 13 puts the app under Google Play's **Families policy**. That requires a mixed-audience
  setup (an age screen, then child-directed handling for younger players), ads only from Families self-certified ad
  SDKs with child-appropriate, non-personalised ads for children, and no transmission of the advertising ID or
  similar identifiers from children. US law (COPPA) adds parental-consent rules for child-directed apps.
- The code is built for a general audience: UMP is called with `TagForUnderAgeOfConsent = false`, AdMob is not
  tagged for child-directed treatment, iOS asks for tracking, Firebase Analytics collects the advertising ID for
  everyone, and Play Games signs in at launch. Targeting under-13s would require changing all of that, plus an age
  gate.
- The content rating (IARC, section 5) is separate from the target audience: a low rating such as PEGI 3 with a 13+
  target audience is normal and allowed.

The policy's "Children" section matches this (not directed at under-13s).

## 5. Google Play: Content rating questionnaire (IARC)

Category: **Game**. Answer the questions as follows (wording varies slightly between questionnaire versions):

| Topic | Answer | Facts to rely on |
|---|---|---|
| Violence | **No** violence against characters | The player's satellite fires lasers, drones and blasts at meteors and comet fragments: inanimate rocks. No people, animals or creatures are shown being hurt; no blood or gore. If the questionnaire asks specifically about destruction of objects or fantasy/sci-fi action, describe it as above. |
| Fear | **No** | Mild peril only (radio lines such as "The fragment got through! Brace yourselves!", "CITY HIT"); no horror imagery or jump scares. |
| Sexuality, nudity | **No** | — |
| Language | **No** | No profanity in any of the four languages. |
| Controlled substances (drugs, alcohol, tobacco) | **No** | — |
| Crude humour | **No** | — |
| Gambling / simulated gambling | **No** | No betting, casino games or chance-based rewards for real money. Gold is earned only by playing and cannot be bought; level-up upgrade cards are shown openly before choosing. |
| Loot boxes / randomised paid items | **No** | The only purchase is Remove Ads. |
| Users interact or exchange content | **No** | No chat, messaging or user-generated content. Leaderboards and achievements are shown in Google Play Games' own UI. |
| Shares the user's location with other users | **No** | — |
| Digital purchases | **Yes** | One in-app purchase (Remove Ads). |
| Unrestricted internet / web browser | **No** | The game opens no web pages. |

Expected result: the lowest or near-lowest tier in each system (for example PEGI 3, ESRB Everyone, USK 0, IARC 3+),
with an "In-Game Purchases" notice. IARC assigns the final ratings.

Other App content items: App access → all functionality is available without special access; News → not a news app;
Government apps → no; Financial features → none; Health apps → no health features.

---

## 6. App Store Connect: App Privacy

**Do you or your third-party partners collect data from this app?** Yes.

**Tracking.** Yes, Device ID is used for tracking: Google Mobile Ads uses the IDFA when the player allows it, and its
privacy manifest marks Device ID as tracking. This is consistent with the game showing the App Tracking Transparency
prompt. No other data type is used for tracking.

"Linked to the user" is answered Yes wherever any SDK in the app ties the data to an identifier (advertising ID,
app instance ID, installation IDs). Apple treats data that counts as personal data under privacy laws as linked.
Where only AdMob/UMP mark a type "not linked" but Firebase or Unity attach installation IDs, the conservative Yes is
used.

| Data type | Linked to the user | Used for tracking | Purposes | Collected by |
|---|---|---|---|---|
| Location → **Coarse Location** | Yes | No | Third-Party Advertising; Developer's Advertising or Marketing; Analytics; App Functionality | Google Mobile Ads (from the IP address; manifest: linked); UMP (region check, App Functionality); Firebase Analytics (from the IP address) |
| Identifiers → **Device ID** | Yes | **Yes** | Third-Party Advertising; Developer's Advertising or Marketing; Analytics; App Functionality | Google Mobile Ads (IDFA after ATT, manifest: tracking); Firebase Analytics app instance ID (IDFA only after ATT); Crashlytics installation UUID; Unity IAP (IDFV) |
| Identifiers → **User ID** | Yes | No | Analytics; App Functionality | Declared by Unity IAP's privacy manifest (Unity installation/player ID in its purchase reports). Conservative: the game has no user IDs of its own |
| Purchases → **Purchase History** | Yes | No | Analytics; App Functionality | Firebase Analytics in-app purchase events (StoreKit), the game's `iap_purchase` event, Unity IAP purchase reports |
| Usage Data → **Product Interaction** | Yes | No | Third-Party Advertising; Developer's Advertising or Marketing; Analytics; App Functionality | Game events and Firebase automatic events; Google Mobile Ads; UMP; Unity IAP |
| Usage Data → **Advertising Data** | Yes | No | Third-Party Advertising; Developer's Advertising or Marketing; Analytics | Google Mobile Ads; the game's `interstitial_*` / `rewarded_*` events |
| Usage Data → **Other Usage Data** | Yes | No | Analytics | Unity IAP manifest; gameplay events |
| Diagnostics → **Crash Data** | Yes | No | Analytics; App Functionality | Firebase Crashlytics (with installation IDs); Google Mobile Ads (not linked on its own) |
| Diagnostics → **Performance Data** | Yes | No | Third-Party Advertising; Developer's Advertising or Marketing; Analytics; App Functionality | Google Mobile Ads and UMP (not linked on their own); Firebase Sessions via Crashlytics (installation ID) |
| Diagnostics → **Other Diagnostic Data** | Yes | No | Third-Party Advertising; Developer's Advertising or Marketing; Analytics; App Functionality | Google Mobile Ads; Unity IAP (manifest: linked); Crashlytics device metadata |

**Not collected:** Contact Info (all), Health and Fitness, Financial Info (Apple handles payment), Precise Location,
Sensitive Info, Contacts, User Content (Emails or Text Messages, Photos or Videos, Audio Data, **Gameplay Content**,
Customer Support, Other User Content), Browsing History, Search History, Surroundings, Body, Other Data.

- *Gameplay Content*: the cloud copy of the save goes to the player's own iCloud key-value store and scores and
  achievements go to Game Center. Both are Apple services the developer cannot read, and Apple's guidance says you
  are not responsible for disclosing data collected by Apple. Gameplay statistics sent to Firebase are already
  declared under Product Interaction and Other Usage Data.
- *Photos or Videos*: the Share button passes a screenshot to the iOS share sheet; the game never uploads it.
- *Customer Support*: privacy emails are not collected through the app. If you later add an in-app support form,
  revisit this.

Optional fields: Privacy Policy URL → the hosted `privacy-policy.html`; User Privacy Choices URL → `<policy URL>#en-ads`.

## 7. App Store: Age rating

Answer the current questionnaire as follows:

| Section → item | Answer | Note |
|---|---|---|
| In-App Controls → Parental Controls | No | — |
| In-App Controls → Age Assurance | No | No age gate or Declared Age Range API |
| Capabilities → Unrestricted Web Access | No | — |
| Capabilities → User-Generated Content | No | — |
| Capabilities → Social Media | No | Game Center leaderboards are not a social feed |
| Capabilities → Messaging and Chat | No | — |
| Capabilities → Shared Location | No | — |
| Capabilities → Advertising | **Yes** | AdMob interstitial and rewarded ads |
| Mature Themes → Profanity or Crude Humor | None | — |
| Mature Themes → Horror/Fear Themes | None | Mild peril only, see IARC "Fear" |
| Mature Themes → Alcohol, Tobacco, or Drug Use or References | None | — |
| Mature Themes → Dating and Relationships | No | — |
| Medical or Wellness → both items | None / No | — |
| Sexuality or Nudity → all items | None | — |
| Violence → Cartoon or Fantasy Violence | None | Only rocks are destroyed; no character is harmed. Cautious alternative: Infrequent (→ 9+) |
| Violence → Realistic Violence; Prolonged Graphic or Sadistic Realistic Violence | None | — |
| Violence → Guns or Other Weapons | None | Sci-fi satellite lasers and drones aimed at meteors, not objects shown causing bodily harm. Cautious alternative: Infrequent (→ 9+) |
| Chance-Based Activities → Gambling | No | — |
| Chance-Based Activities → Simulated Gambling | None | — |
| Chance-Based Activities → Contests | Infrequent | Game Center all-time and daily-challenge leaderboards, no prizes for rank. If you consider the daily challenge a core feature, Frequent is the stricter answer and raises the rating to 13+ |
| Chance-Based Activities → Loot Boxes | No | — |

Expected result with these answers: **4+**. Do not put the app in the Kids category. If the result is 4+, set the
iOS AdMob app's maximum ad content rating to G (see item 4 above); with 9+ use PG.

## 8. App Store: Export compliance

`MobileBuildSetup.OnPostprocessIos` writes `ITSAppUsesNonExemptEncryption = false` into Info.plist (present in the
last build), so App Store Connect should not ask the encryption questions for each build. If it does ask:

- The app's only encryption is HTTPS/TLS for network requests, made through the operating system's networking by
  Google Mobile Ads, Firebase, Game Center/StoreKit and Unity IAP. The game implements no encryption of its own and
  uses no proprietary algorithms.
- On "What type of encryption algorithms does your app implement?" choose **None of the algorithms mentioned above**
  (the exempt option). No documentation upload should be needed for this answer.
- The export determination is your responsibility; Apple's export compliance team (appstore.ec@apple.com) answers
  specific questions.

---

## Consistency notes

Places where `privacy-policy.html` and these forms differ, or where the code contradicts what either says:

1. **Analytics before consent (code vs. lawful-basis wording).** The policy correctly says analytics runs for all
   players and the consent form does not switch it off, and it names legitimate interests as the basis. In the
   EEA/UK, reading the advertising ID and app instance ID for analytics normally needs consent, so the code
   (item 1) rather than the text is what should change before an EEA/UK launch. After the fix, update the "Good to
   know" paragraph and section 6 in both languages.
2. **User IDs are declared in the forms but not named in the policy.** Both forms declare User ID / User IDs
   (conservative, from Play Games identity and Unity IAP). The policy mentions Play Games/Game Center sign-in and
   "random identifiers" but does not say "user ID". Acceptable, but if you keep the declaration, a reviewer may
   expect a matching sentence.
3. **Unity IAP report contents.** The policy lists product, price, currency, transaction ID, result, app version,
   install time, model, OS version, language settings, storage size and the iOS IDFV. The code also sends system
   boot time, a session ID and, if available, a Unity installation ID. The policy says "such as", so it is not
   wrong, but it is not complete.
4. **"Personalised only where you or the law allow it."** Outside the consent-form regions, Android ads are
   personalised by default unless the player deletes or resets the advertising ID in device settings; "you allow"
   here means "you have not opted out". On iOS without tracking permission the IDFA is unavailable. Consider
   rewording to "where the law requires consent we ask first; elsewhere you can opt out in your device settings" if
   you want it exact.
5. **Device language "stays on the device".** True for the game's own use, but Firebase, AdMob and Unity IAP each
   send the device language as part of device information; the policy lists language in those sections, so the two
   statements coexist.
6. **Play Games Services' own analytics and diagnostics** (per Google's disclosure page) are covered by the
   Diagnostics row in the Data safety form, but the policy's Play Games paragraph only describes scores,
   achievements and the saved game.
7. **Notification permission timing.** The policy is neutral ("If you allow notifications"), but the iOS build asks
   at first launch while the code comment says after the first run (item 5).
8. **Policy link in the game.** The policy is meant to be linked from the Settings screen, but no such link exists
   yet (item 2).
9. **Analytics retention.** The policy promises at most 14 months; this holds only while the Google Analytics
   property keeps its retention at 2 or 14 months (item 7).
10. **Age rating vs. audience.** The policy and Play target audience say 13+; the expected App Store rating is 4+.
    That is consistent (content rating is not target audience), but AdMob's maximum ad content rating must match the
    store rating (item 4), which the code does not set.
11. **Tracking prompt language.** The Turkish policy quotes the iOS tracking text in English because the build has
    no Turkish version of it (item 8).

## Sources

Third-party disclosure pages used for SDK behaviour (checked December 2026):

- Google Mobile Ads SDK, Play data disclosure: https://developers.google.com/admob/android/privacy/play-data-disclosure
- Google Mobile Ads SDK, App Store data disclosure: https://developers.google.com/admob/ios/privacy/data-disclosure
- Firebase, Play data disclosure (Crashlytics, Installations, Sessions): https://firebase.google.com/docs/android/play-data-disclosure
- Google Analytics data collection for Play Data safety: https://support.google.com/analytics/answer/11582702
- Google Analytics, App Store data disclosure (IDFA, in-app purchases): https://support.google.com/analytics/answer/10285841
- Firebase privacy and security (Crashlytics 90-day retention, EU-U.S. Data Privacy Framework): https://firebase.google.com/support/privacy
- Play Games Services data collection: https://developer.android.com/games/pgs/data-collection
- Unity IAP, Google Play data safety: https://docs.unity.com/en-us/iap/privacy-and-consent/google-play-data-safety
- Apple, App privacy details: https://developer.apple.com/app-store/app-privacy-details/
- Apple, Age ratings values and definitions: https://developer.apple.com/help/app-store-connect/reference/app-information/age-ratings-values-and-definitions
- Apple, Overview of export compliance: https://developer.apple.com/help/app-store-connect/manage-app-information/overview-of-export-compliance
