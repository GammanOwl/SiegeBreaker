using System.Collections.Generic;

namespace SiegeBreaker.Data.Editor
{
    public static class UnitDataValidator
    {
        // 결과 errors에 발견된 모든 에러 누적 (mutating).
        public static void ValidateGroup(string id, List<UnitCsvRow> group, List<string> errors)
        {
            if (group == null || group.Count == 0)
            {
                errors.Add($"id '{id}': 행 0개.");
                return;
            }

            // grade 1·2·3 정확히 한 번씩
            var seen = new HashSet<int>();
            foreach (var r in group)
            {
                if (!seen.Add(r.grade))
                    errors.Add($"id '{id}': grade {r.grade} 중복.");
            }
            for (int g = 1; g <= 3; g++)
            {
                if (!seen.Contains(g))
                    errors.Add($"id '{id}': grade {g} 누락.");
            }

            // 메타 일관성 (첫 행 기준)
            var first = group[0];
            for (int i = 1; i < group.Count; i++)
            {
                var r = group[i];
                if (r.displayName != first.displayName)
                    errors.Add($"id '{id}': display_name 불일치 ('{first.displayName}' vs '{r.displayName}').");
                if (r.race != first.race)
                    errors.Add($"id '{id}': race 불일치 ({first.race} vs {r.race}).");
                if (r.job != first.job)
                    errors.Add($"id '{id}': job 불일치 ({first.job} vs {r.job}).");
                if (r.targetPriority != first.targetPriority)
                    errors.Add($"id '{id}': target_priority 불일치 ({first.targetPriority} vs {r.targetPriority}).");
                if (r.attackPattern != first.attackPattern)
                    errors.Add($"id '{id}': attack_pattern 불일치 ({first.attackPattern} vs {r.attackPattern}).");
            }
        }
    }
}
