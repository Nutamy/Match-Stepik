using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UI
{
    /// <summary>
    /// Подсказка обучения: рука над полем показывает ход (касается первой фишки и тянет ко второй),
    /// внизу экрана плашка с текстом. Касания проходят насквозь: играть подсказка не мешает.
    /// </summary>
    public class TutorialView
    {
        // Над фишками, ракетами и вспышками
        private const int HandSortingOrder = 1000;
        // Плашка под окнами паузы и конца уровня
        private const int CanvasSorting = OverlayDialog.SortingOrder - 20;
        private const float HandSize = 1.15f;        // в клетках поля
        private const float PanelY = -640f;
        private static readonly Vector2 PanelSize = new Vector2(940f, 230f);

        private static readonly Color PanelRim = new Color(0.8f, 0.6f, 0.34f, 1f);
        private static readonly Color PanelFill = new Color(0.25f, 0.14f, 0.07f, 0.96f);
        private static readonly Color Cream = new Color(1f, 0.9f, 0.72f, 1f);

        private static Sprite _handSprite;

        private readonly GameObject _hand;
        private readonly GameObject _canvas;
        private Sequence _loop;

        public TutorialView(Scene scene, Transform board, Vector3 fromLocal, Vector3 toLocal, string textKey, TMP_Text style)
        {
            _canvas = CreatePanel(scene, textKey, style);
            // Без поля — подсказка только текстом
            if (board == null) return;
            _hand = CreateHand(scene, board, fromLocal);
            Animate(board, fromLocal, toLocal);
        }

        public void Hide()
        {
            _loop?.Kill();
            _loop = null;
            if (_hand != null) Object.Destroy(_hand);
            if (_canvas != null) Object.Destroy(_canvas);
        }

        private static GameObject CreateHand(Scene scene, Transform board, Vector3 fromLocal)
        {
            var go = new GameObject("TutorialHand", typeof(SpriteRenderer));
            SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.SetParent(board, false);
            go.transform.localPosition = fromLocal;
            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = HandSprite;
            renderer.sortingOrder = HandSortingOrder;
            // Спрайт 1 единица мира на 100 пикселей; рука размером чуть больше клетки
            float size = HandSprite.rect.width / HandSprite.pixelsPerUnit;
            go.transform.localScale = Vector3.one * (HandSize / size);
            return go;
        }

        // Касание → тянет фишку к соседней → пауза → исчезает → снова
        private void Animate(Transform board, Vector3 fromLocal, Vector3 toLocal)
        {
            var t = _hand.transform;
            var renderer = _hand.GetComponent<SpriteRenderer>();
            var scale = t.localScale;
            _loop = DOTween.Sequence()
                .AppendCallback(() =>
                {
                    t.localPosition = fromLocal;
                    t.localScale = scale * 1.15f;
                    renderer.color = new Color(1f, 1f, 1f, 0f);
                })
                .Append(renderer.DOFade(1f, 0.25f))
                .Append(t.DOScale(scale, 0.2f).SetEase(Ease.OutQuad))
                .Append(t.DOLocalMove(toLocal, 0.6f).SetEase(Ease.InOutSine))
                .AppendInterval(0.35f)
                .Append(renderer.DOFade(0f, 0.25f))
                .AppendInterval(0.45f)
                .SetLoops(-1)
                .SetLink(_hand);
        }

        private static GameObject CreatePanel(Scene scene, string textKey, TMP_Text style)
        {
            var canvas = OverlayDialog.CreateCanvas(scene, "TutorialCanvas", CanvasSorting);
            // Подсказка не ловит касания
            Object.Destroy(canvas.GetComponent<UnityEngine.UI.GraphicRaycaster>());
            var area = SafeAreaFitter.CreateArea(canvas.transform);

            var rim = UiSprites.CreateImage(area, "PanelRim", UiSprites.Rounded, PanelRim);
            UiIcons.SetCornerRadius(rim, 48f);
            rim.rectTransform.sizeDelta = PanelSize;
            rim.rectTransform.anchoredPosition = new Vector2(0f, PanelY);
            rim.raycastTarget = false;
            var fill = UiSprites.CreateImage(rim.transform, "PanelFill", UiSprites.Rounded, PanelFill);
            UiIcons.SetCornerRadius(fill, 42f);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = new Vector2(6f, 6f);
            fill.rectTransform.offsetMax = new Vector2(-6f, -6f);
            fill.raycastTarget = false;

            var text = OverlayDialog.CreateText(rim.transform, "Text", style, textKey, 62f, PanelSize - new Vector2(80f, 50f));
            text.color = Cream;
            // Длинную подсказку переносим на две строки, а не мельчим
            text.textWrappingMode = TextWrappingModes.Normal;
            text.fontSizeMin = 44f;

            // Плашка появляется мягко, снизу
            rim.rectTransform.anchoredPosition = new Vector2(0f, PanelY - 60f);
            rim.rectTransform.DOAnchorPosY(PanelY, 0.35f).SetEase(Ease.OutBack).SetLink(canvas.gameObject);
            return canvas.gameObject;
        }

        /// <summary>Рука указательным пальцем вверх; кончик пальца — точка касания (опорная точка спрайта).</summary>
        private static Sprite HandSprite => _handSprite != null ? _handSprite : (_handSprite = MakeHand());

        private static readonly Color HandFill = new Color(1f, 0.93f, 0.82f, 1f);
        private static readonly Color HandOutline = new Color(0.3f, 0.16f, 0.06f, 1f);
        private const float Outline = 0.035f;
        private static readonly Vector2 Fingertip = new Vector2(0.42f, 0.95f);

        private static Sprite MakeHand()
        {
            const int size = 128;
            const int samples = 4;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int fill = 0, outline = 0;
                for (int sy = 0; sy < samples; sy++)
                for (int sx = 0; sx < samples; sx++)
                {
                    var p = new Vector2((x + (sx + 0.5f) / samples) / size, (y + (sy + 0.5f) / samples) / size);
                    float d = HandDistance(p);
                    if (d <= 0f) fill++;
                    else if (d <= Outline) outline++;
                }
                float n = samples * samples;
                float a = (fill + outline) / n;
                var color = a > 0f ? Color.Lerp(HandOutline, HandFill, fill / (float)(fill + outline)) : Color.clear;
                color.a = a;
                texture.SetPixel(x, y, color);
            }
            texture.Apply();
            // Опорная точка — кончик пальца, чуть ниже края контура
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(Fingertip.x, Fingertip.y - 0.04f), 100f);
        }

        // Расстояние до формы руки (< 0 — внутри): ладонь, указательный палец, большой палец, согнутые пальцы
        private static float HandDistance(Vector2 p)
        {
            float d = RoundedBox(p, new Vector2(0.5f, 0.27f), new Vector2(0.2f, 0.2f), 0.1f);
            d = Mathf.Min(d, Capsule(p, new Vector2(0.42f, 0.4f), new Vector2(Fingertip.x, Fingertip.y - 0.08f), 0.075f));
            d = Mathf.Min(d, Capsule(p, new Vector2(0.33f, 0.28f), new Vector2(0.16f, 0.44f), 0.065f));
            d = Mathf.Min(d, Capsule(p, new Vector2(0.56f, 0.44f), new Vector2(0.56f, 0.52f), 0.065f));
            d = Mathf.Min(d, Capsule(p, new Vector2(0.68f, 0.42f), new Vector2(0.68f, 0.48f), 0.06f));
            return d;
        }

        private static float Capsule(Vector2 p, Vector2 a, Vector2 b, float r)
        {
            var ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t) - r;
        }

        private static float RoundedBox(Vector2 p, Vector2 center, Vector2 half, float r)
        {
            var q = new Vector2(Mathf.Abs(p.x - center.x), Mathf.Abs(p.y - center.y)) - half + Vector2.one * r;
            return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
        }
    }
}
