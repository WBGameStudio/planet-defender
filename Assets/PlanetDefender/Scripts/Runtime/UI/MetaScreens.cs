using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlanetDefender
{
    // Research lab: six permanent upgrades for Bank Gold, and the satellite colour schemes unlocked by achievements.
    public sealed class LabScreen : UIScreen
    {
        static readonly string[] Branches = { "hull", "magnet", "cannon", "reactor", "scanner", "salvage" };
        readonly TextMeshProUGUI bank;
        readonly RectTransform card;
        readonly List<(string id, TextMeshProUGUI level, TextMeshProUGUI effect, UIKit.ButtonParts buy, List<Image> pips)> rows = new List<(string, TextMeshProUGUI, TextMeshProUGUI, UIKit.ButtonParts, List<Image>)>();
        readonly List<(SkinConfig skin, UIKit.ButtonParts button, Image lockIcon)> skins = new List<(SkinConfig, UIKit.ButtonParts, Image)>();

        public LabScreen(Transform parent, GameManager game) : base(parent, "Lab", game, true, 0.96f)
        {
            card = Modal(column, 640);
            var title = UIKit.Text(card, "Title", Loc.T("lab"), 24, Palette.Text, TextAlignmentOptions.Left, true, 4);
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(24, -26), new Vector2(196, 36));   // left of the bank pill, shrinking for long words
            var pill = MenuScreen.Pill(card, out bank);
            pill.Place(new Vector2(1, 1), new Vector2(-14, -18), new Vector2(104, 34));
            for (int i = 0; i < Branches.Length; i++) rows.Add(Row(Branches[i], -62 - i * 70));

            var skinsTitle = UIKit.Text(card, "SkinsTitle", Loc.T("skins"), 13, Palette.TextDim, TextAlignmentOptions.Left, true, 2);
            skinsTitle.rectTransform.Place(new Vector2(0, 1), new Vector2(18, -490), new Vector2(314, 18));
            var strip = UIKit.Rect(card, "Skins");
            strip.Place(new Vector2(0.5f, 1), new Vector2(0, -512), new Vector2(318, 46));
            var configs = game.Config.skins;
            for (int i = 0; i < configs.Length; i++)
            {
                var skin = configs[i];
                var b = UIKit.Button(strip, "Skin" + i, null, ButtonStyle.Icon, Palette.Panel, new Vector2(46, 46), () => game.SelectSkin(skin.id));
                b.root.Place(new Vector2(0, 0.5f), new Vector2(i * 54.4f, 0), new Vector2(46, 46));
                var dot = UIKit.Image(b.face.transform, "Core", UIKit.Assets.softCircle, skin.Core);
                dot.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 30));
                var lockIcon = UIKit.Image(b.face.transform, "Lock", UIKit.Assets.lockIcon, Palette.TextDim);
                lockIcon.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18, 18));
                skins.Add((skin, b, lockIcon));
            }
            var back = UIKit.Button(card, "Back", Loc.T("back"), ButtonStyle.Ghost, Palette.TextDim, new Vector2(302, 50), () => Hide());
            back.root.Place(new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(302, 50));
            SkinService.Changed += () => { if (Visible) Refresh(); };
        }

        (string, TextMeshProUGUI, TextMeshProUGUI, UIKit.ButtonParts, List<Image>) Row(string id, float y)
        {
            var row = UIKit.Panel(card, "Row_" + id, Palette.Panel, Palette.Line).rectTransform;
            row.Place(new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(322, 62));
            var name = UIKit.Text(row, "Name", Loc.T("research_" + id), 14, Palette.Text, TextAlignmentOptions.Left, true, 1);
            name.rectTransform.Place(new Vector2(0, 1), new Vector2(12, -8), new Vector2(190, 20));
            name.enableAutoSizing = true; name.fontSizeMin = 10; name.fontSizeMax = 14; name.textWrappingMode = TextWrappingModes.NoWrap;
            var effect = UIKit.Text(row, "Effect", "", 11, Palette.TextDim, TextAlignmentOptions.Left, false);
            effect.rectTransform.Place(new Vector2(0, 1), new Vector2(12, -28), new Vector2(190, 16));
            effect.enableAutoSizing = true; effect.fontSizeMin = 8; effect.fontSizeMax = 11; effect.textWrappingMode = TextWrappingModes.NoWrap;
            var pips = new List<Image>();
            for (int i = 0; i < 5; i++)
            {
                var pip = UIKit.Image(row, "Pip" + i, UIKit.Assets.pill, Palette.Line, true);
                pip.rectTransform.Place(new Vector2(0, 0), new Vector2(12 + i * 22, 8), new Vector2(18, 6));
                pips.Add(pip);
            }
            var level = UIKit.Text(row, "Level", "", 11, Palette.Plasma, TextAlignmentOptions.Left, true);
            level.rectTransform.Place(new Vector2(0, 0), new Vector2(124, 3), new Vector2(70, 16));
            var buy = UIKit.Button(row, "Buy", "", ButtonStyle.Buy, Palette.Buy, new Vector2(104, 42), () => { if (game.BuyResearch(id)) Refresh(); }, 14);
            buy.root.Place(new Vector2(1, 0.5f), new Vector2(-10, 0), new Vector2(104, 42));
            return (id, level, effect, buy, pips);
        }

        void Refresh()
        {
            bank.text = UIKit.Num(EconomyService.BankGold);
            foreach (var r in rows)
            {
                int lv = ResearchService.Level(r.id);
                var cfg = game.Config.Research(r.id);
                int max = cfg != null ? cfg.MaxLevel : 5;
                for (int i = 0; i < r.pips.Count; i++) { r.pips[i].gameObject.SetActive(i < max); r.pips[i].color = i < lv ? Palette.Plasma : Palette.Line; }
                r.level.text = $"{lv}/{max}";
                float next = cfg != null ? cfg.Value(Mathf.Min(lv + 1, max)) : 0, now = ResearchService.Value(r.id);
                r.effect.text = Effect(r.id, lv >= max ? now : next, lv >= max);
                bool maxed = ResearchService.Maxed(r.id);
                r.buy.SetLabel(maxed ? Loc.T("max") : UIKit.Num(ResearchService.Price(r.id)));
                r.buy.SetCoin(!maxed);
                r.buy.SetInteractable(ResearchService.CanBuy(r.id));
            }
            foreach (var s in skins)
            {
                bool unlocked = SkinService.Unlocked(s.skin), current = SaveService.Data.skin == s.skin.id;
                s.lockIcon.gameObject.SetActive(!unlocked);
                s.button.face.color = current ? Palette.Line : Palette.Panel;
                s.button.root.localScale = Vector3.one * (current ? 1.08f : 1f);
                s.button.button.interactable = unlocked;
            }
        }

        static string Effect(string id, float value, bool maxed)
        {
            string text = id == "hull" ? Loc.F("research_hull_d", Mathf.RoundToInt(value))
                : id == "salvage" ? Loc.F("research_salvage_d", Mathf.RoundToInt(value))
                : Loc.F("research_" + id + "_d", Mathf.RoundToInt(value * 100));
            return maxed ? text : Loc.F("research_next", text);
        }

        protected override void OnShow() { Refresh(); In(card, 0f, 40, 0.92f); }
    }

    // Thirty achievements with progress; on phones a button opens Game Center / Play Games as well.
    public sealed class AchievementsScreen : UIScreen
    {
        readonly RectTransform card, content;
        readonly TextMeshProUGUI header;
        readonly List<(AchievementConfig a, TextMeshProUGUI title, TextMeshProUGUI progress, Image fill, Image check)> rows = new List<(AchievementConfig, TextMeshProUGUI, TextMeshProUGUI, Image, Image)>();

        public AchievementsScreen(Transform parent, GameManager game) : base(parent, "Achievements", game, true, 0.96f)
        {
            card = Modal(column, 640);
            var title = UIKit.Text(card, "Title", Loc.T("achievements"), 24, Palette.Text, TextAlignmentOptions.Center, true, 4);
            title.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(320, 34));
            header = UIKit.Text(card, "Header", "", 12, Palette.Gold, TextAlignmentOptions.Center, true, 1);
            header.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -54), new Vector2(320, 18));

            var viewport = UIKit.Rect(card, "Viewport");
            viewport.Place(new Vector2(0.5f, 1), new Vector2(0, -78), new Vector2(326, 432));
            viewport.gameObject.AddComponent<RectMask2D>();
            var hit = UIKit.Image(viewport, "Hit", null, new Color(0, 0, 0, 0)); hit.rectTransform.Stretch(); hit.raycastTarget = true;
            content = UIKit.Rect(viewport, "Content");
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
            var list = game.Config.achievements;
            content.sizeDelta = new Vector2(0, list.Length * 48);
            content.anchoredPosition = Vector2.zero;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = content; scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 30;
            for (int i = 0; i < list.Length; i++) rows.Add(Row(list[i], i));

            bool platform = SocialService.Supported;
            if (platform)
            {
                var store = UIKit.Button(card, "Platform", Loc.T(Application.platform == RuntimePlatform.IPhonePlayer ? "game_center" : "play_games"), ButtonStyle.Outline, Palette.Plasma, new Vector2(302, 44), SocialService.ShowAchievements, 13);
                store.root.Place(new Vector2(0.5f, 0), new Vector2(0, 68), new Vector2(302, 44));
            }
            var back = UIKit.Button(card, "Back", Loc.T("back"), ButtonStyle.Ghost, Palette.TextDim, new Vector2(302, 50), () => Hide());
            back.root.Place(new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(302, 50));
        }

        (AchievementConfig, TextMeshProUGUI, TextMeshProUGUI, Image, Image) Row(AchievementConfig a, int index)
        {
            var row = UIKit.Rect(content, "Row" + index);
            row.anchorMin = new Vector2(0, 1); row.anchorMax = new Vector2(1, 1); row.pivot = new Vector2(0.5f, 1);
            row.sizeDelta = new Vector2(0, 44); row.anchoredPosition = new Vector2(0, -index * 48);
            var check = UIKit.Image(row, "Check", UIKit.Assets.trophy, Palette.Gold);
            check.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(4, 2), new Vector2(26, 26));
            var title = UIKit.Text(row, "Title", "", 13, Palette.Text, TextAlignmentOptions.Left, false);
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(38, -4), new Vector2(210, 18));
            title.enableAutoSizing = true; title.fontSizeMin = 9; title.fontSizeMax = 13; title.textWrappingMode = TextWrappingModes.NoWrap;
            var progress = UIKit.Text(row, "Progress", "", 11, Palette.Gold, TextAlignmentOptions.Right, true);
            progress.rectTransform.Place(new Vector2(1, 1), new Vector2(-4, -4), new Vector2(80, 18));
            progress.enableAutoSizing = true; progress.fontSizeMin = 8; progress.fontSizeMax = 11; progress.textWrappingMode = TextWrappingModes.NoWrap;
            var track = UIKit.Image(row, "Track", UIKit.Assets.pill, Palette.Line, true);
            track.rectTransform.Place(new Vector2(0, 0), new Vector2(38, 6), new Vector2(280, 6));
            var fill = UIKit.Image(track.transform, "Fill", UIKit.Assets.pill, Palette.Plasma, true);
            fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = new Vector2(0, 1); fill.rectTransform.pivot = new Vector2(0, 0.5f);
            fill.rectTransform.offsetMin = Vector2.zero; fill.rectTransform.offsetMax = Vector2.zero;
            return (a, title, progress, fill, check);
        }

        protected override void OnShow()
        {
            header.text = Loc.F("achievements_count", AchievementService.Count, game.Config.achievements.Length);
            foreach (var r in rows)
            {
                bool done = AchievementService.Has(r.a.id);
                int value = Mathf.Min(AchievementService.StatValue(r.a.stat), r.a.target);
                r.title.text = GameManager.AchievementTitle(r.a);
                r.title.color = done ? Palette.Text : Palette.TextDim;
                r.progress.text = done ? "+" + UIKit.Num(r.a.reward) : r.a.stat == "survive" ? $"{UIKit.Clock(value)}/{UIKit.Clock(r.a.target)}"
                    : r.a.stat == "evac" ? $"{UIKit.People(value)}/{UIKit.People(r.a.target)}" : $"{UIKit.Num(value)}/{UIKit.Num(r.a.target)}";
                r.progress.color = done ? Palette.Gold : Palette.TextDim;
                r.check.color = done ? Palette.Gold : Palette.Line;
                float f = done ? 1f : value / (float)Mathf.Max(1, r.a.target);
                r.fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(f), 1);
                r.fill.color = done ? Palette.Gold : Palette.Plasma;
                r.fill.enabled = f > 0.01f;
            }
            content.anchoredPosition = Vector2.zero;
            In(card, 0f, 40, 0.92f);
        }
    }

    // A gift to collect: offline gold, the comeback reward. Optional rewarded ad doubles it.
    public sealed class RewardScreen : UIScreen
    {
        readonly RectTransform card;
        readonly TextMeshProUGUI title, amount, body;
        readonly UIKit.ButtonParts claim, claimSolid, watch;
        Action<bool> onClaim;
        bool busy;

        public RewardScreen(Transform parent, GameManager game) : base(parent, "Reward", game, true, 0.94f)
        {
            card = Modal(column, 330);
            title = UIKit.Text(card, "Title", "", 24, Palette.Text, TextAlignmentOptions.Center, true, 3);
            title.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(320, 34));
            amount = UIKit.Text(card, "Amount", "", 46, Palette.Gold, TextAlignmentOptions.Center, true);
            amount.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -62), new Vector2(320, 56));
            body = UIKit.Text(card, "Body", "", 13, Palette.TextDim, TextAlignmentOptions.Center, false);
            body.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -124), new Vector2(300, 44));
            watch = UIKit.Button(card, "Watch", Loc.T("reward_double"), ButtonStyle.Buy, Palette.Buy, new Vector2(302, 56), Watch, 16);
            watch.root.Place(new Vector2(0.5f, 0), new Vector2(0, 82), new Vector2(302, 56));
            claim = UIKit.Button(card, "Claim", Loc.T("daily_claim"), ButtonStyle.Outline, Palette.Plasma, new Vector2(302, 50), () => Close(false));
            claim.root.Place(new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(302, 50));
            claimSolid = UIKit.Button(card, "ClaimSolid", Loc.T("daily_claim"), ButtonStyle.Primary, Palette.Plasma, new Vector2(302, 58), () => Close(false), 18);
            claimSolid.root.Place(new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(302, 58));
        }

        public void Open(string heading, int gold, string text, bool canDouble, Action<bool> claimed)
        {
            onClaim = claimed;
            busy = false;
            Show();
            title.text = heading;
            amount.text = "+" + UIKit.Num(gold);
            body.text = text;
            watch.root.gameObject.SetActive(canDouble);
            claim.root.gameObject.SetActive(canDouble);
            claimSolid.root.gameObject.SetActive(!canDouble);
            card.sizeDelta = new Vector2(350, canDouble ? 330 : 270);
            watch.SetLabel(Loc.T("reward_double"));
            watch.SetInteractable(true);
            In(card, 0f, 40, 0.9f);
        }

        void Watch()
        {
            if (busy) return;
            busy = true;
            watch.SetInteractable(false);
            watch.SetLabel(Loc.T("ad_loading"));
            game.WatchRewardDouble(granted =>
            {
                busy = false;
                if (granted) { Close(true); return; }
                watch.SetInteractable(true);
                watch.SetLabel(Loc.T("ad_retry"));
                AudioService.Instance?.Play(Sfx.Denied);
            });
        }

        void Close(bool doubled)
        {
            if (busy) return;
            AudioService.Instance?.Play(Sfx.Unlock);
            game.Juice.BloomPulse(0.8f, 0.5f);
            Hide();
            var callback = onClaim;
            onClaim = null;
            callback?.Invoke(doubled);
        }
    }

    // Short non-blocking notes over any screen (achievements earned outside a run).
    public sealed class ToastOverlay
    {
        readonly RectTransform box;
        readonly CanvasGroup group;
        readonly TextMeshProUGUI title, body;
        readonly Queue<(string, string)> queue = new Queue<(string, string)>();
        bool busy;

        public ToastOverlay(RectTransform parent)
        {
            box = UIKit.Panel(parent, "Toast", Palette.Panel.WithAlpha(0.95f), Palette.Gold).rectTransform;
            box.Place(new Vector2(0.5f, 0), new Vector2(0, -90), new Vector2(330, 62));
            group = box.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false; group.interactable = false;
            title = UIKit.Text(box, "Title", "", 13, Palette.Gold, TextAlignmentOptions.Center, true, 2);
            title.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(310, 20));
            body = UIKit.Text(box, "Body", "", 13, Palette.Text, TextAlignmentOptions.Center, false);
            body.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(310, 22));
            body.enableAutoSizing = true; body.fontSizeMin = 9; body.fontSizeMax = 13; body.textWrappingMode = TextWrappingModes.NoWrap;
            box.gameObject.SetActive(false);
        }

        public void Show(string heading, string text)
        {
            queue.Enqueue((heading, text));
            if (!busy) Next();
        }

        void Next()
        {
            if (queue.Count == 0) { busy = false; box.gameObject.SetActive(false); return; }
            busy = true;
            var (h, t) = queue.Dequeue();
            title.text = h; body.text = t;
            box.gameObject.SetActive(true);
            box.SetAsLastSibling();
            box.anchoredPosition = new Vector2(0, -90);
            group.alpha = 0;
            AudioService.Instance?.Play(Sfx.Unlock, 0.6f);
            DOTween.Sequence().SetUpdate(true).SetTarget(group)
                .Append(group.DOFade(1f, 0.15f))
                .Join(box.DOAnchorPosY(110f, 0.45f).SetEase(Ease.OutBack, 1.4f))
                .AppendInterval(1.8f)
                .Append(box.DOAnchorPosY(-90f, 0.3f).SetEase(Ease.InCubic))
                .Join(group.DOFade(0f, 0.3f))
                .OnComplete(Next);
        }
    }
}
