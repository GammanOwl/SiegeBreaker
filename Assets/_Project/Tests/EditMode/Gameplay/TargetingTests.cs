using System.Collections.Generic;
using NUnit.Framework;
using SiegeBreaker.Core;
using SiegeBreaker.Gameplay;

namespace SiegeBreaker.Gameplay.Tests
{
    public class TargetingTests
    {
        // 테스트 헬퍼: 최소 ITargetable 구현
        private class TestTarget : ITargetable
        {
            public GridCoord Position { get; }
            public TestTarget(int col, int row) { Position = new GridCoord(col, row); }
        }

        [Test]
        public void FindInRange_EmptyCandidates_ReturnsEmpty()
        {
            var origin = new GridCoord(0, 0);
            var result = Targeting.FindInRange(origin, 5, new List<ITargetable>());
            Assert.IsEmpty(result);
        }

        [Test]
        public void FindInRange_AllInRange_ReturnsAll()
        {
            var origin = new GridCoord(0, 0);
            var candidates = new List<ITargetable>
            {
                new TestTarget(1, 1),    // distance 1
                new TestTarget(2, 0),    // distance 2
                new TestTarget(-1, -1),  // distance 1
            };
            var result = Targeting.FindInRange(origin, 2, candidates);
            Assert.AreEqual(3, result.Count);
        }

        [Test]
        public void FindInRange_SomeOutOfRange_ReturnsOnlyInRange()
        {
            var origin = new GridCoord(0, 0);
            var inRange = new TestTarget(1, 0);  // distance 1
            var outOfRange = new TestTarget(3, 0);  // distance 3
            var candidates = new List<ITargetable> { inRange, outOfRange };
            var result = Targeting.FindInRange(origin, 1, candidates);
            Assert.AreEqual(1, result.Count);
            Assert.AreSame(inRange, result[0]);
        }

        [Test]
        public void FindInRange_RangeZero_OnlyAtOrigin()
        {
            var origin = new GridCoord(2, 2);
            var atOrigin = new TestTarget(2, 2);
            var nearby = new TestTarget(3, 2);
            var candidates = new List<ITargetable> { atOrigin, nearby };
            var result = Targeting.FindInRange(origin, 0, candidates);
            Assert.AreEqual(1, result.Count);
            Assert.AreSame(atOrigin, result[0]);
        }

        [Test]
        public void SelectNearest_EmptyCandidates_ReturnsNull()
        {
            var origin = new GridCoord(0, 0);
            var result = Targeting.SelectNearest(origin, new List<ITargetable>());
            Assert.IsNull(result);
        }

        [Test]
        public void SelectNearest_OneCandidate_ReturnsThat()
        {
            var origin = new GridCoord(0, 0);
            var only = new TestTarget(5, 5);
            var result = Targeting.SelectNearest(origin, new List<ITargetable> { only });
            Assert.AreSame(only, result);
        }

        [Test]
        public void SelectNearest_MultipleCandidates_ReturnsClosest()
        {
            var origin = new GridCoord(0, 0);
            var far = new TestTarget(5, 5);     // distance 5
            var near = new TestTarget(1, 1);    // distance 1
            var mid = new TestTarget(3, 0);     // distance 3
            var result = Targeting.SelectNearest(origin, new List<ITargetable> { far, near, mid });
            Assert.AreSame(near, result);
        }

        [Test]
        public void SelectNearest_TiedDistance_ReturnsFirstInIterationOrder()
        {
            var origin = new GridCoord(0, 0);
            var first = new TestTarget(1, 0);   // distance 1
            var second = new TestTarget(0, 1);  // distance 1 (tied)
            var result = Targeting.SelectNearest(origin, new List<ITargetable> { first, second });
            Assert.AreSame(first, result);
        }
    }
}
