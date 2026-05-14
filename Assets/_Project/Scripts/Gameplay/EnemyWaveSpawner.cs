using System;
using SiegeBreaker.Core;
using SiegeBreaker.Data;
using UnityEngine;

namespace SiegeBreaker.Gameplay
{
    public class EnemyWaveSpawner : MonoBehaviour, ITickable
    {
        [SerializeField] private WaveDef[] _waves = Array.Empty<WaveDef>();
        [SerializeField] private int _fallbackLaneCount = 3;
        [SerializeField] private int _fallbackEnemySpawnColumn = 2;

        private UnitSpriteSet _enemySpriteSet;
        private Color? _enemyTint;
        private int _waveIndex;
        private int _spawnedInWave;
        private int _nextSpawnTick;

        public int SpawnedCount { get; private set; }
        public int TotalEnemyCount { get; private set; }
        public bool IsComplete => _waveIndex >= _waves.Length;

        public void Configure(
            WaveDef[] waves,
            int fallbackLaneCount = 3,
            int fallbackEnemySpawnColumn = 2,
            UnitSpriteSet enemySpriteSet = null,
            Color? enemyTint = null)
        {
            _waves = waves ?? Array.Empty<WaveDef>();
            _fallbackLaneCount = Mathf.Max(1, fallbackLaneCount);
            _fallbackEnemySpawnColumn = fallbackEnemySpawnColumn;
            _enemySpriteSet = enemySpriteSet;
            _enemyTint = enemyTint;
            RecalculateTotalEnemyCount();
            ResetProgress();
        }

        public void Tick(int tickNumber)
        {
            if (IsComplete) return;
            if (tickNumber < _nextSpawnTick) return;

            var wave = _waves[_waveIndex];
            if (wave.enemyCount <= 0)
            {
                AdvanceWave(tickNumber);
                return;
            }

            if (!TrySpawnEnemy(wave)) return;

            SpawnedCount++;
            _spawnedInWave++;

            if (_spawnedInWave >= wave.enemyCount)
            {
                AdvanceWave(tickNumber);
                return;
            }

            _nextSpawnTick = tickNumber + SecondsToTicks(wave.spawnInterval);
        }

        private void OnEnable()
        {
            RecalculateTotalEnemyCount();
            ResetProgress();
            TickManager.Instance?.Register(this);
        }

        private void OnDisable()
        {
            TickManager.Instance?.Unregister(this);
        }

        private void ResetProgress()
        {
            _waveIndex = 0;
            _spawnedInWave = 0;
            SpawnedCount = 0;
            _nextSpawnTick = _waves.Length > 0 ? SecondsToTicks(_waves[0].startDelaySeconds) : 0;
        }

        private void RecalculateTotalEnemyCount()
        {
            int total = 0;
            for (int i = 0; i < _waves.Length; i++)
            {
                total += Mathf.Max(0, _waves[i].enemyCount);
            }

            TotalEnemyCount = total;
        }

        private bool TrySpawnEnemy(WaveDef wave)
        {
            int laneCount = ResolveLaneCount();
            int row = ResolveLane(wave, laneCount);
            var cell = new GridCoord(ResolveEnemySpawnColumn(), row);

            var board = Board.Instance;
            if (board != null && !board.IsInBounds(cell)) return false;

            var registry = UnitRegistry.Instance;
            if (registry != null && registry.IsCellOccupied(cell)) return false;

            return UnitSpawner.SpawnEnemyFootman(cell, _enemySpriteSet, _enemyTint) != null;
        }

        private void AdvanceWave(int tickNumber)
        {
            _waveIndex++;
            _spawnedInWave = 0;

            if (IsComplete) return;

            _nextSpawnTick = tickNumber + SecondsToTicks(_waves[_waveIndex].startDelaySeconds);
        }

        private int ResolveLaneCount()
        {
            var board = Board.Instance;
            return board != null ? Mathf.Max(1, board.Height) : Mathf.Max(1, _fallbackLaneCount);
        }

        private int ResolveEnemySpawnColumn()
        {
            var board = Board.Instance;
            return board != null ? board.Width - 1 : _fallbackEnemySpawnColumn;
        }

        private static int ResolveLane(WaveDef wave, int laneCount)
        {
            if (wave.laneSelection == LaneSelection.Random)
            {
                return GameRandom.Range(0, laneCount);
            }

            return wave.laneIndex;
        }

        private static int SecondsToTicks(float seconds)
        {
            if (seconds <= 0f) return 0;

            float tickSec = ResolveTickIntervalSeconds();
            return Mathf.Max(1, Mathf.CeilToInt(seconds / tickSec));
        }

        private static float ResolveTickIntervalSeconds()
        {
            var cfg = GameData.Manifest?.gameConfig;
            return cfg != null ? cfg.tickIntervalMs / 1000f : 0.05f;
        }
    }
}
