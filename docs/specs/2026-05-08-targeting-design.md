# 사거리·타깃팅 시스템 설계 (주제 D)

**작성일**: 2026-05-08
**대상 마일스톤**: M1 (3×3 보드, 1종족 × 3직업 × 3등급, 사거리 단순화)
**선행 의존**: 주제 C (그리드/보드 — `GridCoord` 사용)

---

## 결정 이력

### Q1. 스코프
- **옵션**: (1) 수학·쿼리만 / (2) + Nearest 1개 / (3) + M1 샘플 3종 (Nearest/Farthest/MaxCluster) + Single/Splash 패턴 / (4) 풀 7 우선순위 + 4 패턴
- **선택**: **(2) 수학·쿼리 + Nearest 1개**
- **근거**: M1엔 D를 호출할 게임플레이 코드 0개 (유닛 배치·전투 루프·적 스폰 모두 없음). 우선순위 함수 패턴만 잡아두면 다른 6개는 30~50줄씩 추가하면 끝 — 실제 사용 코드 등장 후 도입이 단단. 공격 패턴 분기는 전투 시스템 책임. Spatial Hashing은 N<30에 trivial — 명백한 성능 문제 후 도입.

### Q2. ITargetable 인터페이스 형태
- **옵션**: (a) 최소(Position만) / (b) + 팀 enum / (c) + HP·Grade·IsFlying 등
- **선택**: **(a) 최소** — `GridCoord Position`만
- **근거**: Nearest만 구현하므로 Position 외 필드 즉시 미사용. 팀 필터링은 호출처가 candidates 사전 필터로 분리 — 책임 단일화. HP/Grade는 해당 우선순위 도입 시 ITargetable에 1개씩 추가.

---

## 디자인

### Section 1: 아키텍처 개요 (✅ 합의됨)

3개 컴포넌트, 두 어셈블리:

```
SiegeBreaker.Core
└── GridCoord.cs         (Topic C에서 추가됨, 메서드 1개 추가)
    + ChebyshevDistanceTo(GridCoord)

SiegeBreaker.Gameplay
├── ITargetable.cs       - 단일 메서드 인터페이스 (GridCoord Position 노출)
└── Targeting.cs         - 정적 클래스. FindInRange, SelectNearest
```

**API 설계**:
```csharp
public readonly struct GridCoord {
    // 기존 + 신규:
    public int ChebyshevDistanceTo(GridCoord other);
}

public interface ITargetable {
    GridCoord Position { get; }
}

public static class Targeting {
    public static List<ITargetable> FindInRange(GridCoord origin, int range, IEnumerable<ITargetable> candidates);
    public static ITargetable SelectNearest(GridCoord origin, IEnumerable<ITargetable> candidates);
}
```

**핵심 결정**:
- `ChebyshevDistanceTo`는 GridCoord 인스턴스 메서드 (`pos.ChebyshevDistanceTo(target)` 자연스러움)
- Targeting은 정적 함수 모음 — 상태·등록 없음. 호출처가 candidates 제공
- 팀 필터링은 호출처 책임 — Targeting은 geometry만
- `SelectNearest` 동률 정책 = 첫 발견 (iteration 순서 결정적이면 결과 결정적)
- 빈 리스트 → null 반환 (예외 안 던짐)

**의도적 비포함**: Spatial Hashing, 6개 추가 priority, 4 attack patterns, Team enum, TargetRegistry.

### Section 2: 구현 상세 (✅ 합의됨)

#### `GridCoord.cs` 수정

기존 struct에 단일 메서드 추가 (다른 멤버 변경 없음):
```csharp
public int ChebyshevDistanceTo(GridCoord other) =>
    Math.Max(Math.Abs(col - other.col), Math.Abs(row - other.row));
```

`Math.Max` + `Math.Abs` — `using System;` 이미 import됨. 결정적 정수 연산.

#### `ITargetable.cs` (신규, Gameplay)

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

#### `Targeting.cs` (신규, Gameplay)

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

**핵심 설계 포인트**:
- `t == null` 방어 체크 — 호출처가 실수로 null 섞인 리스트 전달해도 크래시 없음
- `SelectNearest` 동률 정책 = 첫 발견 (`<` 비교, `<=` 아님)
- return `List<ITargetable>` (vs IEnumerable) — caller가 다시 iterate/Count/index 가능
- `Math.Max`/`Math.Abs` 사용 (Mathf 아님) — Core가 UnityEngine 의존 줄임

#### 테스트

**`Core/GridCoordTests.cs` 추가** — 5 distance tests:

| Test | 검증 |
|---|---|
| ChebyshevDistanceTo_SameCoord_Zero | `(2,3).ChebyshevDistanceTo((2,3))` == 0 |
| ChebyshevDistanceTo_HorizontalLine | `(0,0)→(3,0)` == 3 |
| ChebyshevDistanceTo_DiagonalDominant | `(0,0)→(3,4)` == 4 (max of 3, 4) |
| ChebyshevDistanceTo_NegativeCoords | `(5,5)→(-1,-2)` == 7 (max of 6, 7) |
| ChebyshevDistanceTo_Symmetric | `a.dist(b) == b.dist(a)` 여러 페어 |

