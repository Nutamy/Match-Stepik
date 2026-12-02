using Game.Chest;
using Game.Tutorial;
using NUnit.Framework;
using UnityEngine;

namespace Tests
{
    public class ChestTests
    {
        private static Vector2Int C(int x, int y) => new Vector2Int(x, y);

        [Test]
        public void Hit_OnlyFromSideNeighbours_NotDiagonal()
        {
            var layer = new ChestLayer(new[] { (C(2, 2), 1) }, 5, 5);
            Assert.AreEqual(0, layer.Hit(new[] { C(1, 1), C(3, 3), C(2, 4) }).Count, "по диагонали и через клетку — не удар");
            Assert.IsTrue(layer.Has(C(2, 2)));

            var hits = layer.Hit(new[] { C(2, 3) });
            Assert.AreEqual(1, hits.Count);
            Assert.AreEqual((C(2, 2), 0), hits[0]);
            Assert.IsTrue(layer.IsCleared);
        }

        [Test]
        public void Hit_OncePerWave_EvenWithManyNeighbours()
        {
            var layer = new ChestLayer(new[] { (C(2, 2), 2) }, 5, 5);
            var hits = layer.Hit(new[] { C(1, 2), C(3, 2), C(2, 1), C(2, 3) });
            Assert.AreEqual(1, hits.Count, "четыре соседа за одну волну — один удар");
            Assert.AreEqual(1, hits[0].Left);
            Assert.AreEqual(1, layer.StrengthAt(C(2, 2)));

            hits = layer.Hit(new[] { C(1, 2) });
            Assert.AreEqual(0, hits[0].Left, "второй удар разбивает крепкий сундук");
            Assert.AreEqual(0, layer.Remaining);
        }

        [Test]
        public void Hit_SeveralChestsInOneWave()
        {
            var layer = new ChestLayer(new[] { (C(1, 1), 1), (C(3, 1), 2) }, 5, 5);
            var hits = layer.Hit(new[] { C(2, 1) });
            Assert.AreEqual(2, hits.Count, "фишка между двумя сундуками бьёт оба");
            Assert.AreEqual(1, layer.Remaining);
            Assert.AreEqual(2, layer.Total, "всего сундуков не меняется");
        }

        [Test]
        public void Layer_SkipsOutsideAndBlankCells_ClampsStrength()
        {
            var layer = new ChestLayer(new[] { (C(-1, 0), 1), (C(5, 0), 1), (C(2, 2), 1), (C(1, 1), 7), (C(0, 0), 0) }, 5, 5,
                (x, y) => !(x == 2 && y == 2));
            Assert.AreEqual(2, layer.Total);
            Assert.AreEqual(ChestLayer.MaxStrength, layer.StrengthAt(C(1, 1)));
            Assert.AreEqual(1, layer.StrengthAt(C(0, 0)), "прочность не меньше 1");
            Assert.IsFalse(layer.Has(C(2, 2)), "в пустой клетке уровня сундука нет");
        }

        [Test]
        public void Hit_EmptyLayer_NoHits()
        {
            var layer = new ChestLayer(null, 5, 5);
            Assert.AreEqual(0, layer.Hit(new[] { C(1, 1) }).Count);
            Assert.IsTrue(layer.IsCleared);
        }

        [Test]
        public void Tutorial_ChestHintOnChestLevel_ButMoveLessonsFirst()
        {
            Assert.AreEqual(TutorialStep.Chest, TutorialPlan.For(10, false, false, true));
            Assert.AreEqual(TutorialStep.Chest, TutorialPlan.For(10, true, true, true), "о сундуках важнее, чем о ковре");
            Assert.AreEqual(TutorialStep.Rocket, TutorialPlan.For(2, false, false, true));
            Assert.IsTrue(TutorialPlan.IsTextOnly(TutorialStep.Chest));
            Assert.AreEqual("tutorial.chest", TutorialPlan.TextKey(TutorialStep.Chest));
        }
    }
}
