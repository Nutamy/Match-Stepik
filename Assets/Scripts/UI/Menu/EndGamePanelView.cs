using System;
using Animations;
using Audio;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Game.Score;
using Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace UI
{
    /// <summary>
    /// Окно конца уровня. Победа: звёзды и кнопки «Меню» / «Дальше» (после последнего уровня только «Меню»).
    /// Поражение: «Меню» / «Ещё раз».
    /// </summary>
    public class EndGamePanelView : MonoBehaviour
    {
        [SerializeField] private GameObject _panel;
        [SerializeField] private RectTransform _window;
        [SerializeField] private Button _closeButton;
        [SerializeField] private TMP_Text _title;
        private IAnimation _animation;
        private AudioManager _audioManager;
        private EndGame _endGame;
        private GameProgress _gameProgress;
        private Data.GameData _gameData;
        private bool _isWinCondition;
        private bool _isExiting;

        private Button _secondButton;
        private LocalizedText _secondLabel;
        private Image[] _stars;

        // В координатах окна (картинка 1536×1024): кнопки рядом под заголовком, звёзды на верхней рамке
        private const float ButtonOffsetX = 230f;
        private const float StarsY = 395f;
        private const float StarSize = 230f;
        private const float StarSpacing = 250f;

        // Окно конца уровня уже на экране: пауза не нужна, «Назад» закрывает окно
        public bool IsShown => _panel != null && _panel.activeSelf;
        // Деревянная кнопка и надпись окна — образец для кнопок паузы
        public Sprite ButtonSprite => _closeButton != null && _closeButton.image != null ? _closeButton.image.sprite : null;
        public TMP_Text TextStyle => _title;

        private void OnEnable()
        {
            _closeButton.onClick.AddListener(ExitGame);
        }

        private void OnDisable()
        {
            _closeButton.onClick.RemoveListener(ExitGame);
        }

        public async void ShowEndGamePanel(bool isWinCondition)
        {
            _isWinCondition = isWinCondition;
            bool isLast = _gameData != null && _gameData.IsLastLevel;
            int stars = 0;
            if (_isWinCondition)
            {
                // После последнего уровня продолжения нет — говорим об этом прямо
                _title.text = Loc.Get(isLast ? "end.win_last" : "end.win");
                stars = _gameProgress != null ? _gameProgress.Stars : 1;
                _endGame.RecordWin(stars);
            }
            else
            {
                _title.text = Loc.Get("end.lose");
            }

            SetupButtons(showSecond: !_isWinCondition || !isLast, secondKey: _isWinCondition ? "end.next" : "end.retry");
            SetupStars(_isWinCondition);

            await StartAnimation();
            if (this == null) return;
            _closeButton.interactable = true;
            if (_secondButton != null) _secondButton.interactable = true;
            if (_isWinCondition) await ShowStars(stars);
        }

        // Вторая кнопка — копия кнопки «Меню» рядом с ней
        private void SetupButtons(bool showSecond, string secondKey)
        {
            if (_secondButton == null)
            {
                _secondButton = Instantiate(_closeButton, _closeButton.transform.parent);
                _secondButton.name = "SecondButton";
                _secondButton.onClick.RemoveAllListeners();
                _secondButton.onClick.AddListener(OnSecondButton);
                _secondLabel = _secondButton.GetComponentInChildren<LocalizedText>(true);
            }

            var menuRect = (RectTransform)_closeButton.transform;
            var secondRect = (RectTransform)_secondButton.transform;
            float y = menuRect.anchoredPosition.y;
            menuRect.anchoredPosition = new Vector2(showSecond ? -ButtonOffsetX : 0f, y);
            secondRect.anchoredPosition = new Vector2(ButtonOffsetX, y);
            _secondButton.gameObject.SetActive(showSecond);
            _secondButton.interactable = false;
            if (_secondLabel != null) _secondLabel.Key = secondKey;
        }

        private void SetupStars(bool visible)
        {
            if (_stars == null)
            {
                _stars = new Image[StarRating.MaxStars];
                for (int i = 0; i < _stars.Length; i++)
                {
                    var image = UiSprites.CreateImage(_window, "Star" + (i + 1), UiSprites.StarEmpty, Color.white);
                    image.rectTransform.sizeDelta = new Vector2(StarSize, StarSize);
                    // Средняя звезда чуть выше и крупнее — как корона над окном
                    float lift = i == 1 ? 40f : 0f;
                    image.rectTransform.anchoredPosition = new Vector2((i - 1) * StarSpacing, StarsY + lift);
                    if (i == 1) image.rectTransform.sizeDelta *= 1.15f;
                    image.raycastTarget = false;
                    _stars[i] = image;
                }
            }

            foreach (var star in _stars)
            {
                star.sprite = UiSprites.StarEmpty;
                star.gameObject.SetActive(visible);
                star.transform.localScale = Vector3.one;
            }
        }

        // Заработанные звёзды загораются по одной
        private async UniTask ShowStars(int count)
        {
            for (int i = 0; i < count && i < _stars.Length; i++)
            {
                if (this == null) return;
                var star = _stars[i];
                star.sprite = UiSprites.StarFull;
                star.transform.localScale = Vector3.one * 0.3f;
                _ = star.transform.DOScale(1f, 0.35f).SetEase(Ease.OutBack).SetLink(star.gameObject);
                _audioManager.PlayPop();
                if (await UniTask.Delay(TimeSpan.FromSeconds(0.3f), cancellationToken: destroyCancellationToken)
                        .SuppressCancellationThrow()) return;
            }
        }

        private async UniTask StartAnimation()
        {
            _panel.SetActive(true);
            _audioManager.PlayWhoosh();
            _animation.MoveUI(_window, new Vector3(0, -151f, 0), 0.9f, Ease.InOutBack);
            await UniTask.Delay(TimeSpan.FromSeconds(0.5f), cancellationToken: destroyCancellationToken).SuppressCancellationThrow();
        }

        /// <summary>То же, что кнопка «Меню»: выход в меню.</summary>
        public void Close() => ExitGame();

        private void ExitGame()
        {
            // Второе нажатие запускало повторную выгрузку сцены
            if (!BeginExit()) return;
            _endGame.End(_isWinCondition);
        }

        private void OnSecondButton()
        {
            if (!BeginExit()) return;
            if (_isWinCondition) _endGame.NextLevel();
            else _endGame.Restart();
        }

        private bool BeginExit()
        {
            if (_isExiting || !IsShown) return false;
            _isExiting = true;
            _closeButton.interactable = false;
            if (_secondButton != null) _secondButton.interactable = false;
            return true;
        }

        [Inject]
        private void Construct(AudioManager audioManager, EndGame endGame, IAnimation animation, Data.GameData gameData,
            GameProgress gameProgress)
        {
            _gameData = gameData;
            _gameProgress = gameProgress;
            _animation = animation;
            _audioManager = audioManager;
            _endGame = endGame;
        }
    }
}
