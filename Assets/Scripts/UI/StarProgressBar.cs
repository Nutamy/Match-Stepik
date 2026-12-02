using DG.Tweening;
using Game.Score;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Шкала очков под счётом: заполняется по мере игры, на ней три звезды —
    /// у цели уровня, у порога второй и третьей звезды. Достигнутая звезда загорается.
    /// Звёзды стоят на шкале через равные отрезки, а заливка внутри каждого отрезка идёт по очкам:
    /// при шкале «по очкам» вторая и третья звезды слипались у конца и третья казалась ближе, чем есть.
    /// </summary>
    public class StarProgressBar
    {
        private static readonly Color BackColor = new Color(0.22f, 0.11f, 0.04f, 0.9f);
        private static readonly Color FillColor = new Color(1f, 0.78f, 0.18f, 1f);
        private const float Padding = 4f;
        // Где на шкале стоят звёзды: цель, вторая, третья
        private static readonly float[] StarSlots = { 0.4f, 0.7f, 1f };

        private readonly GameProgress _progress;
        private readonly RectTransform _fill;
        private readonly Image[] _stars = new Image[StarRating.MaxStars];
        private int _litStars;
        private Tween _fillTween;

        public RectTransform Root { get; }

        private StarProgressBar(GameProgress progress, RectTransform root, RectTransform fill)
        {
            _progress = progress;
            Root = root;
            _fill = fill;
        }

        public static StarProgressBar Create(RectTransform parent, GameProgress progress, Vector2 size, float y)
        {
            var back = UiSprites.CreateImage(parent, "StarProgressBar", UiSprites.Rounded, BackColor);
            back.raycastTarget = false;
            back.pixelsPerUnitMultiplier = 3.1f; // скругление в пол-высоты полоски
            // Панель счёта раскладывает детей в ряд (HorizontalLayoutGroup): шкала в этот ряд не входит
            back.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var root = back.rectTransform;
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 1f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = size;
            root.anchoredPosition = new Vector2(0f, y);

            var fillImage = UiSprites.CreateImage(root, "Fill", UiSprites.Rounded, FillColor);
            fillImage.raycastTarget = false;
            fillImage.pixelsPerUnitMultiplier = 5.6f;
            var fill = fillImage.rectTransform;
            fill.anchorMin = new Vector2(0f, 0f);
            fill.anchorMax = new Vector2(0f, 1f);
            fill.pivot = new Vector2(0f, 0.5f);
            fill.offsetMin = new Vector2(Padding, Padding);
            fill.offsetMax = new Vector2(Padding, -Padding);

            var bar = new StarProgressBar(progress, root, fill);
            float starSize = size.y * 2.6f;
            for (int i = 0; i < bar._stars.Length; i++)
            {
                var star = UiSprites.CreateImage(root, "BarStar" + (i + 1), UiSprites.StarEmpty, Color.white);
                star.raycastTarget = false;
                var r = star.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(bar.StarPosition(i), 0.5f);
                r.sizeDelta = new Vector2(starSize, starSize);
                r.anchoredPosition = Vector2.zero;
                bar._stars[i] = star;
            }

            bar.Refresh(animate: false);
            return bar;
        }

        // Крайняя звезда чуть внутри, чтобы не свисала с конца полоски
        private float StarPosition(int index) => Mathf.Min(StarSlots[index], 0.96f);

        /// <summary>Доля заливки: от 0 до цели — первый отрезок, дальше от порога к порогу.</summary>
        private float FillShare()
        {
            int score = _progress.Score;
            int[] thresholds = { _progress.GoalScore, _progress.TwoStarScore, _progress.ThreeStarScore };
            float fromShare = 0f;
            int fromScore = 0;
            int first = 0;
            // Уровень «собери»: первый отрезок — доля собранных фишек, дальше по очкам до второй и третьей звезды
            if (_progress.HasCollectGoals)
            {
                if (!_progress.IsGoalReached) return Mathf.Lerp(0f, StarPosition(0), _progress.Collect.Share);
                fromShare = StarPosition(0);
                first = 1;
            }
            for (int i = first; i < thresholds.Length; i++)
            {
                float toShare = StarPosition(i);
                int toScore = Mathf.Max(thresholds[i], fromScore + 1);
                if (score < toScore)
                    return Mathf.Lerp(fromShare, toShare, (score - fromScore) / (float)(toScore - fromScore));
                fromShare = toShare;
                fromScore = toScore;
            }
            return 1f;
        }

        public void Refresh(bool animate)
        {
            if (Root == null) return;
            float width = Root.rect.width - Padding * 2f;
            float target = width * Mathf.Clamp01(FillShare());
            _fillTween?.Kill();
            if (animate)
                _fillTween = DOTween.To(() => _fill.sizeDelta.x, x => _fill.sizeDelta = new Vector2(x, _fill.sizeDelta.y),
                    target, 0.35f).SetEase(Ease.OutCubic).SetLink(Root.gameObject);
            else
                _fill.sizeDelta = new Vector2(target, _fill.sizeDelta.y);
            // Пустая полоска не должна показывать «точку» из скруглений
            _fill.gameObject.SetActive(_progress.Score > 0 || _progress.HasCollectGoals && _progress.Collect.Share > 0f);

            int stars = _progress.Stars;
            for (int i = 0; i < _stars.Length; i++)
            {
                bool lit = i < stars;
                _stars[i].sprite = lit ? UiSprites.StarFull : UiSprites.StarEmpty;
                if (lit && i >= _litStars && animate)
                {
                    var t = _stars[i].transform;
                    t.DOKill();
                    t.localScale = Vector3.one;
                    _ = t.DOPunchScale(Vector3.one * 0.6f, 0.45f, 6).SetLink(t.gameObject);
                }
            }
            _litStars = stars;
        }

        /// <summary>Пороги звёзд задаются уровнем после создания шкалы — переставляем звёзды.</summary>
        public void Relayout()
        {
            for (int i = 0; i < _stars.Length; i++)
            {
                var r = _stars[i].rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(StarPosition(i), 0.5f);
            }
            _litStars = _progress.Stars;
            Refresh(animate: false);
        }
    }
}
