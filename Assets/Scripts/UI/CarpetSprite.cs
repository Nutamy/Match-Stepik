using UnityEngine;

namespace UI
{
    /// <summary>
    /// Кусок ковра (текемет) на одну клетку, нарисованный кодом: красное поле, золотая кайма, ромб в центре
    /// и уголки. Соседние куски складываются в один ковёр.
    /// </summary>
    public static class CarpetSprite
    {
        private static Sprite _piece, _white;
        public static Sprite Piece => _piece != null ? _piece : (_piece = Make());

        private static Sprite _frame;
        /// <summary>Рамка клетки ковра поверх фишки: красный край, золотая полоса, золотые уголки; середина прозрачная.</summary>
        public static Sprite Frame => _frame != null ? _frame : (_frame = MakeFrame());

        private static Sprite MakeFrame()
        {
            const int size = 96;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
                float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                var c = Color.clear;
                if (edge < 0.045f) c = Field;
                else if (edge < 0.085f) c = Gold;
                else if (edge < 0.1f) c = new Color(FieldDark.r, FieldDark.g, FieldDark.b, 0.8f);
                // Золотые треугольные уголки
                float cu = Mathf.Min(u, 1f - u), cv = Mathf.Min(v, 1f - v);
                if (cu + cv < 0.24f) c = cu + cv < 0.2f ? Gold : Field;
                texture.SetPixel(x, y, c);
            }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>Белый квадрат 1×1 единица мира для каймы ковра (красится через цвет).</summary>
        public static Sprite White
        {
            get
            {
                if (_white != null) return _white;
                var t = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++) t.SetPixel(x, y, Color.white);
                t.Apply();
                return _white = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            }
        }

        /// <summary>Цвет каймы ковра снаружи.</summary>
        public static readonly Color Border = new Color(0.86f, 0.6f, 0.2f, 1f);
        public static readonly Color BorderShadow = new Color(0.35f, 0.07f, 0.06f, 1f);

        private static readonly Color Field = new Color(0.66f, 0.13f, 0.12f, 1f);
        private static readonly Color FieldDark = new Color(0.5f, 0.09f, 0.09f, 1f);
        private static readonly Color Gold = new Color(0.98f, 0.76f, 0.3f, 1f);

        private static Sprite Make()
        {
            const int size = 96;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
                float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                // Край клетки виден между фишками: золотая полоса, за ней тёмная линия, дальше красное поле
                Color c;
                if (edge < 0.07f) c = Gold;
                else if (edge < 0.1f) c = FieldDark;
                else c = Color.Lerp(Field, FieldDark, Mathf.Clamp01((0.5f - edge) * 0.6f));
                // Ромб в центре: контур и точка
                float d = Mathf.Abs(u - 0.5f) + Mathf.Abs(v - 0.5f);
                if (d > 0.22f && d < 0.27f) c = Gold;
                if (d < 0.07f) c = Gold;
                // Уголки-треугольники
                float cu = Mathf.Min(u, 1f - u), cv = Mathf.Min(v, 1f - v);
                if (cu > 0.12f && cv > 0.12f && cu + cv < 0.29f) c = Gold;
                texture.SetPixel(x, y, c);
            }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
