using System.Collections.Generic;
using Game.Tiles;
using UnityEngine;

namespace Levels
{
    [CreateAssetMenu(fileName = "LevelConfig", menuName = "Configs/LevelConfig")]
    public class LevelConfig : ScriptableObject
    {
        [Header("Grid")] 
        [SerializeField] private List<BlankTile> _blankTilesLayout;
        [SerializeField] private int _width;
        [SerializeField] private int _height;        
        
        [Header("Level")]
        [SerializeField] private int _goalScore;
        [SerializeField] private int _moves;
        [SerializeField] private TileSets _tileSets;
        [SerializeField] private int _levelNumber;

        [Header("Stars (0 — посчитать от цели: ×1,3 и ×1,5)")]
        [SerializeField] private int _twoStarScore;
        [SerializeField] private int _threeStarScore;

        public List<BlankTile> BlankTilesLayout => _blankTilesLayout;
        public int Width => _width;
        public int Height => _height;
        public int GoalScore => _goalScore;
        public int Moves => _moves;
        public TileSets TileSets => _tileSets;
        public int LevelNumber => _levelNumber;
        public int TwoStarScore => Game.Score.StarRating.TwoStarScore(_goalScore, _twoStarScore);
        public int ThreeStarScore => Game.Score.StarRating.ThreeStarScore(_goalScore, _threeStarScore);
    }

    public enum TileSets
    {
        Kingdom,
        Setkz03,
        Setkz03_1,
        Setkz04,
        Setkz04_1,
        Setkz05,
        Setkz06,
        Setkz07,
    }
}