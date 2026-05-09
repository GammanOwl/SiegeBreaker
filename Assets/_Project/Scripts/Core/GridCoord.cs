using System;

namespace SiegeBreaker.Core
{
    /// <summary>
    /// 보드 셀 좌표 (col, row). Immutable value type. Dictionary/HashSet 키 사용 가능 (D 단계 spatial hash 대비).
    /// </summary>
    public readonly struct GridCoord : IEquatable<GridCoord>
    {
        public readonly int col;
        public readonly int row;

        public GridCoord(int col, int row)
        {
            this.col = col;
            this.row = row;
        }

        public bool Equals(GridCoord other) => col == other.col && row == other.row;
        public override bool Equals(object obj) => obj is GridCoord other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(col, row);
        public override string ToString() => $"({col}, {row})";

        public int ChebyshevDistanceTo(GridCoord other) =>
            Math.Max(Math.Abs(col - other.col), Math.Abs(row - other.row));

        public static bool operator ==(GridCoord a, GridCoord b) => a.Equals(b);
        public static bool operator !=(GridCoord a, GridCoord b) => !a.Equals(b);
    }
}
