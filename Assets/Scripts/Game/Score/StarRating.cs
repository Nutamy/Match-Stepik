using UnityEngine;

namespace Game.Score
{
    /// <summary>
    /// Звёзды за уровень: 1 — цель набрана, 2 и 3 — за пороги выше цели.
    /// Пороги можно задать в LevelConfig; если там 0, они считаются от цели.
    /// </summary>
    public static class StarRating
    {
        public const int MaxStars = 3;
        public const float TwoStarFactor = 1.3f;
        public const float ThreeStarFactor = 1.5f;

        public static int TwoStarScore(int goal, int configured) =>
            configured > 0 ? configured : RoundUp(goal * TwoStarFactor);

        public static int ThreeStarScore(int goal, int configured) =>
            configured > 0 ? configured : RoundUp(goal * ThreeStarFactor);

        public static int For(int score, int goal, int twoStarScore, int threeStarScore)
        {
            if (score < goal) return 0;
            if (score >= threeStarScore) return 3;
            if (score >= twoStarScore) return 2;
            return 1;
        }

        // Круглые пороги легче запомнить игроку: до 50 вверх
        private static int RoundUp(float value) => Mathf.CeilToInt(value / 50f) * 50;
    }
}
