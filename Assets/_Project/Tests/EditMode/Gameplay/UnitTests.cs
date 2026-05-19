using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using SiegeBreaker.Core;
using SiegeBreaker.Data;
using SiegeBreaker.Gameplay;
using UnityEngine;

namespace SiegeBreaker.Gameplay.Tests
{
    public class UnitTests
    {
        private GameObject _boardGo;
        private GameObject _fortressGo;
        private GameObject _registryGo;
        private UnitRegistry _registry;
        private List<GameObject> _unitGos;

        [SetUp]
        public void SetUp()
        {
            foreach (var board in Object.FindObjectsByType<Board>(FindObjectsSortMode.None))
            {
                Object.DestroyImmediate(board.gameObject);
            }

            foreach (var fortress in Object.FindObjectsByType<Fortress>(FindObjectsSortMode.None))
            {
                Object.DestroyImmediate(fortress.gameObject);
            }

            foreach (var registry in Object.FindObjectsByType<UnitRegistry>(FindObjectsSortMode.None))
            {
                Object.DestroyImmediate(registry.gameObject);
            }

            _registryGo = new GameObject("TestUnitRegistry");
            _registry = _registryGo.AddComponent<UnitRegistry>();
            _unitGos = new List<GameObject>();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _unitGos)
            {
                if (go != null) Object.DestroyImmediate(go);
            }

            if (_boardGo != null) Object.DestroyImmediate(_boardGo);
            if (_fortressGo != null) Object.DestroyImmediate(_fortressGo);
            Object.DestroyImmediate(_registryGo);
        }

        private Board NewBoard()
        {
            _boardGo = new GameObject("TestBoard");
            return _boardGo.AddComponent<Board>();
        }

        private Fortress NewFortress(int maxHp = 100)
        {
            _fortressGo = new GameObject("TestFortress");
            var fortress = _fortressGo.AddComponent<Fortress>();
            fortress.Configure(maxHp);
            return fortress;
        }

        private Unit NewUnit(
            Faction faction,
            int col,
            int row,
            int hp = 100,
            int attack = 15,
            int range = 1,
            float intervalSec = 1.0f,
            float moveSpeed = 0f)
        {
            var go = new GameObject($"Unit_{faction}_{col}_{row}");
            _unitGos.Add(go);

            var unit = go.AddComponent<Unit>();
            unit.Initialize(faction, new GridCoord(col, row), hp, attack, range, intervalSec, animator: null, moveSpeed);
            if (Board.Instance != null)
            {
                go.transform.position = Board.Instance.CellToWorld(new GridCoord(col, row));
            }

            _registry.Register(unit);
            return unit;
        }

        [Test]
        public void Initialize_SetsStatsAndPosition()
        {
            var u = NewUnit(Faction.Player, 1, 2, hp: 50);

            Assert.AreEqual(Faction.Player, u.Faction);
            Assert.AreEqual(new GridCoord(1, 2), u.Position);
            Assert.AreEqual(50, u.CurrentHp);
            Assert.IsTrue(u.IsAlive);
        }

        [Test]
        public void TakeDamage_DecrementsCurrentHp()
        {
            var u = NewUnit(Faction.Player, 0, 0, hp: 50);

            u.TakeDamage(20);

            Assert.AreEqual(30, u.CurrentHp);
            Assert.IsTrue(u.IsAlive);
        }

        [Test]
        public void TakeDamage_HpZeroOrBelow_TransitionsDying()
        {
            var u = NewUnit(Faction.Player, 0, 0, hp: 10);

            u.TakeDamage(15);

            Assert.LessOrEqual(u.CurrentHp, 0);
            Assert.IsFalse(u.IsAlive);
        }

        [Test]
        public void TakeDamage_AlreadyDead_Ignored()
        {
            var u = NewUnit(Faction.Player, 0, 0, hp: 10);
            u.TakeDamage(15);
            int hpAfterDeath = u.CurrentHp;

            u.TakeDamage(5);

            Assert.AreEqual(hpAfterDeath, u.CurrentHp);
            Assert.IsFalse(u.IsAlive);
        }

