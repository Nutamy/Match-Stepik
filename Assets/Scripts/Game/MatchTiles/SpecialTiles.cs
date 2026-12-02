using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.MatchTiles
{
    /// <summary>Особая фишка вместо обычной. Цвета у неё нет, в линии она не собирается.</summary>
    public enum TileSpecial
    {
        None,
        // Ракета убирает всю строку
        RocketHorizontal,
        // Ракета убирает весь столбец
        RocketVertical,
        // Бомба убирает квадрат 3×3 вокруг себя
        Bomb,
        // Цветная бомба убирает все фишки одного цвета
        ColorBomb,
        // Не фишка, а взрыв от обмена бомбы с ракетой: три строки и три столбца вокруг клетки хода
        BombRocket,
        // Не фишка, а взрыв от обмена двух ракет: строка и столбец через клетку хода
        RocketCross,
        // Не фишка, а взрыв от обмена двух бомб: квадрат 5×5 вокруг клетки хода
        BigBomb,
        // Не фишка, а взрыв от обмена двух цветных бомб: всё поле
        ClearBoard
    }

    /// <summary>Где появится особая фишка (ракета или бомба) и какая.</summary>
    public readonly struct RocketSpawn
    {
        public Vector2Int Cell { get; }
        public TileSpecial Special { get; }

        public RocketSpawn(Vector2Int cell, TileSpecial special)
        {
            Cell = cell;
            Special = special;
        }
    }

    /// <summary>Сработавшая ракета или бомба: откуда и какие клетки убрала (кроме тех, что и так собраны).</summary>
    public readonly struct RocketBlast
    {
        public Vector2Int Origin { get; }
        public TileSpecial Special { get; }
        public List<Vector2Int> Cleared { get; }

        public RocketBlast(Vector2Int origin, TileSpecial special, List<Vector2Int> cleared)
        {
            Origin = origin;
            Special = special;
            Cleared = cleared;
        }
    }

    /// <summary>Что убрать за шаг: собранные клетки, клетки от ракет и бомб, новые особые фишки.</summary>
    public class SpecialResolution
    {
        public HashSet<Vector2Int> Remove { get; } = new HashSet<Vector2Int>();
        public List<RocketSpawn> Spawns { get; } = new List<RocketSpawn>();
        public List<RocketBlast> Blasts { get; } = new List<RocketBlast>();
        // Комбо цветной бомбы с ракетой или бомбой: фишки её цвета, которые сами становятся ракетами или бомбами и срабатывают
        public List<RocketSpawn> Converted { get; } = new List<RocketSpawn>();
        // Ракета или бомба, с которой поменяли цветную бомбу; срабатывает вместе с превращёнными фишками
        public Vector2Int? ComboPartner { get; set; }
    }

    /// <summary>
    /// Чистая логика особых фишек без зависимостей от сцены.
    /// 4 в ряд оставляет на месте одной из фишек ракету поперёк линии,
    /// пересечение линий (T или L) — бомбу в клетке пересечения, 5 в ряд — цветную бомбу.
    /// Особая фишка срабатывает, когда её убирают (другой ракетой или бомбой) или ходят ею:
    /// ракета убирает свою строку или столбец, бомба — квадрат 3×3, цветная бомба — все фишки одного цвета
    /// (цвета фишки, с которой её поменяли, иначе самого частого на поле); задетые особые фишки срабатывают по цепочке.
    /// </summary>
    public static class SpecialTiles
    {
        /// <summary>Бомба убирает клетки не дальше BombRadius по каждой оси: 1 — квадрат 3×3.</summary>
        public const int BombRadius = 1;

        /// <summary>Две бомбы вместе: радиус 2 — квадрат 5×5.</summary>
        public const int BigBombRadius = 2;

        /// <summary>Взрыв от обмена двух особых фишек, а не сама фишка: на поле такой не бывает.</summary>
        public static bool IsPairCombo(TileSpecial special) =>
            special == TileSpecial.BombRocket || special == TileSpecial.RocketCross
            || special == TileSpecial.BigBomb || special == TileSpecial.ClearBoard;

        /// <summary>
        /// Какой общий взрыв дают две особые фишки, поменянные друг с другом; None — особого комбо нет
        /// (цветная бомба с ракетой или бомбой — отдельное комбо с превращением фишек, см. TryFindCombo).
        /// </summary>
        public static TileSpecial PairCombo(TileSpecial a, TileSpecial b)
        {
            if (IsBomb(a) && IsRocket(b) || IsRocket(a) && IsBomb(b)) return TileSpecial.BombRocket;
            if (IsRocket(a) && IsRocket(b)) return TileSpecial.RocketCross;
            if (IsBomb(a) && IsBomb(b)) return TileSpecial.BigBomb;
            if (IsColorBomb(a) && IsColorBomb(b)) return TileSpecial.ClearBoard;
            return TileSpecial.None;
        }

        public static bool IsRocket(TileSpecial special) =>
            special == TileSpecial.RocketHorizontal || special == TileSpecial.RocketVertical;

        public static bool IsBomb(TileSpecial special) => special == TileSpecial.Bomb;

        public static bool IsColorBomb(TileSpecial special) => special == TileSpecial.ColorBomb;

        /// <summary>Ракета или бомба: срабатывает от хода, двойного касания или чужого взрыва.</summary>
        public static bool IsSpecial(TileSpecial special) => special != TileSpecial.None;

        /// <summary>Какая особая фишка получается из группы; None — группа её не даёт.</summary>
        public static TileSpecial SpecialFor(MatchDirection direction)
        {
            switch (direction)
            {
                case MatchDirection.Multiply: return TileSpecial.Bomb;
                case MatchDirection.FiveInARow: return TileSpecial.ColorBomb;
                default: return RocketFor(direction);
            }
        }

        /// <summary>Как SpecialFor(direction), но T или L с прямой линией из 5 тоже даёт цветную бомбу.</summary>
        public static TileSpecial SpecialFor(MatchGroup group) =>
            group.Direction == MatchDirection.Multiply && HasStraightRun(group.Cells, 5)
                ? TileSpecial.ColorBomb
                : SpecialFor(group.Direction);

        private static bool HasStraightRun(List<Vector2Int> cells, int length)
        {
            var set = new HashSet<Vector2Int>(cells);
            foreach (var c in cells)
            {
                // Считаем только от начала отрезка, чтобы не проходить его повторно
                if (!set.Contains(c - Vector2Int.right) && Run(set, c, Vector2Int.right) >= length) return true;
                if (!set.Contains(c - Vector2Int.up) && Run(set, c, Vector2Int.up) >= length) return true;
            }
            return false;
        }

        private static int Run(HashSet<Vector2Int> set, Vector2Int start, Vector2Int step)
        {
            int n = 0;
            for (var c = start; set.Contains(c); c += step) n++;
            return n;
        }

        /// <summary>Какая ракета получается из группы; None — группа ракету не даёт.</summary>
        public static TileSpecial RocketFor(MatchDirection direction)
        {
            // Ракета летит поперёк собранной линии: так она достаёт фишки, которых линия не касалась
            switch (direction)
            {
                case MatchDirection.LongHorizontal: return TileSpecial.RocketVertical;
                case MatchDirection.LongVertical: return TileSpecial.RocketHorizontal;
                default: return TileSpecial.None;
            }
        }

        /// <param name="groups">Собранные группы шага.</param>
        /// <param name="getSpecial">Особая ли фишка в клетке.</param>
        /// <param name="isClearable">Можно ли убрать клетку взрывом (есть подвижная фишка).</param>
        /// <param name="moved">Клетки хода игрока (особая фишка появится там, куда он поставил фишку); в каскаде пусто.</param>
        /// <param name="forced">Особые фишки, которые сработают и без совпадения (игрок сдвинул ракету или бомбу).</param>
        /// <param name="getColor">Цвет обычной фишки (null — пусто или особая фишка); нужен цветной бомбе.</param>
        public static SpecialResolution Resolve(int width, int height, IList<MatchGroup> groups,
            Func<int, int, TileSpecial> getSpecial, Func<int, int, bool> isClearable,
            IList<Vector2Int> moved = null, IList<Vector2Int> forced = null,
            Func<int, int, object> getColor = null)
        {
            var result = new SpecialResolution();
            var spawnCells = new HashSet<Vector2Int>();

            foreach (var group in groups)
            {
                var special = SpecialFor(group);
                if (special != TileSpecial.None && TryPickCell(group.Cells, special, getSpecial, moved, out var cell))
                {
                    result.Spawns.Add(new RocketSpawn(cell, special));
                    spawnCells.Add(cell);
                }

                foreach (var c in group.Cells)
                {
                    if (!spawnCells.Contains(c)) result.Remove.Add(c);
                }
            }

            // Цепочка: каждая убираемая особая фишка убирает свою область, задетые особые фишки тоже срабатывают
            var queue = new Queue<Vector2Int>();
            var fired = new HashSet<Vector2Int>();

            // Комбо: игрок поменял цветную бомбу с ракетой или бомбой — каждая фишка самого частого цвета
            // становится такой же особой фишкой и срабатывает. Цветная бомба идёт первой, чтобы забрать все свои фишки.
            var converted = new Dictionary<Vector2Int, TileSpecial>();
            if (TryFindCombo(forced, getSpecial, out var colorBomb, out var partner))
            {
                var color = PickColor(colorBomb, width, height, getColor);
                foreach (var c in SameColor(colorBomb, color, width, height, getColor))
                {
                    if (spawnCells.Contains(c) || !isClearable(c.x, c.y)) continue;
                    converted[c] = ConvertedSpecial(c, partner);
                }
                result.Remove.Add(colorBomb);
                queue.Enqueue(colorBomb);
                foreach (var m in forced)
                    if (m != colorBomb) result.ComboPartner = m;
            }

            // Комбо двух особых фишек: в клетке хода один общий взрыв, сами фишки отдельно не срабатывают.
            // Бомба + ракета — три строки и три столбца, две ракеты — крест, две бомбы — 5×5, две цветные — всё поле.
            bool bombRocket = TryFindPairCombo(forced, getSpecial, out var comboCenter, out var comboOther, out var pairCombo)
                && converted.Count == 0;
            if (bombRocket)
            {
                converted[comboCenter] = pairCombo;
                fired.Add(comboOther);
                result.Remove.Add(comboCenter);
                queue.Enqueue(comboCenter);
            }

            TileSpecial SpecialAt(Vector2Int c) =>
                converted.TryGetValue(c, out var s) ? s : getSpecial(c.x, c.y);

            foreach (var c in result.Remove)
                if (IsSpecial(SpecialAt(c))) queue.Enqueue(c);
            if (forced != null && !bombRocket)
            {
                foreach (var c in forced)
                {
                    if (!IsSpecial(getSpecial(c.x, c.y)) || spawnCells.Contains(c)) continue;
                    result.Remove.Add(c);
                    queue.Enqueue(c);
                }
            }

            while (queue.Count > 0)
            {
                var origin = queue.Dequeue();
                if (!fired.Add(origin)) continue;

                var special = SpecialAt(origin);
                var cleared = new List<Vector2Int>();
                var area = IsColorBomb(special)
                    ? SameColor(origin, PickColor(origin, width, height, getColor, forced), width, height, getColor)
                    : Area(origin, special, width, height);
                foreach (var c in area)
                {
                    // Только что созданная особая фишка выдерживает взрыв, иначе совпадение рядом с ракетой ничего бы не дало
                    if (c == origin || spawnCells.Contains(c) || !isClearable(c.x, c.y)) continue;
                    if (!result.Remove.Add(c)) continue;
                    cleared.Add(c);
                    if (IsSpecial(SpecialAt(c))) queue.Enqueue(c);
                    if (converted.TryGetValue(c, out var into) && !IsPairCombo(into))
                        result.Converted.Add(new RocketSpawn(c, into));
                }
                result.Blasts.Add(new RocketBlast(origin, special, cleared));
            }

            return result;
        }

        /// <summary>Игрок поменял цветную бомбу с ракетой или обычной бомбой: какая из клеток бомба и что за напарник.</summary>
        public static bool TryFindCombo(IList<Vector2Int> moved, Func<int, int, TileSpecial> getSpecial,
            out Vector2Int colorBomb, out TileSpecial partner)
        {
            colorBomb = default;
            partner = TileSpecial.None;
            if (moved == null || moved.Count != 2 || moved[0] == moved[1]) return false;

            for (int i = 0; i < 2; i++)
            {
                var a = moved[i];
                var b = moved[1 - i];
                var other = getSpecial(b.x, b.y);
                if (!IsColorBomb(getSpecial(a.x, a.y)) || !(IsRocket(other) || IsBomb(other))) continue;
                colorBomb = a;
                partner = other;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Игрок поменял бомбу с ракетой. Центр взрыва — клетка, куда он передвинул фишку (вторая клетка хода),
        /// other — вторая из пары, она исчезает во взрыве, не срабатывая сама.
        /// </summary>
        public static bool TryFindBombRocket(IList<Vector2Int> moved, Func<int, int, TileSpecial> getSpecial,
            out Vector2Int center, out Vector2Int other) =>
            TryFindPairCombo(moved, getSpecial, out center, out other, out var combo) && combo == TileSpecial.BombRocket;

        /// <summary>
        /// Игрок поменял две особые фишки, которые дают общий взрыв (см. PairCombo). Центр — клетка,
        /// куда он передвинул фишку (вторая клетка хода), other — вторая из пары: исчезает во взрыве, не срабатывая сама.
        /// </summary>
        public static bool TryFindPairCombo(IList<Vector2Int> moved, Func<int, int, TileSpecial> getSpecial,
            out Vector2Int center, out Vector2Int other, out TileSpecial combo)
        {
            center = default;
            other = default;
            combo = TileSpecial.None;
            if (moved == null || moved.Count != 2 || moved[0] == moved[1]) return false;

            combo = PairCombo(getSpecial(moved[0].x, moved[0].y), getSpecial(moved[1].x, moved[1].y));
            if (combo == TileSpecial.None) return false;
            center = moved[1];
            other = moved[0];
            return true;
        }

        /// <summary>
        /// Взрыв бомбы с ракетой: строки и столбцы не дальше radius от центра, целиком (без самого центра).
        /// radius 0 — одна строка и один столбец (две ракеты).
        /// Порядок — по времени, когда до клетки долетит ракета (см. BombRocketDistance).
        /// </summary>
        public static List<Vector2Int> Cross(Vector2Int origin, int width, int height, int radius = BombRadius)
        {
            var cells = new List<Vector2Int>();
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                var c = new Vector2Int(x, y);
                if (c == origin) continue;
                if (Mathf.Abs(x - origin.x) <= radius || Mathf.Abs(y - origin.y) <= radius) cells.Add(c);
            }
            cells.Sort((a, b) => BombRocketDistance(a, origin, radius).CompareTo(BombRocketDistance(b, origin, radius)));
            return cells;
        }

        /// <summary>
        /// Сколько клеток пролетит ракета комбо до клетки: ракеты стартуют из строк и столбцов
        /// рядом с центром (не дальше radius), поэтому считаем путь вдоль ближайшей из них.
        /// </summary>
        public static int BombRocketDistance(Vector2Int cell, Vector2Int origin, int radius = BombRadius)
        {
            int dx = Mathf.Abs(cell.x - origin.x);
            int dy = Mathf.Abs(cell.y - origin.y);
            int best = int.MaxValue;
            if (dy <= radius) best = Mathf.Min(best, dx);
            if (dx <= radius) best = Mathf.Min(best, dy);
            return best;
        }

        /// <summary>Всё поле, кроме центра, от ближних к дальним: взрыв двух цветных бомб.</summary>
        public static List<Vector2Int> WholeBoard(Vector2Int origin, int width, int height)
        {
            var cells = new List<Vector2Int>();
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                var c = new Vector2Int(x, y);
                if (c != origin) cells.Add(c);
            }
            cells.Sort((a, b) => Distance(a, origin).CompareTo(Distance(b, origin)));
            return cells;
        }

        /// <summary>Во что превращается фишка цвета в комбо: в бомбу или в ракету, ракеты чередуются шахматкой.</summary>
        public static TileSpecial ConvertedSpecial(Vector2Int cell, TileSpecial partner)
        {
            if (IsBomb(partner)) return TileSpecial.Bomb;
            return (cell.x + cell.y) % 2 == 0 ? TileSpecial.RocketHorizontal : TileSpecial.RocketVertical;
        }

        /// <summary>
        /// Какой цвет убирает цветная бомба: цвет фишки, с которой её поменял игрок,
        /// иначе (двойное касание, чужой взрыв, обмен с особой фишкой) — самый частый цвет на поле.
        /// </summary>
        public static object PickColor(Vector2Int origin, int width, int height,
            Func<int, int, object> getColor, IList<Vector2Int> moved = null)
        {
            if (getColor == null) return null;
            if (moved != null && moved.Contains(origin))
            {
                foreach (var m in moved)
                {
                    if (m == origin) continue;
                    var partner = getColor(m.x, m.y);
                    if (partner != null) return partner;
                }
            }

            // Самый частый цвет; при равенстве — тот, что встретился первым (снизу слева)
            var counts = new Dictionary<object, int>();
            object best = null;
            int bestCount = 0;
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                var color = getColor(x, y);
                if (color == null) continue;
                counts.TryGetValue(color, out int n);
                counts[color] = ++n;
                if (n > bestCount)
                {
                    best = color;
                    bestCount = n;
                }
            }
            return best;
        }

        /// <summary>Все фишки цвета color, от ближних к дальним (без самой бомбы).</summary>
        public static List<Vector2Int> SameColor(Vector2Int origin, object color, int width, int height,
            Func<int, int, object> getColor)
        {
            var cells = new List<Vector2Int>();
            if (color == null || getColor == null) return cells;
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                var c = new Vector2Int(x, y);
                if (c != origin && Equals(getColor(x, y), color)) cells.Add(c);
            }
            cells.Sort((a, b) => Distance(a, origin).CompareTo(Distance(b, origin)));
            return cells;
        }

        /// <summary>Клетки, которые убирает особая фишка, от ближних к дальним (без самой фишки).</summary>
        public static IEnumerable<Vector2Int> Area(Vector2Int origin, TileSpecial special, int width, int height)
        {
            if (IsBomb(special)) return Square(origin, BombRadius, width, height);
            if (special == TileSpecial.BigBomb) return Square(origin, BigBombRadius, width, height);
            if (special == TileSpecial.BombRocket) return Cross(origin, width, height);
            if (special == TileSpecial.RocketCross) return Cross(origin, width, height, 0);
            if (special == TileSpecial.ClearBoard) return WholeBoard(origin, width, height);
            return Line(origin, special, width, height);
        }

        /// <summary>Квадрат вокруг бомбы в пределах поля: сначала соседи по стороне, потом по диагонали.</summary>
        public static IEnumerable<Vector2Int> Square(Vector2Int origin, int radius, int width, int height)
        {
            var cells = new List<Vector2Int>();
            for (int dy = -radius; dy <= radius; dy++)
            for (int dx = -radius; dx <= radius; dx++)
            {
                if (dx == 0 && dy == 0) continue;
                var c = new Vector2Int(origin.x + dx, origin.y + dy);
                if (c.x < 0 || c.y < 0 || c.x >= width || c.y >= height) continue;
                cells.Add(c);
            }
            cells.Sort((a, b) => Distance(a, origin).CompareTo(Distance(b, origin)));
            return cells;
        }

        private static int Distance(Vector2Int a, Vector2Int b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);

        /// <summary>Клетки строки или столбца ракеты, от ближних к дальним (для волны исчезновения).</summary>
        public static IEnumerable<Vector2Int> Line(Vector2Int origin, TileSpecial special, int width, int height)
        {
            bool horizontal = special == TileSpecial.RocketHorizontal;
            int length = horizontal ? width : height;
            int start = horizontal ? origin.x : origin.y;
            for (int d = 1; d < length; d++)
            {
                int a = start - d, b = start + d;
                if (a < 0 && b >= length) yield break;
                if (a >= 0) yield return horizontal ? new Vector2Int(a, origin.y) : new Vector2Int(origin.x, a);
                if (b < length) yield return horizontal ? new Vector2Int(b, origin.y) : new Vector2Int(origin.x, b);
            }
        }

        private static bool TryPickCell(List<Vector2Int> cells, TileSpecial special,
            Func<int, int, TileSpecial> getSpecial, IList<Vector2Int> moved, out Vector2Int cell) =>
            IsBomb(special) && TryPickCrossing(cells, getSpecial, moved, out cell)
            || TryPickSpawnCell(cells, getSpecial, moved, out cell);

        // Бомба встаёт в клетку пересечения: у неё в группе есть соседи и по строке, и по столбцу.
        // Если пересечений несколько (крест из двух T), берём то, куда игрок поставил фишку.
        // Если пересечение занято особой фишкой, бомба встаёт как ракета — в клетку хода или любую свободную.
        private static bool TryPickCrossing(List<Vector2Int> cells, Func<int, int, TileSpecial> getSpecial,
            IList<Vector2Int> moved, out Vector2Int cell)
        {
            var set = new HashSet<Vector2Int>(cells);
            var crossings = new List<Vector2Int>();
            foreach (var c in cells)
            {
                bool inRow = set.Contains(c + Vector2Int.left) || set.Contains(c + Vector2Int.right);
                bool inColumn = set.Contains(c + Vector2Int.down) || set.Contains(c + Vector2Int.up);
                if (inRow && inColumn && getSpecial(c.x, c.y) == TileSpecial.None) crossings.Add(c);
            }

            if (moved != null)
            {
                foreach (var m in moved)
                {
                    if (!crossings.Contains(m)) continue;
                    cell = m;
                    return true;
                }
            }

            if (crossings.Count > 0)
            {
                cell = crossings[0];
                return true;
            }

            cell = default;
            return false;
        }

        // Ход игрока: ракета там, куда он передвинул фишку. Каскад: вторая клетка линии.
        // Клетки с уже готовой особой фишкой пропускаем — она сработает, а новая появится рядом.
        private static bool TryPickSpawnCell(List<Vector2Int> cells, Func<int, int, TileSpecial> getSpecial,
            IList<Vector2Int> moved, out Vector2Int cell)
        {
            if (moved != null)
            {
                foreach (var m in moved)
                {
                    if (cells.Contains(m) && getSpecial(m.x, m.y) == TileSpecial.None)
                    {
                        cell = m;
                        return true;
                    }
                }
            }

            for (int i = 0; i < cells.Count; i++)
            {
                var c = cells[(i + 1) % cells.Count];
                if (getSpecial(c.x, c.y) != TileSpecial.None) continue;
                cell = c;
                return true;
            }

            cell = default;
            return false;
        }
    }
}
