using System;
using Audio;
using Game.Score;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using VContainer.Unity;

namespace UI
{
    /// <summary>
    /// Пауза в уровне: кнопка в углу экрана и системная «Назад» на Android.
    /// Окно «Продолжить / Заново / В меню» останавливает время и звук.
    /// Сворачивание игры тоже ставит паузу, чтобы после возврата игрок не потерял ход.
    /// </summary>
    public class PauseMenu : IStartable, ITickable, IDisposable
    {
        private static readonly Vector2 PauseButtonSize = new Vector2(270f, 180f);
        // Правый нижний угол безопасной зоны: под полем свободно, и до него легко дотянуться большим пальцем
        private static readonly Vector2 PauseButtonMargin = new Vector2(10f, 30f);
        private const float PauseIconFontSize = 70f;

        private readonly EndGamePanelView _endGamePanel;
        private readonly UI.Menu.GameProgressView _progressView;
        private readonly EndGame _endGame;
        private readonly AudioManager _audioManager;

        private OverlayDialog _dialog;
        private SettingsDialog _settings;
        private GameObject _pauseButtonCanvas;
        private bool _isLeaving;

        public PauseMenu(EndGamePanelView endGamePanel, UI.Menu.GameProgressView progressView, EndGame endGame, AudioManager audioManager)
        {
            _progressView = progressView;
            _endGamePanel = endGamePanel;
            _endGame = endGame;
            _audioManager = audioManager;
        }

        public bool IsPaused => _dialog != null && _dialog.IsOpen;

        public void Start()
        {
            var scene = _endGamePanel.gameObject.scene;
            // Надписи паузы тем же шрифтом, что счёт и ходы над полем
            var style = _progressView.ScoreText != null ? _progressView.ScoreText : _endGamePanel.TextStyle;
            var sprite = _endGamePanel.ButtonSprite;

            _dialog = OverlayDialog.Create(scene, "PauseCanvas", style, sprite, "pause.title", new (string, Action)[]
            {
                ("pause.resume", Resume),
                ("pause.restart", Restart),
                ("pause.settings", OpenSettings),
                ("pause.menu", ToMenu),
            });
            _settings = SettingsDialog.Create(scene, style, sprite);

            CreatePauseButton(scene, style, sprite);
            // Сообщения о сворачивании приходят только в MonoBehaviour
            _pauseButtonCanvas.AddComponent<ApplicationPauseListener>().Paused += OnApplicationPaused;
        }

        private void CreatePauseButton(UnityEngine.SceneManagement.Scene scene, TMP_Text style, Sprite sprite)
        {
            var canvas = OverlayDialog.CreateCanvas(scene, "PauseButtonCanvas", OverlayDialog.SortingOrder - 1);
            _pauseButtonCanvas = canvas.gameObject;
            var area = SafeAreaFitter.CreateArea(canvas.transform);

            var button = OverlayDialog.CreateButton(area, "II", style, sprite, PauseButtonSize, OverlayDialog.WoodLabelArea, PauseIconFontSize);
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = new Vector2(-PauseButtonMargin.x, PauseButtonMargin.y);
            button.onClick.AddListener(Pause);
        }

        public void Tick()
        {
            UpdatePauseButton();

            // На Android системная «Назад» приходит как Escape
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;

            if (_settings != null && _settings.IsOpen) _settings.Close();
            else if (_endGamePanel.IsShown) _endGamePanel.Close();
            else if (IsPaused) Resume();
            else Pause();
        }

        private bool CanPause => !_isLeaving && !_endGamePanel.IsShown && _dialog != null;

        private void Pause()
        {
            if (!CanPause || IsPausedOrInSettings) return;
            _audioManager.PlayClick();
            _dialog.Show(true);
            _pauseButtonCanvas.SetActive(false);
            Time.timeScale = 0f;
            AudioListener.pause = true;
        }

        private void Resume()
        {
            if (!IsPaused || _isLeaving) return;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            _dialog.Show(false);
            _pauseButtonCanvas.SetActive(true);
            _audioManager.PlayClick();
        }

        // Настройки поверх паузы: окно паузы прячем, после «Готово» возвращаем
        private void OpenSettings()
        {
            if (_isLeaving || _settings == null) return;
            _audioManager.PlayClick();
            _dialog.Show(false);
            _settings.Open(() => _dialog.Show(true));
        }

        // Пока окно паузы спрятано за настройками, игра всё равно на паузе
        public bool IsPausedOrInSettings => IsPaused || (_settings != null && _settings.IsOpen);

        private void Restart()
        {
            if (_isLeaving) return;
            _isLeaving = true;
            SetDialogInteractable(false);
            _endGame.Restart();
        }

        private void ToMenu()
        {
            if (_isLeaving) return;
            _isLeaving = true;
            SetDialogInteractable(false);
            _endGame.End(false);
        }

        private void OnApplicationPaused()
        {
            if (CanPause && !IsPausedOrInSettings) Pause();
        }

        private void SetDialogInteractable(bool value)
        {
            foreach (var button in _dialog.Root.GetComponentsInChildren<Button>(true)) button.interactable = value;
        }

        private void UpdatePauseButton()
        {
            // Кнопка паузы не нужна, когда показано окно конца уровня
            if (_pauseButtonCanvas != null && !IsPausedOrInSettings)
            {
                bool visible = !_endGamePanel.IsShown && !_isLeaving;
                if (_pauseButtonCanvas.activeSelf != visible) _pauseButtonCanvas.SetActive(visible);
            }
        }

        public void Dispose()
        {
            // Уровень выгружается — время и звук должны идти, что бы ни случилось
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        private class ApplicationPauseListener : MonoBehaviour
        {
            public event Action Paused;

            private void OnApplicationPause(bool paused)
            {
                if (paused) Paused?.Invoke();
            }
        }
    }
}
