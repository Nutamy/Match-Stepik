using NUnit.Framework;
using UI.Menu;
using UnityEngine;

namespace Tests
{
    public class LevelMapLayoutTests
    {
        private const int Count = 15;
        // Кнопка уровня 250 шириной: на самом узком экране (~900) не выходит за край
        private const float NarrowWidth = 900f;
        private const float ButtonWidth = 250f;

        [Test]
        public void LevelsGoUpFromBottomInOrder()
        {
            for (int i = 1; i < Count; i++)
                Assert.Greater(LevelMapLayout.NodeY(i), LevelMapLayout.NodeY(i - 1));
            Assert.AreEqual(LevelMapLayout.BottomPad, LevelMapLayout.NodeY(0));
        }

        [Test]
        public void LevelsStayInsideNarrowScreen()
        {
            for (int i = 0; i < Count; i++)
            {
                float x = LevelMapLayout.NodeX(i) * NarrowWidth;
                Assert.LessOrEqual(Mathf.Abs(x) + ButtonWidth / 2f, NarrowWidth / 2f, $"level {i + 1}");
            }
        }

        [Test]
        public void MapFitsAllLevelsAndSign()
        {
            float height = LevelMapLayout.ContentHeight(Count);
            Assert.Greater(height, LevelMapLayout.NodeY(Count - 1));
            Assert.Greater(height, LevelMapLayout.SignPosition(Count).y + 150f);
            Assert.Greater(LevelMapLayout.SignPosition(Count).y, LevelMapLayout.NodeY(Count - 1) + 200f);
        }

        [Test]
        public void PathConnectsNeighboursWithoutCoveringButtons()
        {
            for (int i = 0; i + 1 < Count; i++)
            {
                var dots = LevelMapLayout.PathDots(i, Count);
                Assert.Greater(dots.Count, 1, $"segment {i + 1}-{i + 2}");
                var a = LevelMapLayout.NodePosition(i);
                var b = LevelMapLayout.NodePosition(i + 1);
                foreach (var dot in dots)
                {
                    Assert.IsFalse(Inside(dot, a) || Inside(dot, b), $"dot {dot} under a level button");
                    Assert.That(dot.y, Is.InRange(a.y - 40f, b.y + 40f));
                }
            }
            Assert.IsEmpty(LevelMapLayout.PathDots(Count - 1, Count));
        }

        private static bool Inside(Vector2 point, Vector2 node)
        {
            var d = point - node;
            return Mathf.Abs(d.x) < 110f && Mathf.Abs(d.y) < 65f;
        }

        [Test]
        public void ScrollShowsCurrentLevelAndStaysInBounds()
        {
            const float viewport = 1920f;
            float max = LevelMapLayout.ContentHeight(Count) - viewport;
            Assert.AreEqual(max, LevelMapLayout.ScrollOffset(0, Count, viewport), 0.01f, "level 1 — map at the bottom");
            Assert.AreEqual(0f, LevelMapLayout.ScrollOffset(Count - 1, Count, viewport), 0.01f, "last level — map at the top");

            float offset = LevelMapLayout.ScrollOffset(7, Count, viewport);
            float fromTop = LevelMapLayout.ContentHeight(Count) - LevelMapLayout.NodeY(7) - offset;
            Assert.That(fromTop, Is.InRange(0f, viewport), "middle level is visible");
        }
    }
}
