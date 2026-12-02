using System;
using System.Collections.Generic;
using Data;
using DG.Tweening;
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
    /// Оформление по макету Наташи (2026-12-02): тёмная панель с золотой рамкой, кремовые надписи,
    /// золотые ползунки, переключатель-таблетка, языки — скруглённые плашки, выбранная золотая.
    /// </summary>
    public class SettingsDialog
    {
        private const int Sorting = OverlayDialog.SortingOrder + 10;

        private static readonly Vector2 PanelSize = new Vector2(1020f, 1340f);
        private const float PanelY = 90f;
        private const float PanelRadius = 64f;
        private const float PanelBorder = 8f;

        private const float TitleFontSize = 135f;
        private const float LabelFontSize = 70f;
        private const float IconSize = 66f;
        private static readonly Vector2 SliderSize = new Vector2(720f, 54f);
        private static readonly Vector2 ToggleSize = new Vector2(300f, 100f);
        private static readonly Vector2 LanguageSize = new Vector2(255f, 128f);
        private const float LanguageSpacing = 305f;
        // Отступы области нажатия «Готово» от краёв картинки 600×400: слева, снизу, справа, сверху
        private static readonly Vector4 DoneRaycastPadding = new Vector4(50f, 65f, 50f, 65f);

        // Цвета макета
        private static readonly Color Cream = new Color(1f, 0.9f, 0.72f, 1f);
        private static readonly Color TitleTop = new Color(1f, 0.96f, 0.86f, 1f);
        private static readonly Color TitleBottom = new Color(0.96f, 0.8f, 0.55f, 1f);
        private static readonly Color PanelRim = new Color(0.8f, 0.6f, 0.34f, 1f);
        private static readonly Color PanelFill = new Color(0.25f, 0.14f, 0.07f, 0.98f);
        private static readonly Color TrackRim = new Color(0.36f, 0.22f, 0.12f, 1f);
        private static readonly Color TrackFill = new Color(0.15f, 0.08f, 0.035f, 1f);
        private static readonly Color Gold = new Color(1f, 0.82f, 0.32f, 1f);
        private static readonly Color GoldGlow = new Color(1f, 0.78f, 0.25f, 0.3f);
        private static readonly Color Knob = new Color(1f, 0.95f, 0.86f, 1f);
        private static readonly Color Shadow = new Color(0f, 0f, 0f, 0.45f);
        private static readonly Color ToggleOffKnob = new Color(0.42f, 0.38f, 0.35f, 1f);
        private static readonly Color ToggleOffText = new Color(0.68f, 0.62f, 0.56f, 1f);
        private static readonly Color ToggleOnText = new Color(0.3f, 0.15f, 0.05f, 1f);
        private static readonly Color PlateRim = new Color(0.45f, 0.3f, 0.2f, 1f);
        private static readonly Color PlateFill = new Color(0.36f, 0.22f, 0.13f, 1f);
        private static readonly Color PlateText = new Color(0.93f, 0.84f, 0.7f, 1f);
        private static readonly Color SelectedRim = new Color(0.97f, 0.78f, 0.42f, 1f);
        private static readonly Color SelectedFill = new Color(0.7f, 0.4f, 0.12f, 1f);
        private static readonly Color SelectedText = new Color(1f, 0.88f, 0.58f, 1f);

        private readonly GameObject _root;
        private readonly Dictionary<Language, Plate> _languageButtons = new Dictionary<Language, Plate>();
        private Action _onClosed;
        private Switch _vibration;

        public bool IsOpen => _root != null && _root.activeSelf;

        private SettingsDialog(GameObject root) => _root = root;

        public static SettingsDialog Create(Scene scene, TMP_Text style, Sprite buttonSprite)
        {
            var canvas = OverlayDialog.CreateCanvas(scene, "SettingsCanvas", Sorting);
            OverlayDialog.AddDim(canvas.transform);
            var area = SafeAreaFitter.CreateArea(canvas.transform);
            var dialog = new SettingsDialog(canvas.gameObject);
            AddPanel(area);

            // Позиции — от верхнего края панели, как на макете
            float top = PanelY + PanelSize.y / 2f;

            var title = CreateText(area, "settings.title", style, TitleFontSize, new Vector2(880f, 190f), Cream);
            title.rectTransform.anchoredPosition = new Vector2(0f, top - 190f);
            // Градиент умножается на цвет надписи, поэтому сам цвет — белый
            title.color = Color.white;
            title.enableVertexGradient = true;
            title.colorGradient = new VertexGradient(TitleTop, TitleTop, TitleBottom, TitleBottom);

            AddIconLabel(area, style, UiIcons.Music, "settings.music", top - 325f);
            AddSlider(area, top - 415f, VolumeSettings.Music, v => VolumeSettings.Music = v);
            AddIconLabel(area, style, UiIcons.Speaker, "settings.sounds", top - 515f);
            AddSlider(area, top - 605f, VolumeSettings.Sound, v => VolumeSettings.Sound = v);

            // Вибрация: надпись слева, переключатель справа
            var vibrationLabel = CreateText(area, "settings.vibration", style, LabelFontSize, new Vector2(420f, 110f), Cream);
            vibrationLabel.alignment = TextAlignmentOptions.Right;
            vibrationLabel.rectTransform.anchoredPosition = new Vector2(-190f, top - 738f);
            dialog._vibration = Switch.Create(area, style, new Vector2(195f, top - 738f), () =>
            {
                Haptics.Enabled = !Haptics.Enabled;
                dialog.ShowVibration(animate: true);
                Haptics.Vibrate(Haptics.Medium);
            });
            dialog.ShowVibration(animate: false);

            var languageLabel = CreateText(area, "settings.language", style, LabelFontSize, new Vector2(760f, 110f), Cream);
            languageLabel.rectTransform.anchoredPosition = new Vector2(0f, top - 865f);
            var languages = (Language[])Enum.GetValues(typeof(Language));
            for (int i = 0; i < languages.Length; i++)
            {
                var language = languages[i];
                var plate = Plate.Create(area, Loc.NativeName(language), style,
                    new Vector2((i - (languages.Length - 1) / 2f) * LanguageSpacing, top - 987f));
                plate.Button.onClick.AddListener(() => Loc.SetLanguage(language));
                dialog._languageButtons[language] = plate;
            }

            var done = OverlayDialog.CreateButton(area, "settings.done", style, buttonSprite,
                OverlayDialog.WoodButtonSize, OverlayDialog.WoodLabelArea, OverlayDialog.ButtonFontSize);
            ((RectTransform)done.transform).anchoredPosition = new Vector2(0f, top - 1195f);
            done.onClick.AddListener(dialog.Close);
            // У деревянной кнопки широкие прозрачные поля: без отступа её верх перехватывал
            // нажатия по нижней части плашек языков. Нажимается только видимое дерево
            done.image.raycastPadding = DoneRaycastPadding;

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
            ShowVibration(animate: false);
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

        private void ShowVibration(bool animate) => _vibration?.Show(Haptics.Enabled, animate);

        // Выбранный язык — золотая плашка, остальные тёмные
        private void HighlightLanguage()
        {
            foreach (var pair in _languageButtons) pair.Value.SetSelected(pair.Key == Loc.Current);
        }

        private static void AddPanel(Transform parent)
        {
            var rim = Rounded(parent, "PanelRim", UiSprites.Rounded, PanelRim, PanelRadius);
            rim.rectTransform.sizeDelta = PanelSize;
            rim.rectTransform.anchoredPosition = new Vector2(0f, PanelY);
            rim.transform.SetAsFirstSibling();
            var fill = Rounded(rim.transform, "PanelFill", UiSprites.Rounded, PanelFill, PanelRadius - PanelBorder);
            Inset(fill.rectTransform, PanelBorder);
        }

        private static TMP_Text CreateText(Transform parent, string key, TMP_Text style, float fontSize, Vector2 box, Color color)
        {
            var text = OverlayDialog.CreateText(parent, key, style, key, fontSize, box);
            text.color = color;
            return text;
        }

        // Значок и надпись рядом, вместе по центру; ширина надписи своя на каждом языке
        private static void AddIconLabel(Transform parent, TMP_Text style, Sprite icon, string key, float y)
        {
            var row = new GameObject(key, typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(parent, false);
            var rect = (RectTransform)row.transform;
            rect.sizeDelta = new Vector2(760f, 110f);
            rect.anchoredPosition = new Vector2(0f, y);
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 20f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var image = UiSprites.CreateImage(rect, "Icon", icon, Cream);
            image.rectTransform.sizeDelta = new Vector2(IconSize, IconSize);
            image.preserveAspect = true;
            image.raycastTarget = false;
            var iconLayout = image.gameObject.AddComponent<LayoutElement>();
            iconLayout.preferredWidth = IconSize;

            var text = CreateText(rect, key, style, LabelFontSize, new Vector2(600f, 110f), Cream);
            // В строке с раскладкой ширину задаёт сама надпись, поэтому без автоуменьшения
            text.enableAutoSizing = false;
            text.fontSize = LabelFontSize;
        }

        private static void AddSlider(Transform parent, float y, float value, Action<float> onChanged)
        {
            var go = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.sizeDelta = SliderSize;
            rect.anchoredPosition = new Vector2(0f, y);
            float radius = SliderSize.y / 2f;

            // Дорожка: тёмная с тонкой обводкой
            var rim = Rounded(rect, "Track", UiSprites.Rounded, TrackRim, radius);
            OverlayDialog.Stretch(rim.rectTransform);
            var track = Rounded(rim.transform, "TrackFill", UiSprites.Rounded, TrackFill, radius - 3f);
            Inset(track.rectTransform, 3f);

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(rect, false);
            var fillAreaRect = (RectTransform)fillArea.transform;
            OverlayDialog.Stretch(fillAreaRect);
            // Заливка: золотая полоса со свечением вокруг; Slider тянет пустой узел, картинки растягиваются за ним
            var fill = new GameObject("Fill", typeof(RectTransform));
            fill.transform.SetParent(fillAreaRect, false);
            var fillRect = (RectTransform)fill.transform;
            fillRect.sizeDelta = Vector2.zero;
            var glow = Rounded(fillRect, "Glow", UiSprites.Rounded, GoldGlow, radius + 10f);
            Inset(glow.rectTransform, -10f);
            var bar = Rounded(fillRect, "Bar", UiIcons.RoundedShaded, Gold, radius);
            OverlayDialog.Stretch(bar.rectTransform);

            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(rect, false);
            var handleAreaRect = (RectTransform)handleArea.transform;
            OverlayDialog.Stretch(handleAreaRect);
            // Ползунок не уезжает за края дорожки
            handleAreaRect.offsetMin = new Vector2(radius, 0f);
            handleAreaRect.offsetMax = new Vector2(-radius, 0f);

            var handle = new GameObject("Handle", typeof(RectTransform));
            handle.transform.SetParent(handleAreaRect, false);
            var handleRect = (RectTransform)handle.transform;
            float knob = SliderSize.y * 1.35f;
            handleRect.sizeDelta = new Vector2(knob, knob);
            var shadow = UiSprites.CreateImage(handleRect, "Shadow", UiSprites.Circle, Shadow);
            OverlayDialog.Stretch(shadow.rectTransform);
            shadow.rectTransform.anchoredPosition = new Vector2(0f, -5f);
            shadow.raycastTarget = false;
            var knobImage = UiSprites.CreateImage(handleRect, "Knob", UiSprites.Circle, Knob);
            OverlayDialog.Stretch(knobImage.rectTransform);

            var slider = go.GetComponent<Slider>();
            slider.fillRect = fillRect;
            slider.handleRect = handleRect;
            slider.targetGraphic = knobImage;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.SetValueWithoutNotify(value);
            slider.onValueChanged.AddListener(v => onChanged(v));
            // Slider растягивает ручку на всю высоту дорожки; возвращаем ей размер круга
            handleRect.sizeDelta = new Vector2(knob, knob - SliderSize.y);
        }

        private static Image Rounded(Transform parent, string name, Sprite sprite, Color color, float radius)
        {
            var image = UiSprites.CreateImage(parent, name, sprite, color);
            UiIcons.SetCornerRadius(image, radius);
            image.raycastTarget = false;
            return image;
        }

        private static void Inset(RectTransform rect, float inset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        /// <summary>Переключатель-таблетка: выкл — тёмный, серый кружок слева, «Выкл»; вкл — золотой, кружок справа, «Вкл».</summary>
        private class Switch
        {
            public Button Button;
            private Image _rim, _fill, _knob;
            private RectTransform _knobRect;
            private TMP_Text _label;
            private LocalizedText _localized;

            public static Switch Create(Transform parent, TMP_Text style, Vector2 position, Action onClick)
            {
                var toggle = new Switch();
                var go = new GameObject("VibrationToggle", typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(parent, false);
                var rect = (RectTransform)go.transform;
                rect.sizeDelta = ToggleSize;
                rect.anchoredPosition = position;
                float radius = ToggleSize.y / 2f;

                toggle._rim = go.GetComponent<Image>();
                toggle._rim.sprite = UiSprites.Rounded;
                toggle._rim.type = Image.Type.Sliced;
                UiIcons.SetCornerRadius(toggle._rim, radius);
                toggle._fill = Rounded(rect, "Fill", UiIcons.RoundedShaded, TrackFill, radius - 4f);
                Inset(toggle._fill.rectTransform, 4f);

                toggle._label = CreateText(rect, "settings.off", style, 60f, new Vector2(ToggleSize.x - ToggleSize.y * 1.3f, ToggleSize.y * 0.8f), ToggleOffText);
                toggle._localized = toggle._label.GetComponent<LocalizedText>();

                var knob = new GameObject("Knob", typeof(RectTransform));
                knob.transform.SetParent(rect, false);
                toggle._knobRect = (RectTransform)knob.transform;
                float size = ToggleSize.y - 16f;
                toggle._knobRect.sizeDelta = new Vector2(size, size);
                var shadow = UiSprites.CreateImage(toggle._knobRect, "Shadow", UiSprites.Circle, Shadow);
                OverlayDialog.Stretch(shadow.rectTransform);
                shadow.rectTransform.anchoredPosition = new Vector2(0f, -4f);
                shadow.raycastTarget = false;
                toggle._knob = UiSprites.CreateImage(toggle._knobRect, "Circle", UiSprites.Circle, ToggleOffKnob);
                OverlayDialog.Stretch(toggle._knob.rectTransform);
                toggle._knob.raycastTarget = false;

                toggle.Button = go.GetComponent<Button>();
                toggle.Button.targetGraphic = toggle._rim;
                toggle.Button.transition = Selectable.Transition.None;
                toggle.Button.onClick.AddListener(() => onClick());
                return toggle;
            }

            public void Show(bool on, bool animate)
            {
                float side = (ToggleSize.x - ToggleSize.y) / 2f;
                var knobPosition = new Vector2(on ? side : -side, 0f);
                _knobRect.DOKill();
                if (animate) _knobRect.DOAnchorPos(knobPosition, 0.15f).SetEase(Ease.OutCubic).SetLink(_knobRect.gameObject);
                else _knobRect.anchoredPosition = knobPosition;

                _rim.color = on ? SelectedRim : TrackRim;
                _fill.color = on ? Gold : TrackFill;
                _knob.color = on ? Knob : ToggleOffKnob;
                _localized.Key = on ? "settings.on" : "settings.off";
                _label.color = on ? ToggleOnText : ToggleOffText;
                // Надпись — на свободной от кружка стороне
                float labelX = ToggleSize.y * 0.45f;
                _label.rectTransform.anchoredPosition = new Vector2(on ? -labelX : labelX, 0f);
            }
        }

        /// <summary>Кнопка языка: скруглённая плашка с обводкой.</summary>
        private class Plate
        {
            public Button Button;
            private Image _rim, _fill;
            private TMP_Text _label;

            public static Plate Create(Transform parent, string text, TMP_Text style, Vector2 position)
            {
                var plate = new Plate();
                var go = new GameObject(text, typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(parent, false);
                var rect = (RectTransform)go.transform;
                rect.sizeDelta = LanguageSize;
                rect.anchoredPosition = position;
                const float radius = 30f;
                const float rimWidth = 5f;

                plate._rim = go.GetComponent<Image>();
                plate._rim.sprite = UiSprites.Rounded;
                plate._rim.type = Image.Type.Sliced;
                UiIcons.SetCornerRadius(plate._rim, radius);
                plate._fill = Rounded(rect, "Fill", UiIcons.RoundedShaded, PlateFill, radius - rimWidth);
                Inset(plate._fill.rectTransform, rimWidth);
                plate._label = CreateText(rect, text, style, 58f, LanguageSize - new Vector2(36f, 30f), PlateText);

                plate.Button = go.GetComponent<Button>();
                plate.Button.targetGraphic = plate._rim;
                var colors = plate.Button.colors;
                colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
                plate.Button.colors = colors;
                return plate;
            }

            public void SetSelected(bool selected)
            {
                if (_rim == null) return;
                _rim.color = selected ? SelectedRim : PlateRim;
                _fill.color = selected ? SelectedFill : PlateFill;
                _label.color = selected ? SelectedText : PlateText;
            }
        }

        private class UnsubscribeOnDestroy : MonoBehaviour
        {
            public Action Action;
            private void OnDestroy() => Action?.Invoke();
        }
    }
}
