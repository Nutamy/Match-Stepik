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
