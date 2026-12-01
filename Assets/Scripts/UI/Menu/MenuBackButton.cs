using System;
using Audio;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer.Unity;

namespace UI.Menu
{
    /// <summary>
    /// Меню: кнопка настроек в правом верхнем углу и системная «Назад»,
    /// которая закрывает настройки, а без них спрашивает, выйти ли из игры.
    /// </summary>
    public class MenuBackButton : IStartable, ITickable
    {
        private static readonly Vector2 SettingsButtonSize = new Vector2(420f, 280f);
        private static readonly Vector2 SettingsButtonMargin = new Vector2(10f, 10f);

        private readonly LevelSequenceView _levelSequenceView;
        private readonly AudioManager _audioManager;
        private OverlayDialog _quitDialog;
        private RectTransform _settingsButton;
        private SettingsDialog _settings;

        public MenuBackButton(LevelSequenceView levelSequenceView, AudioManager audioManager)
        {
            _levelSequenceView = levelSequenceView;
            _audioManager = audioManager;
        }

        public void Start()
        {
            var scene = _levelSequenceView.gameObject.scene;
            var style = _levelSequenceView.TextStyle;
            var sprite = _levelSequenceView.DialogButtonSprite;

            _quitDialog = OverlayDialog.Create(scene, "QuitCanvas", style, sprite, "quit.title", new (string, Action)[]
            {
                ("quit.stay", () => _quitDialog.Show(false)),
                ("quit.quit", Quit),
            });
            _settings = SettingsDialog.Create(scene, style, sprite);

            var canvas = OverlayDialog.CreateCanvas(scene, "SettingsButtonCanvas", OverlayDialog.SortingOrder - 1);
            var area = SafeAreaFitter.CreateArea(canvas.transform);
            var button = OverlayDialog.CreateButton(area, "pause.settings", style, sprite, SettingsButtonSize,
                OverlayDialog.WoodLabelArea, 52f);
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = -SettingsButtonMargin;
            button.onClick.AddListener(OpenSettings);
            _settingsButton = rect;
            // Показываем, только когда известно место между рядами кнопок уровней
            _settingsButton.gameObject.SetActive(false);
        }

        /// <summary>
        /// Кнопки уровней занимают весь экран сеткой 3×5, свободное место — между рядами.
        /// Ставим «Настройки» под кнопкой 3, посередине до кнопки 6: так она не закрывает уровни на любом экране.
        /// </summary>
        private void PlaceSettingsButton()
        {
            if (_settingsButton == null) return;
            StartLevelButton third = null, sixth = null;
            foreach (var b in _levelSequenceView.SpawnedButtons)
            {
                if (b == null) continue;
                if (b.LevelNumber == 3) third = b;
                if (b.LevelNumber == 6) sixth = b;
            }
            if (third == null || sixth == null || !third.gameObject.activeInHierarchy) return;

            // Кнопки уровней и кнопка настроек на разных холстах: переводим через экранные координаты
            var parent = (RectTransform)_settingsButton.parent;
            var ourCamera = parent.GetComponentInParent<Canvas>().rootCanvas.worldCamera;
            var levelCanvas = third.GetComponentInParent<Canvas>();
            var levelCamera = levelCanvas != null && levelCanvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? levelCanvas.rootCanvas.worldCamera : null;
            var screenA = RectTransformUtility.WorldToScreenPoint(levelCamera, third.transform.position);
            var screenB = RectTransformUtility.WorldToScreenPoint(levelCamera, sixth.transform.position);
            // Пока сетка не разложена, кнопки стоят в одной точке — ждём следующего кадра
            if (Mathf.Abs(screenA.y - screenB.y) < 10f) return;
            var screen = new Vector2(screenA.x, (screenA.y + screenB.y) / 2f);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, ourCamera, out var local)) return;

            _settingsButton.anchorMin = _settingsButton.anchorMax = new Vector2(0.5f, 0.5f);
            _settingsButton.pivot = new Vector2(0.5f, 0.5f);
            _settingsButton.anchoredPosition = local - parent.rect.center;
            if (!_settingsButton.gameObject.activeSelf) _settingsButton.gameObject.SetActive(true);
        }

        private void OpenSettings()
        {
            if (_settings == null || _settings.IsOpen) return;
            _audioManager.PlayClick();
            _quitDialog.Show(false);
            _settings.Open(null);
        }

        public void Tick()
        {
            // Каждый кадр: сетка уровней раскладывается не сразу и меняется при повороте/смене размера экрана
            PlaceSettingsButton();

            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame || _quitDialog == null) return;

            if (_settings.IsOpen) _settings.Close();
            else _quitDialog.Show(!_quitDialog.IsOpen);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
