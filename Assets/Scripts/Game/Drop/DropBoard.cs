using System.Collections.Generic;
using DG.Tweening;
using Game.Score;
using Game.Tiles;
using UnityEngine;
using Grid = Game.GridSystem.Grid;

namespace Game.Drop
{
    /// <summary>
    /// Кумыс на поле: каждый торсык — неподвижная для игрока «фишка» в сетке (TileKind.Drop). Его нельзя двигать,
    /// собрать в линию или взорвать, но в RefillGridState он падает вместе с фишками. Торсык на нижней клетке
    /// столбца уходит с поля и засчитывается цели уровня (ключ цели — сам кумыс, см. IGoalIcon).
    /// </summary>
    public class DropBoard : IGoalIcon
    {
        private readonly DropLayer _layer;
        private readonly Grid _grid;
        private readonly Transform _board;
        private readonly HashSet<Tile> _items = new HashSet<Tile>();
        private static TileConfig _config;

        public Sprite Icon => UI.KumysSprite.Flask;
        public int Total => _layer.Total;
        public bool HasItems => _layer.Total > 0;

        private static TileConfig Config => _config != null
            ? _config
            : _config = TileConfig.CreateRuntime(UI.KumysSprite.Flask, TileKind.Drop, false, UI.KumysSprite.SplashColor);

        /// <summary>Падает ли эта клетка вместе с фишками: обычная фишка или торсык (пустые клетки и сундуки стоят).</summary>
        public static bool CanFall(Tile tile) =>
            tile != null && (tile.IsInteractable || tile.TileConfig != null && tile.TileConfig.TileKind == TileKind.Drop);

        public DropBoard(Transform board, Grid grid, IEnumerable<Vector2Int> cells, System.Func<int, int, bool> isPlayable)
        {
            _board = board;
            _grid = grid;
            _layer = new DropLayer(cells, grid.Width, grid.Height, isPlayable);
            foreach (var cell in _layer.Start)
            {
                var go = new GameObject($"Kumys {cell.x},{cell.y}", typeof(SpriteRenderer), typeof(Tile));
                go.transform.SetParent(board, false);
                go.transform.localPosition = grid.GridToWorld(cell.x, cell.y);
                var tile = go.GetComponent<Tile>();
                tile.SetTileConfig(Config);
                var renderer = go.GetComponent<SpriteRenderer>();
                renderer.sortingOrder = 0;
                // Как фишки: виден только внутри поля
                renderer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                grid.SetValue(cell.x, cell.y, tile);
                _items.Add(tile);
            }
        }

        /// <summary>Нижняя клетка столбца x: туда надо довести торсык.</summary>
        public int Bottom(int x) => _layer.Bottom(x);

        /// <summary>
        /// Торсыки, которые стоят на нижней клетке своего столбца: убираются из сетки и засчитываются.
        /// Картинку уводит ShowArrived.
        /// </summary>
        public List<(Tile Tile, Vector2Int Cell)> TakeArrived()
        {
            var taken = new List<(Tile, Vector2Int)>();
            foreach (var cell in _layer.Arrived((x, y) => _items.Contains(_grid.GetValue(x, y))))
            {
                var tile = _grid.GetValue(cell.x, cell.y);
                _grid.SetValue(cell.x, cell.y, null);
                _items.Remove(tile);
                _layer.Collect();
                taken.Add((tile, cell));
            }
            return taken;
        }

        /// <summary>Торсык дошёл: подпрыгивает и исчезает (к счётчику летит копия). Возвращает, где он стоял.</summary>
        public Vector3 ShowArrived(Tile tile)
        {
            if (tile == null) return default;
            var t = tile.transform;
            var world = t.position;
            var renderer = tile.GetComponent<SpriteRenderer>();
            t.DOComplete();
            DOTween.Sequence()
                .Append(t.DOScale(t.localScale * 1.2f, 0.1f))
                .Append(t.DOScale(Vector3.zero, 0.18f).SetEase(Ease.InBack))
                .Join(renderer.DOFade(0f, 0.18f))
                .OnComplete(() => Object.Destroy(tile.gameObject))
                .SetLink(tile.gameObject);
            return world;
        }

        /// <summary>Масштаб торсыка для полёта к счётчику цели.</summary>
        public Vector3 PieceScale => _board != null ? _board.lossyScale * 0.9f : Vector3.one;
    }
}
