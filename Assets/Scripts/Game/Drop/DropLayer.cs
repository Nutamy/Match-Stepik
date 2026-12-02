using System.Collections.Generic;
using UnityEngine;

namespace Game.Drop
{
    /// <summary>
    /// Кумыс на поле без сцены: где торсыки стоят в начале, где низ каждого столбца и сколько уже доведено.
    /// Торсык стоит в клетке вместо фишки: его не двигают, не собирают в линию и не взрывают, но он падает
    /// вместе с фишками (и сквозь пустые клетки и сундуки, как они). Дошёл до нижней клетки столбца — засчитан и убран.
    /// </summary>
    public class DropLayer
    {
        private readonly List<Vector2Int> _start = new List<Vector2Int>();
        // Нижняя клетка поля в каждом столбце (−1 — в столбце нет клеток)
        private readonly int[] _bottom;
        private readonly int _width;

        public int Total => _start.Count;
        public int Collected { get; private set; }
        public int Remaining => Total - Collected;
        public bool IsDone => Collected >= Total;
        public IReadOnlyList<Vector2Int> Start => _start;

        /// <param name="isPlayable">Клетка поля, где бывает фишка (не пустая по раскладке уровня).</param>
        public DropLayer(IEnumerable<Vector2Int> cells, int width, int height, System.Func<int, int, bool> isPlayable = null)
        {
            _width = width;
            _bottom = new int[width];
            for (int x = 0; x < width; x++)
            {
                _bottom[x] = -1;
                for (int y = 0; y < height; y++)
                {
                    if (isPlayable != null && !isPlayable(x, y)) continue;
                    _bottom[x] = y;
                    break;
                }
            }

            if (cells == null) return;
            foreach (var c in cells)
            {
                if (c.x < 0 || c.y < 0 || c.x >= width || c.y >= height) continue;
                if (isPlayable != null && !isPlayable(c.x, c.y)) continue;
                // Торсык, который уже стоит внизу, сразу был бы засчитан: такую раскладку не берём
                if (c.y == _bottom[c.x] || _start.Contains(c)) continue;
                _start.Add(c);
            }
        }

        /// <summary>Нижняя клетка столбца x (−1 — столбца нет).</summary>
        public int Bottom(int x) => x >= 0 && x < _width ? _bottom[x] : -1;

        public bool IsBottom(int x, int y) => y >= 0 && Bottom(x) == y;

        /// <summary>Клетки, где торсык уже стоит на нижней клетке своего столбца. isItem — в клетке торсык.</summary>
        public List<Vector2Int> Arrived(System.Func<int, int, bool> isItem)
        {
            var arrived = new List<Vector2Int>();
            for (int x = 0; x < _width; x++)
            {
                int y = _bottom[x];
                if (y >= 0 && isItem(x, y)) arrived.Add(new Vector2Int(x, y));
            }
            return arrived;
        }

        /// <summary>Торсык доведён до низа и убран с поля.</summary>
        public void Collect()
        {
            if (Collected < Total) Collected++;
        }

        /// <summary>Новая партия: ничего не доведено.</summary>
        public void Reset() => Collected = 0;
    }
}
