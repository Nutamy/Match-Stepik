using System.Collections.Generic;
using DG.Tweening;
using Game.Score;
using Game.Tiles;
using UnityEngine;
using Grid = Game.GridSystem.Grid;

namespace Game.Chest
{
    /// <summary>
    /// Сундуки на поле. Каждый — неподвижная «фишка» в сетке (TileKind.Chest): её нельзя двигать и собрать в линию,
    /// фишки падают сквозь неё, как сквозь пустые клетки. Совпадение или взрыв рядом бьёт сундук;
    /// разбитый сундук освобождает клетку и засчитывается цели уровня (ключ цели — сами сундуки, см. IGoalIcon).
    /// </summary>
    public class ChestBoard : IGoalIcon
    {
        private readonly ChestLayer _layer;
        private readonly Grid _grid;
        private readonly Dictionary<Vector2Int, Tile> _tiles = new Dictionary<Vector2Int, Tile>();
        private readonly HashSet<Vector2Int> _wasStrong = new HashSet<Vector2Int>();
        private readonly Transform _board;
        private static TileConfig _config;

        public Sprite Icon => UI.ChestSprite.Plain;
        public int Total => _layer.Total;
        public bool HasChests => _layer.Total > 0;

        // Один конфиг на все сундуки: неподвижная клетка без цвета
        private static TileConfig Config => _config != null
            ? _config
            : _config = TileConfig.CreateRuntime(UI.ChestSprite.Plain, TileKind.Chest, false, UI.ChestSprite.ChipColor);

        public ChestBoard(Transform board, Grid grid, IEnumerable<(Vector2Int Cell, int Strength)> chests,
            System.Func<int, int, bool> isPlayable)
        {
            _board = board;
            _grid = grid;
            _layer = new ChestLayer(chests, grid.Width, grid.Height, isPlayable);
            foreach (var pair in _layer.Chests)
            {
                var cell = pair.Key;
                var go = new GameObject($"Chest {cell.x},{cell.y}", typeof(SpriteRenderer), typeof(Tile));
                go.transform.SetParent(board, false);
                go.transform.localPosition = grid.GridToWorld(cell.x, cell.y);
                var tile = go.GetComponent<Tile>();
                tile.SetTileConfig(Config);
                var renderer = go.GetComponent<SpriteRenderer>();
                if (pair.Value >= 2) _wasStrong.Add(cell);
                renderer.sprite = UI.ChestSprite.For(pair.Value, _wasStrong.Contains(cell));
                renderer.sortingOrder = 0;
                // Как фишки: виден только внутри поля
                renderer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                grid.SetValue(cell.x, cell.y, tile);
                _tiles[cell] = tile;
            }
        }

        public bool Has(Vector2Int cell) => _layer.Has(cell);

        /// <summary>
        /// Волна удаления (клетки убранных фишек): бьёт сундуки рядом. Разбитые сразу уходят из сетки,
        /// чтобы на их место упали фишки. Картинку меняет ShowHit — когда до сундука дошёл взрыв.
        /// </summary>
        public List<(Vector2Int Cell, int Left)> Hit(IEnumerable<Vector2Int> removed)
        {
            var hits = _layer.Hit(removed);
            foreach (var (cell, left) in hits)
            {
                if (left > 0 || !_tiles.TryGetValue(cell, out var tile)) continue;
                if (_grid.GetValue(cell.x, cell.y) == tile) _grid.SetValue(cell.x, cell.y, null);
            }
            return hits;
        }

        /// <summary>Показать удар: сундук трескается или разлетается. true — разбит; world — где стоял.</summary>
        public bool ShowHit(Vector2Int cell, int left, out Vector3 world)
        {
            world = default;
            if (!_tiles.TryGetValue(cell, out var tile) || tile == null) return false;
            var t = tile.transform;
            world = t.position;
            t.DOComplete();
            if (left > 0)
            {
                tile.GetComponent<SpriteRenderer>().sprite = UI.ChestSprite.For(left, _wasStrong.Contains(cell));
                t.DOPunchRotation(new Vector3(0f, 0f, 12f), 0.3f, 10).SetLink(tile.gameObject);
                t.DOPunchScale(Vector3.one * 0.15f, 0.3f, 8).SetLink(tile.gameObject);
                return false;
            }

            _tiles.Remove(cell);
            var renderer = tile.GetComponent<SpriteRenderer>();
            DOTween.Sequence()
                .Append(t.DOScale(t.localScale * 1.2f, 0.08f))
                .Append(t.DOScale(Vector3.zero, 0.2f).SetEase(Ease.InBack))
                .Join(renderer.DOFade(0f, 0.2f))
                .OnComplete(() => Object.Destroy(tile.gameObject))
                .SetLink(tile.gameObject);
            return true;
        }

        /// <summary>Масштаб сундука для полёта к счётчику цели.</summary>
        public Vector3 PieceScale => _board != null ? _board.lossyScale * 0.9f : Vector3.one;
    }
}
