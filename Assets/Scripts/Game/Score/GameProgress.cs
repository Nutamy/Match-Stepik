using System;
using UnityEngine;

namespace Game.Score
{
    public class GameProgress
    {
        public event Action OnScoreChanged;
        public event Action OnMove;
        // Собрана фишка для цели «собери N»: номер цели
        public event Action<int> OnCollected;
        public CollectProgress Collect { get; } = new CollectProgress();
        public bool HasCollectGoals => Collect.HasGoals;
        // Где на экране счётчик цели (туда летят собранные фишки); задаёт экран счёта
        public Func<int, UnityEngine.Vector3?> CollectTarget { get; set; }
        public int Score { get; private set; }
        public int GoalScore { get; private set; }
        public int Moves { get; private set; }
        // Пороги звёзд; если уровень их не задал (0), они считаются от цели
        public int TwoStarScore => StarRating.TwoStarScore(GoalScore, _twoStarScore);
        public int ThreeStarScore => StarRating.ThreeStarScore(GoalScore, _threeStarScore);
        private int _twoStarScore, _threeStarScore;
        // На уровне «собери» первая звезда — за собранные фишки, вторая и третья — за очки
        public int Stars => !IsGoalReached ? 0 : StarRating.For(Score, HasCollectGoals ? 0 : GoalScore, TwoStarScore, ThreeStarScore);
        public bool IsGoalReached => HasCollectGoals ? Collect.IsDone : Score >= GoalScore;
        // Бонус в конце уровня (оставшиеся ходы → ракеты) уже сыгран
        public bool IsBonusDone { get; private set; }

        public void SetStarScores(int twoStars, int threeStars)
        {
            _twoStarScore = twoStars;
            _threeStarScore = threeStars;
        }

        public void MarkBonusDone() => IsBonusDone = true;

        /// <summary>Цели «собери N»: ключ фишки (TileConfig) и сколько. Пусто — цель по очкам.</summary>
        public void SetCollectGoals(System.Collections.Generic.IList<(object Key, int Count)> goals) => Collect.Set(goals);

        /// <summary>Убрана обычная фишка: если она нужна цели «собери», засчитываем. Возвращает номер цели или −1.</summary>
        public int RegisterRemoved(object key)
        {
            if (!HasCollectGoals) return -1;
            int index = Collect.Register(key);
            if (index >= 0)
            {
                OnCollected?.Invoke(index);
                // Шкала звёзд на уровне «собери» растёт и от собранных фишек
                OnScoreChanged?.Invoke();
            }
            return index;
        }

        public void LoadLevelConfig(int goalScore, int moves)
        {
            Score = 0;
            GoalScore = goalScore;
            Moves = moves;
            IsBonusDone = false;

            OnScoreChanged?.Invoke();
            OnMove?.Invoke();
        }

        public void AddScore(int value)
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            Score += value;
            OnScoreChanged?.Invoke();
        }

        /// <summary>Цель уровня выполнена: очки набраны или (на уровне «собери») фишки собраны.</summary>
        public bool CheckGoalScore() => IsGoalReached;

        public void SpendMoves()
        {
            Moves--;
            OnMove?.Invoke();
        }
    }
}