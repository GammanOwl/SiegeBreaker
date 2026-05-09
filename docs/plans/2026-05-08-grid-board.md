# 그리드/보드 시스템 구현 계획 (주제 C)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Spec(`docs/specs/2026-05-08-grid-board-design.md`)대로 그리드/보드 시스템 구축 — `GridCoord` 좌표 struct (Core), `Board` MonoBehaviour (Gameplay, 좌표↔월드 변환 + IsInBounds + Gizmos 시각화) + 11 EditMode 테스트 + Game 씬 와이어링.

**Architecture:** 2개 코드 파일을 두 어셈블리에 — Core에 `GridCoord`(순수 immutable struct, IEquatable), Gameplay에 `Board`(MonoBehaviour with static Instance, world↔cell 변환, OnDrawGizmos 그리드 라인). Topic B의 TickManager 패턴 동일.

**Tech Stack:** Unity 6000.2.7f2, C# .NET Standard 2.1, NUnit (EditMode), Unity MCP.

**Spec 참조:** `docs/specs/2026-05-08-grid-board-design.md`

---

## Repository State Assumed at Start

- Topic A (M1 데이터 레이어) + Topic B (결정적 시뮬레이션 코어) 완료된 상태. main HEAD: `df4bb52 docs: add grid/board system design spec (topic C)`
- `Assets/_Project/Scripts/Core/`: ITickable, GameRandom 존재
- `Assets/_Project/Scripts/Gameplay/`: TickManager 존재
- `Assets/_Project/Tests/EditMode/Core/`, `Gameplay/`: Tests asmdefs 존재 (Topic B)
- `Bootstrap.unity`에 DataBootstrap 와이어링됨, `Game.unity`에 TickManager 와이어링됨
- Unity Editor 실행 중 가정, MCP 연결됨

---

## File Structure

**Code:**
- Create `Assets/_Project/Scripts/Core/GridCoord.cs` — readonly struct
- Create `Assets/_Project/Scripts/Gameplay/Board.cs` — MonoBehaviour

**테스트:**
- Create `Assets/_Project/Tests/EditMode/Core/GridCoordTests.cs` — 5 tests
- Create `Assets/_Project/Tests/EditMode/Gameplay/BoardTests.cs` — 6 tests

**씬:**
- Modify `Assets/_Project/Scenes/Game.unity` — 빈 GameObject "Board" + Board 컴포넌트 추가

---

## Conventions

- **컴파일 검증**: `mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)` → `mcp__UnityMCP__read_console(types=["error","warning"], count=10)`
- **테스트 실행**: `mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="...")`
- **커밋**: 각 task 끝 1회. 마지막 줄 `Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>`

---

## Tasks

### Task 1: TDD — `GridCoord` struct

**Files:**
- Test: `Assets/_Project/Tests/EditMode/Core/GridCoordTests.cs`
- Create: `Assets/_Project/Scripts/Core/GridCoord.cs`

- [ ] **Step 1: 실패하는 테스트 작성 FIRST**

`Assets/_Project/Tests/EditMode/Core/GridCoordTests.cs`:

```csharp
using System.Collections.Generic;
using NUnit.Framework;
using SiegeBreaker.Core;

namespace SiegeBreaker.Core.Tests
{
    public class GridCoordTests
    {
        [Test]
        public void Equals_SameValues_True()
        {
            var a = new GridCoord(1, 2);
            var b = new GridCoord(1, 2);
            Assert.IsTrue(a.Equals(b));
            Assert.IsTrue(a == b);
        }

        [Test]
        public void Equals_DifferentValues_False()
        {
            var a = new GridCoord(1, 2);
            Assert.IsFalse(a.Equals(new GridCoord(2, 1)));
            Assert.IsFalse(a.Equals(new GridCoord(1, 3)));
        }

        [Test]
        public void GetHashCode_SameValues_Equal()
        {
            var a = new GridCoord(5, 7);
            var b = new GridCoord(5, 7);
            Assert.AreEqual(a.GetHashCode(), b.GetHashCode());
        }

        [Test]
        public void OperatorEqualsAndNotEquals_Work()
        {
            Assert.IsTrue(new GridCoord(1, 2) == new GridCoord(1, 2));
            Assert.IsTrue(new GridCoord(1, 2) != new GridCoord(2, 1));
            Assert.IsFalse(new GridCoord(1, 2) != new GridCoord(1, 2));
        }

        [Test]
        public void UsableAsHashSetKey()
        {
            var set = new HashSet<GridCoord>();
            set.Add(new GridCoord(1, 2));
            set.Add(new GridCoord(1, 2));
            set.Add(new GridCoord(2, 3));
            Assert.AreEqual(2, set.Count);
        }
    }
}
```

- [ ] **Step 2: 테스트 실행 → 실패 확인**

Use Unity MCP. Load schemas first via ToolSearch:
```
ToolSearch query="select:mcp__UnityMCP__refresh_unity,mcp__UnityMCP__run_tests" max_results=2
```

Then:
- `mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)`
- `mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="GridCoordTests")`

