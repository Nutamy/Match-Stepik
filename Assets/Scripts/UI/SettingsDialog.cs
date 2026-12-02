using System;
using System.Collections.Generic;
using Data;
using Localization;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Окно настроек: громкость музыки, громкость звуков, вибрация, язык. Открывается из меню и из паузы.
    /// Всё сохраняется сразу; «Готово» записывает настройки на диск и закрывает окно.
    /// </summary>
    public class SettingsDialog
    {
        private const int Sorting = OverlayDialog.SortingOrder + 10;
        private const float LabelFontSize = 66f;
        private static readonly Vector2 SliderSize = new Vector2(760f, 56f);
        private static readonly Vector2 LanguageButtonSize = new Vector2(330f, 220f);

        private static readonly Color Track = new Color(0.25f, 0.12f, 0.04f, 1f);
        private static readonly Color Fill = new Color(1f, 0.74f, 0.25f, 1f);
        private static readonly Color Knob = new Color(1f, 0.95f, 0.85f, 1f);
        private static readonly Color Unselected = new Color(0.55f, 0.55f, 0.55f, 1f);

        private readonly GameObject _root;
        private readonly Dictionary<Language, Button> _languageButtons = new Dictionary<Language, Button>();
        private Action _onClosed;
        private Button _vibrationButton;

        public bool IsOpen => _root != null && _root.activeSelf;

        private SettingsDialog(GameObject root) => _root = root;

        public static SettingsDialog Create(Scene scene, TMP_Text style, Sprite buttonSprite)
        {
            var canvas = OverlayDialog.CreateCanvas(scene, "SettingsCanvas", Sorting);
            OverlayDialog.AddDim(canvas.transform);
            var area = SafeAreaFitter.CreateArea(canvas.transform);
            var dialog = new SettingsDialog(canvas.gameObject);
            UiSprites.AddPanel(area, new Vector2(1020f, 1400f), 90f);

            var title = OverlayDialog.CreateText(area, "Title", style, "settings.title", OverlayDialog.TitleFontSize, new Vector2(900f, 200f));
            title.rectTransform.anchoredPosition = new Vector2(0f, 620f);

            AddLabel(area, style, "settings.music", 460f);
            AddSlider(area, 380f, VolumeSettings.Music, v => VolumeSettings.Music = v);
            AddLabel(area, style, "settings.sounds", 260f);
            AddSlider(area, 180f, VolumeSettings.Sound, v => VolumeSettings.Sound = v);

            // Вибрация: надпись слева, кнопка «Вкл/Выкл» справа
            var vibrationLabel = OverlayDialog.CreateText(area, "settings.vibration", style, "settings.vibration",
                LabelFontSize, new Vector2(440f, 110f));
            vibrationLabel.rectTransform.anchoredPosition = new Vector2(-170f, 40f);
            dialog._vibrationButton = OverlayDialog.CreateButton(area, "settings.on", style, buttonSprite,
                LanguageButtonSize, OverlayDialog.WoodLabelArea, 56f);
            ((RectTransform)dialog._vibrationButton.transform).anchoredPosition = new Vector2(250f, 40f);
            dialog._vibrationButton.onClick.AddListener(() =>
            {
                Haptics.Enabled = !Haptics.Enabled;
                dialog.ShowVibration();
                Haptics.Vibrate(Haptics.Medium);
            });
            dialog.ShowVibration();

            AddLabel(area, style, "settings.language", -100f);
            var languages = (Language[])Enum.GetValues(typeof(Language));
            for (int i = 0; i < languages.Length; i++)
            {
                var language = languages[i];
                var button = OverlayDialog.CreateButton(area, Loc.NativeName(language), style, buttonSprite,
                    LanguageButtonSize, OverlayDialog.WoodLabelArea, 56f);
                ((RectTransform)button.transform).anchoredPosition = new Vector2((i - (languages.Length - 1) / 2f) * 340f, -230f);
                button.onClick.AddListener(() => Loc.SetLanguage(language));
                dialog._languageButtons[language] = button;
            }

            var done = OverlayDialog.CreateButton(area, "settings.done", style, buttonSprite,
                OverlayDialog.WoodButtonSize, OverlayDialog.WoodLabelArea, OverlayDialog.ButtonFontSize);
            ((RectTransform)done.transform).anchoredPosition = new Vector2(0f, -470f);
            done.onClick.AddListener(dialog.Close);

            Loc.Changed += dialog.HighlightLanguage;
            canvas.gameObject.AddComponent<UnsubscribeOnDestroy>().Action = () => Loc.Changed -= dialog.HighlightLanguage;
            dialog.HighlightLanguage();
            canvas.gameObject.SetActive(false);
            return dialog;
        }

        public void Open(Action onClosed)
        {
            _onClosed = onClosed;
            HighlightLanguage();
            ShowVibration();
            _root.SetActive(true);
        }

        public void Close()
        {
            if (!IsOpen) return;
            VolumeSettings.Save();
            _root.SetActive(false);
            var callback = _onClosed;
            _onClosed = null;
            callback?.Invoke();
        }

        private void ShowVibration()
        {
            if (_vibrationButton == null) return;
            bool on = Haptics.Enabled;
            var label = _vibrationButton.GetComponentInChildren<LocalizedText>(true);
            if (label != null) label.Key = on ? "settings.on" : "settings.off";
            _vibrationButton.image.color = on ? Color.white : Unselected;
        }

        // Выбранный язык — кнопка в полном цвете, остальные приглушены
        private void HighlightLanguage()
        {
            foreach (var pair in _languageButtons)
            {
                if (pair.Value == null) continue;
                pair.Value.image.color = pair.Key == Loc.Current ? Color.white : Unselected;
            }
        }

        private static void AddLabel(Transform parent, TMP_Text style, string key, float y)
        {
            var label = OverlayDialog.CreateText(parent, key, style, key, LabelFontSize, new Vector2(760f, 110f));
            label.rectTransform.anchoredPosition = new Vector2(0f, y);
        }

        private static void AddSlider(Transform parent, float y, float value, Action<float> onChanged)
        {
            var go = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.sizeDelta = SliderSize;
            rect.anchoredPosition = new Vector2(0f, y);

            var background = UiSprites.CreateImage(rect, "Background", UiSprites.Rounded, Track);
            OverlayDialog.Stretch(background.rectTransform);

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(rect, false);
            var fillAreaRect = (RectTransform)fillArea.transform;
            OverlayDialog.Stretch(fillAreaRect);
            var fill = UiSprites.CreateImage(fillAreaRect, "Fill", UiSprites.Rounded, Fill);
            fill.rectTransform.sizeDelta = Vector2.zero;

            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(rect, false);
            var handleAreaRect = (RectTransform)handleArea.transform;
            OverlayDialog.Stretch(handleAreaRect);
            // Ползунок не уезжает за края дорожки
            handleAreaRect.offsetMin = new Vector2(SliderSize.y * 0.5f, 0f);
            handleAreaRect.offsetMax = new Vector2(-SliderSize.y * 0.5f, 0f);
            var handle = UiSprites.CreateImage(handleAreaRect, "Handle", UiSprites.Circle, Knob);
            handle.rectTransform.sizeDelta = new Vector2(SliderSize.y * 1.9f, 0f);
            handle.rectTransform.anchorMin = new Vector2(0f, -0.45f);
            handle.rectTransform.anchorMax = new Vector2(0f, 1.45f);

            var slider = go.GetComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.SetValueWithoutNotify(value);
            slider.onValueChanged.AddListener(v => onChanged(v));
        }

        private class UnsubscribeOnDestroy : MonoBehaviour
        {
            public Action Action;
            private void OnDestroy() => Action?.Invoke();
        }
    }
}