        [Test]
        public void Tick_Dying_CountdownAndDestroy()
        {
            var u = NewUnit(Faction.Player, 0, 0, hp: 10);
            u.TakeDamage(15);
            Assert.IsFalse(u.IsAlive);

            for (int i = 0; i < 10; i++) u.Tick(i);

            Assert.IsTrue(u == null || !u.gameObject.activeInHierarchy,
                "Unit should be destroyed after dying countdown");
        }

        [Test]
        public void Tick_CooldownZero_FiresAttack()
        {
            var attacker = NewUnit(Faction.Player, 1, 1, hp: 100, attack: 15, range: 1, intervalSec: 1.0f);
            var victim = NewUnit(Faction.Enemy, 2, 1, hp: 40);

            attacker.Tick(1);

            Assert.AreEqual(25, victim.CurrentHp);
        }

        [Test]
        public void Tick_CooldownPositive_DecrementsNoFire()
        {
            var attacker = NewUnit(Faction.Player, 1, 1, hp: 100, attack: 15, range: 1, intervalSec: 1.0f);
            var victim = NewUnit(Faction.Enemy, 2, 1, hp: 40);

            attacker.Tick(1);
            int hpAfterFirst = victim.CurrentHp;
            attacker.Tick(2);

            Assert.AreEqual(hpAfterFirst, victim.CurrentHp);
        }

        [Test]
        public void Tick_AttackInterval_HonorsTickSpacing()
        {
            var attacker = NewUnit(Faction.Player, 1, 1, hp: 100, attack: 15, range: 1, intervalSec: 1.0f);
            var victim = NewUnit(Faction.Enemy, 2, 1, hp: 200);

            attacker.Tick(1);
            Assert.AreEqual(185, victim.CurrentHp, "1st hit");

            for (int t = 2; t <= 20; t++) attacker.Tick(t);
            Assert.AreEqual(185, victim.CurrentHp, "no fire between");

            attacker.Tick(21);
            Assert.AreEqual(170, victim.CurrentHp, "2nd hit at tick 21");

            for (int t = 22; t <= 40; t++) attacker.Tick(t);
            Assert.AreEqual(170, victim.CurrentHp, "no fire 22-40");

            attacker.Tick(41);
            Assert.AreEqual(155, victim.CurrentHp, "3rd hit at tick 41");
        }

        [Test]
        public void Tick_NoEnemiesRegistered_NoFire()
        {
            var solo = NewUnit(Faction.Player, 1, 1, hp: 100, attack: 15, range: 5, intervalSec: 1.0f);

            solo.Tick(1);

            Assert.IsTrue(solo.IsAlive);
            Assert.AreEqual(100, solo.CurrentHp);
        }

        [Test]
        public void Tick_EnemyOutOfRange_NoFire()
        {
            var attacker = NewUnit(Faction.Player, 0, 0, hp: 100, attack: 15, range: 1, intervalSec: 1.0f);
            var farEnemy = NewUnit(Faction.Enemy, 5, 5, hp: 100);

            attacker.Tick(1);

            Assert.AreEqual(100, farEnemy.CurrentHp, "out-of-range enemy not hit");
        }

        [Test]
        public void TwoUnits_ExchangeDamage_KillFootmanIn3Hits()
        {
            var orc = NewUnit(Faction.Player, 1, 1, hp: 100, attack: 15, range: 1, intervalSec: 1.0f);
            var footman = NewUnit(Faction.Enemy, 2, 1, hp: 40, attack: 5, range: 1, intervalSec: 1.2f);

            orc.Tick(1);
            footman.Tick(1);
            Assert.AreEqual(25, footman.CurrentHp, "1st Orc hit");
            Assert.AreEqual(95, orc.CurrentHp, "1st Footman hit");

            for (int t = 2; t <= 20; t++)
            {
                orc.Tick(t);
                footman.Tick(t);
            }

            Assert.AreEqual(25, footman.CurrentHp);
            Assert.AreEqual(95, orc.CurrentHp);

            orc.Tick(21);
            footman.Tick(21);
            Assert.AreEqual(10, footman.CurrentHp, "2nd Orc hit");

            for (int t = 22; t <= 25; t++)
            {
                orc.Tick(t);
                footman.Tick(t);
            }

            Assert.AreEqual(90, orc.CurrentHp, "2nd Footman hit at tick 25");

            for (int t = 26; t <= 40; t++)
            {
                orc.Tick(t);
                footman.Tick(t);
            }

            orc.Tick(41);
            Assert.IsFalse(footman.IsAlive, "Footman dies on Orc's 3rd hit at tick 41");
        }

