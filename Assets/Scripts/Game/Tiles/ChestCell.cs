using System;
using UnityEngine;

namespace Game.Tiles
{
    /// <summary>Сундук в раскладке уровня: клетка и сколько ударов выдержит (1 — простой, 2 — с железными ремнями).</summary>
    [Serializable]
    public class ChestCell
    {
        [SerializeField] private int xPosition;
        [SerializeField] private int yPosition;
        [SerializeField, Range(1, 2)] private int strength = 1;

        public int XPosition => xPosition;
        public int YPosition => yPosition;
        public int Strength => strength;
    }
}
