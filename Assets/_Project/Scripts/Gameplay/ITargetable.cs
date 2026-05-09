using SiegeBreaker.Core;

namespace SiegeBreaker.Gameplay
{
    /// <summary>
    /// 타깃 가능한 entity의 계약. 위치만 노출 — 팀/HP 등 다른 속성은
    /// 호출처가 candidates 필터링으로 처리.
    /// </summary>
    public interface ITargetable
    {
        GridCoord Position { get; }
    }
}
