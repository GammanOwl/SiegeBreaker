using System;

namespace SiegeBreaker.Data
{
    [Serializable]
    public struct WaveDef
    {
        public float startDelaySeconds;
        public int enemyCount;
        public float spawnInterval;
        public LaneSelection laneSelection;
        public int laneIndex;        // laneSelection == Specific일 때만 사용.
    }
}
