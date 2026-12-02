using System.Linq;
using Game.Score;
using GameStateMachine.States;
using NUnit.Framework;
using UnityEngine;

public class StarsAndBonusTests
{
    [Test]
    public void StarsFollowThresholds()
    {
        Assert.AreEqual(0, StarRating.For(449, 450, 850, 1050));
        Assert.AreEqual(1, StarRating.For(450, 450, 850, 1050));
        Assert.AreEqual(1, StarRating.For(849, 450, 850, 1050));
        Assert.AreEqual(2, StarRating.For(850, 450, 850, 1050));
        Assert.AreEqual(3, StarRating.For(1050, 450, 850, 1050));
    }

    [Test]
    public void DefaultThresholdsComeFromGoalRoundedUpTo50()
    {
        Assert.AreEqual(1300, StarRating.TwoStarScore(1000, 0));
        Assert.AreEqual(1500, StarRating.ThreeStarScore(1000, 0));
        Assert.AreEqual(600, StarRating.TwoStarScore(450, 0));   // 585 → 600
        Assert.AreEqual(700, StarRating.ThreeStarScore(450, 0)); // 675 → 700
        Assert.AreEqual(777, StarRating.TwoStarScore(450, 777)); // задано в уровне — берётся как есть
    }

    [Test]
    public void BonusPicksDistinctPlainCellsUpToCount()
    {
        var cells = BonusRockets.PickCells(7, 7, (x, y) => (x + y) % 2 == 0, 5, new System.Random(1));
        Assert.AreEqual(5, cells.Count);
        Assert.AreEqual(5, cells.Distinct().Count());
        Assert.IsTrue(cells.All(c => (c.x + c.y) % 2 == 0));
    }

    [Test]
    public void BonusNeverPicksMoreThanThereAre()
    {
        var cells = BonusRockets.PickCells(3, 3, (x, y) => x == 0, 10, new System.Random(2));
        Assert.AreEqual(3, cells.Count);
        Assert.AreEqual(0, BonusRockets.PickCells(3, 3, (x, y) => true, 0, new System.Random(3)).Count);
    }
}
