using System.Text.RegularExpressions;
using UnityEngine;

namespace SiegeBreaker.Data
{
    [CreateAssetMenu(menuName = "SiegeBreaker/Data/Unit", fileName = "Unit_New")]
    public class UnitData : ScriptableObject
    {
        public string id;
        public string displayName;
        public RaceType race;
        public JobType job;
        public TargetPriority targetPriority;
        public AttackPattern attackPattern;
        public UnitGradeStats[] gradeStats = new UnitGradeStats[3];
        public UnitSpriteSet spriteSet;  // M1엔 null 허용 (실제 sprite 에셋 없음)

        private static readonly Regex IdPattern = new(@"^unit_[a-z][a-z0-9_]*$");

        private void OnValidate()
        {
            if (string.IsNullOrEmpty(id) || !IdPattern.IsMatch(id))
                Debug.LogWarning($"[{name}] id 형식 오류: '{id}'", this);
            if (gradeStats == null || gradeStats.Length != 3)
                Debug.LogWarning($"[{name}] gradeStats는 정확히 3개여야 함 (현재 {gradeStats?.Length ?? 0})", this);
        }
    }
}
