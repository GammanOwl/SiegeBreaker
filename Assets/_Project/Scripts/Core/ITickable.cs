namespace SiegeBreaker.Core
{
    /// <summary>
    /// 50ms 결정적 틱에 참여하는 시스템의 계약. tickNumber는 1부터 시작.
    /// </summary>
    public interface ITickable
    {
        void Tick(int tickNumber);
    }
}
