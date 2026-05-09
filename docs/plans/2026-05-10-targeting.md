# 사거리·타깃팅 시스템 구현 계획 (주제 D)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Spec(`docs/specs/2026-05-08-targeting-design.md`)대로 사거리·타깃팅 인프라 구축 — `GridCoord.ChebyshevDistanceTo` 메서드, `ITargetable` 인터페이스, `Targeting` 정적 클래스(`FindInRange`, `SelectNearest`) + 13 EditMode 테스트.

**Architecture:** 3개 코드 산출물 — Core의 `GridCoord`에 `ChebyshevDistanceTo` 메서드 1개 추가, Gameplay에 `ITargetable` 인터페이스(Position 노출)와 `Targeting` 정적 클래스(상태 없음, 호출처가 candidates 제공). 게임플레이 코드 없음 (게임 시스템 등장 시 사용).

**Tech Stack:** Unity 6000.2.7f2, C# .NET Standard 2.1, NUnit (EditMode), Unity MCP.

**Spec 참조:** `docs/specs/2026-05-08-targeting-design.md`

---

## Repository State Assumed at Start

- Topic A/B/C 모두 완료. main HEAD: `a8cdeff docs: add range/targeting system design spec (topic D)`
- `Assets/_Project/Scripts/Core/GridCoord.cs` 존재 (Topic C)
- `Assets/_Project/Scripts/Gameplay/`: TickManager, Board 존재
- `Assets/_Project/Tests/EditMode/Core/GridCoordTests.cs` 존재 (5 tests, Topic C)
- `Assets/_Project/Tests/EditMode/Gameplay/`: TickManagerTests, BoardTests 존재
- 40 EditMode 테스트 모두 PASS
- Unity Editor 실행 중 가정, MCP 연결됨

---

## File Structure

**Code:**
- Modify `Assets/_Project/Scripts/Core/GridCoord.cs` — `ChebyshevDistanceTo` 메서드 1개 추가
- Create `Assets/_Project/Scripts/Gameplay/ITargetable.cs` — 단일 메서드 인터페이스
- Create `Assets/_Project/Scripts/Gameplay/Targeting.cs` — 정적 클래스

**테스트:**
- Modify `Assets/_Project/Tests/EditMode/Core/GridCoordTests.cs` — 5 distance tests 추가
- Create `Assets/_Project/Tests/EditMode/Gameplay/TargetingTests.cs` — 8 tests

**씬:** 변경 없음.

---

## Conventions

- **컴파일 검증**: `mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)` → `mcp__UnityMCP__read_console(types=["error","warning"], count=10)`
- **테스트 실행**: `mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="...")`
- **커밋**: 각 task 끝 1회. 마지막 줄 `Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>`

---

## Tasks

### Task 1: TDD — `GridCoord.ChebyshevDistanceTo` 메서드 추가

**Files:**
- Modify: `Assets/_Project/Tests/EditMode/Core/GridCoordTests.cs` (추가)
- Modify: `Assets/_Project/Scripts/Core/GridCoord.cs` (메서드 추가)

- [ ] **Step 1: 실패하는 테스트 5개를 GridCoordTests.cs에 추가 FIRST**

기존 `Assets/_Project/Tests/EditMode/Core/GridCoordTests.cs` 파일의 마지막 `}` (class 닫는 brace) 직전에 다음 5개 테스트 메서드를 추가:

