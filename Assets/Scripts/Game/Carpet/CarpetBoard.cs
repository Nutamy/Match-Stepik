using System.Collections.Generic;
using DG.Tweening;
using Game.Score;
using UnityEngine;
using Grid = Game.GridSystem.Grid;

namespace Game.Carpet
{
    /// <summary>
    /// Ковёр на поле: под каждой покрытой клеткой лежит кусок текемета. Убрали фишку на клетке —
    /// кусок сворачивается, и он засчитывается цели уровня (ключ цели — сам ковёр, см. IGoalIcon).
    /// </summary>
    public class CarpetBoard : IGoalIcon
    {
        // Под фишками (они рисуются с порядком 0), но над фоновым холстом: он дальше от камеры
        private const int SortingOrder = 0;
        private const float DepthBehindTiles = 0.05f;

        private readonly CarpetLayer _layer;
        private readonly Dictionary<Vector2Int, SpriteRenderer> _pieces = new Dictionary<Vector2Int, SpriteRenderer>();
        private readonly Dictionary<Vector2Int, SpriteRenderer> _frames = new Dictionary<Vector2Int, SpriteRenderer>();
        // Над фишкой (0) и её особой картинкой (1), под вспышками и всплывающими очками
        private const int FrameSortingOrder = 2;
        private readonly Transform _board;

        public Sprite Icon => UI.CarpetSprite.Piece;
        public int Total => _layer.Total;
        public bool HasCarpet => _layer.Total > 0;

        public CarpetBoard(Transform board, Grid grid, IEnumerable<Vector2Int> cells, System.Func<int, int, bool> isPlayable)
        {
            _board = board;
            _layer = new CarpetLayer(cells, grid.Width, grid.Height, isPlayable);
            foreach (var cell in _layer.Cells)
            {
                var go = new GameObject($"Carpet {cell.x},{cell.y}", typeof(SpriteRenderer));
                go.transform.SetParent(board, false);
                var p = grid.GridToWorld(cell.x, cell.y);
                go.transform.localPosition = new Vector3(p.x, p.y, p.z + DepthBehindTiles);
                var renderer = go.GetComponent<SpriteRenderer>();
                renderer.sprite = UI.CarpetSprite.Piece;
                renderer.sortingOrder = SortingOrder;
                // Спрайт ровно в клетку
                float size = renderer.sprite.rect.width / renderer.sprite.pixelsPerUnit;
                go.transform.localScale = Vector3.one / size;
                _pieces[cell] = renderer;

                // Рамка поверх фишки: фишка закрывает кусок почти целиком, а по рамке видно, где ковёр ещё есть
                var frameGo = new GameObject($"CarpetFrame {cell.x},{cell.y}", typeof(SpriteRenderer));
                frameGo.transform.SetParent(board, false);
                frameGo.transform.localPosition = new Vector3(p.x, p.y, p.z - DepthBehindTiles);
                var frame = frameGo.GetComponent<SpriteRenderer>();
                frame.sprite = UI.CarpetSprite.Frame;
                frame.sortingOrder = FrameSortingOrder;
                float frameSize = frame.sprite.rect.width / frame.sprite.pixelsPerUnit;
                frameGo.transform.localScale = Vector3.one / frameSize;
                _frames[cell] = frame;
            }
            _grid = grid;
            RebuildOutline();
        }

        // ---------- Кайма по контуру оставшегося ковра: выступает из-под фишек, чтобы ковёр было видно ----------

        private const float BorderWidth = 0.14f;
        private const float ShadowWidth = 0.05f;
        private readonly Grid _grid;
        private readonly List<GameObject> _outline = new List<GameObject>();

        private void RebuildOutline()
        {
            foreach (var go in _outline) if (go != null) Object.Destroy(go);
            _outline.Clear();
            if (_board == null) return;
            var sides = new[] { Vector2Int.left, Vector2Int.right, Vector2Int.down, Vector2Int.up };
            foreach (var cell in _layer.Cells)
            {
                var center = _grid.GridToWorld(cell.x, cell.y);
                foreach (var side in sides)
                {
                    if (_layer.Has(cell + side)) continue;
                    // Тёмная линия снаружи и золотая полоса — у самого края клетки
                    AddStrip(center, side, 0.5f + BorderWidth - ShadowWidth / 2f, ShadowWidth, UI.CarpetSprite.BorderShadow);
                    AddStrip(center, side, 0.5f + (BorderWidth - ShadowWidth) / 2f, BorderWidth - ShadowWidth, UI.CarpetSprite.Border);
                }
            }
        }

        // Полоса вдоль стороны клетки: offset — от центра клетки до середины полосы, thickness — толщина
        private void AddStrip(Vector3 center, Vector2Int side, float offset, float thickness, Color color)
        {
            var go = new GameObject("CarpetBorder", typeof(SpriteRenderer));
            go.transform.SetParent(_board, false);
            bool horizontal = side.y != 0;
            // Полоса длиннее клетки на ширину каймы с обеих сторон, чтобы углы сходились
            float length = 1f + 2f * BorderWidth;
            go.transform.localPosition = new Vector3(center.x + side.x * offset, center.y + side.y * offset,
                center.z + DepthBehindTiles + 0.01f);
            go.transform.localScale = horizontal ? new Vector3(length, thickness, 1f) : new Vector3(thickness, length, 1f);
            var r = go.GetComponent<SpriteRenderer>();
            r.sprite = UI.CarpetSprite.White;
            r.color = color;
            r.sortingOrder = SortingOrder;
            _outline.Add(go);
        }

        /// <summary>Фишку на клетке убрали. true — ковёр там был и теперь убран; world — где он лежал.</summary>
        public bool TryClear(Vector2Int cell, out Vector3 world)
        {
            world = default;
            if (!_layer.Clear(cell) || !_pieces.TryGetValue(cell, out var piece) || piece == null) return false;
            _pieces.Remove(cell);
            world = piece.transform.position;
            RebuildOutline();
            if (_frames.TryGetValue(cell, out var frame) && frame != null)
            {
                _frames.Remove(cell);
                var ft = frame.transform;
                DOTween.Sequence()
                    .Append(ft.DOScale(ft.localScale * 1.15f, 0.1f))
                    .Append(frame.DOFade(0f, 0.2f))
                    .OnComplete(() => Object.Destroy(frame.gameObject))
                    .SetLink(frame.gameObject);
            }
            var t = piece.transform;
            DOTween.Sequence()
                .Append(t.DOScale(t.localScale * 1.12f, 0.08f))
                .Append(t.DOScale(Vector3.zero, 0.22f).SetEase(Ease.InBack))
                .Join(piece.DOFade(0f, 0.22f))
                .OnComplete(() => Object.Destroy(piece.gameObject))
                .SetLink(piece.gameObject);
            return true;
        }

        /// <summary>Масштаб куска ковра (для полёта к счётчику).</summary>
        public Vector3 PieceScale => _board != null ? _board.lossyScale / (UI.CarpetSprite.Piece.rect.width / UI.CarpetSprite.Piece.pixelsPerUnit) : Vector3.one;
    }
}