Expected: 5 tests FAIL — `GridCoord` 미존재 (CS0246).

- [ ] **Step 3: 최소 구현**

Create `Assets/_Project/Scripts/Core/GridCoord.cs`:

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

- [ ] **Step 4: 테스트 실행 → 통과 확인**

```
mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)
mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="GridCoordTests")
```

Expected: 5 tests PASS.

- [ ] **Step 5: 커밋**

```bash
cd "E:/Siege Breaker"
git add Assets/_Project/Scripts/Core/GridCoord.cs \
        Assets/_Project/Scripts/Core/GridCoord.cs.meta \
        Assets/_Project/Tests/EditMode/Core/GridCoordTests.cs \
        Assets/_Project/Tests/EditMode/Core/GridCoordTests.cs.meta
git commit -m "$(cat <<'EOF'
feat(core): add GridCoord readonly struct with TDD

Immutable (col, row) value type with IEquatable, GetHashCode (via
HashCode.Combine), == / != operators, and ToString. Suitable as
Dictionary/HashSet key — needed by D for Chebyshev range queries
and spatial hashing. Distinct type from Vector2Int prevents grid /
world coord confusion.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 2: TDD — `Board` MonoBehaviour

**Files:**
- Test: `Assets/_Project/Tests/EditMode/Gameplay/BoardTests.cs`
- Create: `Assets/_Project/Scripts/Gameplay/Board.cs`

- [ ] **Step 1: 실패하는 테스트 작성 FIRST**

`Assets/_Project/Tests/EditMode/Gameplay/BoardTests.cs`:

```csharp
using NUnit.Framework;
using SiegeBreaker.Core;
using SiegeBreaker.Gameplay;
using UnityEngine;

namespace SiegeBreaker.Gameplay.Tests
{
    public class BoardTests
    {
        private GameObject _go;
        private Board _board;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("TestBoard");
            _board = _go.AddComponent<Board>();
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_go);
        }

        [Test]
        public void CellToWorld_OriginCell_AtHalfCellSize()
        {
            // 기본 보드: width=3, height=3, cellSize=1
            Vector3 result = _board.CellToWorld(new GridCoord(0, 0));
            Assert.AreEqual(new Vector3(0.5f, 0.5f, 0f), result);
        }

        [Test]
        public void CellToWorld_RespectsTransformOffset()
        {
            _go.transform.position = new Vector3(10f, 5f, 0f);
            Vector3 result = _board.CellToWorld(new GridCoord(0, 0));
            Assert.AreEqual(new Vector3(10.5f, 5.5f, 0f), result);
        }

        [Test]
        public void WorldToCell_CellCenter_ReturnsCell()
        {
            Assert.AreEqual(new GridCoord(0, 0), _board.WorldToCell(new Vector3(0.5f, 0.5f, 0f)));
            Assert.AreEqual(new GridCoord(2, 1), _board.WorldToCell(new Vector3(2.5f, 1.5f, 0f)));
        }

        [Test]
        public void Roundtrip_AllCellsInDefaultBoard_Preserves()
        {
            for (int c = 0; c < 3; c++)
            {
                for (int r = 0; r < 3; r++)
                {
                    var coord = new GridCoord(c, r);
                    Vector3 world = _board.CellToWorld(coord);
                    GridCoord roundtrip = _board.WorldToCell(world);
                    Assert.AreEqual(coord, roundtrip, $"Roundtrip failed for {coord}");
                }
            }
        }

        [Test]
        public void IsInBounds_BoundaryCases()
        {
            // 기본 3×3 — valid: (0,0)~(2,2)
            Assert.IsTrue(_board.IsInBounds(new GridCoord(0, 0)));
            Assert.IsTrue(_board.IsInBounds(new GridCoord(2, 2)));
            Assert.IsFalse(_board.IsInBounds(new GridCoord(-1, 0)));
            Assert.IsFalse(_board.IsInBounds(new GridCoord(3, 0)));
            Assert.IsFalse(_board.IsInBounds(new GridCoord(0, -1)));
            Assert.IsFalse(_board.IsInBounds(new GridCoord(0, 3)));
        }

        [Test]
        public void WorldToCell_OutOfBounds_DoesNotClamp()
        {
            Assert.AreEqual(new GridCoord(-1, 0), _board.WorldToCell(new Vector3(-0.5f, 0.5f, 0f)));
            Assert.AreEqual(new GridCoord(3, 0), _board.WorldToCell(new Vector3(3.5f, 0.5f, 0f)));
        }
    }
}
```

- [ ] **Step 2: 테스트 실행 → 실패 확인**

```
mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)
mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="BoardTests")
```

Expected: 6 tests FAIL — `Board` 미존재.

- [ ] **Step 3: 최소 구현**

Create `Assets/_Project/Scripts/Gameplay/Board.cs`:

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

- [ ] **Step 4: 테스트 실행 → 통과 확인**

```
mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)
mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="BoardTests")
```

Expected: 6 tests PASS.

- [ ] **Step 5: 전체 EditMode 회귀 확인**

```
mcp__UnityMCP__run_tests(test_mode="editmode")
```

Expected: 모든 EditMode 테스트 PASS — Topic A 18 + Topic B 11 + Topic C 11 = 40.

- [ ] **Step 6: 커밋**

```bash
cd "E:/Siege Breaker"
git add Assets/_Project/Scripts/Gameplay/Board.cs \
        Assets/_Project/Scripts/Gameplay/Board.cs.meta \
        Assets/_Project/Tests/EditMode/Gameplay/BoardTests.cs \
        Assets/_Project/Tests/EditMode/Gameplay/BoardTests.cs.meta
