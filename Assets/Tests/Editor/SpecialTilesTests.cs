using System.Collections.Generic;
using System.Linq;
using Game.MatchTiles;
using NUnit.Framework;
using UnityEngine;

namespace Tests.Editor
{
    public class SpecialTilesTests
    {
        // Строки сверху вниз. '.' — пустая клетка; '#' — неподвижная клетка уровня;
        // строчная буква — обычная фишка; H — горизонтальная ракета (убирает строку),
        // V — вертикальная (убирает столбец), B — бомба (убирает 3×3), C — цветная бомба (убирает все фишки одного цвета). У особых фишек нет цвета: ключ уникален, в линии они не собираются.
        private class Board
        {
            private readonly string[] _rows;
            public int Width => _rows[0].Length;
            public int Height => _rows.Length;

            public Board(params string[] rows) => _rows = rows;

            private char At(int x, int y) => _rows[Height - 1 - y][x];

            public object Key(int x, int y)
            {
                char c = At(x, y);
                if (c == '.' || c == '#') return null;
                if (c == 'H' || c == 'V' || c == 'B' || c == 'C') return new Vector2Int(x, y);
                return c;
            }

            public TileSpecial Special(int x, int y)
            {
                switch (At(x, y))
                {
                    case 'H': return TileSpecial.RocketHorizontal;
                    case 'V': return TileSpecial.RocketVertical;
                    case 'B': return TileSpecial.Bomb;
                    case 'C': return TileSpecial.ColorBomb;
                    default: return TileSpecial.None;
                }
            }

            public bool Clearable(int x, int y) => Key(x, y) != null;

            // Цвет — только у обычных фишек (строчные буквы)
            public object Color(int x, int y) => char.IsLower(At(x, y)) ? (object)At(x, y) : null;

            public SpecialResolution Resolve(IList<Vector2Int> moved = null, IList<Vector2Int> forced = null)
            {
                var groups = MatchGrouping.FindGroups(Width, Height, Key);
                return SpecialTiles.Resolve(Width, Height, groups, Special, Clearable, moved, forced, Color);
            }
        }

        private static Vector2Int C(int x, int y) => new Vector2Int(x, y);

        [Test]
        public void FourInRow_HorizontalLine_GivesVerticalRocket()
        {
            Assert.AreEqual(TileSpecial.RocketVertical, SpecialTiles.RocketFor(MatchDirection.LongHorizontal));
            Assert.AreEqual(TileSpecial.RocketHorizontal, SpecialTiles.RocketFor(MatchDirection.LongVertical));
            Assert.AreEqual(TileSpecial.None, SpecialTiles.RocketFor(MatchDirection.Horizontal));
            Assert.AreEqual(TileSpecial.None, SpecialTiles.RocketFor(MatchDirection.FiveInARow));
            Assert.AreEqual(TileSpecial.None, SpecialTiles.RocketFor(MatchDirection.Multiply));
        }

        [Test]
        public void FourInRow_LeavesOneTileAsRocket_AndRemovesThree()
        {
            var r = new Board("baaaab").Resolve();

            Assert.AreEqual(1, r.Spawns.Count);
            Assert.AreEqual(TileSpecial.RocketVertical, r.Spawns[0].Special);
            Assert.AreEqual(3, r.Remove.Count);
            Assert.That(r.Remove, Has.No.Member(r.Spawns[0].Cell));
            Assert.IsEmpty(r.Blasts);
        }

        [Test]
        public void PlayerMove_RocketAppearsWhereTileWasMoved()
        {
            var r = new Board("baaaab").Resolve(moved: new[] { C(3, 0), C(3, 1) });
            Assert.AreEqual(C(3, 0), r.Spawns[0].Cell);
        }

        [Test]
        public void ThreeInRow_GivesNoRocket()
        {
            var r = new Board("baaab").Resolve();
            Assert.IsEmpty(r.Spawns);
            Assert.AreEqual(3, r.Remove.Count);
        }

        [Test]
        public void Rocket_HasNoColor_AndDoesNotMatch()
        {
            var r = new Board("aHa").Resolve();
            Assert.IsEmpty(r.Remove);
        }

