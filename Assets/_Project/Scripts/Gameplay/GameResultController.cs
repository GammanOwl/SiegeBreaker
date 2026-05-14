using UnityEngine;

namespace SiegeBreaker.Gameplay
{
    public enum GameResultState
    {
        Running,
        Victory,
        Defeat
    }

    public class GameResultController : MonoBehaviour
    {
        private static GameResultController _instance;

        public static GameResultController Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Object.FindFirstObjectByType<GameResultController>();
                }

                return _instance;
            }
            private set => _instance = value;
        }

        public GameResultState State { get; private set; } = GameResultState.Running;
        public bool IsFinished => State != GameResultState.Running;

        public void DeclareDefeat()
        {
            if (IsFinished) return;

            State = GameResultState.Defeat;
            if (TickManager.Instance != null)
            {
                TickManager.Instance.IsPaused = true;
            }
        }

        private void Awake()
        {
            TryAssignInstance();
            State = GameResultState.Running;
        }

        private void OnEnable()
        {
            TryAssignInstance();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void TryAssignInstance()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError($"[GameResultController] Duplicate instance detected. Destroying: {name}");
                Destroy(this);
                return;
            }

            Instance = this;
        }
    }
}
