using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlanetDefender
{
    // Main menu (design board "Main menu"): the selected planet floats in the world behind the UI.
    // UI/UX pass: the next goal and the daily challenge are cards (icon, what, progress, reward); the three
    // destinations are icon tiles with a dot when something there is ready, instead of buttons that jump.
    public sealed class MenuScreen : UIScreen
    {
        readonly RectTransform bankPill, titleBox, info, labBadge, planetsBadge;
        readonly TextMeshProUGUI bank, planetName, best;
        readonly UIKit.ButtonParts play, continueRun, planets, ranking, settings, language, lab, trophies;
        readonly MenuCard goal, challenge;
        readonly RectTransform grid;

        // A tappable card: accent icon, a small caps label, one line of text, a reward chip and an optional bar.
        sealed class MenuCard
        {
            public UIKit.ButtonParts button;
            public TextMeshProUGUI label, text, reward;
            public Image fill;
            public RectTransform root => button.root;
        }

        static MenuCard Card(RectTransform parent, string name, Sprite icon, Color accent, UnityEngine.Events.UnityAction onClick, bool bar)
        {
            var c = new MenuCard();
            c.button = UIKit.CardButton(parent, name, new Vector2(342, 58), Palette.Panel.WithAlpha(0.88f), accent.WithAlpha(0.55f), onClick);
            var face = c.button.face.transform;
            var iconBg = UIKit.Image(face, "IconBg", UIKit.Assets.panel, accent.WithAlpha(0.16f), true);
            iconBg.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(40, 40));
            var img = UIKit.Image(iconBg.transform, "Icon", icon, accent);
            img.rectTransform.Stretch(9, 9, 9, 9);
            c.label = UIKit.Text(face, "Label", "", 10, accent, TextAlignmentOptions.Left, true, 1);
            c.label.rectTransform.Place(new Vector2(0, 1), new Vector2(60, -8), new Vector2(222, 14));
            c.label.textWrappingMode = TextWrappingModes.NoWrap; c.label.overflowMode = TextOverflowModes.Ellipsis;
            c.label.enableAutoSizing = true; c.label.fontSizeMin = 8; c.label.fontSizeMax = 10;
            c.text = UIKit.Text(face, "Text", "", 13, Palette.Text, TextAlignmentOptions.Left, false);
            c.text.rectTransform.Place(new Vector2(0, 1), new Vector2(60, -23), new Vector2(206, 18));
            c.text.textWrappingMode = TextWrappingModes.NoWrap; c.text.overflowMode = TextOverflowModes.Ellipsis;
            c.text.enableAutoSizing = true; c.text.fontSizeMin = 10; c.text.fontSizeMax = 13;
            c.reward = UIKit.Text(face, "Reward", "", 14, Palette.Gold, TextAlignmentOptions.Right, true);
            c.reward.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(70, 22));
            c.reward.textWrappingMode = TextWrappingModes.NoWrap;
            if (bar)
            {
                var track = UIKit.Image(face, "Track", UIKit.Assets.pill, Palette.Deep, true);
                track.rectTransform.Place(new Vector2(0, 0), new Vector2(60, 9), new Vector2(200, 5));
                c.fill = UIKit.Image(track.transform, "Fill", UIKit.Assets.pill, accent, true);
                c.fill.rectTransform.anchorMin = Vector2.zero; c.fill.rectTransform.anchorMax = new Vector2(0, 1); c.fill.rectTransform.pivot = new Vector2(0, 0.5f);
                c.fill.rectTransform.offsetMin = Vector2.zero; c.fill.rectTransform.offsetMax = Vector2.zero;
            }
            return c;
        }

        static UIKit.ButtonParts Tile(RectTransform parent, string name, string label, Sprite icon, Color accent, UnityEngine.Events.UnityAction onClick)
        {
            var t = UIKit.CardButton(parent, name, new Vector2(108, 60), Palette.Panel.WithAlpha(0.9f), Palette.Line, onClick);
            t.icon = UIKit.Image(t.face.transform, "Icon", icon, accent);
            t.icon.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 9), new Vector2(24, 24));
            t.label = UIKit.Text(t.face.transform, "Label", label, 11, Palette.Text, TextAlignmentOptions.Center, true, 2);
            t.label.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 7), new Vector2(100, 16));
            t.label.textWrappingMode = TextWrappingModes.NoWrap; t.label.enableAutoSizing = true; t.label.fontSizeMin = 8; t.label.fontSizeMax = 11;
            return t;
        }

        public MenuScreen(Transform parent, GameManager game) : base(parent, "Menu", game)
        {
            bankPill = Pill(column, out bank);
            bankPill.Place(new Vector2(0, 1), new Vector2(24, -28), new Vector2(130, 40));
            settings = UIKit.IconButton(column, "Settings", UIKit.Assets.gear, new Vector2(44, 44), game.OpenSettings, "Settings");
            settings.root.Place(new Vector2(1, 1), new Vector2(-24, -26), new Vector2(44, 44));
            // Flag button: shows the current language, opens the picker.
            language = UIKit.IconButton(column, "Language", UIKit.Assets.flags[Mathf.Max(0, Loc.LanguageIndex)], new Vector2(56, 44), game.OpenLanguage, "Language");
            language.root.Place(new Vector2(1, 1), new Vector2(-78, -26), new Vector2(56, 44));
            language.icon.color = Color.white;
            language.icon.rectTransform.sizeDelta = new Vector2(36, 24);
            trophies = UIKit.IconButton(column, "Achievements", UIKit.Assets.trophy, new Vector2(44, 44), game.OpenAchievements, "Achievements");
            trophies.root.Place(new Vector2(1, 1), new Vector2(-142, -26), new Vector2(44, 44));
            trophies.icon.color = Palette.Gold;

            titleBox = UIKit.Rect(column, "Title");
            titleBox.Place(new Vector2(0.5f, 1), new Vector2(0, -100), new Vector2(390, 96));
            var a = UIKit.Text(titleBox, "A", Loc.T("title_a"), 40, Palette.Text, TextAlignmentOptions.Center, true, 6);
            a.rectTransform.Place(new Vector2(0.5f, 1), Vector2.zero, new Vector2(390, 46));
            var b = UIKit.Text(titleBox, "B", Loc.T("title_b"), 40, Palette.Plasma, TextAlignmentOptions.Center, true, 6);
            b.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -44), new Vector2(390, 46));
            b.fontSizeMax = 40; b.enableAutoSizing = true; b.fontSizeMin = 24;
            a.enableAutoSizing = true; a.fontSizeMin = 24; a.fontSizeMax = 40;

            // The nearest goal, always in sight; tapping it opens the full list.
            goal = Card(column, "Goal", UIKit.Assets.targetIcon, Palette.Gold, game.OpenGoals, true);
            goal.root.Place(new Vector2(0.5f, 1), new Vector2(0, -206), new Vector2(342, 58));
            // Daily challenge: same seed and rule for everyone today.
            challenge = Card(column, "Challenge", UIKit.Assets.calendarIcon, Palette.Xp, game.PlayChallenge, false);
            challenge.root.Place(new Vector2(0.5f, 1), new Vector2(0, -272), new Vector2(342, 58));
            // Today's challenge ranking (Play Games / Game Center): a small button on the card's right edge.
            if (SocialService.Supported)
            {
                var board = UIKit.IconButton(challenge.button.face.transform, "Board", UIKit.Assets.rankIcon, new Vector2(34, 34), game.OpenChallengeLeaderboard, "Daily ranking");
                board.root.Place(new Vector2(1, 0.5f), new Vector2(-8, 0), new Vector2(34, 34));
                challenge.reward.rectTransform.anchoredPosition = new Vector2(-48, 0);
                challenge.text.rectTransform.sizeDelta = new Vector2(160, 18);
                challenge.label.rectTransform.sizeDelta = new Vector2(176, 14);
            }

            info = UIKit.Rect(column, "Info");
            info.Place(new Vector2(0.5f, 0), new Vector2(0, 200), new Vector2(342, 52));
            planetName = UIKit.Text(info, "Planet", "", 13, Palette.TextDim, TextAlignmentOptions.Center, true, 3);
            planetName.rectTransform.Place(new Vector2(0.5f, 1), Vector2.zero, new Vector2(342, 22));
            best = UIKit.Text(info, "Best", "", 14, Palette.TextDim, TextAlignmentOptions.Center, true, 1);
            best.rectTransform.Place(new Vector2(0.5f, 0), Vector2.zero, new Vector2(342, 24));

            play = UIKit.Button(column, "Play", Loc.T("play"), ButtonStyle.Primary, Palette.Plasma, new Vector2(342, 64), game.Play);
            play.root.Place(new Vector2(0.5f, 0), new Vector2(0, 112), new Vector2(342, 64));
            continueRun = UIKit.Button(column, "Continue", Loc.T("continue"), ButtonStyle.Buy, Palette.Buy, new Vector2(342, 48), game.ContinueRun);
            continueRun.root.Place(new Vector2(0.5f, 0), new Vector2(0, 264), new Vector2(342, 48));

            grid = UIKit.Rect(column, "Grid");
            grid.Place(new Vector2(0.5f, 0), new Vector2(0, 34), new Vector2(342, 60));
            planets = Tile(grid, "Planets", Loc.T("planets"), UIKit.Assets.planetIcon, Palette.Plasma, game.OpenShop);
            lab = Tile(grid, "Lab", Loc.T("lab"), UIKit.Assets.labIcon, Palette.Buy, game.OpenLab);
            ranking = Tile(grid, "Ranking", Loc.T("ranking"), UIKit.Assets.rankIcon, Palette.Xp, game.OpenLeaderboard);
            planetsBadge = UIKit.Badge(planets.root, new Vector2(4, 4), Palette.Buy);
            labBadge = UIKit.Badge(lab.root, new Vector2(4, 4), Palette.Buy);
        }

        public static RectTransform Pill(Transform parent, out TextMeshProUGUI value)
        {
            var pill = UIKit.Panel(parent, "Bank", Palette.Panel, Palette.Line);
            pill.sprite = UIKit.Assets.pill;
            pill.transform.GetChild(0).GetComponent<Image>().sprite = UIKit.Assets.pillOutline;
            var coin = UIKit.Image(pill.transform, "Coin", UIKit.Assets.coin, Palette.Gold);
            coin.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(18, 18));
            value = UIKit.Text(pill.transform, "Value", "0", 15, Palette.Gold, TextAlignmentOptions.Left, true, 0);
            value.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(40, 0), new Vector2(120, 24));
            return pill.rectTransform;
        }

        // Also called after the daily reward lands on the bank while the menu stays open.
        public void Refresh()
        {
            var data = SaveService.Data;
            bank.text = UIKit.Num(data.bankGold);
            var mission = MissionService.Closest();
            goal.root.gameObject.SetActive(mission != null);
            if (mission != null)
            {
                goal.label.text = $"{Loc.T("next_goal")}   <color={Palette.Tag(Palette.TextDim)}>{mission.Progress}</color>";
                goal.text.text = mission.Title;
                goal.reward.text = "+" + UIKit.Num(mission.reward);
                goal.fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(mission.Fraction), 1);
            }
            var rule = ChallengeService.Today;
            challenge.root.gameObject.SetActive(rule != null);
            if (rule != null)
            {
                challenge.label.text = $"{Loc.T("challenge_title")} · {UIKit.Caps(Loc.T("rule_" + rule.id + "_name"))}";
                challenge.text.text = Loc.T("rule_" + rule.id);
                challenge.reward.text = ChallengeService.RewardPending ? "+" + UIKit.Num(ChallengeService.Reward)
                    : ChallengeService.BestToday > 0 ? $"<size=11><color={Palette.Tag(Palette.TextDim)}>{Loc.F("challenge_best", UIKit.Num(ChallengeService.BestToday))}</color></size>" : "";
            }
            bool labReady = false;
            foreach (var r in game.Config.research) labReady |= ResearchService.CanBuy(r.id);
            labBadge.gameObject.SetActive(labReady);
            planetsBadge.gameObject.SetActive(EconomyService.NextPlanet(game.Config) is PlanetConfig next && EconomyService.CanBuy(next));
        }

        public void CelebrateBank(int amount)
        {
            bankPill.DOKill(true);
            bankPill.DOPunchScale(Vector3.one * 0.25f, 0.4f, 6, 0.6f).SetUpdate(true);
        }

        protected override void OnShow()
        {
            var data = SaveService.Data;
            var planet = game.Config.Planet(data.selectedPlanet);
            Refresh();
            planetName.text = $"{Loc.T("planet_" + planet.id)}  ·  {Loc.F("lives", planet.hp)}";
            best.text = $"{Loc.T("best")}  <color={Palette.Tag(Palette.Text)}>{UIKit.Num(data.bestScore)}</color>";
            bool canContinue = game.HasResumableRun;
            continueRun.root.gameObject.SetActive(canContinue);
            planets.root.Place(new Vector2(0, 0.5f), Vector2.zero, new Vector2(108, 60));
            lab.root.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(108, 60));
            ranking.root.Place(new Vector2(1, 0.5f), Vector2.zero, new Vector2(108, 60));

            In(titleBox, 0.05f, 30); In(bankPill, 0f, 10); In(settings.root, 0.02f, 10); In(language.root, 0.04f, 10); In(trophies.root, 0.06f, 10);
            In(goal.root, 0.08f, 20); In(challenge.root, 0.1f, 20); In(info, 0.12f); In(play.root, 0.16f); In(grid, 0.22f);
            if (canContinue) In(continueRun.root, 0.2f);
            // Idle float runs on the title's children so it never fights the entrance tween on the box itself.
            foreach (RectTransform child in titleBox)
            {
                child.DOKill();
                child.anchoredPosition = new Vector2(0, child.name == "A" ? 0 : -44);
                child.DOAnchorPosY(child.anchoredPosition.y + 6, 1.6f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo)
                    .SetUpdate(true).SetDelay(child.name == "A" ? 0.6f : 0.75f);
            }
            play.face.DOKill();
            play.juice.transform.DOScale(1.035f, 0.9f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetDelay(0.8f);
        }

        protected override void OnHide()
        {
            foreach (RectTransform child in titleBox) child.DOKill();
            play.juice.transform.DOKill(); play.juice.transform.localScale = Vector3.one;
        }
    }

    // Planet Shop (GDD §4): browse the eight planets in the world view, buy with Bank Gold or select.
    public sealed class ShopScreen : UIScreen
    {
        readonly TextMeshProUGUI bank, title, lives, passive, price, note;
        readonly UIKit.ButtonParts action, left, right, back;
        readonly RectTransform card, lockBadge, dots, progress;
        readonly Image progressFill, selectedCheck;
        readonly List<Image> dotImages = new List<Image>();
        int index;

        public ShopScreen(Transform parent, GameManager game) : base(parent, "Shop", game)
        {
            var bankPill = MenuScreen.Pill(column, out bank);
            bankPill.Place(new Vector2(0, 1), new Vector2(24, -28), new Vector2(130, 40));
            back = UIKit.IconButton(column, "Back", UIKit.Assets.arrowLeft, new Vector2(44, 44), game.BackToMenu, "Back");
            back.root.Place(new Vector2(1, 1), new Vector2(-24, -26), new Vector2(44, 44));
            var heading = UIKit.Text(column, "Heading", Loc.T("planets"), 22, Palette.Text, TextAlignmentOptions.Center, true, 5);
            heading.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -92), new Vector2(390, 32));

            left = UIKit.IconButton(column, "Prev", UIKit.Assets.arrowLeft, new Vector2(48, 48), () => Step(-1), "Previous planet");
            left.root.Place(new Vector2(0, 0.5f), new Vector2(16, 70), new Vector2(48, 48));
            right = UIKit.IconButton(column, "Next", UIKit.Assets.arrowRight, new Vector2(48, 48), () => Step(1), "Next planet");
            right.root.Place(new Vector2(1, 0.5f), new Vector2(-16, 70), new Vector2(48, 48));

            lockBadge = UIKit.Rect(column, "Lock");
            lockBadge.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 70), new Vector2(54, 54));
            var lockBg = UIKit.Image(lockBadge, "Bg", UIKit.Assets.softCircle, Palette.Void.WithAlpha(0.8f)); lockBg.rectTransform.Stretch(-10, -10, -10, -10);
            var lockIcon = UIKit.Image(lockBadge, "Icon", UIKit.Assets.lockIcon, Palette.Text); lockIcon.rectTransform.Stretch(10, 10, 10, 10);

            card = UIKit.Panel(column, "Card", Palette.Panel.WithAlpha(0.92f), Palette.Line).rectTransform;
            card.Place(new Vector2(0.5f, 0), new Vector2(0, 100), new Vector2(342, 226));
            title = UIKit.Text(card, "Name", "", 24, Palette.Text, TextAlignmentOptions.Center, true, 4);
            title.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(320, 32));
            lives = UIKit.Text(card, "Lives", "", 14, Palette.Danger, TextAlignmentOptions.Center, true, 2);
            lives.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -50), new Vector2(320, 22));
            passive = UIKit.Text(card, "Passive", "", 15, Palette.Text, TextAlignmentOptions.Center, false);
            passive.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -78), new Vector2(300, 44));
            passive.enableAutoSizing = true; passive.fontSizeMin = 10; passive.fontSizeMax = 15;   // the passive plus the rescue line
            price = UIKit.Text(card, "Price", "", 13, Palette.TextDim, TextAlignmentOptions.Center, true, 1);
            price.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -124), new Vector2(320, 18));
            // Locked planets: how far the bank is from the price.
            progress = UIKit.Image(card, "Progress", UIKit.Assets.pill, Palette.Deep, true).rectTransform;
            progress.Place(new Vector2(0.5f, 1), new Vector2(0, -147), new Vector2(220, 6));
            progressFill = UIKit.Image(progress, "Fill", UIKit.Assets.pill, Palette.Gold, true);
            progressFill.rectTransform.anchorMin = Vector2.zero; progressFill.rectTransform.anchorMax = new Vector2(0, 1); progressFill.rectTransform.pivot = new Vector2(0, 0.5f);
            progressFill.rectTransform.offsetMin = Vector2.zero; progressFill.rectTransform.offsetMax = Vector2.zero;
            action = UIKit.Button(card, "Action", Loc.T("select"), ButtonStyle.Primary, Palette.Plasma, new Vector2(300, 48), OnAction);
            action.root.Place(new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(300, 48));
            selectedCheck = UIKit.Image(action.face.transform, "Check", UIKit.Assets.checkIcon, Palette.Buy);
            selectedCheck.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18, 18));

            dots = UIKit.Rect(column, "Dots");
            dots.Place(new Vector2(0.5f, 0), new Vector2(0, 342), new Vector2(200, 10));
            var h = dots.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 8; h.childAlignment = TextAnchor.MiddleCenter; h.childControlWidth = false; h.childControlHeight = false;
            for (int i = 0; i < game.Config.planets.Length; i++)
            {
                var d = UIKit.Image(dots, "Dot", UIKit.Assets.softCircle, Palette.Line);
                d.rectTransform.sizeDelta = new Vector2(10, 10);
                dotImages.Add(d);
            }
            note = UIKit.Text(column, "Note", Loc.T("powers_note"), 11, Palette.TextDim, TextAlignmentOptions.Center, false);
            note.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(330, 44));
            note.rectTransform.anchoredPosition = new Vector2(0, 48);
        }

        protected override void OnShow()
        {
            index = game.Config.PlanetIndex(SaveService.Data.selectedPlanet);
            Refresh(0);
            In(card, 0.05f, 60);
        }

        void Step(int delta)
        {
            int n = game.Config.planets.Length;
            index = (index + delta + n) % n;
            Refresh(delta);
        }

        public override void Tick()
        {
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) Step(-1);
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) Step(1);
        }

        void Refresh(int direction)
        {
            var planet = game.Config.planets[index];
            var data = SaveService.Data;
            bool owned = EconomyService.IsUnlocked(planet.id);
            bool selected = data.selectedPlanet == planet.id;
            game.PreviewPlanet(planet, direction);
            bank.text = UIKit.Num(data.bankGold);
            title.text = Loc.T("planet_" + planet.id);
            int bonus = planet.hp - 3;
            lives.text = Loc.F("lives", planet.hp) + (bonus > 0 ? $"  (+{bonus})" : "");
            passive.text = Loc.T("passive_" + planet.passive);
            // The planet's rescue goal, or its "saved" mark once a run reached it.
            if (planet.rescue > 0)
            {
                bool saved = SaveService.Data.savedPlanets.Contains(planet.id);
                string goal = saved ? UIKit.Caps(Loc.T("rescued_line")) : Loc.F("rescue_goal", UIKit.People(planet.rescue));
                passive.text += $"\n<size=80%><color={Palette.Tag(saved ? Palette.Buy : Palette.TextDim)}>{goal}</color></size>";
            }
            if (EconomyService.IsUnlocked(planet.id))
            {
                int mastery = MasteryService.Level(planet.id);
                lives.text += $"  ·  <color={Palette.Tag(Palette.Gold)}>{Loc.F("mastery_level", mastery, MasteryService.MaxLevel)}</color>";
            }
            lockBadge.gameObject.SetActive(!owned);
            progress.gameObject.SetActive(!owned);
            selectedCheck.gameObject.SetActive(false);
            if (owned)
            {
                price.text = "";
                action.root.gameObject.SetActive(true);
                action.style = ButtonStyle.Primary; action.color = Palette.Plasma;
                action.SetLabel(selected ? Loc.T("selected") : Loc.T("select"));
                action.SetCoin(false);
                action.SetInteractable(!selected);
                if (selected)
                {
                    // The planet in use: a calm green "selected" with a tick, not a greyed-out button that looks broken.
                    action.face.color = Palette.Buy.WithAlpha(0.16f);
                    if (action.lip) action.lip.color = Palette.Buy.WithAlpha(0.08f);
                    action.label.color = Palette.Buy;
                    selectedCheck.gameObject.SetActive(true);
                    action.label.ForceMeshUpdate();
                    selectedCheck.rectTransform.anchoredPosition = new Vector2(-(action.label.preferredWidth * 0.5f + 16), 0);
                }
            }
            else
            {
                bool affordable = data.bankGold >= planet.price;
                price.text = affordable ? $"<color={Palette.Tag(Palette.Buy)}>{Loc.T("planet_affordable")}</color>"
                    : $"<color={Palette.Tag(Palette.Gold)}>{UIKit.Num(data.bankGold)}</color> / {UIKit.Num(planet.price)}";
                progressFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(data.bankGold / (float)Mathf.Max(1, planet.price)), 1);
                progressFill.color = affordable ? Palette.Buy : Palette.Gold;
                action.style = ButtonStyle.Buy; action.color = Palette.Buy;
                action.SetLabel($"{Loc.T("buy")}  {UIKit.Num(planet.price)}");
                action.SetCoin(true);
                action.SetInteractable(affordable);
            }
            for (int i = 0; i < dotImages.Count; i++)
            {
                dotImages[i].color = i == index ? Palette.Plasma : Palette.Line;
                dotImages[i].rectTransform.DOKill();
                dotImages[i].rectTransform.DOScale(i == index ? 1.35f : 1f, 0.2f).SetUpdate(true);
            }
            if (direction != 0)
            {
                card.DOKill(true);
                card.DOPunchAnchorPos(new Vector2(-direction * 18, 0), 0.3f, 6, 0.6f).SetUpdate(true);
            }
            lockBadge.DOKill(true);
            if (!owned) lockBadge.DOPunchScale(Vector3.one * 0.25f, 0.3f, 6, 0.6f).SetUpdate(true);
        }

        void OnAction()
        {
            var planet = game.Config.planets[index];
            if (EconomyService.IsUnlocked(planet.id)) { game.SelectPlanet(planet.id); Refresh(0); action.juice.Attention(); return; }
            if (game.BuyPlanet(planet))
            {
                Refresh(0);
                action.juice.Attention();
                card.DOKill(true);
                card.DOPunchScale(Vector3.one * 0.08f, 0.45f, 7, 0.6f).SetUpdate(true);
                int before = SaveService.Data.bankGold + planet.price;
                UIKit.Count(bank, before, SaveService.Data.bankGold, 0.6f);
            }
            else { action.juice.Deny(); AudioService.Instance?.Play(Sfx.Denied); }
        }
    }

    // Leaderboard (GDD §11.1): top entries from Bridge SaaS plus the player's best. No invented rivals ever.
    public sealed class LeaderboardScreen : UIScreen
    {
        readonly RectTransform list, statusBox;
        readonly TextMeshProUGUI status, mine;
        readonly UIKit.ButtonParts retry;
        System.Action onClose;

        public LeaderboardScreen(Transform parent, GameManager game) : base(parent, "Leaderboard", game, true, 0.94f)
        {
            card = Modal(column, 720);
            var title = UIKit.Text(card, "Title", Loc.T("leaderboard"), 22, Palette.Xp, TextAlignmentOptions.Center, true, 4);
            title.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(330, 32));
            var mineBox = UIKit.Panel(card, "Mine", Palette.Panel, Palette.Gold).rectTransform;
            mineBox.Place(new Vector2(0.5f, 1), new Vector2(0, -68), new Vector2(310, 52));
            mine = UIKit.Text(mineBox, "Value", "", 16, Palette.Gold, TextAlignmentOptions.Center, true, 2);
            mine.rectTransform.Stretch(12, 12, 0, 0);
            list = UIKit.Rect(card, "List");
            list.anchorMin = new Vector2(0.5f, 0); list.anchorMax = new Vector2(0.5f, 1); list.pivot = new Vector2(0.5f, 1);
            list.sizeDelta = new Vector2(310, -224); list.anchoredPosition = new Vector2(0, -132);
            UIKit.VStack(list, 4);
            statusBox = UIKit.Rect(card, "Status");
            statusBox.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(300, 150));
            status = UIKit.Text(statusBox, "Text", "", 15, Palette.TextDim, TextAlignmentOptions.Center, false);
            status.rectTransform.Place(new Vector2(0.5f, 1), Vector2.zero, new Vector2(300, 90));
            retry = UIKit.Button(statusBox, "Retry", Loc.T("retry_small"), ButtonStyle.Outline, Palette.Plasma, new Vector2(200, 46), Load);
            retry.root.Place(new Vector2(0.5f, 0), Vector2.zero, new Vector2(200, 46));
            var back = UIKit.Button(card, "Back", Loc.T("back"), ButtonStyle.Ghost, Palette.TextDim, new Vector2(310, 52), () => { Hide(); onClose?.Invoke(); });
            back.root.Place(new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(310, 52));
        }

        readonly RectTransform card;

        public void Open(System.Action closed) { onClose = closed; Show(); }

        protected override void OnShow()
        {
            In(card, 0f, 40, 0.9f);
            mine.text = $"{Loc.T("your_best")}   {UIKit.Num(SaveService.Data.bestScore)}";
            Load();
        }

        void Load()
        {
            if (!LeaderboardService.HasGlobalList)
            {
                for (int i = list.childCount - 1; i >= 0; i--) Object.Destroy(list.GetChild(i).gameObject);
                statusBox.gameObject.SetActive(true);
                retry.root.gameObject.SetActive(false);
                status.text = Loc.T("lb_unavailable");
                return;
            }
            for (int i = list.childCount - 1; i >= 0; i--) Object.Destroy(list.GetChild(i).gameObject);
            statusBox.gameObject.SetActive(true);
            retry.root.gameObject.SetActive(false);
            status.text = Loc.T("lb_loading");
            LeaderboardService.GetEntries((ok, entries) =>
            {
                if (!Visible) return;
                if (!ok) { status.text = Loc.T("lb_error"); retry.root.gameObject.SetActive(true); return; }
                if (entries == null || entries.Count == 0) { status.text = Loc.T("lb_empty"); return; }
                statusBox.gameObject.SetActive(false);
                int shown = 0;
                foreach (var e in entries)
                {
                    if (shown >= 10 && !e.isPlayer) continue;
                    Row(e, shown);
                    shown++;
                }
            });
        }

        void Row(LeaderboardEntry e, int i)
        {
            var row = UIKit.Panel(list, "Row", e.isPlayer ? Palette.Deep : Palette.Panel, e.isPlayer ? Palette.Gold : (Color?)null);
            row.Size(38);
            var rank = UIKit.Text(row.transform, "Rank", "#" + e.rank, 15, e.rank <= 3 ? Palette.Gold : Palette.TextDim, TextAlignmentOptions.Left, true);
            rank.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(56, 30));
            var name = UIKit.Text(row.transform, "Name", e.isPlayer ? $"{e.name} ({Loc.T("rank_you")})" : e.name, 15, Palette.Text, TextAlignmentOptions.Left, false);
            name.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(70, 0), new Vector2(170, 30));
            name.overflowMode = TextOverflowModes.Ellipsis; name.textWrappingMode = TextWrappingModes.NoWrap;
            var score = UIKit.Text(row.transform, "Score", UIKit.Num(e.score), 15, Palette.Text, TextAlignmentOptions.Right, true);
            score.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(110, 30));
            var cg = row.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0;
            cg.DOFade(1, 0.25f).SetDelay(i * 0.04f).SetUpdate(true);
        }
    }
}
