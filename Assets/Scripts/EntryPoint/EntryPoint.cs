using Animations;
using Audio;
using Data;
using Game.MatchTiles;
using Game.Board;
using Game.GridSystem;
using Game.Score;
using Game.Tiles;
using Game.Utils;
using GameStateMachine;
using Levels;
using ResourcesLoading;
using SceneLoading;
using UI;
using UnityEngine;
using VContainer;
using VContainer.Unity;
using System.Threading;
using Cysharp.Threading.Tasks;
using Grid = Game.GridSystem.Grid;

namespace EntryPoint
{
    // Используем IAsyncStartable для поддержки async/await при старте
    public class EntryPoint : IAsyncStartable, System.IDisposable
    {
        private LevelConfig _levelConfig;
        private readonly BlankTileSetup _blankTileSetup;
        private readonly GameBoard _gameBoard;
        private readonly GameData _gameData;
        private StateMachine _stateMachine;
        private Game.Tutorial.LevelTutorial _tutorial;
        private Game.Carpet.CarpetBoard _carpet;
        private Game.Chest.ChestBoard _chests;
        private Game.Drop.DropBoard _drops;
        private readonly Grid _grid;
        private readonly IAnimation _animation;
        private readonly MatchFinder _matchFinder;
        private readonly TilePool _tilePool;
        private readonly GameProgress _gameProgress;
        private readonly ScoreCalculator _scoreCalculator;
        private readonly AudioManager _audioManager;
        private readonly IAsyncSceneLoading _sceneLoading;
        private readonly EndGamePanelView _endGame;
        private readonly GameDebug _gameDebug;
        private readonly GameResourcesLoader _gameResourcesLoader;
        private readonly SetupCamera _setupCamera;
        private readonly FXPool _fxPool;
        private readonly ScorePopups _scorePopups;

        private bool _isDebuging = false;

        public EntryPoint(
            BlankTileSetup blankTileSetup,
            GameBoard gameBoard,
            GameData gameData,
            Grid grid,
            IAnimation animation,
            MatchFinder matchFinder,
            TilePool tilePool,
            GameProgress gameProgress,
            ScoreCalculator scoreCalculator,
            AudioManager audioManager,
            IAsyncSceneLoading sceneLoading,
            EndGamePanelView endGame,
            GameDebug gameDebug,
            GameResourcesLoader gameResourcesLoader,
            SetupCamera setupCamera,
            FXPool fxPool,
            ScorePopups scorePopups)
        {
            _blankTileSetup = blankTileSetup;
            _gameBoard = gameBoard;
            _gameData = gameData;
            _grid = grid;
            _animation = animation;
            _matchFinder = matchFinder;
            _tilePool = tilePool;
            _gameProgress = gameProgress;
            _scoreCalculator = scoreCalculator;
            _audioManager = audioManager;
            _sceneLoading = sceneLoading;
            _endGame = endGame;
            _gameDebug = gameDebug;
            _gameResourcesLoader = gameResourcesLoader;
            _setupCamera = setupCamera;
            _fxPool = fxPool;
            _scorePopups = scorePopups;
        }

        // VContainer вызовет этот метод автоматически при старте сцены
        public async UniTask StartAsync(CancellationToken cancellation)
        {
            try
            {
                await StartLevel();
            }
            catch (System.Exception e)
            {
                // Уровень не собрался (не загрузились фишки и т.п.) — назад в меню вместо вечной загрузки
                _audioManager.StopMusic();
                await _sceneLoading.ReturnToMenuAfterError(e);
                _audioManager.PlayMenuMusic();
            }
        }

        // VContainer вызывает при выгрузке сцены уровня
        public void Dispose()
        {
            _stateMachine?.Dispose();
            _tutorial?.Dispose();
            _tutorial = null;
            _stateMachine = null;
        }

