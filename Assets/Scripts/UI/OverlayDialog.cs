using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Окно поверх всей игры, собранное кодом из уже готовых спрайтов и шрифта сцены:
    /// затемнение, заголовок и столбик деревянных кнопок. Живёт в сцене, где создано, и выгружается вместе с ней.
    /// </summary>
    public class OverlayDialog
    {
        public const int SortingOrder = 200;
        private static readonly Vector2 ReferenceResolution = new Vector2(1080f, 1920f);
        // У картинки кнопки вокруг доски прозрачные поля со свечением, поэтому сама картинка больше видимой кнопки
        private static readonly Vector2 ButtonSize = new Vector2(600f, 400f);
        private const float ButtonStep = 270f;
        private const float TitleGap = 300f;
        public const float TitleFontSize = 130f;
        public const float ButtonFontSize = 72f;

        public GameObject Root { get; }
        public bool IsOpen => Root != null && Root.activeSelf;

        private OverlayDialog(GameObject root) => Root = root;

        public static OverlayDialog Create(Scene scene, string name, TMP_Text style, Sprite buttonSprite,
            string title, IList<(string Label, Action OnClick)> buttons)
        {
            var canvas = CreateCanvas(scene, name, SortingOrder);
            var area = SafeAreaFitter.CreateArea(canvas.transform);

            var dim = new GameObject("Dim", typeof(RectTransform), typeof(Image));
            dim.transform.SetParent(canvas.transform, false);
            dim.transform.SetAsFirstSibling();
            Stretch((RectTransform)dim.transform);
            // Затемнение ловит касания: поле под окном не нажимается. Проект в линейном цвете,
            // поэтому чёрный 0,85 на экране выглядит примерно как 0,6 в обычном смешивании
            dim.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.85f);

            float top = (buttons.Count - 1) * ButtonStep / 2f + TitleGap;
            var titleText = CreateText(area, "Title", style, title, TitleFontSize);
            titleText.rectTransform.anchoredPosition = new Vector2(0f, top);

            for (int i = 0; i < buttons.Count; i++)
            {
                var button = CreateButton(area, buttons[i].Label, style, buttonSprite, ButtonSize, ButtonFontSize);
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

        public static Button CreateButton(Transform parent, string label, TMP_Text style, Sprite sprite, Vector2 size, float fontSize)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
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

            var text = CreateText(rect, "Label", style, label, fontSize);
            text.raycastTarget = false;
            return button;
        }

        private static TMP_Text CreateText(Transform parent, string name, TMP_Text style, string value, float fontSize)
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
            text.fontSize = fontSize;
            text.text = value;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            text.rectTransform.sizeDelta = new Vector2(900f, 200f);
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
