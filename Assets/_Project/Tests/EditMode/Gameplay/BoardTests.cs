using NUnit.Framework;
using SiegeBreaker.Core;
using SiegeBreaker.Gameplay;
using UnityEngine;

namespace SiegeBreaker.Gameplay.Tests
{
    public class BoardTests
    {
        private GameObject _go;
        private Board _board;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("TestBoard");
            _board = _go.AddComponent<Board>();
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_go);
        }

        [Test]
        public void CellToWorld_OriginCell_AtHalfCellSize()
        {
            // 기본 보드: width=3, height=3, cellSize=1
            Vector3 result = _board.CellToWorld(new GridCoord(0, 0));
            Assert.AreEqual(new Vector3(0.5f, 0.5f, 0f), result);
        }

        [Test]
        public void CellToWorld_RespectsTransformOffset()
        {
            _go.transform.position = new Vector3(10f, 5f, 0f);
            Vector3 result = _board.CellToWorld(new GridCoord(0, 0));
            Assert.AreEqual(new Vector3(10.5f, 5.5f, 0f), result);
        }

        [Test]
        public void WorldToCell_CellCenter_ReturnsCell()
        {
            Assert.AreEqual(new GridCoord(0, 0), _board.WorldToCell(new Vector3(0.5f, 0.5f, 0f)));
            Assert.AreEqual(new GridCoord(2, 1), _board.WorldToCell(new Vector3(2.5f, 1.5f, 0f)));
        }

        [Test]
        public void Roundtrip_AllCellsInDefaultBoard_Preserves()
        {
            for (int c = 0; c < 3; c++)
            {
                for (int r = 0; r < 3; r++)
                {
                    var coord = new GridCoord(c, r);
                    Vector3 world = _board.CellToWorld(coord);
                    GridCoord roundtrip = _board.WorldToCell(world);
                    Assert.AreEqual(coord, roundtrip, $"Roundtrip failed for {coord}");
                }
            }
        }

        [Test]
        public void IsInBounds_BoundaryCases()
        {
            // 기본 3×3 — valid: (0,0)~(2,2)
            Assert.IsTrue(_board.IsInBounds(new GridCoord(0, 0)));
            Assert.IsTrue(_board.IsInBounds(new GridCoord(2, 2)));
            Assert.IsFalse(_board.IsInBounds(new GridCoord(-1, 0)));
            Assert.IsFalse(_board.IsInBounds(new GridCoord(3, 0)));
            Assert.IsFalse(_board.IsInBounds(new GridCoord(0, -1)));
            Assert.IsFalse(_board.IsInBounds(new GridCoord(0, 3)));
        }

        [Test]
        public void WorldToCell_OutOfBounds_DoesNotClamp()
        {
            Assert.AreEqual(new GridCoord(-1, 0), _board.WorldToCell(new Vector3(-0.5f, 0.5f, 0f)));
            Assert.AreEqual(new GridCoord(3, 0), _board.WorldToCell(new Vector3(3.5f, 0.5f, 0f)));
        }
    }
}
