using SiegeBreaker.Core;
using SiegeBreaker.Data;
using UnityEngine;

namespace SiegeBreaker.Gameplay
{
    /// <summary>
    /// M1 유닛 런타임 표현. ITickable + ITargetable. 스켈레톤 — Task 3/4/5에서 전투 로직 채움.
    /// </summary>
    public class Unit : MonoBehaviour, ITickable, ITargetable
    {
        public Faction Faction { get; private set; }
        public GridCoord Position { get; private set; }
        public bool IsAlive { get; private set; }
        public int CurrentHp { get; private set; }

        public void Initialize(
            Faction faction, GridCoord cell,
            int maxHp, int attack, int range,
            float attackIntervalSec, UnitAnimator animator)
        {
            Faction = faction;
            Position = cell;
            CurrentHp = maxHp;
            IsAlive = true;
        }

        public void TakeDamage(int amount)
        {
            if (!IsAlive) return;
            CurrentHp -= amount;
            if (CurrentHp <= 0) IsAlive = false;
        }

        public void Tick(int tickNumber)
        {
            // Task 3/4/5에서 채움
        }
    }
}
