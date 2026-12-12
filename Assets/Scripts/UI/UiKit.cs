using UnityEngine;
using UnityEngine.UI;

namespace ZombieUI
{
    /// <summary>Мелкие помощники для интерфейса, собранного кодом.</summary>
    public static class UiKit
    {
        private static Font _font;
        private static Sprite _white;

        public static Font Font
        {
            get
            {
                if (_font == null) _font = LoadFont();
                return _font;
            }
        }

        public static Sprite White
        {
            get
            {
                if (_white == null)
                {
                    Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                    Color[] px = new Color[16];
                    for (int i = 0; i < px.Length; i++) px[i] = Color.white;
                    tex.SetPixels(px);
                    tex.Apply();
                    tex.wrapMode = TextureWrapMode.Clamp;
                    _white = Sprite.Create(tex, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 100f);
                }
                return _white;
            }
        }

        private static Font LoadFont()
        {
            Font f = null;
            try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
            if (f == null)
            {
                try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { }
            }
            if (f == null)
            {
                string[] names = Font.GetOSInstalledFontNames();
                if (names != null && names.Length > 0) f = Font.CreateDynamicFontFromOSFont(names[0], 24);
            }
            if (f == null)
            {
                f = Font.CreateDynamicFontFromOSFont("Arial", 24);
            }
            return f;
        }

        public static RectTransform Rect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(Transform parent, string name)
        {
            RectTransform rt = Rect(parent, name, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image Panel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size, Color color)
        {
            RectTransform rt = Rect(parent, name, anchorMin, anchorMax, pivot, position, size);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = White;
            img.color = color;
            return img;
        }

        public static Image Bar(Transform parent, string name, Vector2 pivot, Vector2 position, Vector2 size, Color background, Color fillColor, out Image fill)
        {
            Image bg = Panel(parent, name, pivot, pivot, pivot, position, size, background);
            RectTransform fillRt = Rect(bg.transform, "Fill", Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            fillRt.offsetMin = new Vector2(2f, 2f);
            fillRt.offsetMax = new Vector2(-2f, -2f);
            fill = fillRt.gameObject.AddComponent<Image>();
            fill.sprite = White;
            fill.color = fillColor;
            return bg;
        }

        public static void SetFill(Image fill, float value01)
        {
            if (fill == null) return;
            float v = Mathf.Clamp01(value01);
            RectTransform rt = fill.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(v, 1f);
            rt.offsetMin = new Vector2(2f, 2f);
            rt.offsetMax = new Vector2(-2f, -2f);
        }

        public static Text Label(Transform parent, string name, string text, int size, TextAnchor anchor, Color color, Vector2 min, Vector2 max, Vector2 pivot, Vector2 position, Vector2 box)
        {
            RectTransform rt = Rect(parent, name, min, max, pivot, position, box);
            Text t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            Outline outline = rt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(1.6f, -1.6f);
            return t;
        }

        public static Button Button(Transform parent, string name, Vector2 pivot, Vector2 position, Vector2 size, Color color, out Text label)
        {
            Image img = Panel(parent, name, pivot, pivot, pivot, position, size, color);
            Button b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            ColorBlock colors = b.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.25f, 1.2f, 1.1f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.colorMultiplier = 1f;
            b.colors = colors;
            label = Label(img.transform, "Label", string.Empty, 24, TextAnchor.MiddleCenter, Color.white, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            RectTransform lrt = label.rectTransform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(10f, 8f);
            lrt.offsetMax = new Vector2(-10f, -8f);
            label.alignment = TextAnchor.MiddleLeft;
            return b;
        }
    }
}
