using System.Collections.Generic;
using SiegeBreaker.Data;
using UnityEngine;

namespace SiegeBreaker.Gameplay
{
    /// <summary>
    /// 활성 Unit 목록 관리. TickManager 패턴 (정적 Instance + Awake 등록 + OnDestroy 정리).
    /// 결정성: 등록 순서가 곧 순회 순서.
    /// </summary>
    public class UnitRegistry : MonoBehaviour
    {
        public static UnitRegistry Instance { get; private set; }

        private readonly List<Unit> _units = new();

        public IReadOnlyList<Unit> All => _units;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError($"[UnitRegistry] 중복 인스턴스 감지. 새 인스턴스 폐기: {name}");
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Register(Unit u)
        {
            if (u == null) return;
            if (!_units.Contains(u)) _units.Add(u);
        }

        public void Unregister(Unit u)
        {
            if (u == null) return;
            _units.Remove(u);
        }

        /// <summary>self 진영과 다르고 alive인 ITargetable만 반환. lazy enumeration.</summary>
        public IEnumerable<ITargetable> AliveEnemiesOf(Faction self)
        {
            for (int i = 0; i < _units.Count; i++)
            {
                var u = _units[i];
                if (u == null) continue;
                if (u.Faction == self) continue;
                if (!u.IsAlive) continue;
                yield return u;
            }
        }
    }
}
