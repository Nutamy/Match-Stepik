using System;
using System.Threading;
using Animations;
using Audio;
using Game.MatchTiles;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Game.Score;
using Game.Tiles;
using UnityEngine;
using Grid = Game.GridSystem.Grid;

namespace GameStateMachine.States
{
    public class SwapTilesState : IState, IDisposable
    {
        private const float ShakeStrength = 0.12f;
        private const float ShakeDuration = 0.3f;

        private CancellationTokenSource _cts;
        private Grid _grid;
        private IStateSwitcher _stateSwitcher;
        private IAnimation _animation;
        private MatchFinder _matchFinder;
        private GameProgress _gameProgress;
        private AudioManager _audioManager;
        private readonly TurnCombo _turnCombo;

        public SwapTilesState(Grid grid, IStateSwitcher stateSwitcher, IAnimation animation, MatchFinder matchFinder, GameProgress gameProgress, AudioManager audioManager, TurnCombo turnCombo)
        {
            _grid = grid;
            _stateSwitcher = stateSwitcher;
            _animation = animation;
            _matchFinder = matchFinder;
            _gameProgress = gameProgress;
            _audioManager = audioManager;
            _turnCombo = turnCombo;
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
            _cts?.Dispose();
            _cts = new CancellationTokenSource();
            _turnCombo.Reset();
            // play sound
            _audioManager.PlayWhoosh();
            // Двойное касание ракеты или бомбы: клетка хода одна, менять нечего — она просто срабатывает
            bool isActivation = _grid.CurrentPosition == _grid.TargetPosition;
            if (!isActivation) await SwapTiles(_grid.CurrentPosition, _grid.TargetPosition);
            // Пока фишки ехали, игрок мог выйти из уровня
            if (_stateSwitcher.IsStopped) return;
            // Ракета или бомба, которую сдвинул игрок, срабатывает и без совпадения
            var moved = new[] { _grid.CurrentPosition, _grid.TargetPosition };
            if (_matchFinder.CheckBoardForMatches(_grid, moved) == false)
            {
                // play sound no match
                _audioManager.PlayNoMatch();
                if (isActivation)
                {
                    _stateSwitcher.SwichState<PlayerTurnState>();
                    return;
                }
                await ShakeSwappedTiles(_grid.CurrentPosition, _grid.TargetPosition);
                if (_stateSwitcher.IsStopped) return;
                await SwapTiles(_grid.TargetPosition, _grid.CurrentPosition);
                _stateSwitcher.SwichState<PlayerTurnState>();
            }
            else
            {
                // play sound match
                _audioManager.PlayMatch();
                // spend move
                _gameProgress.SpendMoves();
                _stateSwitcher.SwichState<RemoveTilesState>();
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

        private async UniTask SwapTiles(Vector2Int current, Vector2Int target)
        {
            var currentTile = _grid.GetValue(current.x, current.y);
            var targetTile = _grid.GetValue(target.x, target.y);
            MoveAnimation(currentTile, target);
            MoveAnimation(targetTile, current);
            
            _grid.SetValue(current.x, current.y, targetTile);
            _grid.SetValue(target.x, target.y, currentTile);
            
            // Раньше вторым аргументом шёл флаг ignoreTimeScale вместо токена — отмены не было
            await UniTask.Delay(TimeSpan.FromSeconds(0.5f), cancellationToken: _cts.Token).SuppressCancellationThrow();
        }

        // Ошибочный ход: обе фишки коротко трясутся поперёк линии обмена, затем возвращаются
        private UniTask ShakeSwappedTiles(Vector2Int current, Vector2Int target)
        {
            var strength = current.x == target.x ? new Vector3(ShakeStrength, 0f, 0f) : new Vector3(0f, ShakeStrength, 0f);
            return UniTask.WhenAll(
                _animation.ShakeTile(_grid.GetValue(current.x, current.y), _grid.GridToWorld(current.x, current.y), strength, ShakeDuration),
                _animation.ShakeTile(_grid.GetValue(target.x, target.y), _grid.GridToWorld(target.x, target.y), strength, ShakeDuration));
        }

        private void MoveAnimation(Tile tileToMove, Vector2Int position)
        {
            _animation.MoveTile(tileToMove, _grid.GridToWorld(position.x, position.y), Ease.OutCubic);
        }
        
        
    }
}