using System.Collections.Generic;
using SiegeBreaker.Core;

namespace SiegeBreaker.Gameplay
{
    public static class Targeting
    {
        /// <summary>origin에서 range 셀 이내(체비셰프)에 있는 모든 candidates 반환. range는 0 이상.</summary>
        public static List<ITargetable> FindInRange(GridCoord origin, int range, IEnumerable<ITargetable> candidates)
        {
            var result = new List<ITargetable>();
            foreach (var t in candidates)
            {
                if (t == null) continue;
                if (origin.ChebyshevDistanceTo(t.Position) <= range)
                    result.Add(t);
            }
            return result;
        }

        /// <summary>candidates 중 origin에서 가장 가까운 것 반환. 동률은 iteration 순서 첫 항목. 빈 리스트면 null.</summary>
        public static ITargetable SelectNearest(GridCoord origin, IEnumerable<ITargetable> candidates)
        {
            ITargetable nearest = null;
            int minDist = int.MaxValue;
            foreach (var t in candidates)
            {
                if (t == null) continue;
                int d = origin.ChebyshevDistanceTo(t.Position);
                if (d < minDist)
                {
                    minDist = d;
                    nearest = t;
                }
            }
            return nearest;
        }
    }
}