        [Test]
        public void HorizontalRocket_ClearsWholeRow()
        {
            var r = new Board(
                "bcdbc",
                "aHacd",
                "cdbcb").Resolve(forced: new[] { C(1, 1) });

            CollectionAssert.AreEquivalent(new[] { C(0, 1), C(1, 1), C(2, 1), C(3, 1), C(4, 1) }, r.Remove);
            Assert.AreEqual(1, r.Blasts.Count);
            Assert.AreEqual(C(1, 1), r.Blasts[0].Origin);
            Assert.AreEqual(4, r.Blasts[0].Cleared.Count);
        }

        [Test]
        public void VerticalRocket_ClearsWholeColumn()
        {
            var r = new Board(
                "bcd",
                "dce",
                "aVa",
                "cdb").Resolve(forced: new[] { C(1, 1) });

            CollectionAssert.AreEquivalent(new[] { C(1, 0), C(1, 1), C(1, 2), C(1, 3) }, r.Remove);
        }

        [Test]
        public void Rocket_DoesNotClearFixedCells()
        {
            var r = new Board("aHa#bc").Resolve(forced: new[] { C(1, 0) });
            Assert.That(r.Remove, Has.No.Member(C(3, 0)));
            Assert.That(r.Remove, Has.Member(C(4, 0)));
            Assert.That(r.Remove, Has.Member(C(5, 0)));
        }

        [Test]
        public void RocketHitByRocket_FiresToo()
        {
            // Горизонтальная ракета в средней строке задевает вертикальную в столбце 4
            var r = new Board(
                "bcdbc",
                "cHabV",
                "cdbcb").Resolve(forced: new[] { C(1, 1) });

            Assert.AreEqual(2, r.Blasts.Count);
            Assert.That(r.Remove, Has.Member(C(4, 2)));
            Assert.That(r.Remove, Has.Member(C(4, 0)));
            Assert.AreEqual(7, r.Remove.Count);
        }

        [Test]
        public void MovedRocket_FiresWithoutMatch()
        {
            var board = new Board(
                "bcd",
                "cHb",
                "dbc");
            Assert.IsEmpty(board.Resolve().Remove);

            var r = board.Resolve(moved: new[] { C(1, 1), C(1, 0) }, forced: new[] { C(1, 1), C(1, 0) });
            CollectionAssert.AreEquivalent(new[] { C(0, 1), C(1, 1), C(2, 1) }, r.Remove);
            Assert.AreEqual(1, r.Blasts.Count);
        }

        [Test]
        public void NewRocket_SurvivesBlastOfOldRocket()
        {
            // Вертикальная четвёрка 'a' в столбце 0 даёт ракету во второй клетке (0,1);
            // в тот же шаг срабатывает ракета H в строке 1 и не задевает новую ракету
            var r = new Board(
                "ab",
                "ac",
                "aH",
                "ac").Resolve(forced: new[] { C(1, 1) });

            Assert.AreEqual(1, r.Spawns.Count);
            Assert.AreEqual(C(0, 1), r.Spawns[0].Cell);
            Assert.That(r.Remove, Has.No.Member(C(0, 1)));
            Assert.AreEqual(1, r.Blasts.Count);
            Assert.IsEmpty(r.Blasts[0].Cleared);
        }

        [Test]
        public void Line_GoesFromNearToFar()
        {
            var cells = SpecialTiles.Line(C(1, 0), TileSpecial.RocketHorizontal, 5, 1).ToList();
            CollectionAssert.AreEqual(new[] { C(0, 0), C(2, 0), C(3, 0), C(4, 0) }, cells);
        }

        [Test]
        public void Crossing_GivesBomb()
        {
            Assert.AreEqual(TileSpecial.Bomb, SpecialTiles.SpecialFor(MatchDirection.Multiply));
            Assert.AreEqual(TileSpecial.RocketVertical, SpecialTiles.SpecialFor(MatchDirection.LongHorizontal));
            Assert.AreEqual(TileSpecial.None, SpecialTiles.SpecialFor(MatchDirection.Horizontal));
        }

        [Test]
        public void LShape_LeavesBombInCorner()
        {
            var r = new Board(
                "abc",
                "acb",
                "aaa").Resolve();

            Assert.AreEqual(1, r.Spawns.Count);
            Assert.AreEqual(TileSpecial.Bomb, r.Spawns[0].Special);
            Assert.AreEqual(C(0, 0), r.Spawns[0].Cell);
            Assert.AreEqual(4, r.Remove.Count);
            Assert.That(r.Remove, Has.No.Member(C(0, 0)));
        }

