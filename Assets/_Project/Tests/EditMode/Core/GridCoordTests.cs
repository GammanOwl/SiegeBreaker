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

        [Test]
        public void ChebyshevDistanceTo_SameCoord_Zero()
        {
            var a = new GridCoord(2, 3);
            Assert.AreEqual(0, a.ChebyshevDistanceTo(new GridCoord(2, 3)));
        }

        [Test]
        public void ChebyshevDistanceTo_HorizontalLine()
        {
            var a = new GridCoord(0, 0);
            Assert.AreEqual(3, a.ChebyshevDistanceTo(new GridCoord(3, 0)));
        }

        [Test]
        public void ChebyshevDistanceTo_DiagonalDominant()
        {
            // |dx|=3, |dy|=4 → max=4
            var a = new GridCoord(0, 0);
            Assert.AreEqual(4, a.ChebyshevDistanceTo(new GridCoord(3, 4)));
        }

        [Test]
        public void ChebyshevDistanceTo_NegativeCoords()
        {
            // (5,5) → (-1,-2): |dx|=6, |dy|=7 → max=7
            var a = new GridCoord(5, 5);
            Assert.AreEqual(7, a.ChebyshevDistanceTo(new GridCoord(-1, -2)));
        }

        [Test]
        public void ChebyshevDistanceTo_Symmetric()
        {
            var pairs = new (GridCoord a, GridCoord b)[]
            {
                (new GridCoord(0, 0), new GridCoord(3, 4)),
                (new GridCoord(-1, -2), new GridCoord(5, 5)),
                (new GridCoord(2, 7), new GridCoord(7, 2)),
            };
            foreach (var (a, b) in pairs)
            {
                Assert.AreEqual(a.ChebyshevDistanceTo(b), b.ChebyshevDistanceTo(a),
                    $"Symmetry failed for {a} ↔ {b}");
            }
        }
    }
}
