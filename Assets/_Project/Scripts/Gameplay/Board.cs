using SiegeBreaker.Core;
using UnityEngine;

namespace SiegeBreaker.Gameplay
{
    public class Board : MonoBehaviour
    {
        private static Board _instance;

        public static Board Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Object.FindFirstObjectByType<Board>();
                }

                return _instance;
            }
            private set => _instance = value;
        }

        [SerializeField] private int _width = 3;
        [SerializeField] private int _height = 3;
        [SerializeField] private float _cellSize = 1f;

        public int Width => _width;
        public int Height => _height;
        public float CellSize => _cellSize;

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

        private void OnValidate()
        {
            if (_width < 1) Debug.LogWarning($"[Board] _width must be >= 1 (current {_width})", this);
            if (_height < 1) Debug.LogWarning($"[Board] _height must be >= 1 (current {_height})", this);
            if (_cellSize <= 0f) Debug.LogWarning($"[Board] _cellSize must be > 0 (current {_cellSize})", this);
        }

        public Vector3 CellToWorld(GridCoord coord)
        {
            float x = (coord.col + 0.5f) * _cellSize;
            float y = (coord.row + 0.5f) * _cellSize;
            return transform.TransformPoint(new Vector3(x, y, 0));
        }

        public GridCoord WorldToCell(Vector3 worldPos)
        {
            Vector3 local = transform.InverseTransformPoint(worldPos);
            int col = Mathf.FloorToInt(local.x / _cellSize);
            int row = Mathf.FloorToInt(local.y / _cellSize);
            return new GridCoord(col, row);
        }

        public bool IsInBounds(GridCoord coord) => IsInBounds(coord.col, coord.row);

        public bool IsInBounds(int col, int row) =>
            col >= 0 && col < _width && row >= 0 && row < _height;

        private void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.5f, 0.5f, 0.5f, 0.5f);

            for (int c = 0; c <= _width; c++)
            {
                Vector3 a = new Vector3(c * _cellSize, 0, 0);
                Vector3 b = new Vector3(c * _cellSize, _height * _cellSize, 0);
                Gizmos.DrawLine(a, b);
            }

            for (int r = 0; r <= _height; r++)
            {
                Vector3 a = new Vector3(0, r * _cellSize, 0);
                Vector3 b = new Vector3(_width * _cellSize, r * _cellSize, 0);
                Gizmos.DrawLine(a, b);
            }

            Gizmos.matrix = Matrix4x4.identity;
        }

        private void TryAssignInstance()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError($"[Board] Duplicate instance detected. Destroying: {name}");
                Destroy(this);
                return;
            }

            Instance = this;
        }
    }
}
