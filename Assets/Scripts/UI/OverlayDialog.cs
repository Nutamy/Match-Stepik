using System;
using System.Collections.Generic;
using Localization;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Окно поверх всей игры, собранное кодом из уже готовых спрайтов и шрифта сцены:
    /// затемнение, заголовок и столбик деревянных кнопок. Живёт в сцене, где создано, и выгружается вместе с ней.
    /// Все надписи задаются ключами перевода и меняются сами при смене языка.
    /// </summary>
    public class OverlayDialog
    {
        public const int SortingOrder = 200;
        private static readonly Vector2 ReferenceResolution = new Vector2(1080f, 1920f);
        // У деревянной кнопки вокруг доски прозрачные поля со свечением, поэтому сама картинка больше видимой кнопки
        public static readonly Vector2 WoodButtonSize = new Vector2(600f, 400f);
        // Часть картинки деревянной кнопки, куда помещается надпись (сама доска без рамки и свечения)
        public static readonly Vector2 WoodLabelArea = new Vector2(0.66f, 0.4f);
        private const float ButtonStep = 250f;
        private const float TitleGap = 290f;
        public const float TitleFontSize = 120f;
        public const float ButtonFontSize = 68f;
        // Длинная надпись (казахский бывает длиннее русского) уменьшается до этой доли, но не мельче
        private const float MinFontShare = 0.55f;

        public GameObject Root { get; }
        public bool IsOpen => Root != null && Root.activeSelf;

        private OverlayDialog(GameObject root) => Root = root;

        public static OverlayDialog Create(Scene scene, string name, TMP_Text style, Sprite buttonSprite,
            string titleKey, IList<(string LabelKey, Action OnClick)> buttons, int sortingOrder = SortingOrder)
        {
            var canvas = CreateCanvas(scene, name, sortingOrder);
            AddDim(canvas.transform);
            var area = SafeAreaFitter.CreateArea(canvas.transform);

            float top = (buttons.Count - 1) * ButtonStep / 2f + TitleGap;
            // Подложка от заголовка до нижней кнопки с запасом по краям
            float panelTop = top + 150f;
            float panelBottom = top - TitleGap - (buttons.Count - 1) * ButtonStep - 150f;
            UiSprites.AddPanel(area, new Vector2(960f, panelTop - panelBottom), (panelTop + panelBottom) / 2f);
            var title = CreateText(area, "Title", style, titleKey, TitleFontSize, new Vector2(860f, 220f));
            title.rectTransform.anchoredPosition = new Vector2(0f, top);

            for (int i = 0; i < buttons.Count; i++)
            {
                var button = CreateButton(area, buttons[i].LabelKey, style, buttonSprite, WoodButtonSize, WoodLabelArea, ButtonFontSize);
                ((RectTransform)button.transform).anchoredPosition = new Vector2(0f, top - TitleGap - i * ButtonStep);
                var onClick = buttons[i].OnClick;
                button.onClick.AddListener(() => onClick());
            }

            canvas.gameObject.SetActive(false);
            return new OverlayDialog(canvas.gameObject);
        }

        public void Show(bool value)
        {
            if (Root != null) Root.SetActive(value);
        }

        public static Canvas CreateCanvas(Scene scene, string name, int sortingOrder)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            SceneManager.MoveGameObjectToScene(go, scene);
            var canvas = go.GetComponent<Canvas>();
            // Холст в режиме камеры, как остальной интерфейс игры: полупрозрачное затемнение в режиме Overlay
            // в этом проекте почти не видно (проверено снимками в редакторе 2026-12-01)
            var camera = Camera.main;
            if (camera != null)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1f;
            }
            else
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }
            canvas.sortingOrder = sortingOrder;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static void AddDim(Transform canvas)
        {
            var dim = new GameObject("Dim", typeof(RectTransform), typeof(Image));
            dim.transform.SetParent(canvas, false);
            dim.transform.SetAsFirstSibling();
            Stretch((RectTransform)dim.transform);
            // Затемнение ловит касания: поле под окном не нажимается. Проект в линейном цвете,
            // поэтому чёрный 0,85 на экране выглядит примерно как 0,6 в обычном смешивании
            dim.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.85f);
        }

        /// <param name="labelKey">Ключ перевода; если такого ключа нет, показывается как есть (например «II»).</param>
        /// <param name="labelArea">Доля кнопки под надпись: у картинок с полями она меньше 1.</param>
        public static Button CreateButton(Transform parent, string labelKey, TMP_Text style, Sprite sprite, Vector2 size,
            Vector2 labelArea, float fontSize)
        {
            var go = new GameObject(labelKey, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.sizeDelta = size;

            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            // Без картинки (не нашлась) кнопка хотя бы видна
            if (sprite == null) image.color = new Color(0.8f, 0.45f, 0.15f, 1f);

            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            button.colors = colors;

            var text = CreateText(rect, "Label", style, labelKey, fontSize, Vector2.Scale(size, labelArea));
            text.raycastTarget = false;
            return button;
        }

        /// <summary>
        /// Надпись по ключу перевода. Текст не переносится: если не влезает в box, шрифт уменьшается
        /// (до MinFontShare от fontSize), поэтому надпись всегда остаётся внутри кнопки.
        /// </summary>
        public static TMP_Text CreateText(Transform parent, string name, TMP_Text style, string key, float fontSize, Vector2 box)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<TextMeshProUGUI>();
            if (style != null)
            {
                text.font = style.font;
                text.fontSharedMaterial = style.fontSharedMaterial;
                text.color = style.color;
            }
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.enableAutoSizing = true;
            text.fontSizeMax = fontSize;
            text.fontSizeMin = Mathf.Round(fontSize * MinFontShare);
            text.fontSize = fontSize;
            text.raycastTarget = false;
            text.rectTransform.sizeDelta = box;

            var localized = go.AddComponent<LocalizedText>();
            localized.Key = key;
            return text;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
