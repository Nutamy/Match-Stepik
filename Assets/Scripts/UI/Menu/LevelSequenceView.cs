using DG.Tweening;
using System.Collections.Generic;
using UI.Menu.Levels;
using UnityEngine;
using UnityEngine.UI;
using VContainer;
using VContainer.Unity;

namespace UI.Menu
{
    /// <summary>
    /// Карта уровней: кнопки идут змейкой снизу вверх по тропинке из точек, пройденная часть тропинки золотая.
    /// Над последним уровнем табличка «Скоро новые уровни». Карта прокручивается и сама встаёт на текущий уровень.
    /// Раскладка считается в <see cref="LevelMapLayout"/>.
    /// </summary>
    public class LevelSequenceView : MonoBehaviour
    {
        [SerializeField] private StartLevelButton _buttonPrefab;
        [SerializeField] private Transform _contentParent;

        // Деревянная кнопка для окон меню (выход, настройки) — та же, что в окнах уровня
        [SerializeField] private Sprite _dialogButtonSprite;

        private static readonly Color PassedDot = new Color(1f, 0.82f, 0.25f, 1f);
        private static readonly Color FutureDot = new Color(1f, 1f, 1f, 0.75f);
        private static readonly Color DotOutline = new Color(0.36f, 0.19f, 0.06f, 0.85f);
        private const float DotSize = 24f;
        private static readonly Color CurrentGlow = new Color(1f, 0.95f, 0.55f, 0.95f);
        private static readonly Vector2 CurrentGlowSize = new Vector2(560f, 400f);
        private static readonly Vector2 SignSize = new Vector2(600f, 400f);

        public StartLevelButton ButtonPrefab => _buttonPrefab;
        public IReadOnlyList<StartLevelButton> SpawnedButtons => _spawnedButtons;
        public Sprite DialogButtonSprite => _dialogButtonSprite != null ? _dialogButtonSprite
            : (_buttonPrefab != null ? _buttonPrefab.Sprite : null);
        public TMPro.TMP_Text TextStyle => _buttonPrefab != null ? _buttonPrefab.LabelStyle : null;

        private SetupLevelSequence _setupLevelSequence;
        private readonly List<StartLevelButton> _spawnedButtons = new List<StartLevelButton>();
        private IObjectResolver _resolver;
        private GameObject _decor;

        [Inject]
        private void Construct(SetupLevelSequence setupLevelSequence, IObjectResolver resolver)
        {
            _setupLevelSequence = setupLevelSequence;
            _resolver = resolver;
        }

        public List<StartLevelButton> SetupButtonsView(int playerMaxLevel)
        {
            // 1. Очищаем старые кнопки и убиваем их анимации ПЕРЕД созданием новых
            foreach (var btn in _spawnedButtons)
            {
                if (btn != null)
                {
                    btn.transform.DOKill();
                    Destroy(btn.gameObject);
                }
            }
            _spawnedButtons.Clear();
            if (_decor != null) Destroy(_decor);

            if (_setupLevelSequence.AllLevels == null)
            {
                Debug.LogError("[LevelSequenceView] AllLevels is null!");
                return _spawnedButtons;
            }

            var sequence = _setupLevelSequence.AllLevels.LevelSequence;
            int count = sequence.Count;
            var content = PrepareContent(count);

            // 2. Тропинка и табличка — под кнопками, поэтому создаются первыми
            _decor = new GameObject("MapDecor", typeof(RectTransform));
            _decor.transform.SetParent(content, false);
            OverlayDialog.Stretch((RectTransform)_decor.transform);
            BuildPath(_decor.transform, count, playerMaxLevel);
            BuildSign(_decor.transform, count);
            if (playerMaxLevel >= 1 && playerMaxLevel <= count) BuildCurrentGlow(_decor.transform, playerMaxLevel - 1);

            // 3. Кнопки уровней по местам на карте
            for (int i = 0; i < count; i++)
            {
                StartLevelButton newButton = _resolver.Instantiate(_buttonPrefab, content);
                Place((RectTransform)newButton.transform, LevelMapLayout.NodePosition(i));

                // СРАЗУ выключаем, чтобы она не мелькнула до начала анимации
                newButton.gameObject.SetActive(false);
                newButton.Init(sequence[i], playerMaxLevel);
                _spawnedButtons.Add(newButton);
            }

            ScrollTo(content, Mathf.Clamp(playerMaxLevel - 1, 0, count - 1), count);
            return _spawnedButtons; // Передаем список выключенных кнопок в MenuView
        }

