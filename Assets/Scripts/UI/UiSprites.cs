using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>Простые картинки интерфейса, нарисованные кодом: скруглённая плашка (растягивается по краям) и круг.</summary>
    public static class UiSprites
    {
        private static Sprite _rounded, _circle;

        public static Sprite Rounded => _rounded != null ? _rounded : (_rounded = MakeRounded());
        public static Sprite Circle => _circle != null ? _circle : (_circle = MakeCircle());

        // Подложка окна: тёмное дерево с обводкой посветлее. Без неё окно в меню тонет в ярком фоне
        private static readonly Color PanelBorder = new Color(0.62f, 0.34f, 0.12f, 1f);
        private static readonly Color PanelFill = new Color(0.22f, 0.11f, 0.04f, 0.96f);
        private const float BorderWidth = 10f;

        public static void AddPanel(Transform parent, Vector2 size, float y)
        {
            var border = CreateImage(parent, "PanelBorder", Rounded, PanelBorder);
            border.rectTransform.sizeDelta = size;
            border.rectTransform.anchoredPosition = new Vector2(0f, y);
            border.transform.SetAsFirstSibling();

            var fill = CreateImage(border.transform, "PanelFill", Rounded, PanelFill);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = new Vector2(BorderWidth, BorderWidth);
            fill.rectTransform.offsetMax = new Vector2(-BorderWidth, -BorderWidth);
        }

        public static Image CreateImage(Transform parent, string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            image.color = color;
            return image;
        }

        private static Sprite _starFull, _starEmpty;

        // Звезда за уровень: золотая с тёмной обводкой; пустая — тёмная с той же обводкой
        public static Sprite StarFull => _starFull != null ? _starFull : (_starFull = MakeStar(new Color(1f, 0.8f, 0.2f), new Color(1f, 0.93f, 0.55f)));
        public static Sprite StarEmpty => _starEmpty != null ? _starEmpty : (_starEmpty = MakeStar(new Color(0.33f, 0.2f, 0.1f), new Color(0.42f, 0.27f, 0.14f)));

        private static readonly Color StarBorder = new Color(0.27f, 0.13f, 0.04f, 1f);

        private static Sprite MakeStar(Color fill, Color highlight)
        {
            const int size = 128;
            const float border = 7f;
            var points = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float angle = Mathf.PI / 2f + i * Mathf.PI / 5f;
                float radius = i % 2 == 0 ? size * 0.48f : size * 0.21f;
                points[i] = new Vector2(size / 2f + Mathf.Cos(angle) * radius, size / 2f + Mathf.Sin(angle) * radius - size * 0.02f);
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float d = SignedDistance(p, points); // < 0 внутри
                Color c;
                if (d > 0f) c = new Color(StarBorder.r, StarBorder.g, StarBorder.b, Mathf.Clamp01(1f - d));
                else if (d > -border) c = StarBorder;
                else
                {
                    // Светлее к верху — звезда выглядит выпуклой
                    float t = Mathf.Clamp01((p.y - size * 0.3f) / (size * 0.6f));
                    c = Color.Lerp(fill, highlight, t * 0.6f);
                    c = Color.Lerp(StarBorder, c, Mathf.Clamp01(-d - border));
                }
                texture.SetPixel(x, y, c);
            }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static float SignedDistance(Vector2 p, Vector2[] polygon)
        {
            float min = float.MaxValue;
            bool inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                var a = polygon[j];
                var b = polygon[i];
                var ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                min = Mathf.Min(min, Vector2.Distance(p, a + ab * t));
                if ((b.y > p.y) != (a.y > p.y) && p.x < (a.x - b.x) * (p.y - b.y) / (a.y - b.y) + b.x) inside = !inside;
            }
            return inside ? -min : min;
        }

        private static Sprite MakeCircle()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            float r = size / 2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(r - d)));
            }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite _glow;

        /// <summary>Мягкое пятно света: белое в середине, плавно тает к краю.</summary>
        public static Sprite Glow => _glow != null ? _glow : (_glow = MakeGlow());

        private static Sprite MakeGlow()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            float r = size / 2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                float a = Mathf.Clamp01(1f - d);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * (3f - 2f * a)));
            }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite MakeRounded()
        {
            const int size = 64;
            const float radius = 28f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(radius - d)));
            }
            texture.Apply();
            var border = new Vector4(radius, radius, radius, radius);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }
    }
}
