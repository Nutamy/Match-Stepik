using System;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Белые значки и плашки, нарисованные кодом (красятся через Image.color):
    /// нота у «Музыки», динамик у «Звуков», скруглённая плашка со светлым верхом.
    /// </summary>
    public static class UiIcons
    {
        private static Sprite _music, _speaker, _shaded;

        public static Sprite Music => _music != null ? _music : (_music = MakeIcon(IsMusic));
        public static Sprite Speaker => _speaker != null ? _speaker : (_speaker = MakeIcon(IsSpeaker));

        /// <summary>Как UiSprites.Rounded, но сверху светлее, снизу темнее — плашка выглядит выпуклой.</summary>
        public static Sprite RoundedShaded => _shaded != null ? _shaded : (_shaded = MakeShaded());

        /// <summary>Радиус скругления у UiSprites.Rounded и RoundedShaded в пикселях картинки.</summary>
        public const float SpriteRadius = 28f;

        /// <summary>Задаёт скругление углов плашки в единицах канваса.</summary>
        public static void SetCornerRadius(UnityEngine.UI.Image image, float radius) =>
            image.pixelsPerUnitMultiplier = SpriteRadius / Mathf.Max(1f, radius);

        // Две восьмые, соединённые ребром (♫)
        private static bool IsMusic(Vector2 p)
        {
            if (InEllipse(p, new Vector2(0.27f, 0.2f), new Vector2(0.17f, 0.12f), -20f)) return true;
            if (InEllipse(p, new Vector2(0.76f, 0.12f), new Vector2(0.17f, 0.12f), -20f)) return true;
            if (p.x >= 0.355f && p.x <= 0.43f && p.y >= 0.2f && p.y <= 0.88f) return true;
            if (p.x >= 0.845f && p.x <= 0.92f && p.y >= 0.12f && p.y <= 0.8f) return true;
            return InPolygon(p, new[]
            {
                new Vector2(0.355f, 0.74f), new Vector2(0.92f, 0.66f),
                new Vector2(0.92f, 0.82f), new Vector2(0.355f, 0.92f)
            });
        }

        // Динамик и две дуги звука
        private static bool IsSpeaker(Vector2 p)
        {
            if (p.x >= 0.04f && p.x <= 0.26f && p.y >= 0.34f && p.y <= 0.66f) return true;
            if (InPolygon(p, new[]
                {
                    new Vector2(0.2f, 0.34f), new Vector2(0.5f, 0.1f),
                    new Vector2(0.5f, 0.9f), new Vector2(0.2f, 0.66f)
                })) return true;
            var d = p - new Vector2(0.5f, 0.5f);
            if (d.x <= 0f || Mathf.Abs(Mathf.Atan2(d.y, d.x)) > 0.85f) return false;
            float r = d.magnitude;
            return r >= 0.16f && r <= 0.25f || r >= 0.33f && r <= 0.42f;
        }

        private static bool InEllipse(Vector2 p, Vector2 center, Vector2 radius, float angle)
        {
            var d = p - center;
            float a = angle * Mathf.Deg2Rad;
            float x = d.x * Mathf.Cos(a) + d.y * Mathf.Sin(a);
            float y = -d.x * Mathf.Sin(a) + d.y * Mathf.Cos(a);
            return x * x / (radius.x * radius.x) + y * y / (radius.y * radius.y) <= 1f;
        }

        private static bool InPolygon(Vector2 p, Vector2[] poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if (poly[i].y > p.y != poly[j].y > p.y &&
                    p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            }
            return inside;
        }

        // Значок 96×96, сглаживание — 4×4 выборки на пиксель
        private static Sprite MakeIcon(Func<Vector2, bool> inside)
        {
            const int size = 96;
            const int samples = 4;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int hits = 0;
                for (int sy = 0; sy < samples; sy++)
                for (int sx = 0; sx < samples; sx++)
                {
                    var p = new Vector2((x + (sx + 0.5f) / samples) / size, (y + (sy + 0.5f) / samples) / size);
                    if (inside(p)) hits++;
                }
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, hits / (float)(samples * samples)));
            }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite MakeShaded()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, SpriteRadius, size - SpriteRadius);
                float cy = Mathf.Clamp(y + 0.5f, SpriteRadius, size - SpriteRadius);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                float shade = Mathf.Lerp(0.78f, 1f, (y + 0.5f) / size);
                texture.SetPixel(x, y, new Color(shade, shade, shade, Mathf.Clamp01(SpriteRadius - d)));
            }
            texture.Apply();
            var border = new Vector4(SpriteRadius, SpriteRadius, SpriteRadius, SpriteRadius);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }
    }
}
