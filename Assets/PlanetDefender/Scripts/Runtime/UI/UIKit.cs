using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PlanetDefender
{
    public enum ButtonStyle { Primary, Outline, Buy, Ghost, Icon, Danger }

    // Builds uGUI in the units of the design board (390 × 844 reference, px = px), so sizes read straight off the
    // mockups. Every tween is unscaled: menus animate while gameplay time is frozen.
    public static class UIKit
    {
        public static GameAssets Assets;

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Stretch(this RectTransform rt, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom); rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        // Anchor + pivot at the same normalized point, then place by anchoredPosition.
        public static RectTransform Place(this RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image Image(Transform parent, string name, Sprite sprite, Color color, bool sliced = false)
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.type = sliced ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            img.raycastTarget = false;
            return img;
        }

        public static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center, bool bold = true, float spacing = 0)
        {
            var rt = Rect(parent, name);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            bool display = bold && size >= DisplayMinSize && UseDisplayFont;
            var boldCut = Assets.boldFont != null ? Assets.boldFont : Assets.font;
            t.font = display ? Assets.titleFont : bold ? boldCut : Assets.font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            // Weight comes from the cut (Medium / Bold / ExtraBold), never from TMP's synthetic bold.
            t.fontStyle = bold && !display && Assets.boldFont == null ? FontStyles.Bold : FontStyles.Normal;
            // Orbitron is about a quarter wider than Liberation Sans: less tracking, and it shrinks to fit its box
            // rather than overflow (callers size boxes for the old font).
            t.characterSpacing = display ? spacing * 0.7f : spacing * 0.85f;
            t.raycastTarget = false;
            t.textWrappingMode = display ? TextWrappingModes.NoWrap : TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            if (display) { t.enableAutoSizing = true; t.fontSizeMax = size; t.fontSizeMin = size * 0.6f; }
            return t;
        }

        public sealed class ButtonParts
        {
            public Button button;
            public RectTransform root;
            public Image face, lip;
            public TextMeshProUGUI label;
            public Image icon;
            public ButtonJuice juice;
            public ButtonStyle style;
            public Color color;
            public void SetLabel(string text) { if (label) label.text = text; }
            Image coin;
            // Gold price buttons carry a coin glyph at the left of the face; the label shifts right to make room.
            public void SetCoin(bool on)
            {
                if (on && coin == null)
                {
                    coin = Image(face.transform, "Coin", Assets.coin, Palette.Void);
                    coin.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(18, 18));
                }
                if (coin) coin.gameObject.SetActive(on);
                if (label) label.rectTransform.Stretch(on ? 34 : 8, 8, 0, 0);
            }
            public void SetInteractable(bool on)
            {
                button.interactable = on;
                Color faceColor = on ? (style == ButtonStyle.Outline || style == ButtonStyle.Ghost ? color : color) : Palette.Disabled;
                face.color = faceColor;
                if (lip) lip.color = on ? Lip(style, color) : Palette.Disabled * 0.7f;
                if (label) label.color = on ? LabelColor(style, color) : Palette.TextDim;
            }
        }

        public static ButtonParts Button(Transform parent, string name, string label, ButtonStyle style, Color color, Vector2 size, UnityAction onClick, float fontSize = 0)
        {
            var root = Rect(parent, name);
            root.sizeDelta = size;
            var parts = new ButtonParts { root = root, style = style, color = color };
            bool solid = style == ButtonStyle.Primary || style == ButtonStyle.Buy || style == ButtonStyle.Danger;
            float lipDepth = solid ? (size.y >= 56 ? 7 : 4) : 0;
            if (lipDepth > 0)
            {
                parts.lip = Image(root, "Lip", Assets.pill, Lip(style, color), true);
                parts.lip.rectTransform.Stretch(0, 0, lipDepth, -lipDepth);
            }
            var face = Image(root, "Face", solid || style == ButtonStyle.Icon ? Assets.pill : Assets.pillOutline,
                style == ButtonStyle.Icon ? Palette.Panel : color, true);
            face.rectTransform.Stretch();
            face.raycastTarget = true;
            parts.face = face;
            // Depth: solid buttons get a lit top; outline and ghost buttons a faint body so they do not read as empty frames.
            if (solid) AddSheen(face.transform, true, 0.28f);
            else if (style != ButtonStyle.Icon)
            {
                var body = Image(face.transform, "Body", Assets.pill, color.WithAlpha(style == ButtonStyle.Ghost ? 0.05f : 0.09f), true);
                body.rectTransform.Stretch();
            }
            else AddSheen(face.transform, true, 0.08f);
            if (style == ButtonStyle.Icon)
            {
                var border = Image(face.transform, "Border", Assets.pillOutline, Palette.Line, true);
                border.rectTransform.Stretch();
            }
            // An empty string still gets a label so SetLabel can fill it later (settings rows); null means icon-only.
            if (label != null)
            {
                if (fontSize <= 0) fontSize = size.y >= 60 ? 22 : size.y >= 50 ? 14 : 13;
                parts.label = Text(face.transform, "Label", label, fontSize, LabelColor(style, color), TextAlignmentOptions.Center, true, solid ? 4 : 3);
                parts.label.rectTransform.Stretch(8, 8, 0, 0);
                parts.label.textWrappingMode = TextWrappingModes.NoWrap;
                parts.label.enableAutoSizing = true;
                parts.label.fontSizeMin = 9; parts.label.fontSizeMax = fontSize;
            }
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.transition = Selectable.Transition.None;
            var nav = button.navigation; nav.mode = Navigation.Mode.None; button.navigation = nav;
            if (onClick != null) button.onClick.AddListener(onClick);
            button.onClick.AddListener(() => AudioService.Instance?.Play(Sfx.UiClick, 0.7f));
            parts.button = button;
            parts.juice = root.gameObject.AddComponent<ButtonJuice>();
            parts.juice.face = face.rectTransform;
            parts.juice.lipDepth = lipDepth;
            return parts;
        }

        public static ButtonParts IconButton(Transform parent, string name, Sprite icon, Vector2 size, UnityAction onClick, string accessibleName = null)
        {
            var parts = Button(parent, name, null, ButtonStyle.Icon, Palette.Panel, size, onClick);
            parts.icon = Image(parts.face.transform, "Icon", icon, Palette.Text);
            parts.icon.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, size * 0.46f);
            parts.root.gameObject.name = accessibleName ?? name;
            return parts;
        }

        // A tappable panel (menu cards, navigation tiles): rounded rectangle face with a coloured rim and the same press juice.
        public static ButtonParts CardButton(Transform parent, string name, Vector2 size, Color fill, Color border, UnityAction onClick)
        {
            var root = Rect(parent, name);
            root.sizeDelta = size;
            var parts = new ButtonParts { root = root, style = ButtonStyle.Icon, color = fill };
            var face = Panel(root, "Face", fill, border);
            face.rectTransform.Stretch();
            face.raycastTarget = true;
            parts.face = face;
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.transition = Selectable.Transition.None;
            var nav = button.navigation; nav.mode = Navigation.Mode.None; button.navigation = nav;
            if (onClick != null) button.onClick.AddListener(onClick);
            button.onClick.AddListener(() => AudioService.Instance?.Play(Sfx.UiClick, 0.7f));
            parts.button = button;
            parts.juice = root.gameObject.AddComponent<ButtonJuice>();
            parts.juice.face = face.rectTransform;
            return parts;
        }

        // A small dot on a button's corner: "something here is ready". It breathes so it is noticed without the whole
        // button jumping around.
        public static RectTransform Badge(RectTransform host, Vector2 offset, Color color)
        {
            var badge = Rect(host, "Badge");
            badge.Place(new Vector2(1, 1), offset, new Vector2(18, 18));
            var rim = Image(badge, "Rim", Assets.dot, Palette.Void);
            rim.rectTransform.Stretch();
            var dot = Image(badge, "Dot", Assets.dot, color);
            dot.rectTransform.Stretch(3, 3, 3, 3);
            dot.rectTransform.DOScale(0.8f, 0.7f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true);
            badge.gameObject.SetActive(false);
            return badge;
        }

        static Color Lip(ButtonStyle style, Color color) =>
            style == ButtonStyle.Primary ? Palette.PlasmaLip : style == ButtonStyle.Buy ? Palette.BuyLip : Color.Lerp(color, Color.black, 0.45f);
        static Color LabelColor(ButtonStyle style, Color color) =>
            style == ButtonStyle.Primary || style == ButtonStyle.Buy || style == ButtonStyle.Danger ? Palette.Void : style == ButtonStyle.Ghost ? Palette.Text : color;

        // A top-lit gradient in the shape of the panel/pill sprites (same 64 px, 20 px slice), generated once: laid over a
        // fill it gives cards and buttons a lit upper edge instead of a flat colour.
        static Sprite panelSheen, pillSheen;
        public static Sprite Sheen(bool pill)
        {
            ref Sprite cached = ref (pill ? ref pillSheen : ref panelSheen);
            if (cached != null) return cached;
            const int n = 64;
            float r = pill ? 16f : 18f;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float qx = Mathf.Abs(x + 0.5f - 32f) - (32f - r), qy = Mathf.Abs(y + 0.5f - 32f) - (32f - r);
                float d = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
                float ramp = Mathf.Pow(y / (n - 1f), 2.2f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(0.5f - d) * ramp));
            }
            tex.SetPixels32(px); tex.Apply();
            cached = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(20, 20, 20, 20));
            return cached;
        }

        static void AddSheen(Transform face, bool pill, float alpha)
        {
            var sheen = Image(face, "Sheen", Sheen(pill), new Color(1f, 1f, 1f, alpha), true);
            sheen.rectTransform.Stretch();
            sheen.transform.SetAsFirstSibling();
        }

        public static Image Panel(Transform parent, string name, Color fill, Color? border = null)
        {
            var img = Image(parent, name, Assets.panel, fill, true);
            AddSheen(img.transform, false, 0.045f);
            if (border.HasValue)
            {
                var b = Image(img.transform, "Border", Assets.panelOutline, border.Value, true);
                b.rectTransform.Stretch();
            }
            return img;
        }

        public static VerticalLayoutGroup VStack(RectTransform rt, float spacing, TextAnchor align = TextAnchor.UpperCenter, RectOffset padding = null)
        {
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing; v.childAlignment = align; v.padding = padding ?? new RectOffset();
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            return v;
        }

        public static LayoutElement Size(this Component c, float height = -1, float width = -1, float flexW = -1)
        {
            if (!c.TryGetComponent<LayoutElement>(out var le)) le = c.gameObject.AddComponent<LayoutElement>();
            if (height >= 0) { le.preferredHeight = height; le.minHeight = height; }
            if (width >= 0) { le.preferredWidth = width; le.minWidth = width; }
            if (flexW >= 0) le.flexibleWidth = flexW;
            return le;
        }

        // One shared outlined variant of the font material (dark rim keeps popups readable over bright FX).
        static readonly System.Collections.Generic.Dictionary<TMP_FontAsset, Material> outlinedByFont = new System.Collections.Generic.Dictionary<TMP_FontAsset, Material>();
        // Bold text at this size and up is a title or a big number and uses the display font.
        const float DisplayMinSize = 20f;

        // Orbitron covers Latin only. A language whose capitals it cannot draw keeps Liberation Sans for every title,
        // so one word never mixes two typefaces. Checked once per language (the UI is rebuilt on a language change).
        static string checkedLanguage;
        static bool displayOk;
        static bool UseDisplayFont
        {
            get
            {
                if (Assets == null || Assets.titleFont == null) return false;
                if (checkedLanguage != Loc.Language)
                {
                    checkedLanguage = Loc.Language;
                    displayOk = Assets.titleFont.HasCharacters(Loc.TitleLetters, out _, false, true);
                }
                return displayOk;
            }
        }

        // Small stand-alone numbers read better in the body font: Orbitron's square zero looks like an empty box there.
        public static TextMeshProUGUI BodyFont(this TextMeshProUGUI t)
        {
            t.font = Assets.boldFont != null ? Assets.boldFont : Assets.font;
            t.fontStyle = Assets.boldFont != null ? FontStyles.Normal : FontStyles.Bold;
            t.characterSpacing = 0;
            t.enableAutoSizing = false;
            return t;
        }

        // Orbitron's zero carries a diagonal slash that reads as an empty-set sign ("Ø") on a score of 0 or "+0".
        // The title font is dynamic and its table is cleared for builds, so the swap to the letter O happens at start.
        public static void PrepareFonts()
        {
            var font = Assets != null ? Assets.titleFont : null;
            if (font == null || !font.name.StartsWith("Orbitron")) return;   // only Orbitron needed the zero swap
            font.TryAddCharacters("0O", out _);
            if (font.characterLookupTable.TryGetValue('0', out var zero) && font.characterLookupTable.TryGetValue('O', out var letterO) && zero.glyphIndex != letterO.glyphIndex)
            {
                zero.glyphIndex = letterO.glyphIndex;
                zero.glyph = letterO.glyph;
            }
        }

        public static Material OutlinedFont(TMP_FontAsset font)
        {
            if (outlinedByFont.TryGetValue(font, out var outlined) && outlined != null) return outlined;
            outlined = new Material(font.material) { name = font.material.name + " (Outline)" };
            outlinedByFont[font] = outlined;
            outlined.EnableKeyword("OUTLINE_ON");
            outlined.SetFloat("_OutlineWidth", 0.22f);
            outlined.SetColor("_OutlineColor", new Color32(6, 10, 24, 255));
            outlined.SetFloat("_FaceDilate", 0.1f);
            return outlined;
        }

        // TMP tweens are a DOTween Pro feature; the free version animates alpha through a getter/setter.
        public static Tween Fade(this TMP_Text text, float to, float duration) =>
            DOTween.To(() => text.alpha, v => text.alpha = v, to, duration).SetTarget(text);

        public static string Clock(int seconds) => $"{Mathf.Max(0, seconds) / 60}:{Mathf.Max(0, seconds) % 60:00}";
        public static string Num(int value) => value.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

        // Head counts for the evacuation story: 950, 12K, 2.4M, 1.1B in the current language's words and decimal mark.
        public static string People(double value)
        {
            var invariant = System.Globalization.CultureInfo.InvariantCulture;
            if (value < 1000) return Mathf.FloorToInt((float)value).ToString(invariant);
            string key = value >= 1e9 ? "num_b" : value >= 1e6 ? "num_m" : "num_k";
            double scaled = value >= 1e9 ? value / 1e9 : value >= 1e6 ? value / 1e6 : value / 1e3;
            string text = scaled.ToString(scaled < 10 ? "0.#" : "0", invariant);
            if (Loc.Language != "en") text = text.Replace('.', ',');   // tr, ru, es write a decimal comma
            return Loc.F(key, text);
        }

        // Upper case for title-style lines; Turkish dotted i becomes İ, not I.
        public static string Caps(string text) => (Loc.Language == "tr" ? text.Replace('i', 'İ') : text).ToUpperInvariant();

        // Counts a TMP number up/down to target (used for score, gold and results).
        public static Tween Count(TextMeshProUGUI text, int from, int to, float duration, Func<int, string> format = null)
        {
            format ??= Num;
            int shown = from;
            return DOTween.To(() => shown, v => { shown = v; text.text = format(v); }, to, duration).SetEase(Ease.OutCubic).SetUpdate(true).SetTarget(text);
        }
    }
}
