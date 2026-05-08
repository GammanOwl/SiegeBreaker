using System.Collections.Generic;
using SiegeBreaker.Core;
using UnityEngine;

namespace SiegeBreaker.Gameplay
{
    public class TickManager : MonoBehaviour
    {
        public static TickManager Instance { get; private set; }

        public int TickNumber { get; private set; }
        public bool IsPaused { get; set; }

        private readonly List<ITickable> _tickables = new();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError($"[TickManager] 중복 인스턴스 감지. 새 인스턴스 폐기: {name}");
                Destroy(this);
                return;
            }
            Instance = this;
        }

        /// <summary>외부에서 한 틱 직접 진행. 테스트·헤드리스 시뮬용.</summary>
        public void Step()
        {
            TickNumber++;
            int n = _tickables.Count;
            // 이중 조건: Tick 도중 자기 자신 Unregister 시 IndexOutOfRange 방어 (계약상 금지지만 크래시 방지).
            for (int i = 0; i < n && i < _tickables.Count; i++)
                _tickables[i].Tick(TickNumber);
        }

        public void Register(ITickable t)
        {
            if (t == null) throw new System.ArgumentNullException(nameof(t));
            if (!_tickables.Contains(t)) _tickables.Add(t);
        }

        public void Unregister(ITickable t) => _tickables.Remove(t);

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
