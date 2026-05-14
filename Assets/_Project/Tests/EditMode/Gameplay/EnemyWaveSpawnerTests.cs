using System.Collections.Generic;
using NUnit.Framework;
using SiegeBreaker.Core;
using SiegeBreaker.Data;
using SiegeBreaker.Gameplay;
using UnityEngine;

namespace SiegeBreaker.Gameplay.Tests
{
    public class EnemyWaveSpawnerTests
    {
        private GameObject _registryGo;
        private UnitRegistry _registry;
        private GameObject _spawnerGo;
        private EnemyWaveSpawner _spawner;
        private readonly List<GameObject> _ownedObjects = new();

        [SetUp]
        public void SetUp()
        {
            foreach (var board in Object.FindObjectsByType<Board>(FindObjectsSortMode.None))
            {
                Object.DestroyImmediate(board.gameObject);
            }

            foreach (var fortress in Object.FindObjectsByType<Fortress>(FindObjectsSortMode.None))
            {
                Object.DestroyImmediate(fortress.gameObject);
            }

            foreach (var registry in Object.FindObjectsByType<UnitRegistry>(FindObjectsSortMode.None))
            {
                Object.DestroyImmediate(registry.gameObject);
            }

            foreach (var unit in Object.FindObjectsByType<Unit>(FindObjectsSortMode.None))
            {
                Object.DestroyImmediate(unit.gameObject);
            }

            GameRandom.Reseed(0);

            _registryGo = new GameObject("TestUnitRegistry");
            _registry = _registryGo.AddComponent<UnitRegistry>();
            _spawnerGo = new GameObject("TestEnemyWaveSpawner");
            _spawner = _spawnerGo.AddComponent<EnemyWaveSpawner>();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var unit in Object.FindObjectsByType<Unit>(FindObjectsSortMode.None))
            {
                if (unit != null) Object.DestroyImmediate(unit.gameObject);
            }

            foreach (var go in _ownedObjects)
            {
                if (go != null) Object.DestroyImmediate(go);
            }

            if (_spawnerGo != null) Object.DestroyImmediate(_spawnerGo);
            if (_registryGo != null) Object.DestroyImmediate(_registryGo);
        }

        [Test]
        public void Tick_StartDelayElapsed_SpawnsEnemyFootmanAtSpecificLane()
        {
            _spawner.Configure(new[] { NewWave(enemyCount: 1, laneIndex: 1) }, fallbackLaneCount: 3, fallbackEnemySpawnColumn: 2);

            _spawner.Tick(1);

            var spawned = SingleAliveUnit();
            Assert.AreEqual(Faction.Enemy, spawned.Faction);
            Assert.AreEqual(new GridCoord(2, 1), spawned.Position);
            Assert.AreEqual(1, _spawner.SpawnedCount);
            Assert.IsTrue(_spawner.IsComplete);
        }

        [Test]
        public void Tick_WithEnemySpriteOverride_AppliesSharedSpriteTintAndFacing()
        {
            var spriteSet = MakeSpriteSet(16);
            var tint = new Color(1f, 0.55f, 0.55f, 1f);
            _spawner.Configure(
                new[] { NewWave(enemyCount: 1, laneIndex: 1) },
                enemySpriteSet: spriteSet,
                enemyTint: tint);

            _spawner.Tick(1);

            var spawned = SingleAliveUnit();
            var renderer = spawned.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(renderer);
            Assert.AreSame(spriteSet.frames[0], renderer.sprite);
            Assert.AreEqual(tint, renderer.color);
            Assert.IsTrue(renderer.flipX);
        }

        [Test]
        public void Tick_SpawnIntervalNotElapsed_DoesNotSpawnNextEnemy()
        {
            _spawner.Configure(new[] { NewWave(enemyCount: 2, spawnInterval: 1f, laneIndex: 1) });

            _spawner.Tick(1);
            SingleAliveUnit().TakeDamage(999);
            _spawner.Tick(2);

            Assert.AreEqual(0, AliveUnitCount());

            _spawner.Tick(21);

            Assert.AreEqual(1, AliveUnitCount());
            Assert.IsTrue(_spawner.IsComplete);
        }

