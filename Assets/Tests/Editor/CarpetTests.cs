using Game.Carpet;
using Game.Score;
using NUnit.Framework;
using UnityEngine;

namespace Tests
{
    public class CarpetTests
    {
        private static Vector2Int C(int x, int y) => new Vector2Int(x, y);

        [Test]
        public void Layer_ClearsEachCellOnce()
        {
            var layer = new CarpetLayer(new[] { C(1, 1), C(2, 1), C(2, 1) }, 4, 4);
            Assert.AreEqual(2, layer.Total, "повтор клетки не считается");
            Assert.IsTrue(layer.Clear(C(1, 1)));
            Assert.IsFalse(layer.Clear(C(1, 1)), "второй раз клетка уже чистая");
            Assert.IsFalse(layer.Clear(C(0, 0)), "клетки без ковра");
            Assert.AreEqual(1, layer.Remaining);
            Assert.IsTrue(layer.Clear(C(2, 1)));
            Assert.IsTrue(layer.IsCleared);
        }

        [Test]
        public void Layer_SkipsOutsideAndBlankCells()
        {
            var layer = new CarpetLayer(new[] { C(-1, 0), C(4, 0), C(1, 1), C(2, 2) }, 4, 4, (x, y) => !(x == 2 && y == 2));
            Assert.AreEqual(1, layer.Total);
            Assert.IsTrue(layer.Has(C(1, 1)));
        }

        private class Carpet : IGoalIcon
        {
            public Sprite Icon => null;
        }

        [Test]
        public void CarpetAsGoal_WinsWhenAllCleared_TogetherWithTiles()
        {
            var carpet = new Carpet();
            var p = new GameProgress();
            p.SetStarScores(500, 900);
            p.SetCollectGoals(new (object, int)[] { ("yurt", 1), (carpet, 2) });
            p.LoadLevelConfig(0, 15);

            p.RegisterRemoved(carpet);
            p.RegisterRemoved(carpet);
            Assert.IsFalse(p.IsGoalReached, "ковёр убран, но юрта не собрана");
            p.RegisterRemoved("yurt");
            Assert.IsTrue(p.IsGoalReached);
        }
    }
}
