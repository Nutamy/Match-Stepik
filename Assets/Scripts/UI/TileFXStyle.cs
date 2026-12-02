using Game.MatchTiles;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Чистая логика вспышки при сборе фишек: цвет берётся у фишки,
    /// у крупных совпадений (4, 5 в ряд, пересечение) — дополнительный большой взрыв.
    /// </summary>
    public static class TileFXStyle
    {
        // Обычная вспышка над каждой фишкой
        public const float TileScale = 1f;

        // Размер большого взрыва в центре группы
        public const float FourScale = 1.7f;
        public const float CrossScale = 2.1f;
        public const float FiveScale = 2.5f;
        // Взрыв бомбы накрывает её квадрат 3×3
        public const float BombScale = 3.2f;
        // Бомба взрывается через столько секунд после того, как её задело или ею сходили
        public const float BombFuse = 0.12f;
        // Вспышка цветной бомбы в её клетке
        public const float ColorBombScale = 2.8f;
        // Комбо цветной бомбы: после последней превращённой фишки пауза, чтобы игрок увидел поле из ракет или бомб...
        public const float ComboAutoFireDelay = 0.5f;
        // ...затем они срабатывают по очереди с таким шагом
        public const float ComboFireStagger = 0.12f;
        // Две бомбы: взрыв на квадрат 5×5, фишки исчезают кольцами от центра с таким шагом
        public const float BigBombScale = 5f;
        public const float BigBombRingStep = 0.08f;
        // Две цветные бомбы: бомба крутится столько секунд, потом поле исчезает волной от клетки хода
        public const float ClearBoardLead = 0.45f;
        public const float ClearBoardScale = 4f;
        public const float ClearBoardRingStep = 0.05f;
        // Тряска камеры на взрывах (в единицах мира, клетка = 1): бомба и две ракеты — слабая, большие комбо — сильнее
        public const float ShakeDuration = 0.12f;
        public const float ShakeSmall = 0.06f;
        public const float ShakeBig = 0.12f;

        /// <summary>Нужен ли группе большой взрыв.</summary>
        public static bool IsBig(MatchDirection direction) => BigScale(direction) > TileScale;

        /// <summary>Во сколько раз большой взрыв больше обычной вспышки; 1 — большого взрыва нет.</summary>
        public static float BigScale(MatchDirection direction)
        {
            switch (direction)
            {
                case MatchDirection.LongHorizontal:
                case MatchDirection.LongVertical:
                    return FourScale;
                case MatchDirection.Multiply:
                    return CrossScale;
                case MatchDirection.FiveInARow:
                    return FiveScale;
                default:
                    return TileScale;
            }
        }

        /// <summary>
        /// Окрашивает исходный цвет частицы в цвет фишки: RGB умножается, прозрачность остаётся как в префабе.
        /// </summary>
        public static Color Tint(Color baseColor, Color tileColor)
        {
            return new Color(baseColor.r * tileColor.r, baseColor.g * tileColor.g, baseColor.b * tileColor.b, baseColor.a);
        }
    }
}