        [Test]
        public void TShape_LeavesBombAtJunction()
        {
            var r = new Board(
                "aaa",
                "bac",
                "cab").Resolve();

            Assert.AreEqual(TileSpecial.Bomb, r.Spawns[0].Special);
            Assert.AreEqual(C(1, 2), r.Spawns[0].Cell);
            Assert.AreEqual(4, r.Remove.Count);
        }

        [Test]
        public void Bomb_ClearsSquareAroundItself()
        {
            var r = new Board(
                "bcdbc",
                "cdbcd",
                "dbBdb",
                "bcdbc",
                "cdbcd").Resolve(forced: new[] { C(2, 2) });

            Assert.AreEqual(9, r.Remove.Count);
            for (int x = 1; x <= 3; x++)
            for (int y = 1; y <= 3; y++)
                Assert.That(r.Remove, Has.Member(C(x, y)));
            Assert.AreEqual(1, r.Blasts.Count);
            Assert.AreEqual(8, r.Blasts[0].Cleared.Count);
        }

        [Test]
        public void BombInCorner_ClearsOnlyCellsOnBoard()
        {
            var r = new Board(
                "bcd",
                "cdb",
                "Bbc").Resolve(forced: new[] { C(0, 0) });

            CollectionAssert.AreEquivalent(new[] { C(0, 0), C(1, 0), C(0, 1), C(1, 1) }, r.Remove);
        }

        [Test]
        public void RocketHitsBomb_BombExplodesToo()
        {
            // Ракета во второй строке снизу задевает бомбу, бомба убирает квадрат вокруг себя
            var r = new Board(
                "bcdbc",
                "cdbcd",
                "HcdBc",
                "bcdbd").Resolve(forced: new[] { C(0, 1) });

            Assert.AreEqual(2, r.Blasts.Count);
            Assert.That(r.Remove, Has.Member(C(4, 2)));
            Assert.That(r.Remove, Has.Member(C(2, 0)));
            Assert.That(r.Remove, Has.No.Member(C(1, 2)));
        }

        [Test]
        public void Square_GoesFromSidesToCorners()
        {
            var cells = SpecialTiles.Square(C(1, 1), 1, 3, 3).ToList();
            Assert.AreEqual(8, cells.Count);
            foreach (var c in cells.Take(4))
                Assert.AreEqual(1, Mathf.Abs(c.x - 1) + Mathf.Abs(c.y - 1));
        }
    
        [Test]
        public void FiveInRow_GivesColorBomb()
        {
            Assert.AreEqual(TileSpecial.ColorBomb, SpecialTiles.SpecialFor(MatchDirection.FiveInARow));

            var r = new Board("baaaaab").Resolve(moved: new[] { C(2, 0), C(2, 1) });

            Assert.AreEqual(1, r.Spawns.Count);
            Assert.AreEqual(TileSpecial.ColorBomb, r.Spawns[0].Special);
            Assert.AreEqual(C(2, 0), r.Spawns[0].Cell);
            Assert.AreEqual(4, r.Remove.Count);
        }

        [Test]
        public void TWithFiveLine_GivesColorBombInsteadOfBomb()
        {
            var r = new Board(
                "..a..",
                "..a..",
                "aaaaa").Resolve();

            Assert.AreEqual(1, r.Spawns.Count);
            Assert.AreEqual(TileSpecial.ColorBomb, r.Spawns[0].Special);
        }

        [Test]
        public void ColorBombSwappedWithTile_ClearsThatColor()
        {
            var r = new Board(
                "abcab",
                "bCbcb",
                "cbaba").Resolve(moved: new[] { C(1, 1), C(2, 1) }, forced: new[] { C(1, 1), C(2, 1) });

            var expected = new List<Vector2Int> { C(1, 1) };
            var board = new Board("abcab", "bCbcb", "cbaba");
            for (int y = 0; y < board.Height; y++)
            for (int x = 0; x < board.Width; x++)
                if (Equals(board.Color(x, y), 'b')) expected.Add(C(x, y));

            CollectionAssert.AreEquivalent(expected, r.Remove);
            Assert.AreEqual(1, r.Blasts.Count);
            Assert.AreEqual(TileSpecial.ColorBomb, r.Blasts[0].Special);
            Assert.AreEqual(expected.Count - 1, r.Blasts[0].Cleared.Count);
        }