        [Test]
        public void Tick_TargetDiesMidTick_AttackerSkipsDeadTarget()
        {
            var a1 = NewUnit(Faction.Player, 0, 0, hp: 100, attack: 50, range: 5, intervalSec: 1.0f);
            var a2 = NewUnit(Faction.Player, 1, 0, hp: 100, attack: 50, range: 5, intervalSec: 1.0f);
            var victim = NewUnit(Faction.Enemy, 2, 0, hp: 30, attack: 1, range: 0, intervalSec: 99f);

            a1.Tick(1);
            Assert.IsFalse(victim.IsAlive);
            int hpAfterDeath = victim.CurrentHp;

            a2.Tick(1);

            Assert.AreEqual(hpAfterDeath, victim.CurrentHp);
        }

        [Test]
        public void Tick_TargetOutOfRange_WithMoveSpeed_EnemyAdvancesLeftOneCell()
        {
            var mover = NewUnit(Faction.Enemy, 3, 1, hp: 40, attack: 5, range: 1, intervalSec: 1.2f, moveSpeed: 1.0f);
            var target = NewUnit(Faction.Player, 0, 1, hp: 100, attack: 15, range: 1, intervalSec: 1.0f);

            mover.Tick(1);

            Assert.AreEqual(new GridCoord(2, 1), mover.Position);
            Assert.AreEqual(100, target.CurrentHp, "moving unit should not attack on the same tick");
        }

        [Test]
        public void Tick_WithBoard_VisuallyInterpolatesBetweenCells()
        {
            var board = NewBoard();
            var startCell = new GridCoord(2, 1);
            var targetCell = new GridCoord(1, 1);
            var startWorld = board.CellToWorld(startCell);
            var targetWorld = board.CellToWorld(targetCell);
            var mover = NewUnit(Faction.Enemy, startCell.col, startCell.row, hp: 40, attack: 5, range: 1, intervalSec: 1.2f, moveSpeed: 1.0f);
            NewUnit(Faction.Player, 0, 1, hp: 100, attack: 15, range: 1, intervalSec: 1.0f);

            mover.Tick(1);

            Assert.AreEqual(targetCell, mover.Position);
            AssertVectorApproximately(startWorld, mover.transform.position);

            AdvanceVisualMove(mover, 0.5f);

            var halfway = mover.transform.position;
            Assert.Greater(halfway.x, targetWorld.x);
            Assert.Less(halfway.x, startWorld.x);
            Assert.AreEqual(startWorld.y, halfway.y, 0.0001f);

            AdvanceVisualMove(mover, 0.5f);

            AssertVectorApproximately(targetWorld, mover.transform.position);
        }

        [Test]
        public void Tick_WithBoard_NoTarget_VisualMoveContinuesPastNextCellTowardLaneEnd()
        {
            var board = NewBoard();
            SetBoardSize(board, width: 5, height: 3);
            var startCell = new GridCoord(2, 1);
            var nextCell = new GridCoord(1, 1);
            var laneEndCell = new GridCoord(0, 1);
            var nextWorld = board.CellToWorld(nextCell);
            var laneEndWorld = board.CellToWorld(laneEndCell);
            var mover = NewUnit(Faction.Enemy, startCell.col, startCell.row, hp: 40, attack: 5, range: 1, intervalSec: 1.2f, moveSpeed: 1.0f);

            mover.Tick(1);

            Assert.AreEqual(nextCell, mover.Position);

            AdvanceVisualMove(mover, 1.0f);
            AssertVectorApproximately(nextWorld, mover.transform.position);

            AdvanceVisualMove(mover, 0.25f);
            Assert.Less(mover.transform.position.x, nextWorld.x);
            Assert.Greater(mover.transform.position.x, laneEndWorld.x);
        }

