# H — 전투 코어 (Combat Core) 설계 문서

**Date**: 2026-05-12
**Status**: 설계 승인됨, 구현 미시작
**Scope**: M1 본편 5-subproject 분해 중 **첫 번째**. 의존 = M1 인프라 A~G 전부.
**다음 sub-project**: I (유닛 이동) — H 완료 후.

---

## 1. 목표 (Goal)

오크 1마리 vs 인간 Footman 1마리, 사거리 안에서 자동 전투. Tick 기반 결정적 시뮬레이션. HP≤0 시 Die 모션 후 소멸. 첫 vertical slice — "공격해서 죽인다"가 동작 증명되면 H 완료.

**비-목표 (Out of scope, 후속 sub-project로)**:
- 유닛 이동 (정지-공격-이동 사이클) → I
- 다수 유닛/적 동시 전투, 웨이브 시스템 → J
- 승패 판정, 재시작 → K
- 실제 스프라이트, HP bar, 데미지 popup → L
- TargetPriority 풀 구현 (H는 Nearest만 지원, 다른 6개는 Nearest 폴백)
- AttackPattern 풀 구현 (Single만, Splash/Cleave/Pierce는 후속)
- Hit 모션 (L에서 도입 검토)
- 시너지/관리인/Modifier 시스템

---

## 2. 결정 사항 (Q1~Q12 사용자 승인)

| 영역 | 결정 |
|---|---|
| 스코프 (Q1) | 로직 + 애니메이션 통합. 시각 피드백(HP bar 등)은 L |
| 진영 (Q2) | 별도 `Faction { Player, Enemy }` enum. RaceType과 분리 |
| 유닛 표현 (Q3) | `Unit` MonoBehaviour 단일 통합 (분리는 추후) |
| 전투 Tick (Q4) | Unit이 ITickable + self-register. CombatSystem 매니저 없음 |
| 적 데이터 (Q5) | Footman 코드 하드코딩 (`EnemyDefs.Footman`). M2에서 SO 도입 |
| 사망 (Q6) | Die 모션 → N틱 후 Destroy. IsAlive=false 즉시 |
| 타깃 (Q7) | 매 틱 재평가. Sticky 안 함 |
| 공격 타이밍 (Q8) | Front-loaded. 사거리 진입 즉시 첫 공격 + N틱 cooldown |
| 데미지 (Q9) | Direct call `victim.TakeDamage(int)`. 공식 `target.hp -= attacker.attack`. Nearest만 |
| Hit 모션 (Q10) | 생략. Attack 스윙으로 피드백 충분 |
| Spawn (Q11) | `UnitSpawner` 정적 팩토리 + `H_TestSpawner` MonoBehaviour |
| 레지스트리 (Q12) | `UnitRegistry` MonoBehaviour 싱글톤 (TickManager 패턴) |

**Tick 변환**: `attackIntervalTicks = round(attackIntervalSec / tickIntervalSec)`. UnitData는 designer-facing 초, 런타임은 ticks. `Unit.Initialize`에서 한 번 변환.

**Attack 모션 라이프**: PlayMotion(Attack) 호출 시 frame 0 리셋, motion frameCount만큼 ticks 재생 후 Unit.Tick에서 명시적으로 PlayMotion(Idle) 복귀. cooldown과 attack motion duration은 독립 (모션이 짧으면 Idle 복귀 후 cooldown 계속, 모션이 길면 다음 공격 시 PlayMotion(Attack)가 처음부터 재시작).

---

## 3. 아키텍처

### 모듈 구조 (asmdef 별)

```
SiegeBreaker.Data
└── Enums.cs                  (수정: Faction { Player, Enemy } 추가)

SiegeBreaker.Gameplay         (신규 4개)
├── Unit.cs                   MonoBehaviour, ITickable + ITargetable
├── UnitRegistry.cs           MonoBehaviour singleton
├── UnitSpawner.cs            static 팩토리
└── EnemyDefs.cs              static, Footman 하드코딩 stats

SiegeBreaker.Systems          (신규 1개)
└── H_TestSpawner.cs          MonoBehaviour, Start에서 spawn 호출
```

