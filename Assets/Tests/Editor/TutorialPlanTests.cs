using System.Collections.Generic;
using Game.MatchTiles;
using Game.Tutorial;
using NUnit.Framework;
using UnityEngine;

namespace Tests
{
    public class TutorialPlanTests
    {
        // Строки сверху вниз; '.' — пустая клетка, 'S' — особая фишка (без цвета, свой ключ)
        private class Board
        {
            private readonly char[,] _cells;
            public int Width { get; }
            public int Height { get; }

            public Board(params string[] rows)
            {
                Height = rows.Length;
                Width = rows[0].Length;
                _cells = new char[Width, Height];
                for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    _cells[x, y] = rows[Height - 1 - y][x];
            }

            public object Color(int x, int y) => char.IsLower(_cells[x, y]) ? (object)_cells[x, y] : null;

            public object Key(int x, int y)
            {
                char c = _cells[x, y];
                if (c == '.') return null;
                if (c == 'S') return new Vector2Int(x, y);
                return c;
            }

            public void Apply(Dictionary<Vector2Int, object> changes)
            {
                foreach (var pair in changes) _cells[pair.Key.x, pair.Key.y] = (char)pair.Value;
            }
        }

        [Test]
        public void Steps_ForFirstThreeLevelsOnly()
        {
            Assert.AreEqual(TutorialStep.Match3, TutorialPlan.For(1));
            Assert.AreEqual(TutorialStep.Rocket, TutorialPlan.For(2));
            Assert.AreEqual(TutorialStep.Combo, TutorialPlan.For(3));
            Assert.AreEqual(TutorialStep.None, TutorialPlan.For(4));
            Assert.AreEqual(TutorialStep.None, TutorialPlan.For(0));
            Assert.IsNull(TutorialPlan.TextKey(TutorialStep.None));
        }

        [Test]
        public void GoalTips_FirstCarpetOrCollectLevel_TextOnly_OncePerGame()
        {
            Assert.AreEqual(TutorialStep.Carpet, TutorialPlan.For(7, isCollect: false, hasCarpet: true));
            Assert.AreEqual(TutorialStep.Collect, TutorialPlan.For(5, isCollect: true, hasCarpet: false));
            Assert.AreEqual(TutorialStep.Match3, TutorialPlan.For(1, isCollect: true, hasCarpet: true), "уроки ходов важнее");
            Assert.IsTrue(TutorialPlan.IsTextOnly(TutorialStep.Carpet));
            Assert.IsFalse(TutorialPlan.IsTextOnly(TutorialStep.Rocket));
            // Подсказка о цели — одна на игру, уроки ходов — по уровню
            Assert.AreEqual(TutorialPlan.DoneKey(TutorialStep.Carpet, 7), TutorialPlan.DoneKey(TutorialStep.Carpet, 11));
            Assert.AreEqual("Tutorial.Done.2", TutorialPlan.DoneKey(TutorialStep.Rocket, 2));
            Assert.IsNotNull(TutorialPlan.TextKey(TutorialStep.Collect));
            Assert.IsNotNull(TutorialPlan.TextKey(TutorialStep.Carpet));
        }

        [Test]
        public void PlantFourMove_GivesFourInRowMove_WithoutReadyLines()
        {
            // Шахматка из трёх цветов: ходов на 4 нет
            var board = new Board(
                "abcabca",
                "bcabcab",
                "cabcabc",
                "abcabca",
                "bcabcab",
                "cabcabc",
                "abcabca");
            Assert.IsFalse(MoveFinder.TryFindMove(board.Width, board.Height, board.Key, 4, out _, out _));

            Assert.IsTrue(TutorialPlan.TryPlantFourMove(board.Width, board.Height, board.Color, board.Key,
                out var changes, out var from, out var to));
            board.Apply(changes);

            Assert.IsFalse(MoveFinder.HasLine(board.Width, board.Height, board.Key), "готовых линий нет");
            Assert.IsTrue(MoveFinder.TryFindMove(board.Width, board.Height, board.Key, 4, out _, out _));
            Assert.AreEqual(1, Mathf.Abs(from.x - to.x) + Mathf.Abs(from.y - to.y), "клетки хода соседние");
            Assert.LessOrEqual(changes.Count, 5);
        }

        [Test]
        public void PlantFourMove_SkipsBlanksAndSpecials()
        {
            // Посередине пусто и особые фишки: подходит только нижняя часть поля
            var board = new Board(
                "......",
                "SSSSSS",
                "abcabc",
                "bcabca");
            Assert.IsTrue(TutorialPlan.TryPlantFourMove(board.Width, board.Height, board.Color, board.Key,
                out var changes, out _, out _));
            foreach (var cell in changes.Keys) Assert.LessOrEqual(cell.y, 1, $"клетка {cell}");
        }

        [Test]
        public void PlantFourMove_NoRoom_ReturnsFalse()
        {
            var board = new Board(
                "abc",
                "bca");
            Assert.IsFalse(TutorialPlan.TryPlantFourMove(board.Width, board.Height, board.Color, board.Key,
                out _, out _, out _));
        }

        [Test]
        public void MoveNearCenter_PrefersCentralMove()
        {
            // Шахматка из двух цветов: ход есть у каждой фишки
            var board = new Board(
                "bcbcbcb",
                "cbcbcbc",
                "bcbcbcb",
                "cbcbcbc",
                "bcbcbcb",
                "cbcbcbc",
                "bcbcbcb");
            Assert.IsTrue(MoveFinder.TryFindMove(board.Width, board.Height, board.Key, out var first, out _));
            Assert.AreEqual(0, first.x, "обычный поиск берёт ход у левого края");

            Assert.IsTrue(MoveFinder.TryFindMoveNearCenter(board.Width, board.Height, board.Key, 3, out var from, out var to));
            Assert.AreEqual(1, Mathf.Abs(from.x - to.x) + Mathf.Abs(from.y - to.y));
            Assert.LessOrEqual(Mathf.Abs(from.x - 3) + Mathf.Abs(from.y - 3), 1, $"ход {from}->{to} у центра");
        }

        [Test]
        public void ComboCells_AdjacentNearCenter()
        {
            var board = new Board(
                "abcab",
                "bc.bc",
                "cabca");
            Assert.IsTrue(TutorialPlan.TryPickComboCells(board.Width, board.Height, board.Color, out var a, out var b));
            Assert.AreEqual(a + Vector2Int.right, b);
            Assert.IsNotNull(board.Color(a.x, a.y));
            Assert.IsNotNull(board.Color(b.x, b.y));
        }
    }
}
