using System.Collections.Generic;
using NUnit.Framework;
using SiegeBreaker.Core;

namespace SiegeBreaker.Core.Tests
{
    public class GridCoordTests
    {
        [Test]
        public void Equals_SameValues_True()
        {
            var a = new GridCoord(1, 2);
            var b = new GridCoord(1, 2);
            Assert.IsTrue(a.Equals(b));
            Assert.IsTrue(a == b);
        }

        [Test]
        public void Equals_DifferentValues_False()
        {
            var a = new GridCoord(1, 2);
            Assert.IsFalse(a.Equals(new GridCoord(2, 1)));
            Assert.IsFalse(a.Equals(new GridCoord(1, 3)));
        }

        [Test]
        public void GetHashCode_SameValues_Equal()
        {
            var a = new GridCoord(5, 7);
            var b = new GridCoord(5, 7);
            Assert.AreEqual(a.GetHashCode(), b.GetHashCode());
        }

        [Test]
        public void OperatorEqualsAndNotEquals_Work()
        {
            Assert.IsTrue(new GridCoord(1, 2) == new GridCoord(1, 2));
            Assert.IsTrue(new GridCoord(1, 2) != new GridCoord(2, 1));
            Assert.IsFalse(new GridCoord(1, 2) != new GridCoord(1, 2));
        }

        [Test]
        public void UsableAsHashSetKey()
        {
            var set = new HashSet<GridCoord>();
            set.Add(new GridCoord(1, 2));
            set.Add(new GridCoord(1, 2));
            set.Add(new GridCoord(2, 3));
            Assert.AreEqual(2, set.Count);
        }
    }
}
