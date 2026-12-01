using System;
using System.Threading;
using Animations;
using Audio;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Game.Score;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace UI
{
    public class EndGamePanelView : MonoBehaviour
    {
        [SerializeField] private GameObject _panel;
        [SerializeField] private RectTransform _window;
        [SerializeField] private Button _closeButton;
        [SerializeField] private TMP_Text _title;
        private IAnimation _animation;
        private AudioManager _audioManager;
        private EndGame _endGame;
        private bool _isWinCondition;
        private bool _isExiting;

        // Окно конца уровня уже на экране: пауза не нужна, «Назад» закрывает окно
        public bool IsShown => _panel != null && _panel.activeSelf;
        // Деревянная кнопка и надпись окна — образец для кнопок паузы
        public Sprite ButtonSprite => _closeButton != null && _closeButton.image != null ? _closeButton.image.sprite : null;
        public TMP_Text TextStyle => _title;

        private const string Win = "Победа!";
        private const string WinLastLevel = "Все уровни пройдены!\nСкоро будут новые";
        private const string Lose = "Ходы закончились";
        private Data.GameData _gameData;

        private void OnEnable()
        {
            Debug.Log("OnEnableEndGamePanel");
            _closeButton.onClick.AddListener(ExitGame);
        }

        private void OnDisable()
        {
            _closeButton.onClick.RemoveListener(ExitGame);
        }

        public async void ShowEndGamePanel(bool isWinCondition)
        {
            Debug.Log("ShowEndGamePanel isWinCondition = " + isWinCondition);
            _isWinCondition = isWinCondition;
            if (_isWinCondition)
            {
                // После последнего уровня продолжения нет — говорим об этом прямо
                _title.text = _gameData != null && _gameData.IsLastLevel ? WinLastLevel : Win;
            }
            else
            {
                _title.text = Lose;
            }

            await StartAnimation();
            if (this == null) return;
            _closeButton.interactable = true;
        }

        private async UniTask StartAnimation()
        {
            Debug.Log("StartAnimation END Game Panel");
            _panel.SetActive(true);
            _audioManager.PlayWhoosh();
            _animation.MoveUI(_window, new Vector3(0, -151f, 0), 0.9f, Ease.InOutBack);
            await UniTask.Delay(TimeSpan.FromSeconds(0.5f), cancellationToken: destroyCancellationToken).SuppressCancellationThrow();
        }

        /// <summary>То же, что кнопка закрытия окна: выход в меню (с открытием следующего уровня после победы).</summary>
        public void Close() => ExitGame();

        private void ExitGame()
        {
            // Второе нажатие запускало повторную выгрузку сцены
            if (_isExiting || !IsShown) return;
            _isExiting = true;
            _closeButton.interactable = false;

            _endGame.End(_isWinCondition);
        }

        [Inject]
        private void Construct(AudioManager audioManager, EndGame endGame, IAnimation animation, Data.GameData gameData)
        {
            _gameData = gameData;
            _animation = animation;
            _audioManager = audioManager;
            _endGame = endGame;
        }
    }
}