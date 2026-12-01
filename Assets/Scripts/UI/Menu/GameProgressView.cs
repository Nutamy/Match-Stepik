using Animations;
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
        }

        private void Unsubscribe()
        {
            if (_gameProgress == null) return;
            _gameProgress.OnScoreChanged -= UpdateScore;
            _gameProgress.OnMove -= UpdateMoves; // Исправлено (было дублирование Score)
        }

        private void OnDisable() => Unsubscribe();

        private void RefreshAllText()
        {
            _score.text = _gameProgress.Score.ToString();
            _goalScore.text = _gameProgress.GoalScore.ToString(); // Здесь должна появиться цифра!
            _moves.text = _gameProgress.Moves.ToString();
            _bar?.Relayout();
        }

        private void UpdateScore()
        {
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