        [Test]
        public void Tick_WithBoard_TargetAhead_VisualMoveStopsAtRangeBoundary()
        {
            var board = NewBoard();
            SetBoardSize(board, width: 7, height: 3);
            var startCell = new GridCoord(6, 1);
            var nextCell = new GridCoord(5, 1);
            var rangeBoundaryCell = new GridCoord(1, 1);
            var rangeBoundaryWorld = board.CellToWorld(rangeBoundaryCell);
            var mover = NewUnit(Faction.Enemy, startCell.col, startCell.row, hp: 40, attack: 5, range: 1, intervalSec: 1.2f, moveSpeed: 1.0f);
            NewUnit(Faction.Player, 0, 1, hp: 100, attack: 15, range: 1, intervalSec: 1.0f);

            mover.Tick(1);

            Assert.AreEqual(nextCell, mover.Position);

            AdvanceVisualMove(mover, 5.0f);

            AssertVectorApproximately(rangeBoundaryWorld, mover.transform.position);
        }

        [Test]
        public void Tick_TargetOutOfRange_PreservesRow()
        {
            var mover = NewUnit(Faction.Enemy, 3, 2, hp: 40, attack: 5, range: 1, intervalSec: 1.2f, moveSpeed: 1.0f);
            NewUnit(Faction.Player, 0, 0, hp: 100, attack: 15, range: 1, intervalSec: 1.0f);

            mover.Tick(1);

            Assert.AreEqual(new GridCoord(2, 2), mover.Position);
        }

        [Test]
        public void Tick_MoveCooldownPositive_DoesNotMoveAgain()
        {
            var mover = NewUnit(Faction.Enemy, 4, 1, hp: 40, attack: 5, range: 1, intervalSec: 1.2f, moveSpeed: 1.0f);
            NewUnit(Faction.Player, 0, 1, hp: 100, attack: 15, range: 1, intervalSec: 1.0f);

            mover.Tick(1);
            mover.Tick(2);

            Assert.AreEqual(new GridCoord(3, 1), mover.Position);
        }

        [Test]
        public void Tick_TargetInRange_WithMoveSpeed_AttacksWithoutMoving()
        {
            var mover = NewUnit(Faction.Enemy, 1, 1, hp: 40, attack: 5, range: 1, intervalSec: 1.2f, moveSpeed: 1.0f);
            var target = NewUnit(Faction.Player, 0, 1, hp: 100, attack: 15, range: 1, intervalSec: 1.0f);

            mover.Tick(1);

            Assert.AreEqual(new GridCoord(1, 1), mover.Position);
            Assert.AreEqual(95, target.CurrentHp);
        }

        [Test]
        public void Tick_NoTarget_WithMoveSpeed_EnemyAdvancesLeft()
        {
            var mover = NewUnit(Faction.Enemy, 2, 1, hp: 40, attack: 5, range: 1, intervalSec: 1.2f, moveSpeed: 1.0f);

            mover.Tick(1);

            Assert.AreEqual(new GridCoord(1, 1), mover.Position);
        }

        [Test]
        public void Tick_NoTarget_WithMoveSpeed_PlayerAdvancesRight()
        {
            var mover = NewUnit(Faction.Player, 0, 1, hp: 100, attack: 15, range: 1, intervalSec: 1.0f, moveSpeed: 1.0f);

            mover.Tick(1);

            Assert.AreEqual(new GridCoord(1, 1), mover.Position);
        }

        [Test]
        public void Tick_AtBoardEdge_DoesNotMoveOutOfBounds()
        {
            NewBoard();
            var mover = NewUnit(Faction.Enemy, 0, 1, hp: 40, attack: 5, range: 1, intervalSec: 1.2f, moveSpeed: 1.0f);

            mover.Tick(1);

            Assert.AreEqual(new GridCoord(0, 1), mover.Position);
        }