        private async UniTask StartLevel()
        {
            _levelConfig = _gameData.CurrentLevel;

            // 1. ЖДЕМ ЗАГРУЗКУ РЕСУРСОВ
            // Это критически важно для Android, чтобы не спавнить пустые объекты
            await _gameResourcesLoader.Load();

            // 2. ИНИЦИАЛИЗАЦИЯ ДАННЫХ
            // Теперь ресурсы в Loader гарантированно есть, и TilePool их увидит
            _tilePool.SetCurrentLevelData(_levelConfig);

            if (_isDebuging)
            {
                _gameDebug.ShowDebug(_gameBoard.transform);
            }

            // 3. НАСТРОЙКА СЕТКИ И ГЕЙМПЛЕЯ
            _grid.SetupGrid(_levelConfig.Width, _levelConfig.Height);
            // Пороги звёзд до загрузки уровня: шкала очков строится по ним при первом обновлении
            _gameProgress.SetStarScores(_levelConfig.TwoStarScore, _levelConfig.ThreeStarScore);
            // Цели «собери N фишек»: номер в наборе уровня → сама фишка (TileConfig)
            var collectGoals = new System.Collections.Generic.List<(object, int)>();
            var tileSet = _gameResourcesLoader.LoadedConfig;
            foreach (var goal in _levelConfig.CollectGoals)
            {
                if (tileSet == null || goal.TileIndex < 0 || goal.TileIndex >= tileSet.Set.Count)
                {
                    Debug.LogError($"Level {_levelConfig.LevelNumber}: collect goal tile {goal.TileIndex} is not in the tile set");
                    continue;
                }
                collectGoals.Add((tileSet.Set[goal.TileIndex], goal.Count));
            }
            // Ковёр: куски под фишками; очистить весь ковёр — тоже цель уровня (засчитывается как «собери»)
            var carpetCells = new System.Collections.Generic.List<Vector2Int>();
            foreach (var c in _levelConfig.CarpetCells) carpetCells.Add(new Vector2Int(c.XPosition, c.YPosition));
            _carpet = carpetCells.Count == 0 ? null : new Game.Carpet.CarpetBoard(_gameBoard.transform, _grid, carpetCells,
                // Пустые клетки раскладки ковра не получают (BlankTileSetup ещё не заполнен)
                (x, y) => !System.Linq.Enumerable.Any(_levelConfig.BlankTilesLayout, b => b.XPosition == x && b.YPosition == y));
            if (_carpet != null && _carpet.HasCarpet) collectGoals.Add((_carpet, _carpet.Total));
            // Сундуки: стоят в сетке вместо фишек с самого начала; разбить все — цель уровня
            var chestCells = new System.Collections.Generic.List<(Vector2Int, int)>();
            foreach (var c in _levelConfig.Chests) chestCells.Add((new Vector2Int(c.XPosition, c.YPosition), c.Strength));
            _chests = chestCells.Count == 0 ? null : new Game.Chest.ChestBoard(_gameBoard.transform, _grid, chestCells,
                (x, y) => !System.Linq.Enumerable.Any(_levelConfig.BlankTilesLayout, b => b.XPosition == x && b.YPosition == y));
            if (_chests != null && _chests.HasChests) collectGoals.Add((_chests, _chests.Total));
            // Кумыс: торсыки стоят в сетке с самого начала; довести все до нижней клетки столбца — цель уровня
            var dropCells = new System.Collections.Generic.List<Vector2Int>();
            foreach (var c in _levelConfig.DropItems) dropCells.Add(new Vector2Int(c.XPosition, c.YPosition));
            _drops = dropCells.Count == 0 ? null : new Game.Drop.DropBoard(_gameBoard.transform, _grid, dropCells,
                (x, y) => !System.Linq.Enumerable.Any(_levelConfig.BlankTilesLayout, b => b.XPosition == x && b.YPosition == y));
            if (_drops != null && _drops.HasItems) collectGoals.Add((_drops, _drops.Total));
            _gameProgress.SetCollectGoals(collectGoals);
            _gameProgress.LoadLevelConfig(_levelConfig.GoalScore, _levelConfig.Moves);

            _blankTileSetup.SetupBlanks(_levelConfig);
            _setupCamera.SetCamera(_grid.Width, _grid.Height, true);

            // Обучение на уровнях 1–3 (рука показывает ход в первый ход уровня)
            _tutorial = new Game.Tutorial.LevelTutorial(_levelConfig.LevelNumber, _grid, _gameBoard,
                _endGame != null ? _endGame.TextStyle : null, _levelConfig.IsCollectLevel, _carpet != null && _carpet.HasCarpet,
                _chests != null && _chests.HasChests, _drops != null && _drops.HasItems);

            // 4. ЗАПУСК СТЕЙТ-МАШИНЫ
            _stateMachine = new StateMachine(
                _gameBoard,
                _grid,
                _animation,
                _matchFinder,
                _tilePool,
                _gameProgress,
                _scoreCalculator,
                _audioManager,
                _endGame,
                _fxPool,
                _scorePopups,
                _tutorial,
                _carpet,
                _chests,
                _drops);

            // 5. ЗАВЕРШЕНИЕ ЗАГРУЗКИ
            // Прячем экран загрузки только когда всё готово
            _sceneLoading.LoadingDone(true);
        }
    }
}