### 의존 그래프

```
H_TestSpawner ──→ UnitSpawner ──→ Unit ──→ ITickable, ITargetable
                                  │
                                  ├──→ UnitRegistry (자기 등록, 적 조회)
                                  ├──→ Targeting.SelectNearest (D 산출)
                                  ├──→ UnitAnimator (E 산출, optional)
                                  └──→ Faction enum

UnitSpawner ──→ EnemyDefs (Footman 분기)
UnitSpawner ──→ UnitData (Player 분기, GameData.Manifest 경유)
UnitSpawner ──→ Board.CellToWorld (위치 변환, C 산출)
```

### 씬 변경 (Game.unity)
- 추가: `UnitRegistry` GameObject (빈 GameObject + UnitRegistry 컴포넌트)
- 추가: `H_TestSpawner` GameObject
- 제거: `DemoUnit` GameObject + `DemoUnit.cs` 스크립트 (역할 종료)

### 테스트 어셈블리
- 기존 `SiegeBreaker.Gameplay.Tests.Editor` 어셈블리에 `UnitTests.cs`, `UnitRegistryTests.cs` 추가. 신규 asmdef 불필요.

---

## 4. 컴포넌트 API

### 4.1 `Enums.cs` (수정)
```csharp
public enum Faction { Player, Enemy }
```

### 4.2 `Unit.cs` (신규)
```csharp
public class Unit : MonoBehaviour, ITickable, ITargetable
{
    public Faction Faction { get; private set; }
    public GridCoord Position { get; private set; }
    public bool IsAlive { get; private set; }
    public int CurrentHp { get; private set; }

    private int _maxHp, _attack, _range;
    private int _attackCooldownMaxTicks;
    private int _attackMotionMaxTicks;
    private int _dieMotionMaxTicks;
    private int _cooldownTicks;
    private int _attackMotionTicks;
    private int _dyingTicksRemaining;
    private UnitAnimator _animator;  // null 허용 (테스트)

    public void Initialize(
        Faction faction,
        GridCoord cell,
        int maxHp,
        int attack,
        int range,
        float attackIntervalSec,
        UnitAnimator animator);

    private void OnEnable();   // UnitRegistry.Instance?.Register(this) + TickManager.Instance?.Register(this)
    private void OnDisable();  // 두 곳 모두 ?. Unregister

    public void Tick(int tickNumber);   // 메인 전투 로직
    public void TakeDamage(int amount); // 외부 호출, HP≤0 시 Die 전이
}
```

### 4.3 `UnitRegistry.cs` (신규)
```csharp
public class UnitRegistry : MonoBehaviour
{
    public static UnitRegistry Instance { get; private set; }

    private readonly List<Unit> _units = new();

    public void Register(Unit u);
    public void Unregister(Unit u);
    public IReadOnlyList<Unit> All => _units;
    public IEnumerable<ITargetable> AliveEnemiesOf(Faction self);  // alive && faction != self
}
```

### 4.4 `EnemyDefs.cs` (신규)
```csharp
public static class EnemyDefs
{
    public static class Footman
    {
        public const int Hp = 40;
        public const int Attack = 5;
        public const int Range = 1;
        public const float AttackIntervalSec = 1.2f;
        // moveSpeed는 I에서 의미, H에선 정지
    }
}
```

