using System.Linq;
using Game.Drop;
using Game.Tutorial;
using NUnit.Framework;
using UnityEngine;

namespace Tests
{
    public class DropTests
    {
        private static Vector2Int C(int x, int y) => new Vector2Int(x, y);

        [Test]
        public void Bottom_IsLowestPlayableCell_OfEachColumn()
        {
            // Столбец 1: две нижние клетки пустые по раскладке; столбец 2 пустой целиком
            bool Playable(int x, int y) => !(x == 1 && y < 2) && x != 2;
            var layer = new DropLayer(new[] { C(0, 4) }, 3, 5, Playable);
            Assert.AreEqual(0, layer.Bottom(0));
            Assert.AreEqual(2, layer.Bottom(1));
            Assert.AreEqual(-1, layer.Bottom(2));
            Assert.IsTrue(layer.IsBottom(1, 2));
            Assert.IsFalse(layer.IsBottom(1, 0));
        }

        [Test]
        public void Start_SkipsCellsOutsideBlankOrAlreadyAtBottom()
        {
            bool Playable(int x, int y) => !(x == 1 && y == 3);
            var layer = new DropLayer(new[] { C(0, 4), C(0, 4), C(1, 3), C(2, 0), C(5, 1), C(2, 2) }, 3, 5, Playable);
            CollectionAssert.AreEquivalent(new[] { C(0, 4), C(2, 2) }, layer.Start.ToArray(),
                "повтор, пустая клетка, нижняя клетка и клетка вне поля не берутся");
            Assert.AreEqual(2, layer.Total);
        }

        [Test]
        public void Arrived_OnlyItemsOnTheBottomCell()
        {
            var layer = new DropLayer(new[] { C(0, 3), C(1, 3) }, 3, 4);
            var items = new[] { C(0, 0), C(1, 1) };
            var arrived = layer.Arrived((x, y) => items.Contains(C(x, y)));
            CollectionAssert.AreEqual(new[] { C(0, 0) }, arrived, "торсык над нижней клеткой ещё не дошёл");
        }

        [Test]
        public void Collect_CountsUpToTotal()
        {
            var layer = new DropLayer(new[] { C(0, 3), C(1, 3) }, 3, 4);
            Assert.AreEqual(2, layer.Remaining);
            layer.Collect();
            Assert.IsFalse(layer.IsDone);
            layer.Collect();
            layer.Collect();
            Assert.IsTrue(layer.IsDone);
            Assert.AreEqual(0, layer.Remaining);
            layer.Reset();
            Assert.AreEqual(2, layer.Remaining);
        }

        [Test]
        public void Tutorial_DropHintFirst_OnlyAfterLevelThree()
        {
            Assert.AreEqual(TutorialStep.Drop, TutorialPlan.For(8, false, false, false, true));
            Assert.AreEqual(TutorialStep.Drop, TutorialPlan.For(12, true, true, true, true), "о кумысе подсказка в первую очередь");
            Assert.AreEqual(TutorialStep.Combo, TutorialPlan.For(3, false, false, false, true));
            Assert.IsTrue(TutorialPlan.IsTextOnly(TutorialStep.Drop));
            Assert.AreEqual("tutorial.drop", TutorialPlan.TextKey(TutorialStep.Drop));
        }
    }
}
