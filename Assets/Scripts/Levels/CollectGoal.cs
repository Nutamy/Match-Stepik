using System;
using UnityEngine;

namespace Levels
{
    /// <summary>Цель уровня «собери N фишек»: номер фишки в наборе уровня (TileSetConfig) и сколько собрать.</summary>
    [Serializable]
    public class CollectGoal
    {
        [SerializeField] private int _tileIndex;
        [SerializeField] private int _count;

        public int TileIndex => _tileIndex;
        public int Count => _count;

        public CollectGoal(int tileIndex, int count)
        {
            _tileIndex = tileIndex;
            _count = count;
        }
    }
}
