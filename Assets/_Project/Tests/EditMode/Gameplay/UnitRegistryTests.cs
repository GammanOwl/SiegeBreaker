using System.Collections.Generic;
using NUnit.Framework;
using SiegeBreaker.Core;
using SiegeBreaker.Data;
using SiegeBreaker.Gameplay;
using UnityEngine;

namespace SiegeBreaker.Gameplay.Tests
{
    public class UnitRegistryTests
    {
        private GameObject _registryGo;
        private UnitRegistry _registry;
        private List<GameObject> _unitGos;

        [SetUp]
        public void SetUp()
        {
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
                if (go != null) Object.DestroyImmediate(go);
            Object.DestroyImmediate(_registryGo);
        }

        private Unit NewUnit(Faction faction, int col = 0, int row = 0, int hp = 10)
        {
            var go = new GameObject("TestUnit");
            _unitGos.Add(go);
            var unit = go.AddComponent<Unit>();
            unit.Initialize(faction, new GridCoord(col, row),
                            maxHp: hp, attack: 1, range: 1,
                            attackIntervalSec: 1.0f, animator: null);
            return unit;
        }

        [Test]
        public void Register_AddsUnitToList()
        {
            var u = NewUnit(Faction.Player);
            _registry.Register(u);
            Assert.AreEqual(1, _registry.All.Count);
            Assert.AreSame(u, _registry.All[0]);
        }

        [Test]
        public void Unregister_RemovesUnit()
        {
            var u = NewUnit(Faction.Player);
            _registry.Register(u);
            _registry.Unregister(u);
            Assert.AreEqual(0, _registry.All.Count);
        }

        [Test]
        public void Register_DuplicateIgnored()
        {
            var u = NewUnit(Faction.Player);
            _registry.Register(u);
            _registry.Register(u);
            Assert.AreEqual(1, _registry.All.Count);
        }

        [Test]
        public void AliveEnemiesOf_FiltersByFactionAndAlive()
        {
            var p1 = NewUnit(Faction.Player);
            var p2 = NewUnit(Faction.Player);
            var e1 = NewUnit(Faction.Enemy);
            var e2 = NewUnit(Faction.Enemy);
            _registry.Register(p1);
            _registry.Register(p2);
            _registry.Register(e1);
            _registry.Register(e2);

            e2.TakeDamage(999);  // e2 사망 → IsAlive=false

            var enemiesOfPlayer = new List<ITargetable>(_registry.AliveEnemiesOf(Faction.Player));
            Assert.AreEqual(1, enemiesOfPlayer.Count);
            Assert.AreSame(e1, enemiesOfPlayer[0]);
        }

        [Test]
        public void IsCellOccupied_ReturnsTrueForAliveUnitAtCell()
        {
            var unit = NewUnit(Faction.Player, col: 1, row: 2);
            _registry.Register(unit);

            Assert.IsTrue(_registry.IsCellOccupied(new GridCoord(1, 2)));
        }

        [Test]
        public void IsCellOccupied_IgnoresDeadUnit()
        {
            var unit = NewUnit(Faction.Player, col: 1, row: 2);
            _registry.Register(unit);
            unit.TakeDamage(999);

            Assert.IsFalse(_registry.IsCellOccupied(new GridCoord(1, 2)));
        }

        [Test]
        public void IsCellOccupied_IgnoresSpecifiedUnit()
        {
            var unit = NewUnit(Faction.Player, col: 1, row: 2);
            _registry.Register(unit);

            Assert.IsFalse(_registry.IsCellOccupied(new GridCoord(1, 2), unit));
        }

        [Test]
        public void CountAlive_CountsAliveUnitsByTotalAndFaction()
        {
            var p1 = NewUnit(Faction.Player);
            var p2 = NewUnit(Faction.Player);
            var e1 = NewUnit(Faction.Enemy);
            var e2 = NewUnit(Faction.Enemy);
            _registry.Register(p1);
            _registry.Register(p2);
            _registry.Register(e1);
            _registry.Register(e2);

            e2.TakeDamage(999);

            Assert.AreEqual(3, _registry.CountAlive());
            Assert.AreEqual(2, _registry.CountAlive(Faction.Player));
            Assert.AreEqual(1, _registry.CountAlive(Faction.Enemy));
        }
    }
}
