namespace SiegeBreaker.UI
{
    /// <summary>
    /// 모든 UI 화면의 계약. Show/Hide만 노출 — 구현은 SetActive/CanvasGroup/animation 등 자유.
    /// ScreenManager가 Stack에 Push/Pop할 때 Show/Hide 호출.
    /// </summary>
    public interface IScreen
    {
        void Show();
        void Hide();
    }
}