**`Gameplay/TargetingTests.cs` 신규** — 8 tests:

테스트 헬퍼 (파일 내부 private):
```csharp
private class TestTarget : ITargetable
{
    public GridCoord Position { get; }
    public TestTarget(int col, int row) { Position = new GridCoord(col, row); }
}
```

| Test | 검증 |
|---|---|
| FindInRange_EmptyCandidates_ReturnsEmpty | 빈 입력 → 빈 출력 |
| FindInRange_AllInRange_ReturnsAll | origin (0,0), range 2; (1,1), (2,0), (-1,-1) → 3개 모두 |
| FindInRange_SomeOutOfRange_ReturnsOnlyInRange | range 1; (1,0) in, (3,0) out → (1,0)만 |
| FindInRange_RangeZero_OnlyAtOrigin | range 0; origin에 있는 것만 |
| SelectNearest_EmptyCandidates_ReturnsNull | 빈 입력 → null |
| SelectNearest_OneCandidate_ReturnsThat | 1개 → 그것 |
| SelectNearest_MultipleCandidates_ReturnsClosest | origin (0,0); (5,5), (1,1), (3,0) → (1,1) (거리 1) |
| SelectNearest_TiedDistance_ReturnsFirstInIterationOrder | origin (0,0); (1,0), (0,1) (둘 다 거리 1) → (1,0) (첫 인자) |

#### 미커버 (의도적)

| 동작 | 미커버 이유 |
|---|---|
| `null` candidates 입력 (전체 IEnumerable이 null) | foreach가 NRE — 호출처 버그 (CLAUDE.md "trust internal") |
| 음수 range | 모든 거리 ≥ 0, 음수 range면 빈 리스트 자연 반환 |
| 거대 N 성능 | M1 N<30, irrelevant |

### Section 3: 라이프사이클 & 통합 검증 (✅ 합의됨)

#### 라이프사이클: 거의 없음

- 씬 와이어링 없음 (Game.unity 변경 0)
- GameObject 추가 없음 (Targeting 정적, 인스턴스 없음)
- 정적 Instance 패턴 없음 (`Targeting.X(...)` 직접)
- 상태 없음 (입력 → 출력 매핑)

#### 통합 패턴 (미래 사용 예시)

```csharp
public class UnitAI : MonoBehaviour, ITickable
{
    public GridCoord Position { get; private set; }
    public int Range { get; private set; }

    public void Tick(int tickNumber)
    {
        // 호출처가 candidates 준비 (적만 필터링)
        IEnumerable<ITargetable> enemies = EnemyRegistry.Instance.AllEnemies;

        var inRange = Targeting.FindInRange(Position, Range, enemies);
        var target = Targeting.SelectNearest(Position, inRange);

        if (target != null) { /* 공격 */ }
    }
}
```

D는 "어디 있는지" + "어떻게 가까운지"만 답함. 누구를 후보로 넣을지(team 필터), 무엇을 할지(데미지)는 호출처 책임.

#### 엣지 케이스 정책

| 상황 | 동작 |
|---|---|
| candidates에 null 항목 섞임 | 무시 (방어 체크) |
| candidates 자체가 null (IEnumerable null) | foreach NRE — 호출처 버그 |
| 음수 range | 모든 거리 ≥ 0, 빈 리스트 반환 |
| `SelectNearest` 호출 시 range 체크 안 함 | 가장 가까운 것 반환 (사거리 안인지 호출처 별도 확인). 패턴: `SelectNearest(origin, FindInRange(...))` 두 번 거름 |

#### 검증 (M1 수준)

**자동**: EditMode 테스트 13개 (5 distance + 8 targeting) PASS
**수동**: 없음 (시각적 산출물 없음, 게임 인터랙션 없음)

---

## 구현 산출물 요약

코드 (3 파일):
- `Assets/_Project/Scripts/Core/GridCoord.cs` — 메서드 1개 추가 (`ChebyshevDistanceTo`)
- `Assets/_Project/Scripts/Gameplay/ITargetable.cs` — 신규 인터페이스
- `Assets/_Project/Scripts/Gameplay/Targeting.cs` — 신규 정적 클래스

테스트 (2 파일):
- `Assets/_Project/Tests/EditMode/Core/GridCoordTests.cs` — 5 distance tests 추가
- `Assets/_Project/Tests/EditMode/Gameplay/TargetingTests.cs` — 신규 (8 tests)

씬: 변경 없음.

총 13개 신규 EditMode 테스트, 1개 코드 수정 + 2개 신규.

## PROJECT_CONTEXT.md 커버리지

스펙 6.2/6.3/6.4 대비 약 15%:
- ✅ 체비셰프 거리
- ✅ 사거리 N 기반 쿼리
- ✅ Nearest 우선순위 (1/7)
- ❌ Spatial Hashing (성능 문제 시)
- ❌ Farthest/Weakest/Strongest/HighestGrade/MaxCluster/FlyingPriority (호출처 등장 시 추가)
- ❌ Single/Splash/Cleave/Pierce 패턴 분기 (전투 시스템에서 처리)

나머지는 후속 작업/마일스톤에서 추가.
