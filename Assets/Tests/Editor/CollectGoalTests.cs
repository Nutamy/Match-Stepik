using Game.Score;
using NUnit.Framework;

namespace Tests
{
    public class CollectGoalTests
    {
        [Test]
        public void Register_CountsOnlyNeededTiles_UntilGoalIsMet()
        {
            var c = new CollectProgress();
            c.Set(new (object, int)[] { ("yurt", 2), ("horse", 1) });

            Assert.AreEqual(-1, c.Register("camel"), "чужая фишка не засчитывается");
            Assert.AreEqual(0, c.Register("yurt"));
            Assert.AreEqual(1, c.Remaining(0));
            Assert.IsFalse(c.IsDone);

            Assert.AreEqual(0, c.Register("yurt"));
            Assert.AreEqual(-1, c.Register("yurt"), "сверх цели не считается");
            Assert.AreEqual(0, c.Remaining(0));
            Assert.IsFalse(c.IsDone);

            Assert.AreEqual(1, c.Register("horse"));
            Assert.IsTrue(c.IsDone);
            Assert.AreEqual(1f, c.Share);
        }

        [Test]
        public void Share_CountsAllGoalsTogether()
        {
            var c = new CollectProgress();
            c.Set(new (object, int)[] { ("a", 3), ("b", 1) });
            c.Register("a");
            Assert.AreEqual(0.25f, c.Share, 1e-5f);
        }

        [Test]
        public void EmptyOrZeroGoals_AreIgnored()
        {
            var c = new CollectProgress();
            c.Set(new (object, int)[] { (null, 5), ("a", 0) });
            Assert.IsFalse(c.HasGoals);
            Assert.IsTrue(c.IsDone);
        }

        [Test]
        public void GameProgress_CollectLevel_WinsByTiles_StarsByScore()
        {
            var p = new GameProgress();
            p.SetStarScores(1000, 1500);
            p.SetCollectGoals(new (object, int)[] { ("yurt", 2) });
            p.LoadLevelConfig(0, 20);

            p.AddScore(1200);
            Assert.IsFalse(p.IsGoalReached, "очки без фишек не дают победы");
            Assert.AreEqual(0, p.Stars);

            int collectedEvents = 0;
            p.OnCollected += _ => collectedEvents++;
            p.RegisterRemoved("yurt");
            p.RegisterRemoved("camel");
            p.RegisterRemoved("yurt");

            Assert.AreEqual(2, collectedEvents);
            Assert.IsTrue(p.IsGoalReached);
            Assert.IsTrue(p.CheckGoalScore());
            Assert.AreEqual(2, p.Stars, "1200 очков — вторая звезда");
        }

        [Test]
        public void GameProgress_ScoreLevel_Unchanged()
        {
            var p = new GameProgress();
            p.LoadLevelConfig(500, 10);
            Assert.AreEqual(-1, p.RegisterRemoved("yurt"));
            p.AddScore(499);
            Assert.IsFalse(p.IsGoalReached);
            p.AddScore(1);
            Assert.IsTrue(p.IsGoalReached);
            Assert.AreEqual(1, p.Stars);
        }
    }
}
