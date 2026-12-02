using Game.Board;
using Game.MatchTiles;
using Game.Tiles;
using TMPro;
using UI;
using UnityEngine;
using Grid = Game.GridSystem.Grid;

namespace Game.Tutorial
{
    /// <summary>
    /// Обучение на уровнях 1–3: в первый ход уровня рука показывает нужный ход, внизу — текст.
    /// На первом уровне с ковром и на первом уровне «собери» — только текст о цели.
    /// Подсказка уходит после первого хода игрока и больше на этом уровне не показывается
    /// (если выйти из уровня, не сделав хода, она появится снова).
    /// </summary>
    public class LevelTutorial
    {
        private const string DoneKeyPrefix = "Tutorial.Done.";

        private readonly int _level;
        private readonly TutorialStep _step;
        private readonly Grid _grid;
        private readonly GameBoard _board;
        private readonly TMP_Text _style;
        private TutorialView _view;
        private bool _tried;

        public LevelTutorial(int level, Grid grid, GameBoard board, TMP_Text style, bool isCollect = false, bool hasCarpet = false,
            bool hasChests = false, bool hasDrops = false)
        {
            _level = level;
            _step = TutorialPlan.For(level, isCollect, hasCarpet, hasChests, hasDrops);
            _grid = grid;
            _board = board;
            _style = style;
        }

        public bool IsShown => _view != null;

        public static bool IsDone(int level) => PlayerPrefs.GetInt(DoneKeyPrefix + level, 0) == 1;

        private string DoneKey => TutorialPlan.DoneKey(_step, _level);

        /// <summary>Забыть пройденные уроки: подсказки на уровнях 1–3 покажутся снова.</summary>
        public static void ResetAll()
        {
            for (int level = 1; level <= 3; level++) PlayerPrefs.DeleteKey(DoneKeyPrefix + level);
            PlayerPrefs.DeleteKey(TutorialPlan.DoneKey(TutorialStep.Collect, 0));
            PlayerPrefs.DeleteKey(TutorialPlan.DoneKey(TutorialStep.Carpet, 0));
            PlayerPrefs.DeleteKey(TutorialPlan.DoneKey(TutorialStep.Chest, 0));
            PlayerPrefs.DeleteKey(TutorialPlan.DoneKey(TutorialStep.Drop, 0));
            PlayerPrefs.Save();
        }

        /// <summary>Первый ход уровня: готовит поле и показывает руку. Возвращает true, если подсказка на экране.</summary>
        public bool TryShow()
        {
            if (_tried) return IsShown;
            _tried = true;
            if (_step == TutorialStep.None || PlayerPrefs.GetInt(DoneKey, 0) == 1 || _board == null) return false;

            if (TutorialPlan.IsTextOnly(_step))
            {
                _view = new TutorialView(_board.gameObject.scene, null, default, default, TutorialPlan.TextKey(_step), _style);
                return true;
            }

            if (!PrepareMove(out var from, out var to)) return false;
            var fromLocal = _grid.GridToWorld(from.x, from.y);
            var toLocal = _grid.GridToWorld(to.x, to.y);
            _view = new TutorialView(_board.gameObject.scene, _board.transform, fromLocal, toLocal,
                TutorialPlan.TextKey(_step), _style);
            return true;
        }

        /// <summary>Игрок сделал ход: подсказка выполнила своё.</summary>
        public void OnPlayerMove()
        {
            if (_view == null) return;
            _view.Hide();
            _view = null;
            PlayerPrefs.SetInt(DoneKey, 1);
            PlayerPrefs.Save();
        }

        /// <summary>Выход из уровня: убрать руку, урок не засчитывать.</summary>
        public void Dispose()
        {
            _view?.Hide();
            _view = null;
        }

        private bool PrepareMove(out Vector2Int from, out Vector2Int to)
        {
            from = to = default;
            switch (_step)
            {
                case TutorialStep.Match3:
                    return MoveFinder.TryFindMoveNearCenter(_grid.Width, _grid.Height, Key, 3, out from, out to);

                case TutorialStep.Rocket:
                    if (MoveFinder.TryFindMoveNearCenter(_grid.Width, _grid.Height, Key, 4, out from, out to)) return true;
                    if (!TutorialPlan.TryPlantFourMove(_grid.Width, _grid.Height, Color, Key, out var changes, out from, out to))
                        return _board.TryFindMove(out from, out to);
                    foreach (var pair in changes)
                        _grid.GetValue(pair.Key.x, pair.Key.y).SetTileConfig((TileConfig)pair.Value);
                    return true;

                case TutorialStep.Combo:
                    if (!TutorialPlan.TryPickComboCells(_grid.Width, _grid.Height, Color, out from, out to)) return false;
                    _grid.GetValue(from.x, from.y).SetSpecial(TileSpecial.RocketHorizontal);
                    _grid.GetValue(to.x, to.y).SetSpecial(TileSpecial.Bomb);
                    return true;
            }
            return false;
        }

        private object Key(int x, int y) => MatchFinder.GetMatchKey(_grid.GetValue(x, y));

        private object Color(int x, int y)
        {
            var tile = _grid.GetValue(x, y);
            if (tile == null || !tile.IsInteractable || tile.Special != TileSpecial.None) return null;
            return tile.TileConfig;
        }
    }
}
