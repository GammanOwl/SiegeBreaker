# 그리드/보드 시스템 설계 (주제 C)

**작성일**: 2026-05-08
**대상 마일스톤**: M1 (3×3 보드, 1종족 × 3직업 × 3등급, 사거리 단순화)
**선행 의존**: 주제 B (결정적 시뮬레이션 코어). 직접 의존은 없지만 Game.unity 씬 동거.

---

## 결정 이력

### Q1. 스코프
- **옵션**: (1) 최소 기반 (GridCoord + Board 좌표 변환만) / (2) + 라인 iteration / (3) + 셀 점유 슬롯
- **선택**: **(1) 최소 기반**
- **근거**: 라인 iteration은 5줄짜리 메서드 — D 단계가 필요해질 때 추가. 점유 슬롯은 유닛 entity 타입 등장 전엔 추상이 비어있음. "Three similar lines is better than premature abstraction".

### Q2. GridCoord 타입
- **옵션**: (a) 커스텀 struct col/row / (b) 커스텀 struct x/y / (c) Unity Vector2Int 직접
- **선택**: **(a) 커스텀 struct + col/row**
- **근거**: 그리드 좌표와 월드 좌표를 타입 시스템으로 분리 (Vector2/Vector2Int 혼용 사고 방지). col/row는 보드 도메인 모호성 없음. Core 어셈블리에 두어 D/E/Gameplay 모두 의존.

### Q3. Board 라이프사이클
- **옵션**: (a) MonoBehaviour Board / (b) Plain C# class + BoardBootstrap / (c) 정적 클래스
- **선택**: **(a) MonoBehaviour Board**
- **근거**: TickManager와 동일 패턴. 씬 단위 라이프사이클, Inspector 디버그 친화적, Gizmos로 시각화 가능. (b)는 추가 격리 비용이 M1엔 과함. (c)는 보드 크기 같은 인스턴스 상태가 있어 부적합.

---

## 디자인

### Section 1: 아키텍처 개요 (✅ 합의됨)

2개 컴포넌트, 두 어셈블리:

```
SiegeBreaker.Core
└── GridCoord.cs       - readonly struct (col, row), IEquatable, ==, !=, GetHashCode

SiegeBreaker.Gameplay
└── Board.cs           - MonoBehaviour. width/height/cellSize, 좌표↔월드 변환, IsInBounds, OnDrawGizmos
```

**좌표 시스템**:
- World 평면: X-Y plane (Z=0, 2D 카메라 뷰)
- X 축 = col (왼쪽 → 오른쪽)
- Y 축 = row (아래 → 위)
- GridCoord (col, row) → Local Position (col + 0.5, row + 0.5, 0) * cellSize (셀 중앙 기준)
- Local → World: Board GameObject Transform이 처리

**변환 API** (Board 메서드):
- `Vector3 CellToWorld(GridCoord)` — 셀 중앙 World 좌표
- `GridCoord WorldToCell(Vector3)` — 보드 밖이면 음수/초과값 raw 반환
- `bool IsInBounds(GridCoord)`, `bool IsInBounds(int col, int row)` — 경계 검사

**WorldToCell 경계 밖 정책**: raw 좌표 반환 (clamp 안 함, throw 안 함). 호출처가 IsInBounds로 명시 체크. 정책 선택 여지 보존.

**디버그 시각화**: `OnDrawGizmos()`로 그리드 라인 그리기. Scene 뷰에서 보드 모양 확인 가능 (Play 안 해도 보임).

**핵심 결정**:
- `Board.Instance` 정적 패턴 (TickManager와 동일)
- 셀 중앙 = 좌표 (스프라이트 배치·사거리 직관적)
- 2D X-Y plane (모바일 스프라이트 게임)
- Board Transform이 World 오프셋 처리
- M1 Inspector 셋업, M3+에서 `Configure(StageData)` 추가

### Section 2: 컴포넌트 구현 상세 (✅ 합의됨)

#### `GridCoord.cs` (Core)

```csharp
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

        public static bool operator ==(GridCoord a, GridCoord b) => a.Equals(b);
        public static bool operator !=(GridCoord a, GridCoord b) => !a.Equals(b);
    }
}
```

`readonly struct`로 immutability 보장. `IEquatable<GridCoord>` 구현으로 boxing 없는 dictionary 키 사용. `HashCode.Combine`은 .NET Standard 2.1 표준.

#### `Board.cs` (Gameplay)

```csharp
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
```

핵심 설계 포인트:
- `Board.Instance` 정적 + Awake 중복 체크 (TickManager 패턴)
- OnValidate 경고만 (자동 수정 안 함)
- TransformPoint/InverseTransformPoint 사용 (Board GameObject 이동/회전/스케일 대응)
- Mathf.FloorToInt for WorldToCell (경계 정확, 음수도 자연스럽게 -1)
- Gizmos.matrix 패턴 (Board Transform 한 번에 적용, 끝에 identity 복원)

### Section 3: 라이프사이클 & 씬 와이어링 (✅ 합의됨)

#### Board GameObject 위치
`Game.unity` 씬에 단일 GameObject. **`DontDestroyOnLoad` 미사용** (TickManager와 동일).

#### 씬 구조
```
Game.unity
├── TickManager     (Topic B에서 추가됨)
└── Board           (Topic C에서 추가)
    └── Board 컴포넌트 (_width=3, _height=3, _cellSize=1)
```

Board Transform 기본 (0,0,0). 코드는 World 좌표만 보므로 향후 카메라 정렬 시 Position 변경 가능.

