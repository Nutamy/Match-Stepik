using System;
using Levels;
using UnityEngine;

namespace Data
{
    public class GameData
    {
        // Ключ PlayerPrefs: номер последнего открытого уровня
        public const string UnlockedLevelKey = "Progress.UnlockedLevel";

        public LevelConfig CurrentLevel { get; private set; }
        public int CurrentLevellIndex { get; private set; }
        public bool IsEnabledSound { get; private set; }
        // Все уровни по порядку (известны после загрузки списка в меню)
        public System.Collections.Generic.IReadOnlyList<LevelConfig> Levels { get; private set; } = new LevelConfig[0];
        public int LevelCount => Levels.Count;
        public bool IsLastLevel => CurrentLevel != null && LevelCount > 0 && CurrentLevel.LevelNumber >= LevelCount;

        /// <summary>Следующий уровень после текущего или null, если текущий последний.</summary>
        public LevelConfig NextLevel
        {
            get
            {
                if (CurrentLevel == null) return null;
                foreach (var level in Levels)
                    if (level != null && level.LevelNumber == CurrentLevel.LevelNumber + 1) return level;
                return null;
            }
        }

        public void SetLevels(System.Collections.Generic.IReadOnlyList<LevelConfig> levels) =>
            Levels = levels ?? new LevelConfig[0];

        public GameData()
        {
            IsEnabledSound = true;
            CurrentLevellIndex = Mathf.Max(1, PlayerPrefs.GetInt(UnlockedLevelKey, 1));
        }

        public void SetCurrentLevelIndex(int index)
        {
            if (index < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            CurrentLevellIndex = index;
            SaveProgress();
        }

        public void OpenNextLevel()
        {
            CurrentLevellIndex++;
            SaveProgress();
        }

        private void SaveProgress()
        {
            PlayerPrefs.SetInt(UnlockedLevelKey, CurrentLevellIndex);
            PlayerPrefs.Save();
        }

        public void SetEnabledSound(bool value) => IsEnabledSound = value;

        public void SetCurrentLevelConfig(LevelConfig level)
        {
            if (level != null) CurrentLevel = level;
        }
    }
}