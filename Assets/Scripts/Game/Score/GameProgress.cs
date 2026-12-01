using System;
using UnityEngine;

namespace Game.Score
{
    public class GameProgress
    {
        public event Action OnScoreChanged;
        public event Action OnMove;
        public int Score { get; private set; }
        public int GoalScore { get; private set; }
        public int Moves { get; private set; }
        // Пороги звёзд; если уровень их не задал (0), они считаются от цели
        public int TwoStarScore => StarRating.TwoStarScore(GoalScore, _twoStarScore);
        public int ThreeStarScore => StarRating.ThreeStarScore(GoalScore, _threeStarScore);
        private int _twoStarScore, _threeStarScore;
        public int Stars => StarRating.For(Score, GoalScore, TwoStarScore, ThreeStarScore);
        // Бонус в конце уровня (оставшиеся ходы → ракеты) уже сыгран
        public bool IsBonusDone { get; private set; }

        public void SetStarScores(int twoStars, int threeStars)
        {
            _twoStarScore = twoStars;
            _threeStarScore = threeStars;
        }

        public void MarkBonusDone() => IsBonusDone = true;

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

        public bool CheckGoalScore()
        {
            return Score >= GoalScore;
        }

        public void SpendMoves()
        {
            Moves--;
            OnMove?.Invoke();
        }
    }
}