        /// <summary>Содержимое прокрутки во всю ширину и высотой с карту; сетку из сцены выключаем.</summary>
        private RectTransform PrepareContent(int count)
        {
            var content = (RectTransform)_contentParent;
            var grid = content.GetComponent<LayoutGroup>();
            if (grid != null) grid.enabled = false;
            var fitter = content.GetComponent<ContentSizeFitter>();
            if (fitter != null) fitter.enabled = false;

            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(0f, LevelMapLayout.ContentHeight(count));
            content.anchoredPosition = Vector2.zero;
            return content;
        }

        /// <summary>
        /// Точка карты привязывается к доле ширины (x) и к низу карты (y):
        /// на узком экране змейка сжимается по ширине, а не уезжает за край.
        /// </summary>
        private static void Place(RectTransform rect, Vector2 mapPoint)
        {
            float x = 0.5f + mapPoint.x / LevelMapLayout.ReferenceWidth;
            rect.anchorMin = rect.anchorMax = new Vector2(x, 0f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, mapPoint.y);
        }

        private static void BuildPath(Transform parent, int count, int playerMaxLevel)
        {
            for (int i = 0; i + 1 < count; i++)
            {
                // Отрезок к уровню i+2 пройден, если этот уровень уже открыт
                bool passed = i + 2 <= playerMaxLevel;
                foreach (var point in LevelMapLayout.PathDots(i, count))
                {
                    var dot = UiSprites.CreateImage(parent, "Dot", UiSprites.Circle, passed ? PassedDot : FutureDot);
                    dot.raycastTarget = false;
                    dot.rectTransform.sizeDelta = Vector2.one * DotSize;
                    Place(dot.rectTransform, point);
                    var outline = dot.gameObject.AddComponent<Outline>();
                    outline.effectColor = DotOutline;
                    outline.effectDistance = new Vector2(3f, -3f);
                }
            }
        }

        private void BuildSign(Transform parent, int count)
        {
            if (count <= 0) return;
            var sign = UiSprites.CreateImage(parent, "ComingSoon", DialogButtonSprite, Color.white);
            sign.raycastTarget = false;
            sign.type = Image.Type.Simple;
            sign.preserveAspect = true;
            sign.rectTransform.sizeDelta = SignSize;
            Place(sign.rectTransform, LevelMapLayout.SignPosition(count));
            OverlayDialog.CreateText(sign.rectTransform, "Label", TextStyle, "map.soon", 46f,
                Vector2.Scale(SignSize, OverlayDialog.WoodLabelArea));
        }

        /// <summary>
        /// Текущий уровень: тёплое мягкое свечение под табличкой, которое медленно дышит.
        /// Лежит на карте под кнопками, а не внутри кнопки: иначе оно рисовалось бы поверх таблички.
        /// </summary>
        private static void BuildCurrentGlow(Transform parent, int index)
        {
            var glow = UiSprites.CreateImage(parent, "CurrentGlow", UiSprites.Glow, CurrentGlow);
            glow.raycastTarget = false;
            glow.rectTransform.sizeDelta = CurrentGlowSize;
            Place(glow.rectTransform, LevelMapLayout.NodePosition(index));
            glow.transform.localScale = Vector3.one * 0.85f;
            glow.transform.DOScale(1.1f, 0.9f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(glow.gameObject);
        }

        /// <summary>Сразу показываем карту на текущем уровне, а не с самого верха.</summary>
        private void ScrollTo(RectTransform content, int index, int count)
        {
            var scroll = content.GetComponentInParent<ScrollRect>();
            var viewport = scroll != null && scroll.viewport != null ? scroll.viewport : (RectTransform)content.parent;
            Canvas.ForceUpdateCanvases();
            float offset = LevelMapLayout.ScrollOffset(index, count, viewport.rect.height);
            if (scroll != null) scroll.StopMovement();
            content.anchoredPosition = new Vector2(0f, offset);
        }
    }
}
