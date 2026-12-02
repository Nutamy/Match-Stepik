using System;
using UnityEngine;

namespace Data
{
    /// <summary>Громкость музыки и звуков, 0..1, хранится в PlayerPrefs.</summary>
    public static class VolumeSettings
    {
        private const string MusicKey = "Settings.MusicVolume";
        private const string SoundKey = "Settings.SoundVolume";

        public static event Action Changed;

        public static float Music
        {
            get => PlayerPrefs.GetFloat(MusicKey, 1f);
            set => Set(MusicKey, value);
        }

        public static float Sound
        {
            get => PlayerPrefs.GetFloat(SoundKey, 1f);
            set => Set(SoundKey, value);
        }

        // Слух воспринимает громкость не линейно: квадрат делает ползунок «ровным» на слух
        public static float ToGain(float slider) => Mathf.Clamp01(slider) * Mathf.Clamp01(slider);

        private static void Set(string key, float value)
        {
            value = Mathf.Clamp01(value);
            if (Mathf.Approximately(PlayerPrefs.GetFloat(key, 1f), value)) return;
            PlayerPrefs.SetFloat(key, value);
            Changed?.Invoke();
        }

        /// <summary>Сохраняет на диск; вызывается, когда игрок закрыл окно настроек.</summary>
        public static void Save() => PlayerPrefs.Save();
    }
}