        [Test]
        public void ColorBombDoubleTap_ClearsMostCommonColor()
        {
            // c встречается 6 раз, b — 3, a — 2
            var r = new Board(
                "cacb",
                "cCbc",
                "acbc").Resolve(moved: new[] { C(1, 1), C(1, 1) }, forced: new[] { C(1, 1), C(1, 1) });

            Assert.AreEqual(7, r.Remove.Count);
            Assert.That(r.Blasts[0].Cleared.All(c => c != C(1, 1)));
            Assert.That(r.Remove, Has.Member(C(1, 1)));
        }

        [Test]
        public void RocketHitsColorBomb_ColorBombFiresToo()
        {
            var r = new Board(
                "cbcb",
                "HaCa",
                "bcbc").Resolve(forced: new[] { C(0, 1) });

            Assert.AreEqual(2, r.Blasts.Count);
            Assert.AreEqual(TileSpecial.ColorBomb, r.Blasts[1].Special);
            // Ракета убрала свою строку, цветная бомба — все оставшиеся фишки самого частого цвета
            Assert.That(r.Remove, Has.Member(C(1, 1)).And.Member(C(3, 1)));
            Assert.That(r.Blasts[1].Cleared, Is.Not.Empty);
        }

        [Test]
        public void ColorBomb_SpareOtherSpecials()
        {
            var r = new Board("aCaBa").Resolve(forced: new[] { C(1, 0) });

            Assert.AreEqual(1, r.Blasts.Count);
            Assert.That(r.Remove, Has.No.Member(C(3, 0)));
            Assert.AreEqual(4, r.Remove.Count);
        }
    
        [Test]
        public void ColorBombSwappedWithRocket_EveryTileOfColorBecomesRocketAndFires()
        {
            // b — самый частый цвет (5), a и c — по 4; готовых троек нет
            var board = new Board(
                "abcab",
                "cCHbc",
                "bacba");
            var move = new[] { C(1, 1), C(2, 1) };
            var r = board.Resolve(moved: move, forced: move);

            var aCells = new[] { C(0, 0), C(3, 0), C(3, 1), C(1, 2), C(4, 2) };
            CollectionAssert.AreEquivalent(aCells, r.Converted.Select(c => c.Cell));
            Assert.That(r.Converted.All(c => SpecialTiles.IsRocket(c.Special)));
            // Шахматка: в комбо есть и горизонтальные, и вертикальные ракеты
            Assert.AreEqual(TileSpecial.RocketHorizontal, r.Converted.First(c => c.Cell == C(0, 0)).Special);
            Assert.AreEqual(TileSpecial.RocketVertical, r.Converted.First(c => c.Cell == C(3, 0)).Special);

            // Первой срабатывает цветная бомба, потом ракета-напарник и каждая новая ракета
            Assert.AreEqual(TileSpecial.ColorBomb, r.Blasts[0].Special);
            foreach (var cell in aCells) Assert.That(r.Blasts.Any(b => b.Origin == cell), cell.ToString());
            Assert.That(r.Blasts.Any(b => b.Origin == C(2, 1)));
            // Горизонтальные ракеты в каждой строке убирают всё поле
            Assert.AreEqual(15, r.Remove.Count);
        }

        [Test]
        public void ColorBombSwappedWithBomb_EveryTileOfColorBecomesBomb()
        {
            var board = new Board(
                "abcabcab",
                "cbBCcabc",
                "bcabcabc");
            var move = new[] { C(2, 1), C(3, 1) };
            var r = board.Resolve(moved: move, forced: move);

            Assert.IsNotEmpty(r.Converted);
            Assert.That(r.Converted.All(c => c.Special == TileSpecial.Bomb));
            Assert.That(r.Converted.All(c => r.Blasts.Any(b => b.Origin == c.Cell && b.Special == TileSpecial.Bomb)));
        }

        [Test]
        public void ColorBombDoubleTap_NoCombo()
        {
            var board = new Board("aCHab");
            var r = board.Resolve(moved: new[] { C(1, 0), C(1, 0) }, forced: new[] { C(1, 0), C(1, 0) });

            Assert.IsEmpty(r.Converted);
        }

        [Test]
        public void RocketHitsColorBomb_NoCombo()
        {
            var r = new Board(
                "cbcb",
                "HaCa",
                "bcbc").Resolve(forced: new[] { C(0, 1) });

            Assert.IsEmpty(r.Converted);
        }

        // Поле 7×7 без совпадений; бомба и ракета рядом в центре
        private static readonly string[] ComboBoard =
        {
            "bcdbcdb",
            "cdbcdbc",
            "dbcdbcd",
            "bcdBVbc",
            "cdbcdbc",
            "dbcdbcd",
            "bcdbcdb"
        };