```csharp
        [Test]
        public void ChebyshevDistanceTo_SameCoord_Zero()
        {
            var a = new GridCoord(2, 3);
            Assert.AreEqual(0, a.ChebyshevDistanceTo(new GridCoord(2, 3)));
        }

        [Test]
        public void ChebyshevDistanceTo_HorizontalLine()
        {
            var a = new GridCoord(0, 0);
            Assert.AreEqual(3, a.ChebyshevDistanceTo(new GridCoord(3, 0)));
        }

        [Test]
        public void ChebyshevDistanceTo_DiagonalDominant()
        {
            // |dx|=3, |dy|=4 → max=4
            var a = new GridCoord(0, 0);
            Assert.AreEqual(4, a.ChebyshevDistanceTo(new GridCoord(3, 4)));
        }

        [Test]
        public void ChebyshevDistanceTo_NegativeCoords()
        {
            // (5,5) → (-1,-2): |dx|=6, |dy|=7 → max=7
            var a = new GridCoord(5, 5);
            Assert.AreEqual(7, a.ChebyshevDistanceTo(new GridCoord(-1, -2)));
        }

        [Test]
        public void ChebyshevDistanceTo_Symmetric()
        {
            var pairs = new (GridCoord a, GridCoord b)[]
            {
                (new GridCoord(0, 0), new GridCoord(3, 4)),
                (new GridCoord(-1, -2), new GridCoord(5, 5)),
                (new GridCoord(2, 7), new GridCoord(7, 2)),
            };
            foreach (var (a, b) in pairs)
            {
                Assert.AreEqual(a.ChebyshevDistanceTo(b), b.ChebyshevDistanceTo(a),
                    $"Symmetry failed for {a} ↔ {b}");
            }
        }
```

기존 테스트는 그대로 유지. class 안에 5개만 추가됨.

- [ ] **Step 2: 테스트 실행 → 실패 확인**

Use Unity MCP. Load schemas first via ToolSearch:
```
ToolSearch query="select:mcp__UnityMCP__refresh_unity,mcp__UnityMCP__run_tests" max_results=2
```

Then:
- `mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)`
- `mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="ChebyshevDistanceTo")`

Expected: 5 tests FAIL — `ChebyshevDistanceTo` 메서드 미존재 (CS1061).

- [ ] **Step 3: GridCoord.cs에 ChebyshevDistanceTo 메서드 추가**

`Assets/_Project/Scripts/Core/GridCoord.cs`의 `ToString()` 메서드 다음, `==` 연산자 정의 직전 위치에 다음 메서드를 추가:

```csharp
        public int ChebyshevDistanceTo(GridCoord other) =>
            Math.Max(Math.Abs(col - other.col), Math.Abs(row - other.row));
```

`Math.Max`/`Math.Abs`는 `using System;`(이미 있음)에서 제공. 다른 멤버는 변경하지 않음.

- [ ] **Step 4: 테스트 실행 → 통과 확인**

```
mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)
mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="ChebyshevDistanceTo")
```

Expected: 5 tests PASS. 기존 GridCoord 5 테스트도 회귀 없음.

- [ ] **Step 5: 커밋**

```bash
cd "E:/Siege Breaker"
git add Assets/_Project/Scripts/Core/GridCoord.cs \
        Assets/_Project/Tests/EditMode/Core/GridCoordTests.cs
git commit -m "$(cat <<'EOF'
feat(core): add GridCoord.ChebyshevDistanceTo (TDD)

Returns max(|dx|, |dy|) — the king-move distance suitable for
square-range queries (sercheing within a (2N+1)×(2N+1) area).
Uses System.Math (not Unity.Mathf) to keep Core lightweight on
UnityEngine. Used by Targeting.FindInRange / SelectNearest in the
next tasks.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 2: `ITargetable` 인터페이스

**Files:**
- Create: `Assets/_Project/Scripts/Gameplay/ITargetable.cs`

- [ ] **Step 1: 인터페이스 작성**

`Assets/_Project/Scripts/Gameplay/ITargetable.cs`:

```csharp
using SiegeBreaker.Core;

namespace SiegeBreaker.Gameplay
{
    /// <summary>
    /// 타깃 가능한 entity의 계약. 위치만 노출 — 팀/HP 등 다른 속성은
    /// 호출처가 candidates 필터링으로 처리.
    /// </summary>
    public interface ITargetable
    {
        GridCoord Position { get; }
    }
}
```

- [ ] **Step 2: 컴파일 확인**

Use Unity MCP. Load schemas first via ToolSearch:
```
ToolSearch query="select:mcp__UnityMCP__refresh_unity,mcp__UnityMCP__read_console" max_results=2
```

Then:
- `mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)`
- `mcp__UnityMCP__read_console(action="get", types=["error","warning"], count=10, format="plain")`

Expected: 0 에러, 0 경고.

- [ ] **Step 3: 커밋**

```bash
cd "E:/Siege Breaker"
git add Assets/_Project/Scripts/Gameplay/ITargetable.cs \
        Assets/_Project/Scripts/Gameplay/ITargetable.cs.meta
