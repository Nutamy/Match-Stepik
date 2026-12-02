using TMPro;
using Levels;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace UI.Menu
{
    public class StartLevelButton : MonoBehaviour
    {
        [SerializeField] private TMP_Text _levelText;
        [SerializeField] private Button _levelButton;

        private LevelConfig _myLevelConfig;
        private StartGame _startGame;

        // Публичное свойство, если вдруг понадобится извне
        // Шрифт и картинка кнопки — образец для окна выхода в меню
        public TMP_Text LabelStyle => _levelText;
        public Sprite Sprite => _levelButton != null && _levelButton.image != null ? _levelButton.image.sprite : null;

        public int LevelNumber => _myLevelConfig != null ? _myLevelConfig.LevelNumber : 0;

        private void OnEnable()
        {
            _levelButton.onClick.AddListener(OnButtonClick);
        }

        private void OnDisable()
        {
            _levelButton.onClick.RemoveListener(OnButtonClick);
        }

        // Метод инициализации кнопки данными
        public void Init(LevelConfig config, int currentProgressLevel)
        {
            _myLevelConfig = config;

            if (_myLevelConfig == null)
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);
            _levelText.text = _myLevelConfig.LevelNumber.ToString();

            // Кнопка активна, если номер уровня меньше или равен прогрессу игрока
            _levelButton.interactable = _myLevelConfig.LevelNumber <= currentProgressLevel;
            // Закрытый уровень на карте — плотная серая табличка: полупрозрачная просвечивала бы фоном
            var colors = _levelButton.colors;
            colors.disabledColor = new Color(0.62f, 0.62f, 0.66f, 1f);
            _levelButton.colors = colors;

            // Под пройденным уровнем — его лучший результат звёздами
            int stars = Data.LevelStars.Get(_myLevelConfig.LevelNumber);
            bool passed = _myLevelConfig.LevelNumber < currentProgressLevel || stars > 0;
            ShowStars(passed ? stars : -1);
        }

        private UnityEngine.UI.Image[] _stars;

        /// <param name="count">Сколько звёзд золотые; -1 — ряд звёзд не показывать.</param>
        private void ShowStars(int count)
        {
            if (count < 0)
            {
                if (_stars != null) foreach (var s in _stars) s.gameObject.SetActive(false);
                return;
            }

            // Кнопка 250×350, а дерево на картинке ~220×130 по центру: звёзды садятся на нижний край дерева
            // и не шире самой кнопки, чтобы не заезжать на соседний уровень
            var rect = (RectTransform)transform;
            float width = rect.rect.width > 0f ? rect.rect.width : 250f;
            float starSize = width * 0.26f;
            if (_stars == null)
            {
                _stars = new UnityEngine.UI.Image[Game.Score.StarRating.MaxStars];
                for (int i = 0; i < _stars.Length; i++)
                {
                    var image = UI.UiSprites.CreateImage(transform, "Star" + (i + 1), UI.UiSprites.StarEmpty, Color.white);
                    var r = image.rectTransform;
                    r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
                    r.sizeDelta = Vector2.one * starSize;
                    r.anchoredPosition = new Vector2((i - 1) * starSize * 1.05f, -width * 0.26f + (i == 1 ? -width * 0.03f : 0f));
                    image.raycastTarget = false;
                    _stars[i] = image;
                }
            }

            for (int i = 0; i < _stars.Length; i++)
            {
                _stars[i].sprite = i < count ? UI.UiSprites.StarFull : UI.UiSprites.StarEmpty;
                _stars[i].gameObject.SetActive(true);
            }
        }

        private void OnButtonClick()
        {
            if (_myLevelConfig != null && _startGame != null)
            {
                Debug.Log($"[StartLevelButton] Starting level: {_myLevelConfig.LevelNumber}");
                _startGame.Start(_myLevelConfig);
            }
        }

        [Inject]
        private void Construct(StartGame startGame)
        {
            _startGame = startGame;
        }
    }
}