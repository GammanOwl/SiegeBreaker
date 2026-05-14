using SiegeBreaker.Data;
using SiegeBreaker.Gameplay;
using TMPro;
using UnityEngine;

namespace SiegeBreaker.UI
{
    /// <summary>
    /// Runtime debug HUD for the early M1 loop.
    /// </summary>
    public class TickHud : MonoBehaviour, IScreen
    {
        [SerializeField] private TMP_Text _tickText;

        private EnemyWaveSpawner _waveSpawner;

        private void Start()
        {
            if (ScreenManager.Instance != null)
                ScreenManager.Instance.Push(this);
        }

        public void Show() => gameObject.SetActive(true);
        public void Hide() => gameObject.SetActive(false);

        private void Update()
        {
            if (_tickText == null) return;

            int tick = TickManager.Instance != null ? TickManager.Instance.TickNumber : 0;
            var fortress = Fortress.Instance;
            var registry = UnitRegistry.Instance;
            if (_waveSpawner == null) _waveSpawner = Object.FindFirstObjectByType<EnemyWaveSpawner>();

            _tickText.text = BuildText(
                tick,
                fortress != null ? fortress.CurrentHp : (int?)null,
                fortress != null ? fortress.MaxHp : (int?)null,
                registry != null ? registry.CountAlive() : (int?)null,
                registry != null ? registry.CountAlive(Faction.Player) : (int?)null,
                registry != null ? registry.CountAlive(Faction.Enemy) : (int?)null,
                _waveSpawner != null ? _waveSpawner.SpawnedCount : (int?)null,
                _waveSpawner != null ? _waveSpawner.TotalEnemyCount : (int?)null,
                _waveSpawner != null ? _waveSpawner.IsComplete : (bool?)null,
                GameResultController.Instance != null ? GameResultController.Instance.State : (GameResultState?)null);
        }

        public static string BuildText(
            int tick,
            int? fortressHp,
            int? fortressMaxHp,
            int? aliveTotal,
            int? alivePlayers,
            int? aliveEnemies,
            int? spawnedEnemies,
            int? totalEnemies,
            bool? waveComplete,
            GameResultState? resultState)
        {
            string fortress = fortressHp.HasValue && fortressMaxHp.HasValue
                ? $"{fortressHp.Value}/{fortressMaxHp.Value}"
                : "-";
            string total = aliveTotal.HasValue ? aliveTotal.Value.ToString() : "-";
            string players = alivePlayers.HasValue ? alivePlayers.Value.ToString() : "-";
            string enemies = aliveEnemies.HasValue ? aliveEnemies.Value.ToString() : "-";
            string spawned = spawnedEnemies.HasValue && totalEnemies.HasValue
                ? $"{spawnedEnemies.Value}/{totalEnemies.Value}"
                : "-";
            string wave = waveComplete.HasValue ? (waveComplete.Value ? "완료" : "진행") : "-";
            string result = FormatResult(resultState);

            return
                $"Tick: {tick}\n" +
                $"성채 HP: {fortress}\n" +
                $"유닛: {total} (아군 {players} / 적 {enemies})\n" +
                $"스폰: {spawned}\n" +
                $"웨이브: {wave}\n" +
                $"결과: {result}";
        }

        private static string FormatResult(GameResultState? state)
        {
            if (!state.HasValue) return "-";

            return state.Value switch
            {
                GameResultState.Running => "진행",
                GameResultState.Victory => "승리",
                GameResultState.Defeat => "패배",
                _ => "-"
            };
        }
    }
}
