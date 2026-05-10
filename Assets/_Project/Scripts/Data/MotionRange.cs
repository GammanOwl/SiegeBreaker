using System;

namespace SiegeBreaker.Data
{
    /// <summary>
    /// MotionConfig 내부 사용. 한 모션의 프레임 인덱스 범위 + 반복 여부.
    /// startFrame: UnitSpriteSet.frames[] 글로벌 인덱스. frameCount: 0 가능 (프레임 없음 = null sprite).
    /// </summary>
    [Serializable]
    public struct MotionRange
    {
        public MotionType type;
        public int startFrame;
        public int frameCount;
        public bool loop;
    }
}
