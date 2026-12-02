using UnityEngine;

namespace UI
{
    /// <summary>
    /// Торсык с кумысом на одну клетку, нарисованный кодом: круглый кожаный сосуд с горлышком и деревянной пробкой,
    /// золотая строчка по краю, ушки для ремня и белая капля кумыса посередине.
    /// </summary>
    public static class KumysSprite
    {
        private static Sprite _flask;

        /// <summary>Торсык; он же — значок цели.</summary>
        public static Sprite Flask => _flask != null ? _flask : (_flask = Make());

        /// <summary>Цвет брызг, когда торсык дошёл до низа.</summary>
        public static readonly Color SplashColor = new Color(0.98f, 0.96f, 0.9f, 1f);

        private static readonly Color Outline = new Color(0.25f, 0.12f, 0.05f, 1f);
        // Кожа темнее и краснее деревянного поля, чтобы торсык не сливался с ним
        private static readonly Color Leather = new Color(0.56f, 0.25f, 0.12f, 1f);
        private static readonly Color LeatherDark = new Color(0.36f, 0.14f, 0.06f, 1f);
        private static readonly Color LeatherLight = new Color(0.76f, 0.42f, 0.22f, 1f);
        private static readonly Color Gold = new Color(0.98f, 0.78f, 0.32f, 1f);
        private static readonly Color Wood = new Color(0.55f, 0.33f, 0.15f, 1f);
        private static readonly Color Milk = new Color(0.99f, 0.98f, 0.94f, 1f);
        private static readonly Color MilkShade = new Color(0.86f, 0.84f, 0.78f, 1f);

        private const int Size = 128;
        // Сглаживание: 4×4 точки на пиксель
        private const int Samples = 4;

        private static Sprite Make()
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                Color sum = Color.clear;
                for (int sy = 0; sy < Samples; sy++)
                for (int sx = 0; sx < Samples; sx++)
                {
                    float u = (x + (sx + 0.5f) / Samples) / Size, v = (y + (sy + 0.5f) / Samples) / Size;
                    var c = Sample(u, v);
                    // Складываем с учётом прозрачности, чтобы край не темнел
                    sum += new Color(c.r * c.a, c.g * c.a, c.b * c.a, c.a);
                }
                sum /= Samples * Samples;
                texture.SetPixel(x, y, sum.a > 0f ? new Color(sum.r / sum.a, sum.g / sum.a, sum.b / sum.a, sum.a) : Color.clear);
            }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
        }

        // Тело: эллипс; значение < 1 — внутри
        private const float BodyX = 0.5f, BodyY = 0.42f, BodyRx = 0.37f, BodyRy = 0.35f;

        private static float Body(float u, float v)
        {
            float dx = (u - BodyX) / BodyRx, dy = (v - BodyY) / BodyRy;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        // Рисунок крупнее клетки по умолчанию: торсык занимает почти всю клетку, как фишка
        private const float Zoom = 0.88f;

        private static Color Sample(float u, float v)
        {
            u = 0.5f + (u - 0.5f) * Zoom;
            v = 0.5f + (v - 0.5f) * Zoom;
            // Пробка
            if (Mathf.Abs(u - 0.5f) < 0.095f && v > 0.84f && v < 0.935f)
                return Mathf.Abs(u - 0.5f) > 0.07f || v > 0.915f || v < 0.86f ? Outline : Wood;

            // Горлышко: чуть сужается кверху
            float neckHalf = Mathf.Lerp(0.1f, 0.075f, Mathf.InverseLerp(0.7f, 0.86f, v));
            if (Mathf.Abs(u - 0.5f) < neckHalf + 0.02f && v > 0.68f && v <= 0.86f)
            {
                if (Mathf.Abs(u - 0.5f) > neckHalf) return Outline;
                // Перевязка горлышка золотым шнуром
                if (Mathf.Abs(v - 0.79f) < 0.018f) return Gold;
                return u < 0.48f ? LeatherLight : Leather;
            }

            // Ушки для ремня на плечах
            foreach (float side in new[] { -1f, 1f })
            {
                float d = new Vector2(u - (0.5f + side * 0.29f), v - 0.71f).magnitude;
                if (d < 0.07f && d > 0.028f) return d > 0.055f ? Outline : LeatherDark;
            }

            float b = Body(u, v);
            if (b > 1f) return Color.clear;
            if (b > 0.9f) return Outline;

            // Кожа: светлее слева сверху, темнее к низу
            float light = Mathf.Clamp01(0.55f - (u - 0.35f) * 0.9f + (v - 0.4f) * 0.8f);
            var c = Color.Lerp(LeatherDark, LeatherLight, light);
            // Блик
            if (new Vector2((u - 0.3f) / 0.07f, (v - 0.6f) / 0.04f).magnitude < 1f) c = Color.Lerp(c, Color.white, 0.45f);

            // Золотая строчка по краю: короткие стежки
            if (b > 0.77f && b < 0.83f)
            {
                float angle = Mathf.Atan2((v - BodyY) / BodyRy, (u - BodyX) / BodyRx);
                if (Mathf.Repeat(angle * 18f / Mathf.PI, 1f) < 0.6f) c = Gold;
            }

            // Капля кумыса посередине: круг снизу и острый кончик сверху
            float du = u - 0.5f, dv = v - 0.38f;
            float r = 0.15f;
            bool drop = new Vector2(du, dv).magnitude < r
                        || dv > 0f && dv < 0.27f && Mathf.Abs(du) < r * (1f - dv / 0.27f);
            bool dropEdge = new Vector2(du, dv).magnitude < r + 0.025f
                            || dv > 0f && dv < 0.3f && Mathf.Abs(du) < (r + 0.025f) * (1f - dv / 0.3f);
            if (drop)
            {
                c = du + dv * 0.4f > 0.05f ? MilkShade : Milk;
                // Блик на капле
                if (new Vector2(du + 0.06f, dv - 0.03f).magnitude < 0.03f) c = Color.white;
            }
            else if (dropEdge) c = Outline;

            return c;
        }
    }
}
