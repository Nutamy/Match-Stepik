using UnityEngine;

namespace UI
{
    /// <summary>
    /// Сундук-сандық на одну клетку, нарисованный кодом: деревянный короб с крышкой, золотые уголки,
    /// ромб-орнамент и замок. Крепкий сундук (два удара) стянут железными ремнями,
    /// после первого удара ремни слетают и по дереву идут трещины.
    /// </summary>
    public static class ChestSprite
    {
        private static Sprite _strong, _cracked, _plain;

        /// <summary>Сундук, который выдержит ещё два удара: с железными ремнями.</summary>
        public static Sprite Strong => _strong != null ? _strong : (_strong = Make(straps: true, cracks: false));
        /// <summary>Крепкий сундук после первого удара: без ремней, с трещинами.</summary>
        public static Sprite Cracked => _cracked != null ? _cracked : (_cracked = Make(straps: false, cracks: true));
        /// <summary>Простой сундук (один удар); он же — значок цели.</summary>
        public static Sprite Plain => _plain != null ? _plain : (_plain = Make(straps: false, cracks: false));

        /// <summary>Картинка сундука, который выдержит ещё strength ударов; wasStrong — сундук был с ремнями.</summary>
        public static Sprite For(int strength, bool wasStrong) =>
            strength >= 2 ? Strong : wasStrong ? Cracked : Plain;

        /// <summary>Цвет щепок, когда сундук получает удар или ломается.</summary>
        public static readonly Color ChipColor = new Color(0.78f, 0.5f, 0.24f, 1f);

        private static readonly Color WoodLight = new Color(0.72f, 0.42f, 0.2f, 1f);
        private static readonly Color WoodDark = new Color(0.5f, 0.26f, 0.12f, 1f);
        private static readonly Color Lid = new Color(0.8f, 0.5f, 0.24f, 1f);
        private static readonly Color Outline = new Color(0.27f, 0.12f, 0.06f, 1f);
        private static readonly Color Gold = new Color(0.98f, 0.76f, 0.3f, 1f);
        private static readonly Color GoldDark = new Color(0.72f, 0.48f, 0.12f, 1f);
        private static readonly Color Iron = new Color(0.46f, 0.5f, 0.56f, 1f);
        private static readonly Color IronLight = new Color(0.72f, 0.76f, 0.8f, 1f);

        private const float Margin = 0.06f;
        private const float Corner = 0.1f;
        private const float LidLine = 0.64f;

        private static Sprite Make(bool straps, bool cracks)
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
                texture.SetPixel(x, y, Pixel(u, v, straps, cracks));
            }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        // Расстояние до края скруглённого прямоугольника короба (больше нуля — внутри)
        private static float Inside(float u, float v)
        {
            float half = 0.5f - Margin;
            float dx = Mathf.Abs(u - 0.5f) - (half - Corner);
            float dy = Mathf.Abs(v - 0.5f) - (half - Corner);
            float outside = new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dy, 0f)).magnitude + Mathf.Min(Mathf.Max(dx, dy), 0f);
            return Corner - outside;
        }

        private static Color Pixel(float u, float v, bool straps, bool cracks)
        {
            float d = Inside(u, v);
            if (d < 0f) return Color.clear;
            // Мягкий край: полпикселя сглаживания
            float alpha = Mathf.Clamp01(d * 128f);
            if (d < 0.035f) return Fade(Outline, alpha);

            // Дерево: доски поперёк, у крышки свои
            bool lid = v > LidLine;
            float plank = lid ? (v - LidLine) / (0.5f - Margin - (LidLine - 0.5f)) : (v - Margin) / (LidLine - Margin);
            var c = lid ? Lid : Color.Lerp(WoodDark, WoodLight, 0.55f + 0.45f * Mathf.Sin(u * 9f + v * 3f) * 0.3f);
            if (!lid && Mathf.Repeat(plank * 3f, 1f) < 0.07f) c = WoodDark;
            // Шов между крышкой и коробом
            if (Mathf.Abs(v - LidLine) < 0.022f) c = Outline;

            // Золотая окантовка по краю и уголки
            if (d < 0.07f) c = Gold;
            float cu = Mathf.Min(u, 1f - u) - Margin, cv = Mathf.Min(v, 1f - v) - Margin;
            if (cu < 0.17f && cv < 0.17f && cu + cv < 0.22f) c = cu + cv < 0.2f ? Gold : GoldDark;

            // Ромб-орнамент на передней стенке
            float rd = Mathf.Abs(u - 0.5f) + Mathf.Abs(v - 0.36f) * 1.15f;
            if (rd > 0.13f && rd < 0.17f) c = Gold;
            if (rd < 0.05f) c = Gold;
            // Рожки орнамента (кошкар муйiз) по бокам ромба
            float hu = Mathf.Abs(u - 0.5f) - 0.24f, hv = v - 0.36f;
            if (Mathf.Abs(new Vector2(hu, hv).magnitude - 0.05f) < 0.014f && hv > -0.02f) c = Gold;

            // Замок на шве
            if (Mathf.Abs(u - 0.5f) < 0.065f && Mathf.Abs(v - (LidLine - 0.02f)) < 0.075f)
                c = Mathf.Abs(u - 0.5f) < 0.045f && Mathf.Abs(v - (LidLine - 0.02f)) < 0.055f ? Gold : GoldDark;
            if (Mathf.Abs(u - 0.5f) < 0.012f && v < LidLine - 0.02f && v > LidLine - 0.07f) c = Outline;

            if (straps)
            {
                // Два железных ремня с заклёпками
                foreach (float su in new[] { 0.27f, 0.73f })
                {
                    float du = Mathf.Abs(u - su);
                    if (du < 0.06f) c = du < 0.045f ? (du < 0.015f ? IronLight : Iron) : Outline;
                    foreach (float rv in new[] { 0.2f, 0.47f, 0.8f })
                        if (new Vector2(u - su, v - rv).magnitude < 0.022f) c = IronLight;
                }
            }

            if (cracks)
            {
                // Трещины-зигзаги по доскам
                if (Crack(u, v, 0.2f, 0.14f, 0.4f) || Crack(v, u, 0.8f, 0.15f, 0.3f) || Crack(u, v, 0.79f, 0.3f, 0.45f))
                    c = Outline;
            }

            return Fade(c, alpha);
        }

        // Зигзаг вдоль оси v от точки (start, from) длиной length; в координатах (a, b)
        private static bool Crack(float a, float b, float start, float from, float length)
        {
            float t = (b - Mathf.Min(from, from + length)) / Mathf.Abs(length);
            if (t < 0f || t > 1f) return false;
            float zig = start + Mathf.PingPong(t * 4f, 1f) * 0.06f - 0.03f;
            return Mathf.Abs(a - zig) < 0.012f;
        }

        private static Color Fade(Color c, float alpha) => new Color(c.r, c.g, c.b, c.a * alpha);
    }
}
