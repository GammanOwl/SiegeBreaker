using SiegeBreaker.Gameplay;
using TMPro;
using UnityEngine;

namespace SiegeBreaker.UI
{
    /// <summary>
    /// M1 데모 HUD. TickManager의 TickNumber를 매 프레임 텍스트로 표시.
    /// 단순 polling — 이벤트 기반은 M2+ 필요 시.
    /// </summary>
    public class TickHud : MonoBehaviour, IScreen
    {
        [SerializeField] private TMP_Text _tickText;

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
            _tickText.text = $"Tick: {tick}";
        }
    }
}
