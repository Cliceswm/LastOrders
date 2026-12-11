using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace LastOrders
{
    /// <summary>Small helpers that build uGUI elements in code, styled with the CA1 palette and fonts.</summary>
    public static class UIFactory
    {
        public static Font TitleFont;
        public static Font BodyFont;
        public static UnityAction ClickSound;

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Stretch(RectTransform r, Vector2 anchorMin, Vector2 anchorMax)
        {
            r.anchorMin = anchorMin;
            r.anchorMax = anchorMax;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
        }

        public static RectTransform FullScreen(string name, Transform parent, Color? dim = null)
        {
            RectTransform r = Rect(name, parent);
            Stretch(r, Vector2.zero, Vector2.one);
            if (dim.HasValue)
            {
                var img = r.gameObject.AddComponent<Image>();
                img.color = dim.Value;
            }
            return r;
        }

        public static Image Panel(string name, Transform parent, Color colour, bool border = false)
        {
            RectTransform r = Rect(name, parent);
            var img = r.gameObject.AddComponent<Image>();
            img.color = colour;
            if (border)
            {
                var o = r.gameObject.AddComponent<Outline>();
                o.effectColor = Palette.Gold;
                o.effectDistance = new Vector2(4f, -4f);
                var o2 = r.gameObject.AddComponent<Outline>();
                o2.effectColor = Palette.Gold;
                o2.effectDistance = new Vector2(-4f, 4f);
            }
            return img;
        }

        /// <summary>A fixed-size panel centred on an anchor point, with a vertical layout inside.</summary>
        public static RectTransform Card(Transform parent, Vector2 anchor, Vector2 size, float spacing = 14f)
        {
            Image img = Panel("Card", parent, Palette.PanelColor, true);
            RectTransform r = img.rectTransform;
            r.anchorMin = anchor;
            r.anchorMax = anchor;
            r.sizeDelta = size;
            r.anchoredPosition = Vector2.zero;
            VList(r, spacing, new RectOffset(32, 32, 28, 28));
            return r;
        }

        public static VerticalLayoutGroup VList(Component target, float spacing, RectOffset padding = null)
        {
            var v = target.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.childAlignment = TextAnchor.UpperCenter;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            if (padding != null) v.padding = padding;
            return v;
        }

        public static HorizontalLayoutGroup HList(Component target, float spacing)
        {
            var h = target.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;
            return h;
        }

        public static Text Label(Transform parent, string text, int size, Color colour,
            TextAnchor align = TextAnchor.MiddleCenter, bool title = false)
        {
            RectTransform r = Rect("Text", parent);
            var t = r.gameObject.AddComponent<Text>();
            t.font = title ? TitleFont : BodyFont;
            t.fontSize = size;
            t.color = colour;
            t.alignment = align;
            t.text = text;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1.15f;
            t.raycastTarget = false;
            return t;
        }

        public static Button Button(Transform parent, string text, UnityAction onClick, int fontSize = 20,
            float height = 58f, Color? background = null, Color? textColour = null)
        {
            Image img = Panel("Button - " + text, parent, background ?? Palette.Gold);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            ColorBlock cb = b.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.15f, 1.1f, 1f, 1f);
            cb.selectedColor = Color.white;
            cb.pressedColor = new Color(0.75f, 0.68f, 0.55f, 1f);
            cb.disabledColor = new Color(0.4f, 0.4f, 0.4f, 1f);
            cb.colorMultiplier = 1.2f;
            b.colors = cb;

            Text label = Label(img.transform, text, fontSize, textColour ?? Palette.Stout, TextAnchor.MiddleCenter, true);
            Stretch(label.rectTransform, Vector2.zero, Vector2.one);

            var le = img.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;

            if (ClickSound != null) b.onClick.AddListener(ClickSound);
            if (onClick != null) b.onClick.AddListener(onClick);
            return b;
        }

        public static Image Icon(Transform parent, Sprite sprite, float size, Color? tint = null)
        {
            RectTransform r = Rect("Icon", parent);
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.color = tint ?? Color.white;
            img.raycastTarget = false;
            var le = r.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = size;
            le.preferredHeight = size;
            le.minWidth = size;
            le.minHeight = size;
            return img;
        }

        public static LayoutElement Space(Transform parent, float height, float flexible = 0f)
        {
            RectTransform r = Rect("Space", parent);
            var le = r.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            le.flexibleHeight = flexible;
            return le;
        }
    }
}