git commit -m "$(cat <<'EOF'
feat(gameplay): add Board MonoBehaviour with cell↔world conversion (TDD)

MonoBehaviour with static Instance, [SerializeField] width/height/cellSize
defaults (3,3,1). CellToWorld returns cell center via
transform.TransformPoint; WorldToCell uses InverseTransformPoint +
FloorToInt (no clamping — caller checks IsInBounds). OnValidate warns
on bad inputs. OnDrawGizmos renders gray grid lines via Gizmos.matrix
for Scene-view debug.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 3: `Game.unity` 씬 와이어링 + 시각 검증

**Files:**
- Modify: `Assets/_Project/Scenes/Game.unity`

- [ ] **Step 1: Game 씬 로드**

Use Unity MCP. Load schemas first:
```
ToolSearch query="select:mcp__UnityMCP__manage_scene,mcp__UnityMCP__manage_gameobject,mcp__UnityMCP__read_console" max_results=3
```

Then:
```
mcp__UnityMCP__manage_scene(action="load", scene_path="Assets/_Project/Scenes/Game.unity")
```

- [ ] **Step 2: Board GameObject 생성 + 컴포넌트 추가**

```
mcp__UnityMCP__manage_gameobject(
  action="create",
  name="Board",
  components_to_add=["SiegeBreaker.Gameplay.Board"]
)
```

- [ ] **Step 3: 씬 저장**

```
mcp__UnityMCP__manage_scene(action="save")
```

- [ ] **Step 4: 콘솔 확인**

```
mcp__UnityMCP__read_console(action="get", types=["error","warning"], count=10, format="plain")
```

Expected: 0 에러, 0 경고. 특히 `[Board] 중복 인스턴스` 또는 컴포넌트 누락 에러 없음.

- [ ] **Step 5: 수동 검증 체크리스트 (사용자 안내용 — 자동화 안 됨)**

이 단계는 자동 실행 안 함. 사용자가 직접 확인하고 보고서에 결과 명기:

1. Game.unity 열기 (Project 창에서 더블클릭)
2. Hierarchy에 `TickManager`(B에서 추가)와 `Board`(C에서 추가) 두 GameObject 보임
3. Scene 뷰에서 Board GameObject 선택 시 회색 반투명 그리드 라인 3×3 보임
4. Inspector에서 `_width = 5` 변경 → Scene 뷰 그리드가 5칸으로 즉시 갱신
5. Board.transform.position을 (10, 5, 0)으로 변경 → 그리드도 함께 이동
6. `_width = 0` 입력 → Console에 OnValidate 경고 출력 (그 후 다시 3으로 복원)

위 6개 모두 만족하면 통합 동작 OK.

- [ ] **Step 6: 커밋**

```bash
cd "E:/Siege Breaker"
git add Assets/_Project/Scenes/Game.unity
git commit -m "$(cat <<'EOF'
chore(scene): add Board GameObject to Game.unity

Single empty GameObject "Board" with Board component (defaults: 3x3,
cellSize=1). Lives in Game scene only (no DontDestroyOnLoad) — same
policy as TickManager. Scene view shows gray gridlines via Board's
OnDrawGizmos. Game systems (added in Topic D+) access via
Board.Instance.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

## Done Definition

전체 완료 시 다음 모두 만족:

- [ ] `git log --oneline | head -3` — 3개 task 커밋 추가됨
- [ ] Unity 콘솔 에러/경고 0건
- [ ] EditMode 테스트 40건 PASS (Topic A 18 + Topic B 11 + Topic C 11)
- [ ] Game 씬 Hierarchy에 TickManager + Board 두 GameObject 존재
- [ ] Scene 뷰에서 회색 그리드 라인 3×3 표시
- [ ] `Board.Instance` 정적 접근으로 좌표 변환 가능 (M1엔 사용자 0개)

## Out of Scope (Reminder)

이 plan에서 의도적으로 제외:
- `Configure(width, height, cellSize)` 메서드 — M3+ StageRunner 도입 시 추가
- 라인/행 iteration (`GetLane(int row)`) — D 단계 필요 시 추가
- 셀 점유 슬롯 (`GetEntity/SetEntity`) — 유닛 시스템 등장 후
- Spatial hashing — D의 사거리 쿼리 최적화 도구로 분리
- 회전·스케일 Transform 테스트 — TransformPoint는 Unity 검증된 함수
