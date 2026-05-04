using System;

namespace SiegeBreaker.Data
{
    [Serializable]
    public struct UnitGradeStats
    {
        public int hp;
        public int attack;
        public int range;            // 체비셰프 셀 수
        public float attackInterval; // 초. 런타임 tick 변환.
        public float moveSpeed;      // 셀/초. 런타임 tick/셀 변환.
    }
}
