using System;
using System.Collections.Generic;
using System.Threading;
using Animations;
using Audio;
using Game.Board;
using Game.MatchTiles;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Game.Score;
using Game.Tiles;
using UnityEngine;
using Grid = Game.GridSystem.Grid;

namespace GameStateMachine.States
{
    public class RefillGridState : IState, IDisposable
    {
        private CancellationTokenSource _cts;
        private Grid _grid;
        private IStateSwitcher _stateSwitcher;
        private IAnimation _animation;
        private MatchFinder _matchFinder;
        private TilePool _tilePool;
        private readonly Transform _parent;
        private GameProgress _gameProgress;
        private AudioManager _audioManager;
        private GameBoard _gameBoard;
        // Кумыс: торсыки падают с фишками, а дошедшие до низа уходят с поля
        private readonly Game.Drop.DropBoard _drops;
        private readonly UI.FXPool _fxPool;
        
        public RefillGridState(Grid grid, IStateSwitcher stateSwitcher, IAnimation animation, 
            MatchFinder matchFinder, TilePool tilePool, Transform parent, GameProgress gameProgress, AudioManager audioManager, GameBoard gameBoard,
            Game.Drop.DropBoard drops = null, UI.FXPool fxPool = null)
        {
            _drops = drops;
            _fxPool = fxPool;
            _grid = grid;
            _stateSwitcher = stateSwitcher;
            _animation = animation;
            _matchFinder = matchFinder;
            _tilePool = tilePool;
            _parent = parent;
            _gameProgress = gameProgress;
            _audioManager= audioManager;
            _gameBoard = gameBoard;
        }

        public void Enter() => EnterAsync().Forget(LogError);

        // Ошибка внутри хода не должна теряться молча, как было с async void
        private static void LogError(Exception e)
        {
            if (e is OperationCanceledException) return;
            Debug.LogException(e);
        }

        private async UniTask EnterAsync()
        {
            await DropAndRefill();
            if (_stateSwitcher.IsStopped) return;
            // Торсык дошёл до низа: убираем его и снова роняем столбец, пока доходить некому
            while (CollectArrivedDrops())
            {
                await UniTask.Delay(TimeSpan.FromSeconds(DropCollectPause), cancellationToken: _gameBoard.destroyCancellationToken)
                    .SuppressCancellationThrow();
                await DropAndRefill();
                if (_stateSwitcher.IsStopped) return;
            }
            if (_matchFinder.CheckBoardForMatches(_grid))
            {
                // Звук удаления проигрывает RemoveTilesState — здесь не дублируем
                _stateSwitcher.SwichState<RemoveTilesState>();
            }
            else
            {
                // Play sound check game over
                _audioManager.PlayNoMatch();
                await CheckEndGame();
            }
        }

        public void Exit()
        {
            _cts?.Cancel();
        }

        public void Dispose()
        {
            _cts?.Dispose();
        }

        // Скорость падения: базовое время + время на каждую клетку пути
        private const float DropBaseDuration = 0.14f;
        private const float DropPerCell = 0.045f;
        private const float DropMaxDuration = 0.45f;
        // Небольшая волна слева направо
        private const float ColumnStagger = 0.025f;

        /// <summary>
        /// Один проход по столбцам: оставшиеся фишки падают в пустоты, новые появляются над полем
        /// и падают следом. Все движения идут одновременно, ждём только самое долгое.
        /// </summary>
        private async UniTask DropAndRefill()
        {
            _cts?.Dispose();
            _cts = new CancellationTokenSource();
            float longest = 0f;
            bool anyMoved = false;

            for (int x = 0; x < _grid.Width; x++)
            {
                float delay = x * ColumnStagger;
                int spawned = 0;

                for (int y = 0; y < _grid.Height; y++)
                {
                    if (_grid.GetValue(x, y)) continue;

                    // Ищем ближайшую подвижную фишку выше (пустые клетки уровня пропускаем)
                    int from = -1;
                    for (int i = y + 1; i < _grid.Height; i++)
                    {
                        var above = _grid.GetValue(x, i);
                        // Торсык с кумысом падает так же, как фишка
                        if (!Game.Drop.DropBoard.CanFall(above)) continue;
                        from = i;
                        break;
                    }

                    Tile tile;
                    int distance;
                    if (from >= 0)
                    {
                        tile = _grid.GetValue(x, from);
                        _grid.SetValue(x, from, null);
                        distance = from - y;
                    }
                    else
                    {
                        // Новая фишка стартует над полем, каждая следующая в столбце — ещё выше
                        int startY = _grid.Height + spawned;
                        spawned++;
                        tile = _tilePool.GetTile(_grid.GridToWorld(x, startY), _parent);
                        tile.gameObject.SetActive(true);
                        distance = startY - y;
                    }

                    _grid.SetValue(x, y, tile);
                    float duration = Mathf.Min(DropBaseDuration + DropPerCell * distance, DropMaxDuration);
                    _animation.DropTile(tile, _grid.GridToWorld(x, y), duration, delay);
                    longest = Mathf.Max(longest, delay + duration);
                    anyMoved = true;
                }
            }

            if (!anyMoved) return;

            _audioManager.PlayWhoosh();
            await UniTask.Delay(TimeSpan.FromSeconds(longest), cancellationToken: _cts.Token)
                .SuppressCancellationThrow();
            _audioManager.PlayPop();
        }

        // Пауза после того, как торсык ушёл с поля: чтобы было видно, что он засчитан, прежде чем столбец осыплется
        private const float DropCollectPause = 0.22f;

        private bool CollectArrivedDrops()
        {
            if (_drops == null || !_drops.HasItems) return false;
            var arrived = _drops.TakeArrived();
            foreach (var (tile, cell) in arrived)
            {
                var world = _drops.ShowArrived(tile);
                _fxPool?.PlayFX(_gameBoard.transform.TransformPoint(_grid.GridToWorld(cell.x, cell.y)), _gameBoard.transform,
                    UI.KumysSprite.SplashColor, UI.TileFXStyle.FourScale);
                Data.Haptics.Vibrate(Data.Haptics.Medium);
                _audioManager.PlayRemove();
                int goal = _gameProgress.RegisterRemoved(_drops);
                if (goal < 0) continue;
                var target = _gameProgress.CollectTarget?.Invoke(goal);
                if (target.HasValue)
                    UI.CollectFly.Play(_gameBoard.transform, _drops.Icon, world, target.Value, _drops.PieceScale);
            }
            return arrived.Count > 0;
        }

        private async UniTask CheckEndGame()
        {
            if (_gameProgress.CheckGoalScore())
            {
                // Цель набрана: если остались ходы, сначала бонус (ходы → ракеты), потом окно победы
                if (_gameProgress.Moves > 0 && !_gameProgress.IsBonusDone)
                {
                    _stateSwitcher.SwichState<BonusState>();
                    return;
                }
                _audioManager.PlayWin();
                _stateSwitcher.SwichState<WinState>();
            }
            else if (_gameProgress.Moves <= 0)
            {
                _audioManager.PlayLose();
                _stateSwitcher.SwichState<LoseState>();
            }
            else
            {
                // Ходов на поле не осталось — перемешиваем, иначе игрок застрянет
                if (!_gameBoard.HasPossibleMove())
                {
                    _audioManager.PlayWhoosh();
                    await _gameBoard.ShuffleAsync();
                }
                _stateSwitcher.SwichState<PlayerTurnState>();
            }
            
        }
    }
}