        [Test]
        public void Tick_SpawnCellOccupied_DoesNotSpawn()
        {
            NewUnit(Faction.Enemy, 2, 1);
            _spawner.Configure(new[] { NewWave(enemyCount: 1, laneIndex: 1) });

            _spawner.Tick(1);

            Assert.AreEqual(1, AliveUnitCount());
            Assert.AreEqual(0, _spawner.SpawnedCount);
            Assert.IsFalse(_spawner.IsComplete);
        }

        [Test]
        public void Tick_SpawnCellCleared_RetriesNextTick()
        {
            var blocker = NewUnit(Faction.Enemy, 2, 1);
            _spawner.Configure(new[] { NewWave(enemyCount: 1, laneIndex: 1) });

            _spawner.Tick(1);
            blocker.TakeDamage(999);
            _spawner.Tick(2);

            Assert.AreEqual(1, AliveUnitCount());
            Assert.AreEqual(1, _spawner.SpawnedCount);
            Assert.IsTrue(_spawner.IsComplete);
        }

        [Test]
        public void Tick_RandomLane_UsesDeterministicGameRandom()
        {
            GameRandom.Reseed(3);
            _spawner.Configure(
                new[] { NewWave(enemyCount: 1, laneSelection: LaneSelection.Random) },
                fallbackLaneCount: 3,
                fallbackEnemySpawnColumn: 2);

            _spawner.Tick(1);

            Assert.AreEqual(new GridCoord(2, 0), SingleAliveUnit().Position);
        }

        [Test]
        public void Configure_SumsTotalEnemyCount()
        {
            _spawner.Configure(new[]
            {
                NewWave(enemyCount: 2),
                NewWave(enemyCount: 3),
                NewWave(enemyCount: -5)
            });

            Assert.AreEqual(5, _spawner.TotalEnemyCount);
        }

        private Unit NewUnit(Faction faction, int col, int row)
        {
            var go = new GameObject($"Unit_{faction}_{col}_{row}");
            _ownedObjects.Add(go);

            var unit = go.AddComponent<Unit>();
            unit.Initialize(faction, new GridCoord(col, row), maxHp: 10, attack: 1, range: 1, attackIntervalSec: 1f, animator: null);
            _registry.Register(unit);
            return unit;
        }

        private static WaveDef NewWave(
            int enemyCount,
            float startDelaySeconds = 0f,
            float spawnInterval = 1f,
            LaneSelection laneSelection = LaneSelection.Specific,
            int laneIndex = 1)
        {
            return new WaveDef
            {
                startDelaySeconds = startDelaySeconds,
                enemyCount = enemyCount,
                spawnInterval = spawnInterval,
                laneSelection = laneSelection,
                laneIndex = laneIndex
            };
        }

        private static UnitSpriteSet MakeSpriteSet(int frameCount)
        {
            var set = ScriptableObject.CreateInstance<UnitSpriteSet>();
            set.frames = new Sprite[frameCount];
            for (int i = 0; i < frameCount; i++)
            {
                set.frames[i] = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.zero);
            }

            return set;
        }

        private int AliveUnitCount()
        {
            int count = 0;
            for (int i = 0; i < _registry.All.Count; i++)
            {
                if (_registry.All[i] != null && _registry.All[i].IsAlive) count++;
            }

            return count;
        }

        private Unit SingleAliveUnit()
        {
            Unit result = null;
            for (int i = 0; i < _registry.All.Count; i++)
            {
                var unit = _registry.All[i];
                if (unit == null || !unit.IsAlive) continue;

                Assert.IsNull(result, "Expected exactly one alive unit.");
                result = unit;
            }

            Assert.IsNotNull(result, "Expected exactly one alive unit.");
            return result;
        }
    }
}
