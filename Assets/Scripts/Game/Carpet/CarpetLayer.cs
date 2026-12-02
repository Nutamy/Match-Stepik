using System.Collections.Generic;
using UnityEngine;

namespace Game.Carpet
{
    /// <summary>
    /// Ковёр под фишками без сцены: какие клетки ещё покрыты. Клетка очищается, когда убирают фишку на ней
    /// (совпадением, ракетой или бомбой). Цель уровня — очистить все клетки.
    /// </summary>
    public class CarpetLayer
    {
        private readonly HashSet<Vector2Int> _cells = new HashSet<Vector2Int>();

        public int Total { get; private set; }
        public int Remaining => _cells.Count;
        public bool IsCleared => _cells.Count == 0;

        /// <param name="isPlayable">Клетка поля, где бывает фишка (не пустая по раскладке уровня).</param>
        public CarpetLayer(IEnumerable<Vector2Int> cells, int width, int height, System.Func<int, int, bool> isPlayable = null)
        {
            if (cells == null) return;
            foreach (var c in cells)
            {
                if (c.x < 0 || c.y < 0 || c.x >= width || c.y >= height) continue;
                if (isPlayable != null && !isPlayable(c.x, c.y)) continue;
                _cells.Add(c);
            }
            Total = _cells.Count;
        }

        public bool Has(Vector2Int cell) => _cells.Contains(cell);

        /// <summary>Фишку на клетке убрали: ковёр там исчезает. true — клетка была покрыта.</summary>
        public bool Clear(Vector2Int cell) => _cells.Remove(cell);

        public IEnumerable<Vector2Int> Cells => _cells;
    }
}
