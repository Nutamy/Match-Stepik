using Game.Score;
using UI;
using UnityEngine;

namespace GameStateMachine.States
{
    public class WinState : IState
    {
        private EndGamePanelView _endGame;

        public WinState(EndGamePanelView endGame)
        {
            _endGame = endGame;
        }

        public void Enter()
        {
            _endGame.ShowEndGamePanel(true);
            Data.Haptics.Vibrate(Data.Haptics.Strong);
            Debug.Log("Win");
        }

        public void Exit()
        {
            
        }

    }
}