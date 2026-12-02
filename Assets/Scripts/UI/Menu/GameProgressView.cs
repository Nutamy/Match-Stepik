using Animations;
using DG.Tweening;
using Game.Score;
using TMPro;
using UnityEngine;
using VContainer;

namespace UI.Menu
{
    public class GameProgressView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _score;
        [SerializeField] private TMP_Text _goalScore;
        [SerializeField] private TMP_Text _moves;

        public TMP_Text ScoreText => _score;

        private GameProgress _gameProgress;
        private IAnimation _animation;
        private UI.StarProgressBar _bar;
        private Vector3Int _barThresholds;

        // Шкала со звёздами под цифрами счёта (в координатах панели счёта 800×200, от её верха)
        // Над полем мало места: подписи и цифры одного размера во всех трёх столбцах,
        // цифры вплотную под подписью (их центр около −152 от верха панели), под ними шкала, выше рамки поля (около −230)
        private const float LabelFontSize = 40f;
        private const float NumberFontSize = 62f;
        private const float NumberOffsetY = -52f;
        private static readonly Vector2 NumberBox = new Vector2(300f, 70f);
        private static readonly Vector2 BarSize = new Vector2(500f, 18f);
        private const float BarY = -200f;

        [Inject]
        private void Construct(GameProgress gameProgress, IAnimation animation)
        {
            _gameProgress = gameProgress;
            _animation = animation;
        }

        private void OnEnable()
        {
            // Чтобы не падал NullRef, если OnEnable вызвался раньше Construct
            if (_gameProgress != null) Subscribe();
        }

        private void Start()
        {
            // Если OnEnable пропустил подписку, подписываемся здесь
            Subscribe();

            ApplyLayout();
            CreateCollectCounters();
            CreateBar();

            // ПРИНУДИТЕЛЬНО обновляем текст при старте
            RefreshAllText();

            // Счёт и ходы не должны прятаться под вырезом камеры
            UI.SafeAreaFitter.KeepBelowNotch(_score.rectTransform);
        }

        private void ApplyLayout()
        {
            foreach (var number in new[] { _goalScore, _score, _moves })
            {
                if (number == null) continue;
                // Автоподбор оставляем только на уменьшение: пятизначный счёт ужмётся, остальные одного размера
                number.enableAutoSizing = true;
                number.fontSizeMax = NumberFontSize;
                number.fontSizeMin = NumberFontSize * 0.7f;
                number.fontSize = NumberFontSize;
                number.alignment = TextAlignmentOptions.Center;
                number.rectTransform.sizeDelta = NumberBox;
                number.rectTransform.anchoredPosition = new Vector2(0f, NumberOffsetY);

                var label = number.transform.parent != null ? number.transform.parent.GetComponent<TMP_Text>() : null;
                if (label == null) continue;
                label.enableAutoSizing = true;
                label.fontSizeMax = LabelFontSize;
                label.fontSizeMin = LabelFontSize * 0.7f;
                label.fontSize = LabelFontSize;
                label.alignment = TextAlignmentOptions.Center;
            }
        }

        private void CreateBar()
        {
            if (_bar != null || _gameProgress == null) return;
            // Панель со всеми тремя надписями — общий родитель «Цели», «Очков» и «Ходов»
            var label = _score.transform.parent;
            var panel = label != null ? label.parent as RectTransform : null;
            if (panel == null) return;
            _bar = UI.StarProgressBar.Create(panel, _gameProgress, BarSize, BarY);
            _barThresholds = Thresholds();
        }

        private Vector3Int Thresholds() =>
            new Vector3Int(_gameProgress.GoalScore, _gameProgress.TwoStarScore, _gameProgress.ThreeStarScore);

        private void UpdateBar()
        {
            if (_bar == null) return;
            var thresholds = Thresholds();
            if (thresholds != _barThresholds)
            {
                _barThresholds = thresholds;
                _bar.Relayout();
            }
            else _bar.Refresh(animate: true);
        }

        private void Subscribe()
        {
            // Отписываемся перед подпиской, чтобы не было дублей
            Unsubscribe();
            _gameProgress.OnScoreChanged += UpdateScore;
            _gameProgress.OnMove += UpdateMoves;
            _gameProgress.OnCollected += UpdateCollected;
        }

        private void Unsubscribe()
        {
            if (_gameProgress == null) return;
            _gameProgress.OnScoreChanged -= UpdateScore;
            _gameProgress.OnMove -= UpdateMoves; // Исправлено (было дублирование Score)
            _gameProgress.OnCollected -= UpdateCollected;
        }

        private void OnDisable() => Unsubscribe();

