using UnityEngine;

namespace SiegeBreaker.Data
{
    [CreateAssetMenu(menuName = "SiegeBreaker/Data/Motion Config", fileName = "MotionConfig")]
    public class MotionConfig : ScriptableObject
    {
        // 미리 라벨된 default — Inspector에서 각 슬롯의 startFrame/frameCount/loop만 채우면 됨
        public MotionRange[] ranges =
        {
            new MotionRange { type = MotionType.Idle },
            new MotionRange { type = MotionType.Walk },
            new MotionRange { type = MotionType.Attack },
            new MotionRange { type = MotionType.Hit },
            new MotionRange { type = MotionType.Die }
        };

        public bool TryGetRange(MotionType type, out MotionRange range)
        {
            for (int i = 0; i < ranges.Length; i++)
            {
                if (ranges[i].type == type)
                {
                    range = ranges[i];
                    return true;
                }
            }
            range = default;
            return false;
        }
    }
}
