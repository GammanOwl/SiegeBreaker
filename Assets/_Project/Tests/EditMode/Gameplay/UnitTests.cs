using NUnit.Framework;
using SiegeBreaker.Core;
using SiegeBreaker.Data;
using SiegeBreaker.Gameplay;
using UnityEngine;

namespace SiegeBreaker.Gameplay.Tests
{
    public class UnitTests
    {
        private GameObject _registryGo;
        private UnitRegistry _registry;

        [SetUp]
        public void SetUp()
        {
            _registryGo = new GameObject("TestUnitRegistry");
            _registry = _registryGo.AddComponent<UnitRegistry>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_registryGo);
        }

        private Unit NewUnit(Faction faction, int col, int row,
                             int hp = 100, int attack = 15, int range = 1,
                             float intervalSec = 1.0f)
        {
            var go = new GameObject($"Unit_{faction}_{col}_{row}");
            var unit = go.AddComponent<Unit>();
            unit.Initialize(faction, new GridCoord(col, row),
                            hp, attack, range, intervalSec, animator: null);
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
            u.TakeDamage(15);  // 사망
            int hpAfterDeath = u.CurrentHp;
            u.TakeDamage(5);   // 사후 피격
            Assert.AreEqual(hpAfterDeath, u.CurrentHp);  // 무변
            Assert.IsFalse(u.IsAlive);
        }

        [Test]
        public void Tick_Dying_CountdownAndDestroy()
        {
            // 적이 없으면 alive 유닛은 cooldown 그대로지만, dying 유닛은 매 tick 카운트다운
            // _dieMotionMaxTicks는 animator null이므로 default(예: 3 또는 0)
            // 사망 후 충분히 많은 tick 후 GameObject가 destroyed인지만 검증
            var u = NewUnit(Faction.Player, 0, 0, hp: 10);
            u.TakeDamage(15);  // 사망
            Assert.IsFalse(u.IsAlive);

            // animator null → _dieMotionMaxTicks=0 fallback (Mathf.Max(1, 0)=1 → 1 tick 후 destroy)
            // 정확한 tick 수는 구현에서 Mathf.Max(1, _dieMotionMaxTicks) 가드
            for (int i = 0; i < 10; i++) u.Tick(i);

            Assert.IsTrue(u == null || !u.gameObject.activeInHierarchy,
                "Unit should be destroyed after dying countdown");
        }
    }
}