        private void RefreshAllText()
        {
            _score.text = _gameProgress.Score.ToString();
            if (_gameProgress.HasCollectGoals && _collectIcons.Count == 0) CreateCollectCounters();
            _goalScore.text = _gameProgress.GoalScore.ToString(); // Здесь должна появиться цифра!
            for (int i = 0; i < _collectCounts.Count; i++) _collectCounts[i].text = _gameProgress.Collect.Remaining(i).ToString();
            _moves.text = _gameProgress.Moves.ToString();
            _bar?.Relayout();
        }

        private void UpdateScore()
        {
            // Цели «собери» задаются, когда уровень уже загружен (после Start этого экрана)
            if (_gameProgress.HasCollectGoals && _collectIcons.Count == 0) CreateCollectCounters();
            _score.text = _gameProgress.Score.ToString();
            _goalScore.text = _gameProgress.GoalScore.ToString();
            UpdateBar();

            // Используем метод с DOKill, чтобы анимации не стакались!
            if (_animation != null)
            {
                // Передаем объект текста. DOKill внутри AnimationManager 
                // сбросит масштаб в 1 перед каждым новым "пушем"
                _animation.PunchScoreText(_score.gameObject);
            }
        }

        // ---------- Цель «собери N фишек»: вместо числа цели — значок фишки и сколько осталось ----------

        private const float CollectIconSize = 66f;
        private const float CollectFontSize = 56f;
        private readonly System.Collections.Generic.List<UnityEngine.UI.Image> _collectIcons = new System.Collections.Generic.List<UnityEngine.UI.Image>();
        private readonly System.Collections.Generic.List<TMP_Text> _collectCounts = new System.Collections.Generic.List<TMP_Text>();

        private void CreateCollectCounters()
        {
            if (_gameProgress == null || !_gameProgress.HasCollectGoals || _collectIcons.Count > 0) return;
            _goalScore.gameObject.SetActive(false);

            var row = new GameObject("CollectGoals", typeof(RectTransform), typeof(UnityEngine.UI.HorizontalLayoutGroup));
            var rowRect = (RectTransform)row.transform;
            rowRect.SetParent(_goalScore.rectTransform.parent, false);
            rowRect.anchorMin = _goalScore.rectTransform.anchorMin;
            rowRect.anchorMax = _goalScore.rectTransform.anchorMax;
            rowRect.pivot = _goalScore.rectTransform.pivot;
            rowRect.anchoredPosition = _goalScore.rectTransform.anchoredPosition;
            rowRect.sizeDelta = new Vector2(NumberBox.x, CollectIconSize);
            var layout = row.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 6f;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            int goals = _gameProgress.Collect.Count;
            // Две цели в ячейке поуже: значки чуть меньше
            float iconSize = goals > 1 ? CollectIconSize * 0.8f : CollectIconSize;
            for (int i = 0; i < goals; i++)
            {
                var key = _gameProgress.Collect.KeyAt(i);
                // Ключ цели — фишка (TileConfig) или что-то со своей картинкой (ковёр)
                var sprite = key is Game.Tiles.TileConfig config ? config.Sprite : (key as IGoalIcon)?.Icon;
                var icon = UI.UiSprites.CreateImage(rowRect, "Icon" + i, sprite, Color.white);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                icon.rectTransform.sizeDelta = new Vector2(iconSize, iconSize);
                _collectIcons.Add(icon);

                var count = Instantiate(_goalScore, rowRect);
                count.gameObject.SetActive(true);
                count.name = "Count" + i;
                count.enableAutoSizing = false;
                count.fontSize = goals > 1 ? CollectFontSize * 0.85f : CollectFontSize;
                count.alignment = TextAlignmentOptions.Left;
                count.rectTransform.sizeDelta = new Vector2(goals > 1 ? 62f : 90f, CollectIconSize);
                count.text = _gameProgress.Collect.Remaining(i).ToString();
                _collectCounts.Add(count);
            }

            // Куда летят собранные фишки
            _gameProgress.CollectTarget = index =>
                index >= 0 && index < _collectIcons.Count && _collectIcons[index] != null
                    ? _collectIcons[index].rectTransform.position
                    : (Vector3?)null;
        }

        private void UpdateCollected(int index)
        {
            if (index < 0 || index >= _collectCounts.Count) return;
            _collectCounts[index].text = _gameProgress.Collect.Remaining(index).ToString();
            var icon = _collectIcons[index].transform;
            icon.DOKill(true);
            icon.localScale = Vector3.one;
            icon.DOPunchScale(Vector3.one * 0.25f, 0.25f, 6).SetLink(icon.gameObject);
        }

        private void UpdateMoves()
        {
            _moves.text = _gameProgress.Moves.ToString();

            if (_animation != null)
            {
                _animation.PunchScoreText(_moves.gameObject);
            }
        }

    }
}