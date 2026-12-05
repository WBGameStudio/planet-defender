using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlanetDefender
{
    // The opening screen on mobile: the planet's horizon below (GameManager.EnterTitle), the logo assembling above it,
    // debris streaking past, and one instruction: tap. The whole screen is the button.
    public sealed class TitleScreen : UIScreen
    {
        const int StreakCount = 7;
        readonly TextMeshProUGUI a, b, tagline, tap, version;
        readonly RectTransform logo, line, tapBox, ring, streakLayer;
        readonly Image glow, ringImage;
        readonly Image[] streaks = new Image[StreakCount];
        float shownAt;
        bool leaving;

        public TitleScreen(Transform parent, GameManager game) : base(parent, "Title", game)
        {
            // Soft shade behind the logo so it reads over any nebula colour.
            var shade = UIKit.Image(root, "Shade", UIKit.Assets.softCircle, Palette.Void.WithAlpha(0.55f));
            shade.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, 120), new Vector2(900, 760));
            shade.transform.SetAsFirstSibling();

            streakLayer = UIKit.Rect(column, "Streaks").Stretch();
            for (int i = 0; i < StreakCount; i++)
            {
                streaks[i] = UIKit.Image(streakLayer, "Streak", UIKit.Assets.pill, Palette.PlasmaSoft.WithAlpha(0f), true);
                streaks[i].rectTransform.localRotation = Quaternion.Euler(0, 0, 35f);
                streaks[i].raycastTarget = false;
            }

            logo = UIKit.Rect(column, "Logo");
            logo.Place(new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(390, 200));
            glow = UIKit.Image(logo, "Glow", UIKit.Assets.softCircle, Palette.Plasma.WithAlpha(0f));
            glow.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, 60), new Vector2(460, 250));
            a = UIKit.Text(logo, "A", Loc.T("title_a"), 54, Palette.Text, TextAlignmentOptions.Center, true, 6);
            a.rectTransform.Place(new Vector2(0.5f, 1), Vector2.zero, new Vector2(390, 60));
            b = UIKit.Text(logo, "B", Loc.T("title_b"), 54, Palette.Plasma, TextAlignmentOptions.Center, true, 6);
            b.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -56), new Vector2(390, 60));
            foreach (var t in new[] { a, b }) { t.textWrappingMode = TextWrappingModes.NoWrap; t.overflowMode = TextOverflowModes.Overflow; }
            line = UIKit.Image(logo, "Line", UIKit.Assets.pill, Palette.Plasma.Hdr(1.3f), true).rectTransform;
            line.Place(new Vector2(0.5f, 1), new Vector2(0, -128), new Vector2(230, 2));
            tagline = UIKit.Text(logo, "Tagline", Loc.T("title_tagline"), 13, Palette.TextDim, TextAlignmentOptions.Top, false, 0.5f);
            tagline.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -142), new Vector2(340, 44));
            tagline.lineSpacing = 6;

            // Call to action, above the thumb: a breathing ring around the play mark, the words under it.
            tapBox = UIKit.Rect(column, "Tap");
            tapBox.Place(new Vector2(0.5f, 0), new Vector2(0, 130), new Vector2(390, 130));
            tapBox.gameObject.AddComponent<CanvasGroup>();
            var tapShade = UIKit.Image(tapBox, "Shade", UIKit.Assets.softCircle, Palette.Void.WithAlpha(0.6f));
            tapShade.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -6), new Vector2(460, 240));
            ringImage = UIKit.Image(tapBox, "Ring", UIKit.Assets.ring, Palette.Plasma.WithAlpha(0.8f));
            ring = ringImage.rectTransform;
            ring.Place(new Vector2(0.5f, 1), new Vector2(0, 0), new Vector2(72, 72));
            var core = UIKit.Image(tapBox, "Core", UIKit.Assets.softCircle, Palette.Plasma.WithAlpha(0.22f));
            core.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(56, 56));
            var play = UIKit.Image(tapBox, "Play", UIKit.Assets.playIcon, Palette.Text);
            play.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(2, -24), new Vector2(24, 24));
            tap = UIKit.Text(tapBox, "Label", Loc.T("tap_to_start"), 14, Palette.Text, TextAlignmentOptions.Center, true, 5);
            tap.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(380, 24));
            tap.enableAutoSizing = true; tap.fontSizeMin = 10; tap.fontSizeMax = 14; tap.textWrappingMode = TextWrappingModes.NoWrap;

            version = UIKit.Text(column, "Version", Loc.F("version", Application.version), 10, Palette.TextDim.WithAlpha(0.6f), TextAlignmentOptions.Center, false, 1);
            version.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 22), new Vector2(300, 16));

            var hit = UIKit.Image(root, "Hit", null, new Color(0, 0, 0, 0));
            hit.rectTransform.Stretch();
            hit.raycastTarget = true;
            var button = hit.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(OnTap);
        }

        void OnTap()
        {
            // A beat for the logo to land; an impatient second-launch tap still gets through quickly.
            if (leaving || Time.unscaledTime - shownAt < 0.5f) return;
            leaving = true;
            ring.DOKill();
            ring.DOScale(2.4f, 0.3f).SetEase(Ease.OutCubic).SetUpdate(true);
            ringImage.DOFade(0f, 0.3f).SetUpdate(true);
            game.LeaveTitle();
        }

        protected override void OnShow()
        {
            leaving = false;
            shownAt = Time.unscaledTime;
            Kill();
            // Logo: letters drift together out of wide spacing, the line draws itself, then the tagline.
            foreach (var t in new[] { a, b })
            {
                var text = t;
                bool second = text == b;
                text.alpha = 0f;
                text.characterSpacing = 46f;
                float delay = second ? 0.45f : 0.2f;
                text.Fade(1f, 0.7f).SetDelay(delay).SetUpdate(true).SetId(this);
                DOTween.To(() => text.characterSpacing, v => text.characterSpacing = v, 6f, 1.1f).SetDelay(delay).SetEase(Ease.OutCubic).SetUpdate(true).SetId(this);
            }
            glow.color = Palette.Plasma.WithAlpha(0f);
            glow.DOFade(0.16f, 1.4f).SetDelay(0.5f).SetUpdate(true).SetId(this)
                .OnComplete(() => glow.DOFade(0.09f, 2.2f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true).SetId(this));
            line.localScale = new Vector3(0f, 1f, 1f);
            line.DOScaleX(1f, 0.7f).SetDelay(1.15f).SetEase(Ease.OutCubic).SetUpdate(true).SetId(this);
            tagline.alpha = 0f;
            tagline.Fade(1f, 0.8f).SetDelay(1.5f).SetUpdate(true).SetId(this);

            var tapGroup = tapBox.GetComponent<CanvasGroup>();
            tapGroup.alpha = 0f;
            tapBox.anchoredPosition = new Vector2(0, 110);
            tapGroup.DOFade(1f, 0.6f).SetDelay(1.9f).SetUpdate(true).SetId(this);
            tapBox.DOAnchorPosY(130, 0.6f).SetDelay(1.9f).SetEase(Ease.OutCubic).SetUpdate(true).SetId(this);
            ring.localScale = Vector3.one;
            ringImage.color = Palette.Plasma.WithAlpha(0.8f);
            ring.DOScale(1.18f, 0.9f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true).SetId(this);
            tap.alpha = 1f;
            tap.Fade(0.45f, 0.9f).SetDelay(2.5f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true).SetId(this);
            version.alpha = 0f;
            version.Fade(0.6f, 0.8f).SetDelay(2.2f).SetUpdate(true).SetId(this);

            for (int i = 0; i < StreakCount; i++) Launch(i, 0.3f + i * 0.55f);
        }

        // One piece of debris crossing the sky, upper right to lower left; relaunches itself with new numbers.
        void Launch(int i, float delay)
        {
            var img = streaks[i];
            var rt = img.rectTransform;
            float length = Random.Range(70f, 170f), speed = Random.Range(420f, 760f), travel = Random.Range(380f, 620f);
            Vector2 dir = new Vector2(-Mathf.Cos(35f * Mathf.Deg2Rad), -Mathf.Sin(35f * Mathf.Deg2Rad));
            Vector2 from = new Vector2(Random.Range(-120f, 420f), Random.Range(-40f, -420f));
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(length, Random.Range(1.5f, 2.6f));
            rt.anchoredPosition = from;
            img.color = (Random.value < 0.3f ? Palette.Meteor : Palette.PlasmaSoft).WithAlpha(0f);
            float time = travel / speed, peak = Random.Range(0.25f, 0.6f);
            DOTween.Sequence().SetUpdate(true).SetId(this).SetDelay(delay)
                .Append(rt.DOAnchorPos(from + dir * travel, time).SetEase(Ease.Linear))
                .Join(img.DOFade(peak, time * 0.3f))
                .Insert(time * 0.55f, img.DOFade(0f, time * 0.45f))
                .OnComplete(() => { if (Visible) Launch(i, Random.Range(0.4f, 2.6f)); });
        }

        void Kill() => DOTween.Kill(this);

        protected override void OnHide() => Kill();
    }
}
