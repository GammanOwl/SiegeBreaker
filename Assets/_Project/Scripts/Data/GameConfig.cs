using UnityEngine;

namespace SiegeBreaker.Data
{
    [CreateAssetMenu(menuName = "SiegeBreaker/Data/Game Config", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        public int tickIntervalMs = 50;
        public float graceTimeAfterMoveSeconds = 0.3f;

        private void OnValidate()
        {
            if (tickIntervalMs < 1)
                Debug.LogWarning($"[{name}] tickIntervalMs는 1 이상이어야 함", this);
            if (graceTimeAfterMoveSeconds < 0f)
                Debug.LogWarning($"[{name}] graceTimeAfterMoveSeconds는 0 이상이어야 함", this);
        }
    }
}