        [Test]
        public void Tick_EnemyAtLeftEdge_WithFortress_DamagesFortressAndExits()
        {
            NewBoard();
            var fortress = NewFortress(maxHp: 100);
            var mover = NewUnit(Faction.Enemy, 0, 1, hp: 40, attack: 5, range: 1, intervalSec: 1.2f, moveSpeed: 1.0f);

            mover.Tick(1);

            Assert.AreEqual(95, fortress.CurrentHp);
            Assert.IsFalse(mover.IsAlive);
            Assert.IsFalse(_registry.IsCellOccupied(new GridCoord(0, 1)));
        }

        [Test]
        public void Tick_PlayerAtRightEdge_WithFortress_DoesNotDamageFortress()
        {
            NewBoard();
            var fortress = NewFortress(maxHp: 100);
            var mover = NewUnit(Faction.Player, 2, 1, hp: 100, attack: 15, range: 1, intervalSec: 1.0f, moveSpeed: 1.0f);

            mover.Tick(1);

            Assert.AreEqual(100, fortress.CurrentHp);
            Assert.AreEqual(new GridCoord(2, 1), mover.Position);
            Assert.IsTrue(mover.IsAlive);
        }

        [Test]
        public void Tick_NextCellOccupiedByAlly_DoesNotBlockMovement()
        {
            var mover = NewUnit(Faction.Enemy, 2, 1, hp: 40, attack: 5, range: 1, intervalSec: 1.2f, moveSpeed: 1.0f);
            NewUnit(Faction.Enemy, 1, 1, hp: 40, attack: 5, range: 1, intervalSec: 1.2f);

            mover.Tick(1);

            Assert.AreEqual(new GridCoord(1, 1), mover.Position);
        }

        [Test]
        public void Tick_NextCellOccupiedByEnemy_DoesNotMoveWhenOutOfRange()
        {
            var mover = NewUnit(Faction.Enemy, 2, 1, hp: 40, attack: 5, range: 0, intervalSec: 1.2f, moveSpeed: 1.0f);
            NewUnit(Faction.Player, 1, 1, hp: 100, attack: 15, range: 1, intervalSec: 1.0f);

            mover.Tick(1);

            Assert.AreEqual(new GridCoord(2, 1), mover.Position);
        }

        [Test]
        public void Tick_NextCellOccupiedByEnemy_DoesNotConsumeMoveCooldown()
        {
            var mover = NewUnit(Faction.Enemy, 2, 1, hp: 40, attack: 5, range: 0, intervalSec: 1.2f, moveSpeed: 1.0f);
            var blocker = NewUnit(Faction.Player, 1, 1, hp: 100, attack: 15, range: 1, intervalSec: 1.0f);

            mover.Tick(1);
            blocker.TakeDamage(999);
            mover.Tick(2);

            Assert.AreEqual(new GridCoord(1, 1), mover.Position);
        }

        [Test]
        public void Tick_DeadUnitInNextCell_DoesNotBlockMovement()
        {
            var mover = NewUnit(Faction.Enemy, 2, 1, hp: 40, attack: 5, range: 1, intervalSec: 1.2f, moveSpeed: 1.0f);
            var blocker = NewUnit(Faction.Player, 1, 1, hp: 100, attack: 15, range: 1, intervalSec: 1.0f);
            blocker.TakeDamage(999);

            mover.Tick(1);

            Assert.AreEqual(new GridCoord(1, 1), mover.Position);
        }

        private static void AdvanceVisualMove(Unit unit, float deltaSeconds)
        {
            var method = typeof(Unit).GetMethod("AdvanceVisualMove", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(method);
            method.Invoke(unit, new object[] { deltaSeconds });
        }

        private static void AssertVectorApproximately(Vector3 expected, Vector3 actual)
        {
            Assert.AreEqual(expected.x, actual.x, 0.0001f);
            Assert.AreEqual(expected.y, actual.y, 0.0001f);
            Assert.AreEqual(expected.z, actual.z, 0.0001f);
        }

        private static void SetBoardSize(Board board, int width, int height)
        {
            typeof(Board).GetField("_width", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(board, width);
            typeof(Board).GetField("_height", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(board, height);
        }
    }
}
