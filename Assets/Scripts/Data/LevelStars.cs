using UnityEngine;

namespace Data
{
    /// <summary>Лучший результат по звёздам для каждого уровня, хранится в PlayerPrefs.</summary>
    public static class LevelStars
    {
        private static string Key(int level) => $"Progress.Stars.{level}";

        public static int Get(int level) => Mathf.Clamp(PlayerPrefs.GetInt(Key(level), 0), 0, 3);

        /// <summary>Сохраняет, если звёзд больше прежнего. Возвращает true, если это новый рекорд.</summary>
        public static bool SaveBest(int level, int stars)
        {
            if (stars <= Get(level)) return false;
            PlayerPrefs.SetInt(Key(level), Mathf.Clamp(stars, 0, 3));
            PlayerPrefs.Save();
            return true;
        }
    }
}
