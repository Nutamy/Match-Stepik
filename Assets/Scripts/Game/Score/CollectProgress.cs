using System;
using System.Collections.Generic;

namespace Game.Score
{
    /// <summary>
    /// Счётчик цели «собери N фишек»: какие фишки нужны (ключ — цвет фишки, в игре TileConfig) и сколько уже собрано.
    /// Без сцены, чтобы проверять тестами и в симуляторе.
    /// </summary>
    public class CollectProgress
    {
        private readonly List<object> _keys = new List<object>();
        private readonly List<int> _required = new List<int>();
        private readonly List<int> _collected = new List<int>();

        public int Count => _keys.Count;
        public bool HasGoals => _keys.Count > 0;
        public object KeyAt(int index) => _keys[index];
        public int Required(int index) => _required[index];
        public int Collected(int index) => _collected[index];
        public int Remaining(int index) => Math.Max(0, _required[index] - _collected[index]);

        public bool IsDone
        {
            get
            {
                for (int i = 0; i < _keys.Count; i++)
                    if (Remaining(i) > 0) return false;
                return true;
            }
        }

        /// <summary>Доля выполнения 0..1 по всем целям вместе (для шкалы звёзд).</summary>
        public float Share
        {
            get
            {
                int need = 0, have = 0;
                for (int i = 0; i < _keys.Count; i++)
                {
                    need += _required[i];
                    have += Math.Min(_collected[i], _required[i]);
                }
                return need == 0 ? 1f : have / (float)need;
            }
        }

        public void Set(IList<(object Key, int Count)> goals)
        {
            _keys.Clear();
            _required.Clear();
            _collected.Clear();
            if (goals == null) return;
            foreach (var g in goals)
            {
                if (g.Key == null || g.Count <= 0) continue;
                _keys.Add(g.Key);
                _required.Add(g.Count);
                _collected.Add(0);
            }
        }

        /// <summary>Убрана фишка с ключом key. Возвращает номер цели, которой она засчитана; -1 — не нужна (или цель уже собрана).</summary>
        public int Register(object key)
        {
            for (int i = 0; i < _keys.Count; i++)
            {
                if (!Equals(_keys[i], key) || Remaining(i) == 0) continue;
                _collected[i]++;
                return i;
            }
            return -1;
        }
    }
}
