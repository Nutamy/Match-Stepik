using System.Collections.Generic;
using UnityEngine;

namespace Game.Chest
{
    /// <summary>
    /// Сундуки на поле без сцены: где стоят и сколько ударов ещё выдержат. Сундук стоит в клетке вместо фишки,
    /// его нельзя двигать, фишки падают сквозь него. Удар — когда в соседней клетке (сверху, снизу, слева, справа)
    /// убрали фишку: совпадением, ракетой или бомбой. За одну волну удаления сундук получает не больше одного удара.
    /// </summary>
    public class ChestLayer
    {
        public const int MaxStrength = 2;

        private static readonly Vector2Int[] Sides = { Vector2Int.left, Vector2Int.right, Vector2Int.down, Vector2Int.up };

        private readonly Dictionary<Vector2Int, int> _strength = new Dictionary<Vector2Int, int>();

        public int Total { get; private set; }
        public int Remaining => _strength.Count;
        public bool IsCleared => _strength.Count == 0;

        /// <param name="isPlayable">Клетка поля, где бывает фишка (не пустая по раскладке уровня).</param>
        public ChestLayer(IEnumerable<(Vector2Int Cell, int Strength)> chests, int width, int height,
            System.Func<int, int, bool> isPlayable = null)
        {
            if (chests == null) return;
            foreach (var (c, strength) in chests)
            {
                if (c.x < 0 || c.y < 0 || c.x >= width || c.y >= height) continue;
                if (isPlayable != null && !isPlayable(c.x, c.y)) continue;
                _strength[c] = Mathf.Clamp(strength, 1, MaxStrength);
            }
            Total = _strength.Count;
        }

        public bool Has(Vector2Int cell) => _strength.ContainsKey(cell);
        public bool Has(int x, int y) => _strength.ContainsKey(new Vector2Int(x, y));

        /// <summary>Сколько ударов ещё выдержит сундук (0 — сундука нет).</summary>
        public int StrengthAt(Vector2Int cell) => _strength.TryGetValue(cell, out int s) ? s : 0;

        public IEnumerable<KeyValuePair<Vector2Int, int>> Chests => _strength;

        /// <summary>
        /// Волна удаления: removed — клетки, где убрали фишки (и клетки, где из совпадения появилась особая фишка).
        /// Каждый сундук рядом получает один удар. Возвращает задетые сундуки и сколько у них осталось (0 — разбит и убран).
        /// </summary>
        public List<(Vector2Int Cell, int Left)> Hit(IEnumerable<Vector2Int> removed)
        {
            var hits = new List<(Vector2Int, int)>();
            if (removed == null || _strength.Count == 0) return hits;
            var hit = new HashSet<Vector2Int>();
            foreach (var cell in removed)
            foreach (var side in Sides)
            {
                var chest = cell + side;
                if (!_strength.ContainsKey(chest) || !hit.Add(chest)) continue;
                int left = _strength[chest] - 1;
                if (left > 0) _strength[chest] = left;
                else _strength.Remove(chest);
                hits.Add((chest, left));
            }
            return hits;
        }
    }
}
