using System;
using UnityEngine;

namespace SiegeBreaker.Data
{
    [CreateAssetMenu(menuName = "SiegeBreaker/Data/Data Manifest", fileName = "DataManifest")]
    public class DataManifest : ScriptableObject
    {
        public UnitData[] units = Array.Empty<UnitData>();
        public StageData[] stages = Array.Empty<StageData>();
        public GameConfig gameConfig;
        public MotionConfig motionConfig;  // 전역 1개. M1엔 null 허용.

        public UnitData FindUnit(string id) =>
            id == null ? null : Array.Find(units, u => u != null && u.id == id);

        public StageData FindStage(string id) =>
            id == null ? null : Array.Find(stages, s => s != null && s.id == id);
    }
}
