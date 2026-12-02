using System.Collections.Generic;
using UnityEngine;

namespace UI.Menu
{
    /// <summary>
    /// Раскладка карты уровней: уровни идут змейкой снизу вверх, между ними тропинка из точек.
    /// Координаты — в единицах холста эталонной ширины <see cref="ReferenceWidth"/>:
    /// x от центра карты, y от её нижнего края.
    /// </summary>
    public static class LevelMapLayout
    {
        public const float ReferenceWidth = 1080f;
        // Шаг между уровнями по высоте: табличка с номером ~130 и звёзды под ней помещаются с запасом
        public const float Step = 330f;
        // Снизу место, чтобы первый уровень не лежал на краю экрана
        public const float BottomPad = 360f;
        // Сверху табличка «Скоро новые уровни» и место под кнопкой настроек
        public const float TopPad = 780f;
        // Насколько далеко уровень отходит от середины (доля ширины): кнопка 250 не выходит за край и на узком экране
        public const float Amplitude = 0.27f;
        // Изгиб змейки: на сколько радиан поворачивает синус от уровня к уровню
        private const float Bend = 1.1f;

        // Точки тропинки не заходят под табличку уровня: она ~220×130, со звёздами ниже
        public static readonly Vector2 NodeClearance = new Vector2(160f, 135f);
        public const float DotSpacing = 40f;

        public static float ContentHeight(int count) =>
            count <= 0 ? BottomPad + TopPad : BottomPad + (count - 1) * Step + TopPad;

        /// <summary>Доля ширины от центра (−Amplitude…+Amplitude) для уровня с индексом index (с нуля).</summary>
        public static float NodeX(int index) => Amplitude * Mathf.Sin(index * Bend);

        public static float NodeY(int index) => BottomPad + index * Step;

        public static Vector2 NodePosition(int index) => new Vector2(NodeX(index) * ReferenceWidth, NodeY(index));

        /// <summary>
        /// Место таблички «Скоро новые уровни» над последним уровнем.
        /// Чуть левее середины: справа вверху экрана кнопка «Настройки».
        /// </summary>
        public static Vector2 SignPosition(int count) => new Vector2(-0.14f * ReferenceWidth, NodeY(count - 1) + Step * 1.1f);

        /// <summary>
        /// Точки тропинки от уровня from до from+1 по плавной кривой через соседние уровни.
        /// Точки, попавшие под таблички уровней, пропускаются.
        /// </summary>
        public static List<Vector2> PathDots(int from, int count)
        {
            var dots = new List<Vector2>();
            if (from < 0 || from + 1 >= count) return dots;

            Vector2 p0 = NodePosition(Mathf.Max(from - 1, 0));
            Vector2 p1 = NodePosition(from);
            Vector2 p2 = NodePosition(from + 1);
            Vector2 p3 = NodePosition(Mathf.Min(from + 2, count - 1));

            // Идём по кривой мелкими шагами и ставим точку через каждые DotSpacing пройденного пути
            const int samples = 200;
            float travelled = DotSpacing / 2f;
            Vector2 previous = p1;
            for (int i = 1; i <= samples; i++)
            {
                Vector2 point = CatmullRom(p0, p1, p2, p3, i / (float)samples);
                travelled += Vector2.Distance(previous, point);
                previous = point;
                if (travelled < DotSpacing) continue;
                travelled -= DotSpacing;
                if (UnderNode(point, p1) || UnderNode(point, p2)) continue;
                dots.Add(point);
            }
            return dots;
        }

        private static bool UnderNode(Vector2 point, Vector2 node)
        {
            float dx = (point.x - node.x) / NodeClearance.x;
            float dy = (point.y - node.y) / NodeClearance.y;
            return dx * dx + dy * dy < 1f;
        }

        private static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3);
        }

        /// <summary>
        /// Сдвиг содержимого прокрутки (верх содержимого к верху окна), при котором уровень index стоит
        /// на доле anchor высоты окна снизу. Не выходит за края карты.
        /// </summary>
        public static float ScrollOffset(int index, int count, float viewportHeight, float anchor = 0.35f)
        {
            float height = ContentHeight(count);
            float max = Mathf.Max(0f, height - viewportHeight);
            float offset = height - NodeY(index) - viewportHeight * (1f - anchor);
            return Mathf.Clamp(offset, 0f, max);
        }
    }
}
