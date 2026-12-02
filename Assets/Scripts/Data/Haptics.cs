using System;
using UnityEngine;

namespace Data
{
    /// <summary>
    /// Короткая вибрация телефона: на 4 в ряд и больше, на взрывах и на победе.
    /// Включается и выключается в настройках, по умолчанию включена. В редакторе ничего не делает.
    /// </summary>
    public static class Haptics
    {
        private const string Key = "Settings.Vibration";

        public const long Light = 20;
        public const long Medium = 40;
        public const long Strong = 70;

        // Каскад даёт много событий подряд: чаще этого интервала телефон не дёргаем
        private const float MinInterval = 0.08f;
        private static float _lastTime = -1f;

        public static event Action Changed;

        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(Key, 1) == 1;
            set
            {
                if (Enabled == value) return;
                PlayerPrefs.SetInt(Key, value ? 1 : 0);
                Changed?.Invoke();
            }
        }

        public static void Vibrate(long milliseconds)
        {
            if (!Enabled) return;
            float now = Time.unscaledTime;
            if (_lastTime >= 0f && now - _lastTime < MinInterval) return;
            _lastTime = now;
            Play(milliseconds);
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaObject _vibrator;
        private static int _sdk;
        private static bool _broken;

        private static void Play(long milliseconds)
        {
            if (_broken) return;
            try
            {
                if (_vibrator == null)
                {
                    using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                        _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                        _sdk = version.GetStatic<int>("SDK_INT");
                }
                if (_vibrator == null) return;

                if (_sdk >= 26)
                {
                    using (var effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                    using (var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, -1))
                        _vibrator.Call("vibrate", effect);
                }
                else
                {
                    _vibrator.Call("vibrate", milliseconds);
                }
            }
            catch (Exception e)
            {
                // Без вибрации игра продолжается; до перезапуска больше не пробуем
                Debug.LogWarning("Vibration failed: " + e.Message);
                _broken = true;
            }
        }
#else
        private static void Play(long milliseconds) { }
#endif

        // Unity добавляет в манифест разрешение VIBRATE, только если в коде есть Handheld.Vibrate
#if UNITY_ANDROID
        private static void RequestVibratePermission() => Handheld.Vibrate();
#endif
    }
}
