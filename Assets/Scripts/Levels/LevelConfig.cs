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

        [Header("Собрать фишки (пусто — цель по очкам). Номер — место фишки в наборе уровня")]
        [SerializeField] private List<CollectGoal> _collectGoals = new List<CollectGoal>();

        [Header("Ковёр: клетки под фишками; цель — убрать фишки со всех (пусто — без ковра)")]
        [SerializeField] private List<BlankTile> _carpetCells = new List<BlankTile>();

        [Header("Сундуки: стоят вместо фишек, ломаются от совпадений рядом; цель — разбить все (пусто — без сундуков)")]
        [SerializeField] private List<ChestCell> _chests = new List<ChestCell>();

        [Header("Кумыс: клетки, где стоят торсыки; цель — довести все до нижней клетки столбца (пусто — без кумыса)")]
        [SerializeField] private List<BlankTile> _dropItems = new List<BlankTile>();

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
        public IReadOnlyList<CollectGoal> CollectGoals => _collectGoals ?? (_collectGoals = new List<CollectGoal>());
        public bool IsCollectLevel => CollectGoals.Count > 0;
        public IReadOnlyList<BlankTile> CarpetCells => _carpetCells ?? (_carpetCells = new List<BlankTile>());
        public IReadOnlyList<ChestCell> Chests => _chests ?? (_chests = new List<ChestCell>());
        public IReadOnlyList<BlankTile> DropItems => _dropItems ?? (_dropItems = new List<BlankTile>());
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