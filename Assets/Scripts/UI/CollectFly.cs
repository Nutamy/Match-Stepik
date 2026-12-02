using DG.Tweening;
using UnityEngine;

namespace UI
{
    /// <summary>Собранная фишка летит к счётчику цели «собери N»: копия картинки подпрыгивает и улетает вверх к счётчику.</summary>
    public static class CollectFly
    {
        // Над полем и вспышками
        private const int SortingOrder = 900;
        private const float Duration = 0.55f;

        public static void Play(Transform board, Sprite sprite, Vector3 from, Vector3 to, Vector3 scale)
        {
            if (board == null || sprite == null) return;
            var go = new GameObject("CollectFly", typeof(SpriteRenderer));
            go.transform.SetParent(board, true);
            go.transform.position = from;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = SortingOrder;

            // Цель на холсте счёта: та же камера, берём только x и y
            var target = new Vector3(to.x, to.y, from.z);
            DOTween.Sequence()
                .Append(go.transform.DOScale(scale * 1.25f, 0.12f).SetEase(Ease.OutQuad))
                .Append(go.transform.DOMove(target, Duration).SetEase(Ease.InCubic))
                .Join(go.transform.DOScale(scale * 0.55f, Duration).SetEase(Ease.InQuad))
                .OnComplete(() => Object.Destroy(go))
                .SetLink(go);
        }
    }
}
