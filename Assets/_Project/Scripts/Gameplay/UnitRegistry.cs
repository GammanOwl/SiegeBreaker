using System.Collections.Generic;
using SiegeBreaker.Data;
using SiegeBreaker.Core;
using UnityEngine;

namespace SiegeBreaker.Gameplay
{
    /// <summary>
    /// Tracks active units in deterministic registration order.
    /// </summary>
    public class UnitRegistry : MonoBehaviour
    {
        private static UnitRegistry _instance;

        public static UnitRegistry Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Object.FindFirstObjectByType<UnitRegistry>();
                }

                return _instance;
            }
            private set => _instance = value;
        }

        private readonly List<Unit> _units = new();

        public IReadOnlyList<Unit> All => _units;

        private void Awake()
        {
            TryAssignInstance();
        }

        private void OnEnable()
        {
            TryAssignInstance();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Register(Unit unit)
        {
            if (unit == null) return;
            if (Instance == null) Instance = this;
            if (!_units.Contains(unit)) _units.Add(unit);
        }

        public void Unregister(Unit unit)
        {
            if (unit == null) return;
            _units.Remove(unit);
        }

        public IEnumerable<ITargetable> AliveEnemiesOf(Faction self)
        {
            for (int i = 0; i < _units.Count; i++)
            {
                var unit = _units[i];
                if (unit == null) continue;
                if (unit.Faction == self) continue;
                if (!unit.IsAlive) continue;
                yield return unit;
            }
        }

        public int CountAlive()
        {
            int count = 0;
            for (int i = 0; i < _units.Count; i++)
            {
                var unit = _units[i];
                if (unit != null && unit.IsAlive) count++;
            }

            return count;
        }

        public int CountAlive(Faction faction)
        {
            int count = 0;
            for (int i = 0; i < _units.Count; i++)
            {
                var unit = _units[i];
                if (unit != null && unit.IsAlive && unit.Faction == faction) count++;
            }

            return count;
        }

        public bool IsCellOccupied(GridCoord cell, Unit ignoredUnit = null)
        {
            for (int i = 0; i < _units.Count; i++)
            {
                var unit = _units[i];
                if (unit == null) continue;
                if (unit == ignoredUnit) continue;
                if (!unit.IsAlive) continue;
                if (unit.Position.Equals(cell)) return true;
            }

            return false;
        }

        private void TryAssignInstance()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError($"[UnitRegistry] Duplicate instance detected. Destroying: {name}");
                Destroy(this);
                return;
            }

            Instance = this;
        }
    }
}
