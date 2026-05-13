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
        [SerializeField] private GridCoord _orcCell = new GridCoord(1, 1);
        [SerializeField] private GridCoord _footmanCell = new GridCoord(2, 1);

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

            UnitSpawner.SpawnEnemyFootman(_footmanCell);
        }
    }
}