### 4.5 `UnitSpawner.cs` (신규)
```csharp
public static class UnitSpawner
{
    public static Unit SpawnPlayerUnit(UnitData data, int gradeIndex, GridCoord cell);
    public static Unit SpawnEnemyFootman(GridCoord cell);
    // 내부 공통:
    //   GameObject 생성 → AddComponent: SpriteRenderer, UnitAnimator, Unit
    //   MotionConfig: GameData.Manifest.motionConfig 있으면 그것 사용, null이면 synth
    //     synth 시: Idle 3프레임 loop, Attack 3프레임 oneshot, Die 3프레임 oneshot
    //     (Walk는 H 미사용 — 빈 구간 OK)
    //   UnitSpriteSet synth: 9프레임 (3 모션 * 3프레임)
    //     - 오크: 회색조 pulse (DemoUnit과 같은 패턴, PPU=32, 32x32 px)
    //     - footman: 적색조 pulse
    //   UnitAnimator.Configure(renderer, config, spriteSet) 호출
    //   UnitAnimator.PlayMotion(Idle) 명시 호출 (초기 상태)
    //   transform.position = Board.Instance.CellToWorld(cell)
    //   Unit.Initialize(faction, cell, hp, attack, range, intervalSec, animator)
    //   return unit;
}
```

### 4.6 `H_TestSpawner.cs` (신규)
```csharp
public class H_TestSpawner : MonoBehaviour
{
    private void Start()
    {
        var orcData = GameData.Manifest?.FindUnit("unit_orc_warrior");
        if (orcData != null)
            UnitSpawner.SpawnPlayerUnit(orcData, gradeIndex: 0, new GridCoord(1, 1));
        else
            Debug.LogWarning("[H_TestSpawner] unit_orc_warrior not found in manifest");
        UnitSpawner.SpawnEnemyFootman(new GridCoord(2, 1));
    }
}
```

---

## 5. 전투 시퀀스 (시뮬레이션 예시)

**설정**: Orc Warrior grade 1 hp=100 atk=15 range=1 interval=1.0s. Footman hp=40 atk=5 range=1 interval=1.2s. 위치 Orc=(1,1), Footman=(2,1). 거리=1.

**Tick 변환**: tickInterval=0.05s. Orc cooldownMax=20, Footman cooldownMax=24.

| Tick | Orc | Footman | HP (Orc/Foot) |
|---|---|---|---|
| 0 (Spawn) | cooldown=0, Idle | cooldown=0, Idle | 100 / 40 |
| 1 | 발사, Footman -15, Attack motion, cooldown=20 | 발사, Orc -5, Attack motion, cooldown=24 | 95 / 25 |
| 2 | cooldown 20→19, attackMotion 3→2 | cooldown 24→23, attackMotion 3→2 | 95 / 25 |
| 4 | attackMotion 0 → PlayMotion(Idle) | attackMotion 0 → PlayMotion(Idle) | 95 / 25 |
| 21 | cooldown 0 → 발사, Footman -15 (=10) | cooldown 4→3 | 90 / 10 |
| 25 | cooldown 16 | cooldown 0 → 발사, Orc -5 | 85 / 10 |
| 41 | cooldown 0 → 발사, Footman -15 (=-5) → **Die()** | (이미 dying) | 85 / 0 |
| 42-44 | cooldown 19→16, idle | _dyingTicks 3→0 | 85 / -5 (dead) |
| 44 | 단독 | **Destroy** | 85 / — |
| 45+ | enemies=empty → no fire, Idle 유지 | — | 85 / — |

(주: 시점은 의사 시뮬레이션. 실제 frame 길이는 MotionConfig synth에 따라 조정. attackMotion 0 → Idle 복귀는 fire 후 정확히 frameCount tick 뒤.)

### Tick 로직 의사코드 (Unit.Tick)
```csharp
public void Tick(int tickNumber)
{
    if (!IsAlive)
    {
        if (_dyingTicksRemaining > 0)
        {
            _dyingTicksRemaining--;
            if (_dyingTicksRemaining == 0) Destroy(gameObject);
        }
        return;
    }

    if (_cooldownTicks > 0) _cooldownTicks--;

    if (_attackMotionTicks > 0)
    {
        _attackMotionTicks--;
        if (_attackMotionTicks == 0) _animator?.PlayMotion(MotionType.Idle);
    }

    if (_cooldownTicks > 0) return;

    var enemies = UnitRegistry.Instance.AliveEnemiesOf(Faction);
    var target = Targeting.SelectNearest(Position, enemies);
    if (target == null) return;
    if (Position.ChebyshevDistanceTo(target.Position) > _range) return;

    ((Unit)target).TakeDamage(_attack);
    _animator?.PlayMotion(MotionType.Attack);
    _cooldownTicks = _attackCooldownMaxTicks;
    _attackMotionTicks = _attackMotionMaxTicks;
}
```

