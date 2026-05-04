namespace SiegeBreaker.Data
{
    public enum RaceType
    {
        Demon, Skeleton, Ghost, Golem, Orc, Beastfolk, Insect
    }

    public enum JobType
    {
        Warrior, Archer, Wizard, Assassin, Guardian, Shaman
    }

    public enum TargetPriority
    {
        Nearest, Farthest, Weakest, Strongest, HighestGrade, MaxCluster, FlyingPriority
    }

    public enum AttackPattern
    {
        Single, Splash, Cleave, Pierce
    }

    public enum LaneSelection
    {
        Specific, Random
    }
}
