using System.Collections.Generic;
using UnityEngine;

namespace SiegeBreaker.UI
{
    /// <summary>
    /// UI 화면 스택. Push/Pop으로 화면 전이. 모달 오버레이 자연스러움.
    /// </summary>
    public class ScreenManager : MonoBehaviour
    {
        public static ScreenManager Instance { get; private set; }

        private readonly List<IScreen> _stack = new();

        public int Count => _stack.Count;
        public IScreen Top => _stack.Count > 0 ? _stack[^1] : null;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError($"[ScreenManager] 중복 인스턴스 감지. 새 인스턴스 폐기: {name}");
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>스택 top에 push + Show 호출. null 인자 시 ArgumentNullException.</summary>
        public void Push(IScreen screen)
        {
            if (screen == null) throw new System.ArgumentNullException(nameof(screen));
            _stack.Add(screen);
            screen.Show();
        }

        /// <summary>스택 top pop + Hide 호출. 빈 스택이면 null 반환.</summary>
        public IScreen Pop()
        {
            if (_stack.Count == 0) return null;
            var top = _stack[^1];
            _stack.RemoveAt(_stack.Count - 1);
            top.Hide();
            return top;
        }
    }
}