        [Test]
        public void BombSwappedWithRocket_ClearsThreeRowsAndThreeColumns()
        {
            // Ход из (3,3) в (4,3): центр взрыва во второй клетке хода, куда игрок передвинул фишку
            var moved = new[] { C(3, 3), C(4, 3) };
            var r = new Board(ComboBoard).Resolve(moved, moved);

            for (int x = 0; x < 7; x++)
            for (int y = 0; y < 7; y++)
            {
                bool inCross = Mathf.Abs(x - 4) <= 1 || Mathf.Abs(y - 3) <= 1;
                Assert.AreEqual(inCross, r.Remove.Contains(C(x, y)), $"клетка ({x},{y})");
            }

            // Один общий взрыв, бомба и ракета отдельно не срабатывают
            Assert.AreEqual(1, r.Blasts.Count);
            Assert.AreEqual(TileSpecial.BombRocket, r.Blasts[0].Special);
            Assert.AreEqual(C(4, 3), r.Blasts[0].Origin);
            Assert.AreEqual(r.Remove.Count - 1, r.Blasts[0].Cleared.Count);
            Assert.That(r.Blasts[0].Cleared, Has.Member(C(3, 3)));
            Assert.IsEmpty(r.Converted);
        }

        [Test]
        public void RocketSwappedWithBomb_SameCombo()
        {
            var moved = new[] { C(4, 3), C(3, 3) };
            var r = new Board(ComboBoard).Resolve(moved, moved);

            Assert.AreEqual(1, r.Blasts.Count);
            Assert.AreEqual(TileSpecial.BombRocket, r.Blasts[0].Special);
            Assert.AreEqual(C(3, 3), r.Blasts[0].Origin);
            // 3 строки по 7 + 3 столбца по 7 − 9 клеток пересечения
            Assert.AreEqual(33, r.Remove.Count);
        }

        [Test]
        public void BombRocketCombo_AtEdge_StaysOnBoard()
        {
            var moved = new[] { C(1, 0), C(0, 0) };
            var r = new Board(
                "bcdb",
                "cdbc",
                "dbcd",
                "BVbc").Resolve(moved, moved);

            // Строки 0–1 целиком и столбцы 0–1 целиком: 8 + 8 − 4
            Assert.AreEqual(12, r.Remove.Count);
            Assert.That(r.Remove, Has.No.Member(C(2, 2)));
        }

        [Test]
        public void BombRocketCombo_ChainsIntoOtherSpecials()
        {
            var board = (string[])ComboBoard.Clone();
            board[0] = "bcdbHdb"; // ракета в верхней строке, столбец 4 — задета комбо
            var moved = new[] { C(3, 3), C(4, 3) };
            var r = new Board(board).Resolve(moved, moved);

            Assert.AreEqual(2, r.Blasts.Count);
            // Задетая горизонтальная ракета убрала всю верхнюю строку
            for (int x = 0; x < 7; x++) Assert.That(r.Remove, Has.Member(C(x, 6)));
        }

        [Test]
        public void BombRocketDistance_FollowsNearestRocket()
        {
            Assert.AreEqual(3, SpecialTiles.BombRocketDistance(C(6, 2), C(3, 3)));
            Assert.AreEqual(2, SpecialTiles.BombRocketDistance(C(4, 5), C(3, 3)));
            Assert.AreEqual(1, SpecialTiles.BombRocketDistance(C(4, 4), C(3, 3)));
        }

        [Test]
        public void TwoBombsSwapped_NoBombRocketCombo()
        {
            var moved = new[] { C(0, 0), C(1, 0) };
            var r = new Board("BBcd").Resolve(moved, moved);

            Assert.That(r.Blasts.Select(b => b.Special), Has.No.Member(TileSpecial.BombRocket));
        }

        // Поле 7×7 без готовых совпадений; пара особых фишек в (3,3) и (4,3)
        private static string[] PairBoard(char a, char b)
        {
            var board = (string[])ComboBoard.Clone();
            // Строка y = 3 — четвёртая сверху
            var row = board[3].ToCharArray();
            row[3] = a;
            row[4] = b;
            board[3] = new string(row);
            return board;
        }

