using System;
using System.Collections.Generic;
using Audio;
using Cysharp.Threading.Tasks;
using Game.Board;
using Game.MatchTiles;
using Game.Score;
using Game.Tiles;
using Localization;
using UI;
using UnityEngine;
using Grid = Game.GridSystem.Grid;

namespace GameStateMachine.States
{
    /// <summary>
    /// Цель набрана, а ходы остались: каждый оставшийся ход превращает случайную фишку в ракету,
    /// потом все ракеты и бомбы на поле срабатывают по очереди. Очки за них идут в счёт и в звёзды.
    /// </summary>
    public class BonusState : IState
    {
        // Больше ракет поле не вмещает красиво; лишние ходы дают очки без ракет
        public const int MaxRockets = 12;
        public const int PointsPerExtraMove = 50;
        private const float ConvertStep = 0.12f;
        private const float FireStep = 0.18f;
        private const float RocketPunch = 0.35f;

        private readonly Grid _grid;
        private readonly IStateSwitcher _stateSwitcher;
        private readonly MatchFinder _matchFinder;
        private readonly GameProgress _gameProgress;
        private readonly AudioManager _audioManager;
        private readonly GameBoard _gameBoard;
        private readonly ScorePopups _scorePopups;
        private readonly Animations.IAnimation _animation;
        private readonly System.Random _random = new System.Random();

        public BonusState(Grid grid, IStateSwitcher stateSwitcher, MatchFinder matchFinder, GameProgress gameProgress,
            AudioManager audioManager, GameBoard gameBoard, ScorePopups scorePopups, Animations.IAnimation animation)
        {
            _grid = grid;
            _stateSwitcher = stateSwitcher;
            _matchFinder = matchFinder;
            _gameProgress = gameProgress;
            _audioManager = audioManager;
            _gameBoard = gameBoard;
            _scorePopups = scorePopups;
            _animation = animation;
        }

        public void Enter() => EnterAsync().Forget(e =>
        {
            if (!(e is OperationCanceledException)) Debug.LogException(e);
        });

        public void Exit() { }

        private async UniTask EnterAsync()
        {
            _gameProgress.MarkBonusDone();
            var token = _gameBoard.destroyCancellationToken;

            var center = _grid.GridToWorld(0, 0) + new Vector3((_grid.Width - 1) / 2f, (_grid.Height - 1) / 2f, 0f);
            _scorePopups.ShowPraise(_gameBoard.transform.TransformPoint(center), Loc.Get("bonus"));
            if (await UniTask.Delay(TimeSpan.FromSeconds(0.6f), cancellationToken: token).SuppressCancellationThrow()) return;

            var cells = BonusRockets.PickCells(_grid.Width, _grid.Height,
                (x, y) => IsPlainTile(_grid.GetValue(x, y)), Mathf.Min(_gameProgress.Moves, MaxRockets), _random);

            foreach (var cell in cells)
            {
                if (_stateSwitcher.IsStopped) return;
                var tile = _grid.GetValue(cell.x, cell.y);
                if (!IsPlainTile(tile)) continue;
                tile.SetSpecial(_random.Next(2) == 0 ? TileSpecial.RocketHorizontal : TileSpecial.RocketVertical);
                _animation.DoPunchAnimate(tile.gameObject, Vector3.one * RocketPunch, 0.25f);
                _audioManager.PlayPop();
                _gameProgress.SpendMoves();
                if (await UniTask.Delay(TimeSpan.FromSeconds(ConvertStep), cancellationToken: token).SuppressCancellationThrow()) return;
            }

            // Ходов больше, чем ракет: остаток — просто очки
            while (_gameProgress.Moves > 0)
            {
                _gameProgress.SpendMoves();
                _gameProgress.AddScore(PointsPerExtraMove);
            }

            if (_stateSwitcher.IsStopped) return;

            // Срабатывают все особые фишки на поле: и бонусные ракеты, и оставшиеся от игры
            var forced = new List<Vector2Int>();
            for (int x = 0; x < _grid.Width; x++)
            for (int y = 0; y < _grid.Height; y++)
            {
                var tile = _grid.GetValue(x, y);
                if (tile != null && tile.IsInteractable && SpecialTiles.IsSpecial(tile.Special)) forced.Add(new Vector2Int(x, y));
            }

            if (forced.Count > 0 && _matchFinder.CheckBoardForMatches(_grid, forced))
            {
                for (int i = 0; i < forced.Count; i++) _matchFinder.StartDelays[forced[i]] = i * FireStep;
                _stateSwitcher.SwichState<RemoveTilesState>();
            }
            else
            {
                _audioManager.PlayWin();
                _stateSwitcher.SwichState<WinState>();
            }
        }

        private static bool IsPlainTile(Tile tile) =>
            tile != null && tile.IsInteractable && tile.Special == TileSpecial.None;
    }

    /// <summary>Выбор клеток под бонусные ракеты (без сцены, для тестов).</summary>
    public static class BonusRockets
    {
        public static List<Vector2Int> PickCells(int width, int height, Func<int, int, bool> isPlain, int count, System.Random random)
        {
            var cells = new List<Vector2Int>();
            if (count <= 0) return cells;
            for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                if (isPlain(x, y)) cells.Add(new Vector2Int(x, y));

            for (int i = cells.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (cells[i], cells[j]) = (cells[j], cells[i]);
            }

            if (count < cells.Count) cells.RemoveRange(count, cells.Count - count);
            return cells;
        }
    }
}