#### 라이프사이클
```
Game 씬 로드
  ├─ Board.Awake → Instance = this
  └─ Board.OnDrawGizmos → Scene 뷰 그리드 표시 (에디터)

Play 진입
  └─ Board는 정적 (Update 없음). 게임 시스템들이 Board.Instance 통해 좌표 변환 사용

Game 씬 이탈
  └─ Board.OnDestroy → Instance = null
```

#### 사용 패턴 (향후 D/E)
```csharp
// D 단계: 사거리 계산
int chebyshev = Mathf.Max(Mathf.Abs(a.col-b.col), Mathf.Abs(a.row-b.row));

// E 단계: 스프라이트 배치
Vector3 worldPos = Board.Instance.CellToWorld(unitPos);
spriteTransform.position = worldPos;

// 입력 처리: 마우스 → 셀
GridCoord clicked = Board.Instance.WorldToCell(Camera.main.ScreenToWorldPoint(Input.mousePosition));
if (Board.Instance.IsInBounds(clicked)) { /* 셀 선택 */ }
```

#### 향후 확장 (M3+)
`StageData` 진입 시 보드 크기 변경:
```csharp
// Board에 추가 예정 (M1 미포함):
public void Configure(int width, int height) { _width = width; _height = height; }
```

#### 엣지 케이스 정책

| 상황 | 동작 |
|---|---|
| Board 없는 씬에서 Instance 접근 | null. 호출처가 null check 또는 NRE |
| 같은 씬에 Board 2개 | Awake 중복 체크 → 새 인스턴스 폐기 + LogError |
| WorldToCell 음수 좌표 | raw 반환. IsInBounds로 명시 체크 |
| Gizmos in Play mode | Scene 뷰만 보임, Game 뷰 안 보임 (Unity 표준) |
| 도메인 리로드 | static Instance 리셋. Unity 표준 |

### Section 4: 테스트 전략 (✅ 합의됨)

#### 테스트 어셈블리 (재사용)
- `SiegeBreaker.Core.Tests.Editor` ← `GridCoordTests` 추가
- `SiegeBreaker.Gameplay.Tests.Editor` ← `BoardTests` 추가

#### `Core/GridCoordTests.cs` — 5 tests

| Test | 검증 |
|---|---|
| Equals_SameValues_True | `(1,2).Equals((1,2))` == true |
| Equals_DifferentValues_False | `(1,2) != (2,1)`, `(1,2) != (1,3)` |
| GetHashCode_SameValues_Equal | 같은 값 두 인스턴스의 hash 동일 |
| OperatorEqualsAndNotEquals_Work | `==`, `!=` 연산자 |
| UsableAsHashSetKey | HashSet에 같은 좌표 2회 Add → Count == 1 |

#### `Gameplay/BoardTests.cs` — 6 tests

| Test | 검증 |
|---|---|
| CellToWorld_OriginCell_AtHalfCellSize | 기본 (cellSize=1): `(0,0)` → `(0.5, 0.5, 0)` |
| CellToWorld_RespectsTransformOffset | Board.transform.position=(10,5,0); `(0,0)` → `(10.5, 5.5, 0)` |
| WorldToCell_CellCenter_ReturnsCell | `(0.5, 0.5, 0)` → `(0,0)`; `(2.5, 1.5, 0)` → `(2,1)` |
| Roundtrip_AllCellsInDefaultBoard_Preserves | 3×3 모든 셀: CellToWorld → WorldToCell 동일 |
| IsInBounds_BoundaryCases | `(0,0)`, `(2,2)` true; `(-1,0)`, `(3,0)`, `(0,-1)`, `(0,3)` false |
| WorldToCell_OutOfBounds_DoesNotClamp | `(-0.5, 0.5, 0)` → `(-1, 0)` (raw 음수, clamp 안 함) |

`[SetUp]`/`[TearDown]`은 TickManager 테스트 패턴 (GameObject + AddComponent + DestroyImmediate).

#### M1엔 미커버 (의도적)

| 동작 | 미커버 이유 |
|---|---|
| `Configure(width, height, cellSize)` 메서드 | M3+ StageRunner 도입 시 추가. M1 테스트는 기본값(3,3,1) 충분. |
| OnDrawGizmos 시각화 | Editor-only, 사람 눈으로 Scene 뷰 검증. |
| 회전·스케일 Transform | TransformPoint/InverseTransformPoint는 Unity 검증 함수. translate만 테스트. |

#### 수동 검증 (Implementer 체크리스트)
1. EditMode 테스트 11개 (5 GridCoord + 6 Board) PASS
2. Game.unity → Hierarchy에 Board GameObject 추가 → Scene 뷰에 회색 그리드 라인 3×3 보임
3. Board.transform.position 변경 → 그리드 따라 이동
4. Inspector _width/_height/_cellSize 변경 → 그리드 크기·위치 즉시 갱신
5. Inspector `_width = 0` → Console OnValidate 경고

---

## 구현 산출물 요약

코드 (2 파일):
- `Assets/_Project/Scripts/Core/GridCoord.cs`
- `Assets/_Project/Scripts/Gameplay/Board.cs`

테스트 (2 파일):
- `Assets/_Project/Tests/EditMode/Core/GridCoordTests.cs` (5 tests)
- `Assets/_Project/Tests/EditMode/Gameplay/BoardTests.cs` (6 tests)

씬:
- `Assets/_Project/Scenes/Game.unity`에 빈 GameObject "Board" + Board 컴포넌트 추가

총 11개 신규 EditMode 테스트, 2개 코드 파일, 2개 테스트 파일, 1개 씬 수정.
