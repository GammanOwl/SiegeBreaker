namespace SiegeBreaker.Gameplay
{
    /// <summary>
    /// M1 적 진영 하드코딩 stats. M2에서 EnemyData ScriptableObject로 이관 예정.
    /// </summary>
    public static class EnemyDefs
    {
        public static class Footman
        {
            public const int Hp = 40;
            public const int Attack = 5;
            public const int Range = 1;
            public const float AttackIntervalSec = 1.2f;
            // moveSpeed는 I(이동)에서 의미, H에선 정지
        }
    }
}