git commit -m "$(cat <<'EOF'
feat(gameplay): add ITargetable interface for targeting candidates

Single-property contract: GridCoord Position. Team/HP/etc are
intentionally excluded — caller handles candidate filtering before
passing to Targeting.FindInRange. Used by Targeting in the next task.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 3: TDD — `Targeting` 정적 클래스

**Files:**
- Test: `Assets/_Project/Tests/EditMode/Gameplay/TargetingTests.cs`
- Create: `Assets/_Project/Scripts/Gameplay/Targeting.cs`

- [ ] **Step 1: 실패하는 테스트 작성 FIRST**

`Assets/_Project/Tests/EditMode/Gameplay/TargetingTests.cs`:

```csharp
using System.Collections.Generic;
using NUnit.Framework;
using SiegeBreaker.Core;
using SiegeBreaker.Gameplay;

namespace SiegeBreaker.Gameplay.Tests
{
    public class TargetingTests
    {
        // 테스트 헬퍼: 최소 ITargetable 구현
        private class TestTarget : ITargetable
        {
            public GridCoord Position { get; }
            public TestTarget(int col, int row) { Position = new GridCoord(col, row); }
        }

        [Test]
        public void FindInRange_EmptyCandidates_ReturnsEmpty()
        {
            var origin = new GridCoord(0, 0);
            var result = Targeting.FindInRange(origin, 5, new List<ITargetable>());
            Assert.IsEmpty(result);
        }

        [Test]
        public void FindInRange_AllInRange_ReturnsAll()
        {
            var origin = new GridCoord(0, 0);
            var candidates = new List<ITargetable>
            {
                new TestTarget(1, 1),    // distance 1
                new TestTarget(2, 0),    // distance 2
                new TestTarget(-1, -1),  // distance 1
            };
            var result = Targeting.FindInRange(origin, 2, candidates);
            Assert.AreEqual(3, result.Count);
        }

        [Test]
        public void FindInRange_SomeOutOfRange_ReturnsOnlyInRange()
        {
            var origin = new GridCoord(0, 0);
            var inRange = new TestTarget(1, 0);  // distance 1
            var outOfRange = new TestTarget(3, 0);  // distance 3
            var candidates = new List<ITargetable> { inRange, outOfRange };
            var result = Targeting.FindInRange(origin, 1, candidates);
            Assert.AreEqual(1, result.Count);
            Assert.AreSame(inRange, result[0]);
        }

        [Test]
        public void FindInRange_RangeZero_OnlyAtOrigin()
        {
            var origin = new GridCoord(2, 2);
            var atOrigin = new TestTarget(2, 2);
            var nearby = new TestTarget(3, 2);
            var candidates = new List<ITargetable> { atOrigin, nearby };
            var result = Targeting.FindInRange(origin, 0, candidates);
            Assert.AreEqual(1, result.Count);
            Assert.AreSame(atOrigin, result[0]);
        }

        [Test]
        public void SelectNearest_EmptyCandidates_ReturnsNull()
        {
            var origin = new GridCoord(0, 0);
            var result = Targeting.SelectNearest(origin, new List<ITargetable>());
            Assert.IsNull(result);
        }

        [Test]
        public void SelectNearest_OneCandidate_ReturnsThat()
        {
            var origin = new GridCoord(0, 0);
            var only = new TestTarget(5, 5);
            var result = Targeting.SelectNearest(origin, new List<ITargetable> { only });
            Assert.AreSame(only, result);
        }

        [Test]
        public void SelectNearest_MultipleCandidates_ReturnsClosest()
        {
            var origin = new GridCoord(0, 0);
            var far = new TestTarget(5, 5);     // distance 5
            var near = new TestTarget(1, 1);    // distance 1
            var mid = new TestTarget(3, 0);     // distance 3
            var result = Targeting.SelectNearest(origin, new List<ITargetable> { far, near, mid });
            Assert.AreSame(near, result);
        }

        [Test]
        public void SelectNearest_TiedDistance_ReturnsFirstInIterationOrder()
        {
            var origin = new GridCoord(0, 0);
            var first = new TestTarget(1, 0);   // distance 1
            var second = new TestTarget(0, 1);  // distance 1 (tied)
            var result = Targeting.SelectNearest(origin, new List<ITargetable> { first, second });
            Assert.AreSame(first, result);
        }
    }
}
```

