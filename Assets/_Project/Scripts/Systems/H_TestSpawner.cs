using SiegeBreaker.Core;
using SiegeBreaker.Data;
using SiegeBreaker.Gameplay;
using UnityEngine;

namespace SiegeBreaker.Systems
{
    /// <summary>
    /// Temporary smoke spawner for the H combat-core slice.
    /// </summary>
    public class H_TestSpawner : MonoBehaviour
    {
        [SerializeField] private GridCoord _orcCell = new GridCoord(0, 1);
        [SerializeField]
        private WaveDef[] _enemyWaves =
        {
            new WaveDef
            {
                startDelaySeconds = 0f,
                enemyCount = 999,
                spawnInterval = 1f,
                laneSelection = LaneSelection.Specific,
                laneIndex = 1
            }
        };

        private void Start()
        {
            var orcData = GameData.Manifest?.FindUnit("unit_orc_warrior");
            if (orcData != null)
            {
                UnitSpawner.SpawnPlayerUnit(orcData, gradeIndex: 0, _orcCell);
            }
            else
            {
                Debug.LogWarning("[H_TestSpawner] unit_orc_warrior was not found in the manifest.");
            }

            var enemyWaveSpawner = gameObject.AddComponent<EnemyWaveSpawner>();
            enemyWaveSpawner.Configure(_enemyWaves);
        }
    }
}