        [Test]
        public void TwoRocketsSwapped_ClearRowAndColumnThroughMoveCell()
        {
            var moved = new[] { C(3, 3), C(4, 3) };
            var r = new Board(PairBoard('H', 'H')).Resolve(moved, moved);

            for (int x = 0; x < 7; x++)
            for (int y = 0; y < 7; y++)
                Assert.AreEqual(x == 4 || y == 3, r.Remove.Contains(C(x, y)), $"клетка ({x},{y})");

            // Один общий взрыв из клетки хода, ракеты отдельно не срабатывают
            Assert.AreEqual(1, r.Blasts.Count);
            Assert.AreEqual(TileSpecial.RocketCross, r.Blasts[0].Special);
            Assert.AreEqual(C(4, 3), r.Blasts[0].Origin);
            Assert.That(r.Blasts[0].Cleared, Has.Member(C(3, 3)));
            Assert.IsEmpty(r.Converted);
        }

        [Test]
        public void TwoVerticalRockets_SameCross()
        {
            var moved = new[] { C(3, 3), C(4, 3) };
            var r = new Board(PairBoard('V', 'H')).Resolve(moved, moved);

            Assert.AreEqual(TileSpecial.RocketCross, r.Blasts[0].Special);
            // Строка 7 + столбец 7 − центр
            Assert.AreEqual(13, r.Remove.Count);
        }

        [Test]
        public void TwoBombsSwapped_ClearFiveByFive()
        {
            var moved = new[] { C(3, 3), C(4, 3) };
            var r = new Board(PairBoard('B', 'B')).Resolve(moved, moved);

            for (int x = 0; x < 7; x++)
            for (int y = 0; y < 7; y++)
            {
                bool inSquare = Mathf.Abs(x - 4) <= 2 && Mathf.Abs(y - 3) <= 2;
                Assert.AreEqual(inSquare, r.Remove.Contains(C(x, y)), $"клетка ({x},{y})");
            }
            Assert.AreEqual(1, r.Blasts.Count);
            Assert.AreEqual(TileSpecial.BigBomb, r.Blasts[0].Special);
        }

        [Test]
        public void TwoBombsAtEdge_StayOnBoard()
        {
            var moved = new[] { C(1, 0), C(0, 0) };
            var r = new Board(
                "bcdb",
                "cdbc",
                "dbcd",
                "BBbc").Resolve(moved, moved);

            // От (0,0) радиус 2: столбцы 0–2, строки 0–2
            Assert.AreEqual(9, r.Remove.Count);
            Assert.That(r.Remove, Has.No.Member(C(3, 0)));
        }

        [Test]
        public void TwoColorBombsSwapped_ClearWholeBoard()
        {
            var moved = new[] { C(3, 3), C(4, 3) };
            var board = PairBoard('C', 'C');
            board[0] = "bcdbH#b"; // ракета и пустая клетка в верхней строке
            var r = new Board(board).Resolve(moved, moved);

            for (int x = 0; x < 7; x++)
            for (int y = 0; y < 7; y++)
                Assert.AreEqual(!(x == 5 && y == 6), r.Remove.Contains(C(x, y)), $"клетка ({x},{y})");

            Assert.AreEqual(TileSpecial.ClearBoard, r.Blasts[0].Special);
            Assert.AreEqual(C(4, 3), r.Blasts[0].Origin);
            // Задетая ракета срабатывает, но всё уже убрано — её взрыв пустой
            Assert.AreEqual(2, r.Blasts.Count);
            Assert.IsEmpty(r.Blasts[1].Cleared);
        }

        [Test]
        public void PairCombo_Table()
        {
            Assert.AreEqual(TileSpecial.BombRocket, SpecialTiles.PairCombo(TileSpecial.Bomb, TileSpecial.RocketVertical));
            Assert.AreEqual(TileSpecial.RocketCross, SpecialTiles.PairCombo(TileSpecial.RocketVertical, TileSpecial.RocketVertical));
            Assert.AreEqual(TileSpecial.BigBomb, SpecialTiles.PairCombo(TileSpecial.Bomb, TileSpecial.Bomb));
            Assert.AreEqual(TileSpecial.ClearBoard, SpecialTiles.PairCombo(TileSpecial.ColorBomb, TileSpecial.ColorBomb));
            // Цветная с ракетой или бомбой — отдельное комбо с превращением фишек
            Assert.AreEqual(TileSpecial.None, SpecialTiles.PairCombo(TileSpecial.ColorBomb, TileSpecial.Bomb));
            Assert.AreEqual(TileSpecial.None, SpecialTiles.PairCombo(TileSpecial.Bomb, TileSpecial.None));
        }
    }
}
