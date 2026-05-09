using SiegeBreaker.Core;
using UnityEngine;

namespace SiegeBreaker.Gameplay
{
    public class Board : MonoBehaviour
    {
        public static Board Instance { get; private set; }

        [SerializeField] private int _width = 3;
        [SerializeField] private int _height = 3;
        [SerializeField] private float _cellSize = 1f;

        public int Width => _width;
        public int Height => _height;
        public float CellSize => _cellSize;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError($"[Board] 중복 인스턴스 감지. 새 인스턴스 폐기: {name}");
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnValidate()
        {
            if (_width < 1) Debug.LogWarning($"[Board] _width는 1 이상 (현재 {_width})", this);
            if (_height < 1) Debug.LogWarning($"[Board] _height는 1 이상 (현재 {_height})", this);
            if (_cellSize <= 0f) Debug.LogWarning($"[Board] _cellSize는 0보다 큼 (현재 {_cellSize})", this);
        }

        /// <summary>셀 중앙의 World 좌표 반환. Board.Transform 기준 local → world 자동 변환.</summary>
        public Vector3 CellToWorld(GridCoord coord)
        {
            float x = (coord.col + 0.5f) * _cellSize;
            float y = (coord.row + 0.5f) * _cellSize;
            return transform.TransformPoint(new Vector3(x, y, 0));
        }

        /// <summary>
        /// World 좌표가 속한 셀 반환. 경계 밖이면 raw 음수/초과값.
        /// 경계 검사는 IsInBounds로 명시 체크 (정책은 호출처가 결정).
        /// </summary>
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
            // Gizmos.matrix로 Board Transform 적용; 각 라인 endpoint TransformPoint 호출 회피
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.5f, 0.5f, 0.5f, 0.5f);

            // 세로선 (col 경계)
            for (int c = 0; c <= _width; c++)
            {
                Vector3 a = new Vector3(c * _cellSize, 0, 0);
                Vector3 b = new Vector3(c * _cellSize, _height * _cellSize, 0);
                Gizmos.DrawLine(a, b);
            }
            // 가로선 (row 경계)
            for (int r = 0; r <= _height; r++)
            {
                Vector3 a = new Vector3(0, r * _cellSize, 0);
                Vector3 b = new Vector3(_width * _cellSize, r * _cellSize, 0);
                Gizmos.DrawLine(a, b);
            }

            Gizmos.matrix = Matrix4x4.identity; // 다음 Gizmos 호출에 영향 없도록 복원
        }
    }
}
