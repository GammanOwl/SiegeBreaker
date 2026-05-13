namespace SiegeBreaker.Gameplay
{
    /// <summary>
    /// Hardcoded M1 enemy stats. EnemyData ScriptableObjects can replace this in a later data pass.
    /// </summary>
    public static class EnemyDefs
    {
        public static class Footman
        {
            public const int Hp = 40;
            public const int Attack = 5;
            public const int Range = 1;
            public const float AttackIntervalSec = 1.2f;
            public const float MoveSpeed = 1.0f;
        }
    }
}