### Die 처리 (TakeDamage 내부)
```csharp
public void TakeDamage(int amount)
{
    if (!IsAlive) return;
    CurrentHp -= amount;
    if (CurrentHp <= 0) Die();
}

private void Die()
{
    IsAlive = false;
    _animator?.PlayMotion(MotionType.Die);
    _dyingTicksRemaining = Mathf.Max(1, _dieMotionMaxTicks);
    // TickManager.Unregister는 Destroy 시점에 OnDisable에서 자동
}
```

---

## 6. 엣지 케이스 (Edge Cases)

| ID | 시나리오 | 동작 |
|---|---|---|
| E1 | Spawn 순서 | Spawn 호출 순서 = UnitRegistry/TickManager 등록 순서 = Tick 순회 순서. 결정성 보장 |
| E2 | 같은 tick 동시 사망 | 양쪽 TakeDamage 모두 적용, 양쪽 Die. 이미 Tick 호출 완료한 유닛은 영향 없음 |
| E3 | Tick 도중 타깃 사망 | 다음 attacker의 Tick에서 AliveEnemiesOf 필터로 제외. 헛공격 방지 |
| E4 | 자기 자신 Unregister 도중 | TickManager.Step의 `i < _tickables.Count` 가드 (이미 구현). 안전 |
| E5 | Targeting 동률 | SelectNearest는 iteration 첫 항목 반환 = 등록 순서 첫 = 결정적 |
| E6 | Animator null (테스트) | 모든 `_animator?.PlayMotion(...)` 가드. NRE 없음 |
| E7 | UnitRegistry.Instance null | Unit이 OnEnable 시 Register 시도 → null이면 silent skip (Debug.LogWarning 1회) |
| E8 | TargetPriority가 Nearest 아님 (Archer=Farthest, Wizard=MaxCluster) | H에선 무조건 Nearest. UnitData.targetPriority 값은 H에서 사용 안 함 |
| E9 | AttackPattern이 Single 아님 (Wizard=Splash) | H에선 단일 타깃에만 데미지. 추가 타깃 무시 |
| E10 | UnitData.spriteSet이 null (M1 placeholder) | UnitSpawner 내부 synth (회색 pulse). UnitData 자산엔 null 그대로 유지 |

---

## 7. 테스트 전략

### EditMode 신규 ~15 테스트

**`UnitRegistryTests` (4)**
1. `Register_AddsUnitToList`
2. `Unregister_RemovesUnit`
3. `Register_DuplicateIgnored`
4. `AliveEnemiesOf_FiltersByFactionAndAlive`

**`UnitTests` (11)**
1. `Initialize_SetsStatsAndPosition`
2. `Tick_CooldownZero_FiresAttack`
3. `Tick_CooldownPositive_DecrementsNoFire`
4. `Tick_AttackInterval_HonorsTickSpacing` — 정확히 20-tick 간격으로 3회 발사
5. `TakeDamage_DecrementsCurrentHp`
6. `TakeDamage_HpZeroOrBelow_TransitionsDying` — IsAlive=false, _dyingTicksRemaining > 0
7. `Tick_Dying_CountdownAndDestroy`
8. `Tick_NoEnemiesRegistered_NoFire`
9. `Tick_EnemyOutOfRange_NoFire`
10. `TwoUnits_ExchangeDamage_KillFootmanIn3Hits` — Orc vs Footman 통합 시나리오
11. `Tick_TargetDiesMidTick_AttackerSkipsDeadTarget`