- [ ] **Step 2: 테스트 실행 → 실패 확인**

```
mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)
mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="TargetingTests")
```

Expected: 8 tests FAIL — `Targeting` 미존재 (CS0103).

- [ ] **Step 3: 최소 구현**

Create `Assets/_Project/Scripts/Gameplay/Targeting.cs`:

```csharp
using System.Collections.Generic;
using SiegeBreaker.Core;

namespace SiegeBreaker.Gameplay
{
    public static class Targeting
    {
        /// <summary>origin에서 range 셀 이내(체비셰프)에 있는 모든 candidates 반환. range는 0 이상.</summary>
        public static List<ITargetable> FindInRange(GridCoord origin, int range, IEnumerable<ITargetable> candidates)
        {
            var result = new List<ITargetable>();
            foreach (var t in candidates)
            {
                if (t == null) continue;
                if (origin.ChebyshevDistanceTo(t.Position) <= range)
                    result.Add(t);
            }
            return result;
        }

        /// <summary>candidates 중 origin에서 가장 가까운 것 반환. 동률은 iteration 순서 첫 항목. 빈 리스트면 null.</summary>
        public static ITargetable SelectNearest(GridCoord origin, IEnumerable<ITargetable> candidates)
        {
            ITargetable nearest = null;
            int minDist = int.MaxValue;
            foreach (var t in candidates)
            {
                if (t == null) continue;
                int d = origin.ChebyshevDistanceTo(t.Position);
                if (d < minDist)
                {
                    minDist = d;
                    nearest = t;
                }
            }
            return nearest;
        }
    }
}
```

- [ ] **Step 4: 테스트 실행 → 통과 확인**

```
mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)
mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="TargetingTests")
```

Expected: 8 tests PASS.

- [ ] **Step 5: 전체 EditMode 회귀 확인**

```
mcp__UnityMCP__run_tests(test_mode="editmode")
```

Expected: 모든 EditMode 테스트 PASS — Topic A 18 + B 11 + C 11 + D 13 = 53.

- [ ] **Step 6: 커밋**

```bash
cd "E:/Siege Breaker"
git add Assets/_Project/Scripts/Gameplay/Targeting.cs \
        Assets/_Project/Scripts/Gameplay/Targeting.cs.meta \
        Assets/_Project/Tests/EditMode/Gameplay/TargetingTests.cs \
        Assets/_Project/Tests/EditMode/Gameplay/TargetingTests.cs.meta
git commit -m "$(cat <<'EOF'
feat(gameplay): add Targeting static class with TDD

FindInRange filters ITargetable candidates by Chebyshev distance ≤ range.
SelectNearest picks the closest, breaking ties by iteration order
(deterministic when caller provides deterministic order). Both functions
defensively skip null entries in candidates. Stateless — caller provides
candidates list (no registry, no team filtering — those belong to the
caller).

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

## Done Definition

전체 완료 시 다음 모두 만족:

- [ ] `git log --oneline | head -3` — 3개 task 커밋 추가됨
- [ ] Unity 콘솔 에러/경고 0건
- [ ] EditMode 테스트 53건 PASS (Topic A 18 + B 11 + C 11 + D 13)
- [ ] `Targeting.FindInRange` / `Targeting.SelectNearest` 호출 가능 — M1엔 사용자 0개

## Out of Scope (Reminder)

이 plan에서 의도적으로 제외:
- Spatial Hashing — N<30에 trivial. 명백한 성능 문제 시 도입.
- Farthest, Weakest, Strongest, HighestGrade, MaxCluster, FlyingPriority — 호출처(전투 시스템) 등장 시 패턴 따라 추가
- 4 attack patterns (Single/Splash/Cleave/Pierce) 분기 로직 — 전투 시스템 책임
- Team enum — 호출처가 candidates 필터링으로 처리
- TargetRegistry — entity 시스템이 자기 컬렉션 관리
