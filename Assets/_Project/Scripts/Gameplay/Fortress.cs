using UnityEngine;

namespace SiegeBreaker.Gameplay
{
    public class Fortress : MonoBehaviour
    {
        private static Fortress _instance;

        public static Fortress Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Object.FindFirstObjectByType<Fortress>();
                }

                return _instance;
            }
            private set => _instance = value;
        }

        [SerializeField] private int _maxHp = 100;

        public int MaxHp => _maxHp;
        public int CurrentHp { get; private set; }
        public bool IsBreached => CurrentHp <= 0;

        public void Configure(int maxHp)
        {
            _maxHp = Mathf.Max(1, maxHp);
            CurrentHp = _maxHp;
        }

        public void TakeDamage(int amount)
        {
            if (amount <= 0 || IsBreached) return;

            CurrentHp = Mathf.Max(0, CurrentHp - amount);
            if (IsBreached)
            {
                GameResultController.Instance?.DeclareDefeat();
            }
        }

        private void Awake()
        {
            TryAssignInstance();
            CurrentHp = Mathf.Max(1, _maxHp);
        }

        private void OnEnable()
        {
            TryAssignInstance();
            if (CurrentHp <= 0) CurrentHp = Mathf.Max(1, _maxHp);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnValidate()
        {
            if (_maxHp < 1) Debug.LogWarning($"[Fortress] _maxHp must be >= 1 (current {_maxHp})", this);
        }

        private void TryAssignInstance()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError($"[Fortress] Duplicate instance detected. Destroying: {name}");
                Destroy(this);
                return;
            }

            Instance = this;
        }
    }
}