**테스트 인프라**:
- TickManager 없이 직접 `unit.Tick(N)` 호출 (결정성, MonoBehaviour Update 회피).
- SetUp: GameObject + UnitRegistry AddComponent → Instance 설정.
- 각 Unit은 GameObject + AddComponent. Initialize는 animator 인자 null (테스트 편의). Unit 내부 `_animator?.` 가드로 안전.
- TearDown: 모든 GameObject DestroyImmediate.

### PlayMode / 시각 검증 (사용자 확인)
1. Bootstrap → Game 자동 전이
2. Game 씬: 회색 사각형 (Orc, 1,1), 적색 사각형 (Footman, 2,1)
3. 초당 ~1회 양쪽 Attack motion (색 깜빡 또는 프레임 변화)
4. ~3초 후 Footman의 Die motion → 사라짐
5. Orc 단독 Idle 펄스 계속
6. HUD "Tick: N" 계속 증가
7. 콘솔 0 errors

### 자동 테스트 안 함 (의도적)
- UnitSpawner의 GameObject 생성: scene 의존, PlayMode 영역. 시각 검증으로 대체.
- H_TestSpawner orchestration: 동일 이유.
- UnitAnimator 통합: E에서 별도 테스트 (12개) 있음. H에서 재테스트 안 함.
- Sprite synth 결과: 시각 검증만.

### 회귀 가드
- 기존 71 EditMode 테스트 PASS 유지.
- H 완료 후 신규 baseline = **86 EditMode 테스트** (71 + 15).

---

## 8. 데이터 검증

- Orc Warrior grade 1: hp=100, atk=15, range=1, interval=1.0s → 사거리 1 셀 안 적을 1초마다 15 데미지.
- Footman 하드코딩: hp=40, atk=5, range=1, interval=1.2s → Orc를 1.2초마다 5 데미지.
- 예상 결과: Footman은 Orc 3타 (≈3.0초)에 사망, 그 사이 Orc는 ~2-3 피격 (10~15 HP 손실).

UnitData CSV 변경 없음. EnemyDefs 외 신규 데이터 자산 없음.

---

## 9. M1 본편 흐름에서의 H 위치

```
[A~G 인프라] → [H 전투 코어] → I 이동 → J 스폰 → K 승패 → L 시각 폴리시
                ↑ 여기
```

H 완료 시:
- 2 유닛 정지 자동 전투 동작
- 양쪽 사망 검증 가능 (Orc도 Footman 추가 spawn 시 죽일 수 있음)
- 다음 단계 I에서 Footman이 라인을 따라 진격하는 이동 메커닉 추가

H의 결과물이 I/J/K/L 의 검증 기준점이 됨.

---

## 10. 결정 로그 (요약)

| Q | 결정 | 이유 |
|---|---|---|
| Q1 | B (로직+애니메이션) | 시각 검증 가능, 시너지 효과 큼 |
| Q2 | A (Faction enum) | RaceType은 시너지/콘텐츠용, 게임 규칙 분리 |
| Q3 | A (Unit 단일 통합) | M1 1인 프로토타입 yagni, 분리 추후 |
| Q4 | A (Unit ITickable) | 단순, 결정성은 spawn 순서로 보장 |
| Q5 | A (Footman 하드코딩) | CLAUDE.md M1 결정 따름 |
| Q6 | B (Die 모션 후 N틱) | 시각 검증 강화, 결정성 보장 |
| Q7 | B (매 틱 재평가) | TargetPriority 의미 정확, M1 규모 비용 무시 |
| Q8 | A (front-loaded) | 반응성, 게임 표준 |
| Q9 | A (direct call + Nearest만) | yagni, 우선순위 완성은 별도 sub-project |
| Q10 | B (Hit 모션 생략) | 단순, L에서 도입 검토 |
| Q11 | B (UnitSpawner 팩토리) | J spawn 시스템의 mini-prototype |
| Q12 | A (UnitRegistry 싱글톤) | 인프라 일관성 (TickManager 패턴) |
