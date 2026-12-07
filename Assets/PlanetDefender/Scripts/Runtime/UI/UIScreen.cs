using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlanetDefender
{
    // A full-screen layer with fade in/out. Screens are plain objects owned by UIController; all motion is unscaled.
    public abstract class UIScreen
    {
        public readonly RectTransform root;
        protected readonly CanvasGroup group;
        protected readonly GameManager game;
        protected readonly RectTransform column;
        public bool Visible { get; private set; }
        public string DebugState => $"visible={Visible} active={root.gameObject.activeSelf} alpha={group.alpha:0.00} tweening={DOTween.IsTweening(group)} shows={shows} hides={hides}";
        int shows, hides;

        protected UIScreen(Transform parent, string name, GameManager game, bool dim = false, float dimAlpha = 0.9f)
        {
            this.game = game;
            root = UIKit.Rect(parent, name).Stretch();
            group = root.gameObject.AddComponent<CanvasGroup>();
            if (dim)
            {
                var shade = UIKit.Image(root, "Dim", null, new Color(0.016f, 0.024f, 0.063f, dimAlpha));
                shade.rectTransform.Stretch();
                shade.raycastTarget = true;
            }
            column = UIKit.Rect(root, "Column");
            column.anchorMin = new Vector2(0.5f, 0); column.anchorMax = new Vector2(0.5f, 1); column.pivot = new Vector2(0.5f, 0.5f);
            column.sizeDelta = new Vector2(390, 0);
            root.gameObject.SetActive(false);
        }

        public void Show()
        {
            root.gameObject.SetActive(true);
            root.SetAsLastSibling();
            Visible = true;
            shows++;
            group.DOKill();
            group.alpha = 0;
            group.interactable = true; group.blocksRaycasts = true;
            group.DOFade(1, 0.22f).SetUpdate(true);
            OnShow();
        }

        public void Hide(bool instant = false)
        {
            if (!Visible && !root.gameObject.activeSelf) return;
            bool wasVisible = Visible;
            Visible = false;
            hides++;
            group.DOKill();
            group.interactable = false; group.blocksRaycasts = false;
            if (wasVisible) OnHide();
            if (instant) { group.alpha = 0; root.gameObject.SetActive(false); return; }
            group.DOFade(0, 0.16f).SetUpdate(true).OnComplete(() => root.gameObject.SetActive(false));
        }

        protected virtual void OnShow() { }
        protected virtual void OnHide() { }
        public virtual void Tick() { }

        // Centred solid card for modal screens, so nothing underneath ever reads through the controls.
        protected static RectTransform Modal(RectTransform parent, float height)
        {
            var card = UIKit.Panel(parent, "Card", Palette.Deep, Palette.Line).rectTransform;
            card.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(350, height));
            return card;
        }

        // Entrance used across screens: rise + overshoot, staggered by delay.
        // The sequence is keyed on the element's CanvasGroup, so button juice, idle loops or OnDisable kills on the
        // transform can never cut it short, and the target is the element's remembered home position, never the
        // position it happens to have now (an interrupted entrance used to become the next one's target: the menu drifted).
        protected static void In(RectTransform rt, float delay, float rise = 40f, float fromScale = 0.92f)
        {
            if (rt == null) return;
            if (!rt.TryGetComponent<CanvasGroup>(out var cg)) cg = rt.gameObject.AddComponent<CanvasGroup>();
            DOTween.Kill(cg, true);
            if (!rt.TryGetComponent<EntranceHome>(out var home)) { home = rt.gameObject.AddComponent<EntranceHome>(); home.position = rt.anchoredPosition; }
            var target = home.position;
            rt.anchoredPosition = target - new Vector2(0, rise);
            rt.localScale = Vector3.one * fromScale;
            cg.alpha = 0;
            DOTween.Sequence().SetUpdate(true).SetTarget(cg).SetDelay(delay)
                .Append(rt.DOAnchorPos(target, 0.42f).SetEase(Ease.OutBack, 1.4f))
                .Join(rt.DOScale(1f, 0.42f).SetEase(Ease.OutBack, 1.6f))
                .Join(cg.DOFade(1f, 0.2f));
        }
    }

    public sealed class LoadingScreen : UIScreen
    {
        readonly TextMeshProUGUI dots;
        public LoadingScreen(Transform parent, GameManager game) : base(parent, "Loading", game)
        {
            var bg = UIKit.Image(root, "Bg", null, Palette.Void); bg.rectTransform.Stretch(); bg.transform.SetAsFirstSibling();
            var a = UIKit.Text(column, "TitleA", "PLANET", 40, Palette.Text, TextAlignmentOptions.Center, true, 6);
            a.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(390, 50));
            var b = UIKit.Text(column, "TitleB", "DEFENDER", 40, Palette.Plasma, TextAlignmentOptions.Center, true, 6);
            b.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -6), new Vector2(390, 50));
            dots = UIKit.Text(column, "Status", Loc.T("loading"), 13, Palette.TextDim, TextAlignmentOptions.Center, true, 4);
            dots.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -70), new Vector2(390, 24));
            dots.Fade(0.35f, 0.6f).SetLoops(-1, LoopType.Yoyo).SetUpdate(true);
        }
    }

    public sealed class CountdownOverlay : UIScreen
    {
        readonly TextMeshProUGUI number;
        public CountdownOverlay(Transform parent, GameManager game) : base(parent, "Countdown", game)
        {
            number = UIKit.Text(column, "Number", "3", 120, Palette.Plasma, TextAlignmentOptions.Center, true, 0);
            number.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 80), new Vector2(390, 160));
            group.blocksRaycasts = false;
        }

        public Sequence Run(System.Action done)
        {
            Show();
            group.blocksRaycasts = false;
            var seq = DOTween.Sequence().SetUpdate(true);
            for (int i = 3; i >= 0; i--)
            {
                int n = i;
                seq.AppendCallback(() =>
                {
                    number.text = n > 0 ? n.ToString() : Loc.T("countdown_go");
                    number.color = n > 0 ? Palette.Plasma : Palette.Buy;
                    number.fontSize = n > 0 ? 120 : 72;
                    number.rectTransform.localScale = Vector3.one * 1.8f;
                    number.alpha = 0;
                    AudioService.Instance?.Play(n > 0 ? Sfx.Countdown : Sfx.Revive, 0.8f, n > 0 ? 1f : 1.2f);
                });
                seq.Append(number.rectTransform.DOScale(1f, 0.35f).SetEase(Ease.OutBack));
                seq.Join(number.Fade(1f, 0.15f));
                seq.AppendInterval(n > 0 ? 0.35f : 0.2f);
                seq.Append(number.Fade(0f, 0.12f));
            }
            seq.OnComplete(() => { Hide(true); done?.Invoke(); });
            return seq;
        }
    }

    // Music / sound / vibration / language. Shown from the main menu and from the pause screen.
    // UI/UX pass: on/off settings are rows with a switch on the right, not buttons whose label says "ON".
    public sealed class SettingsScreen : UIScreen
    {
        sealed class SwitchRow { public UIKit.ButtonParts button; public RectTransform knob; public Image track; public bool shown, on; }

        readonly SwitchRow music, sound, haptics;
        readonly UIKit.ButtonParts language, removeAds, restore, privacy, signIn;
        readonly TextMeshProUGUI languageValue;
        readonly Image languageFlag;
        readonly RectTransform card;
        System.Action onClose;

        public SettingsScreen(Transform parent, GameManager game) : base(parent, "Settings", game, true, 0.94f)
        {
            bool vibration = HapticsService.Supported, store = StoreService.ShowRows && (Application.platform != RuntimePlatform.IPhonePlayer || game.Config.mobile.iosPurchases), social = SocialService.Supported;
            int extra = (store ? 2 : 0) + (social ? 1 : 0) + (MobileAdsService.PrivacyOptionsRequired ? 1 : 0);
            card = Modal(column, (vibration ? 444 : 376) + extra * 62 + 34);
            var title = UIKit.Text(card, "Title", Loc.T("settings"), 24, Palette.Text, TextAlignmentOptions.Center, true, 4);
            title.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -26), new Vector2(320, 36));
            music = Row("Music", -86, UIKit.Assets.musicIcon, Loc.T("music"), () => { var a = AudioService.Instance; a.MusicMuted = !a.MusicMuted; Refresh(); });
            sound = Row("Sound", -154, UIKit.Assets.soundIcon, Loc.T("sfx"), () => { var a = AudioService.Instance; a.SfxMuted = !a.SfxMuted; Refresh(); });
            if (vibration) haptics = Row("Haptics", -222, UIKit.Assets.vibrateIcon, Loc.T("vibration"), () => { HapticsService.Enabled = !HapticsService.Enabled; HapticsService.Play(Haptic.Medium); Refresh(); });

            language = UIKit.CardButton(card, "Language", new Vector2(302, 56), Palette.Panel, Palette.Line, game.OpenLanguage);
            language.root.Place(new Vector2(0.5f, 1), new Vector2(0, vibration ? -290 : -222), new Vector2(302, 56));
            languageFlag = UIKit.Image(language.face.transform, "Flag", UIKit.Assets.flags[0], Color.white);
            languageFlag.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(30, 20));
            var languageLabel = UIKit.Text(language.face.transform, "Label", Loc.T("language"), 14, Palette.Text, TextAlignmentOptions.Left, true, 2);
            languageLabel.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(56, 0), new Vector2(130, 24));
            languageLabel.textWrappingMode = TextWrappingModes.NoWrap;
            languageValue = UIKit.Text(language.face.transform, "Value", "", 13, Palette.Plasma, TextAlignmentOptions.Right, true, 1);
            languageValue.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(-40, 0), new Vector2(120, 24));
            var chevron = UIKit.Image(language.face.transform, "Chevron", UIKit.Assets.arrowRight, Palette.TextDim);
            chevron.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(18, 18));

            float y = vibration ? -358 : -290;
            if (store)
            {
                removeAds = SmallRow("RemoveAds", ref y, StoreService.BuyRemoveAds, Palette.Buy);
                restore = SmallRow("Restore", ref y, () => { restore.SetLabel(Loc.T("restoring")); StoreService.Restore(ok => restore.SetLabel(Loc.T(ok ? "restored" : "restore_failed"))); }, Palette.TextDim);
            }
            if (social) signIn = SmallRow("SignIn", ref y, SocialService.SignInManually, Palette.Plasma);
            if (MobileAdsService.PrivacyOptionsRequired) privacy = SmallRow("Privacy", ref y, MobileAdsService.ShowPrivacyOptions, Palette.TextDim);
            var back = UIKit.Button(card, "Back", Loc.T("back"), ButtonStyle.Ghost, Palette.TextDim, new Vector2(302, 52), () => { Hide(); onClose?.Invoke(); });
            back.root.Place(new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(302, 52));
            // Footer links: the privacy policy page (stores require it inside the app) and the third-party credits.
            // The site serves Turkish at /privacy and English at /en/privacy; Turkish players get their own page.
            string policy = game.Config.mobile.privacyUrl;
            if (Loc.Language == "tr" && !string.IsNullOrEmpty(policy)) policy = policy.Replace("/en/privacy", "/privacy");
            bool hasPolicy = !string.IsNullOrEmpty(policy);
            var credits = UIKit.Button(card, "Credits", Loc.T("credits"), ButtonStyle.Ghost, Palette.TextDim, new Vector2(146, 30), () => game.UI.Credits.Show(), 11);
            credits.root.Place(new Vector2(0.5f, 0), new Vector2(hasPolicy ? 76 : 0, 84), new Vector2(146, 30));
            if (hasPolicy)
            {
                var link = UIKit.Button(card, "PrivacyPolicy", Loc.T("privacy_policy"), ButtonStyle.Ghost, Palette.TextDim, new Vector2(146, 30), () => Application.OpenURL(policy), 11);
                link.root.Place(new Vector2(0.5f, 0), new Vector2(-76, 84), new Vector2(146, 30));
                link.label.enableAutoSizing = true; link.label.fontSizeMin = 8; link.label.fontSizeMax = 11;
            }
            var version = UIKit.Text(card, "Version", Loc.F("version", Application.version), 10, Palette.TextDim.WithAlpha(0.7f), TextAlignmentOptions.Center, false, 1);
            version.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 6), new Vector2(300, 16));
        }

        SwitchRow Row(string name, float y, Sprite icon, string text, UnityEngine.Events.UnityAction toggle)
        {
            var row = new SwitchRow();
            row.button = UIKit.CardButton(card, name, new Vector2(302, 56), Palette.Panel, Palette.Line, toggle);
            row.button.root.Place(new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(302, 56));
            var face = row.button.face.transform;
            var img = UIKit.Image(face, "Icon", icon, Palette.Plasma);
            img.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(17, 0), new Vector2(24, 24));
            var label = UIKit.Text(face, "Label", text, 14, Palette.Text, TextAlignmentOptions.Left, true, 2);
            label.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(56, 0), new Vector2(160, 24));
            label.textWrappingMode = TextWrappingModes.NoWrap; label.enableAutoSizing = true; label.fontSizeMin = 10; label.fontSizeMax = 14;
            row.track = UIKit.Image(face, "Track", UIKit.Assets.pill, Palette.Line, true);
            row.track.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(54, 30));
            var knob = UIKit.Image(row.track.transform, "Knob", UIKit.Assets.dot, Color.white);
            row.knob = knob.rectTransform;
            row.knob.Place(new Vector2(0, 0.5f), new Vector2(4, 0), new Vector2(22, 22));
            return row;
        }

        static void SetSwitch(SwitchRow row, bool on)
        {
            if (row == null) return;
            bool animate = row.shown && row.on != on;
            row.on = on; row.shown = true;
            float x = on ? 54 - 22 - 4 : 4;
            Color track = on ? Palette.Buy : Palette.Line;
            row.knob.DOKill(); row.track.DOKill();
            if (animate)
            {
                row.knob.DOAnchorPosX(x, 0.18f).SetEase(Ease.OutBack, 1.6f).SetUpdate(true);
                row.track.DOColor(track, 0.18f).SetUpdate(true);
            }
            else { row.knob.anchoredPosition = new Vector2(x, 0); row.track.color = track; }
        }

        UIKit.ButtonParts SmallRow(string name, ref float y, UnityEngine.Events.UnityAction action, Color color)
        {
            var b = UIKit.Button(card, name, "", ButtonStyle.Outline, color, new Vector2(302, 50), action, 13);
            b.root.Place(new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(302, 50));
            y -= 62;
            return b;
        }

        public void Open(System.Action closed) { onClose = closed; StoreService.Retry(); Show(); }

        // Store state changes (price loaded, purchase finished) arrive while the card is open.
        public void RefreshRows()
        {
            if (removeAds != null)
            {
                bool owned = SaveService.Data.adsRemoved;
                removeAds.SetLabel(owned ? Loc.T("ads_removed") : StoreService.Busy ? Loc.T("ad_loading") : $"{Loc.T("remove_ads")}   {StoreService.Price}");
                removeAds.SetInteractable(!owned && StoreService.Ready && !StoreService.Busy);
            }
            if (restore != null && string.IsNullOrEmpty(restore.label.text)) restore.SetLabel(Loc.T("restore"));
            if (signIn != null) { signIn.SetLabel(SocialService.SignedIn ? Loc.T("signed_in") : Loc.T(Application.platform == RuntimePlatform.IPhonePlayer ? "sign_in_gc" : "sign_in_gpg")); signIn.SetInteractable(!SocialService.SignedIn); }
            if (privacy != null) privacy.SetLabel(Loc.T("privacy"));
        }
        protected override void OnShow()
        {
            foreach (var row in new[] { music, sound, haptics }) if (row != null) row.shown = false;
            Refresh();
            In(card, 0f, 40, 0.9f);
        }

        void Refresh()
        {
            var a = AudioService.Instance;
            SetSwitch(music, !a.MusicMuted);
            SetSwitch(sound, !a.SfxMuted);
            SetSwitch(haptics, HapticsService.Enabled);
            languageValue.text = Loc.NativeNames[Mathf.Max(0, Loc.LanguageIndex)].ToUpperInvariant();
            languageFlag.sprite = UIKit.Assets.flags[Mathf.Max(0, Loc.LanguageIndex)];
            if (restore != null) restore.SetLabel(Loc.T("restore"));
            RefreshRows();
        }
    }

    // Settings → Credits: the licences that ask for attribution (planet maps, CC BY 4.0) and the rest, for transparency.
    public sealed class CreditsScreen : UIScreen
    {
        readonly RectTransform card;

        public CreditsScreen(Transform parent, GameManager game) : base(parent, "Credits", game, true, 0.94f)
        {
            card = Modal(column, 520);
            var title = UIKit.Text(card, "Title", Loc.T("credits"), 24, Palette.Text, TextAlignmentOptions.Center, true, 4);
            title.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -26), new Vector2(320, 36));
            float y = -78;
            Section(Loc.T("credits_planets"), "Solar System Scope (solarsystemscope.com)\nCC BY 4.0, based on NASA imagery", ref y);
            Section(Loc.T("credits_sound"), "Kenney (kenney.nl), CC0\nSRG774 \u2014 Dark Sci-Fi Audio Pack (OpenGameArt), CC0", ref y);
            Section(Loc.T("credits_fonts"), "Exo 2 \u2014 Natanael Gama, SIL OFL 1.1\nLiberation Sans \u2014 Red Hat, SIL OFL 1.1", ref y);
            Section(Loc.T("credits_code"), "DOTween \u2014 Demigiant\nUnity, Google Mobile Ads, Firebase", ref y);
            var back = UIKit.Button(card, "Back", Loc.T("back"), ButtonStyle.Ghost, Palette.TextDim, new Vector2(302, 52), () => Hide());
            back.root.Place(new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(302, 52));
        }

        void Section(string heading, string body, ref float y)
        {
            var h = UIKit.Text(card, "Heading", UIKit.Caps(heading), 12, Palette.Plasma, TextAlignmentOptions.Center, true, 2);
            h.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(320, 20));
            var b = UIKit.Text(card, "Body", body, 12, Palette.Text, TextAlignmentOptions.Center, false, 0);
            b.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, y - 22), new Vector2(320, 40));
            b.enableAutoSizing = true; b.fontSizeMin = 9; b.fontSizeMax = 12;
            y -= 88;
        }

        protected override void OnShow() => In(card, 0f, 40, 0.9f);
    }

    // Language picker (flag button on the main menu, or Settings → Language). English is the default.
    public sealed class LanguageScreen : UIScreen
    {
        readonly RectTransform card;

        public LanguageScreen(Transform parent, GameManager game) : base(parent, "Language", game, true, 0.94f)
        {
            card = Modal(column, 30 + 52 + Loc.Languages.Length * 68 + 90);
            var title = UIKit.Text(card, "Title", Loc.T("language"), 24, Palette.Text, TextAlignmentOptions.Center, true, 4);
            title.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -26), new Vector2(320, 36));
            for (int i = 0; i < Loc.Languages.Length; i++)
            {
                string code = Loc.Languages[i];
                bool current = code == Loc.Language;
                var b = UIKit.Button(card, code, Loc.NativeNames[i].ToUpperInvariant(), current ? ButtonStyle.Primary : ButtonStyle.Outline,
                    Palette.Plasma, new Vector2(302, 58), () => Pick(code), 17);
                b.root.Place(new Vector2(0.5f, 1), new Vector2(0, -82 - i * 68), new Vector2(302, 58));
                b.label.rectTransform.Stretch(76, 16, 0, 0);
                b.label.alignment = TextAlignmentOptions.Left;
                var flag = UIKit.Image(b.face.transform, "Flag", UIKit.Assets.flags[i], Color.white);
                flag.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(45, 30));
            }
            var back = UIKit.Button(card, "Back", Loc.T("back"), ButtonStyle.Ghost, Palette.TextDim, new Vector2(302, 52), () => Hide());
            back.root.Place(new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(302, 52));
        }

        protected override void OnShow() => In(card, 0f, 40, 0.9f);

        void Pick(string code)
        {
            Hide(true);
            if (code == Loc.Language) return;
            SaveService.Data.settings.language = code;
            SaveService.Save();
            Loc.SetLanguage(code);   // UIController rebuilds every screen in the new language
        }
    }
}
