using System;
using System.Collections.Generic;
using System.Linq;
using Animations;
using Audio;
using Game.MatchTiles;
using Game.Board;
using Game.GridSystem;
using Game.Score;
using Game.Tiles;
using Game.Tutorial;
using GameStateMachine.States;
using UI;

namespace GameStateMachine
{
    public class StateMachine : IStateSwitcher, IDisposable
    {
        private List<IState> _states;
        private IState _currentState;
        private GameBoard _gameBoard;
        private Grid _grid;
        private IAnimation _animation;
        private MatchFinder _matchFinder;
        private TilePool _tilePool;
        private GameProgress _gameProgress;
        private ScoreCalculator _scoreCalculator;
        private AudioManager _audioManager;
        private EndGamePanelView _endGame;
        private FXPool _fxPool;

        public StateMachine(GameBoard gameBoard, Grid grid, IAnimation animation, MatchFinder matchFinder, TilePool tilePool, GameProgress gameProgress, ScoreCalculator scoreCalculator, AudioManager audioManager, EndGamePanelView endGame, FXPool fxPool, ScorePopups scorePopups,
            LevelTutorial tutorial = null, Game.Carpet.CarpetBoard carpet = null,
            Game.Chest.ChestBoard chests = null, Game.Drop.DropBoard drops = null)
        {
            _gameBoard = gameBoard;
            _grid = grid;
            _animation = animation;
            _matchFinder = matchFinder;
            _tilePool = tilePool;
            _gameProgress = gameProgress;
            _scoreCalculator = scoreCalculator;
            _audioManager = audioManager;
            _endGame = endGame;
            _fxPool = fxPool;
            var turnCombo = new TurnCombo();
            _states = new List<IState>()
            {
                new PrepareState(this, _gameBoard),
                new PlayerTurnState(_grid, this, _animation, _audioManager, _gameBoard, tutorial),
                new SwapTilesState(_grid, this, _animation, _matchFinder, _gameProgress, _audioManager, turnCombo),
                new RemoveTilesState(_grid, this, _animation, _matchFinder, _scoreCalculator, _audioManager, _fxPool, _gameBoard, scorePopups, turnCombo, _gameProgress, carpet, chests),
                new RefillGridState(_grid, this, _animation, _matchFinder, _tilePool, _gameBoard.transform, _gameProgress, _audioManager, _gameBoard, drops, _fxPool),
                new BonusState(_grid, this, _matchFinder, _gameProgress, _audioManager, _gameBoard, scorePopups, _animation),
                new WinState(_endGame),
                new LoseState(_endGame)
            };
            _currentState = _states[0];
            _currentState.Enter();
        }

        /// <summary>Уровень выгружается: машина больше не переключает состояния.</summary>
        public bool IsStopped { get; private set; }

        public void SwichState<T>() where T : IState
        {
            // Ход, начатый до выхода из уровня, может закончиться уже после выгрузки сцены — дальше не идём
            if (IsStopped) return;
            var state = _states.FirstOrDefault(state => state is T);
            _currentState.Exit();
            _currentState = state;
            _currentState?.Enter();
        }

        /// <summary>
        /// Выход из уровня (пауза → «Заново» / «В меню», конец уровня): отключаем ввод и подписки.
        /// Иначе ввод прошлого уровня продолжает ловить касания и обращается к уничтоженной камере.
        /// </summary>
        public void Dispose()
        {
            if (IsStopped) return;
            IsStopped = true;
            _currentState?.Exit();
            foreach (var state in _states)
            {
                if (state is IDisposable disposable) disposable.Dispose();
            }
        }
    }
}