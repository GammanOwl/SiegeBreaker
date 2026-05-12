# H — 전투 코어 구현 계획 (M1 본편 sub-project 1/5)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Spec(`docs/specs/2026-05-12-h-combat-core-design.md`)대로 Unit/UnitRegistry/UnitSpawner 구축 — Tick 기반 결정적 전투 루프, Orc Warrior 1마리 vs Footman 1마리 자동 전투 동작 + Die 모션 후 소멸 + 86 EditMode 테스트 PASS.

**Architecture:** `SiegeBreaker.Gameplay` 어셈블리에 4개 신규 (Unit, UnitRegistry, UnitSpawner, EnemyDefs), `SiegeBreaker.Data`에 Faction enum 1줄 추가, `SiegeBreaker.Systems`에 H_TestSpawner 1개. Unit은 ITickable+ITargetable 구현. UnitRegistry는 TickManager/Board와 같은 MonoBehaviour singleton 패턴. 신규 EditMode 15 테스트 (Gameplay 어셈블리 기존 13개 → 28개로 증가).

**Tech Stack:** Unity 6000.2.7f2, C# .NET Standard 2.1, NUnit (EditMode), Unity MCP, 기존 TickManager/Board/Targeting/UnitAnimator 재사용.

**Spec 참조:** `docs/specs/2026-05-12-h-combat-core-design.md`

---

## Repository State Assumed at Start

- M1 인프라 A~G 모두 완료. main HEAD `2f91c47 docs: add H combat core design spec (M1 본편 sub-project 1/5)`
- 71 EditMode 테스트 PASS (A 18 + B 11 + C 11 + D 13 + E 12 + G 6)
- Game.unity에 기존: TickManager, Board, DemoUnit, ScreenManager, Canvas/HUD/TickText, EventSystem, Main Camera
- Bootstrap → Game 자동 전이 동작 (F)
- `Assets/_Project/Data/Units/Unit_OrcWarrior.asset` 존재 (grade 1: hp=100, atk=15, range=1, interval=1.0s)
- DataManifest는 `FindUnit(string id)` 메서드 제공 (Dictionary 아닌 배열 검색)
- Pre-existing 누적 untracked folder .meta (Editor.meta, Tests.meta 등) — 이 plan에서 staging 안 함
- Unity Editor 실행 중 가정, MCP 연결됨

---

## File Structure

**신규 파일 (Gameplay 4개):**
- `Assets/_Project/Scripts/Gameplay/Unit.cs` — MonoBehaviour, ITickable+ITargetable, 전투 상태 머신
- `Assets/_Project/Scripts/Gameplay/UnitRegistry.cs` — MonoBehaviour singleton, 활성 유닛 목록
- `Assets/_Project/Scripts/Gameplay/UnitSpawner.cs` — static 팩토리, GameObject 합성
- `Assets/_Project/Scripts/Gameplay/EnemyDefs.cs` — static, Footman 하드코딩 stats

**수정:**
- `Assets/_Project/Scripts/Data/Enums.cs` — `Faction { Player, Enemy }` enum 추가

**신규 (Systems):**
- `Assets/_Project/Scripts/Systems/H_TestSpawner.cs` — Start에서 spawn 호출

**제거:**
- `Assets/_Project/Scripts/Systems/DemoUnit.cs` 및 .meta — 역할 종료
- Game.unity의 DemoUnit GameObject

**테스트 (기존 Gameplay 어셈블리에 추가):**
- `Assets/_Project/Tests/EditMode/Gameplay/UnitRegistryTests.cs` — 4 tests
- `Assets/_Project/Tests/EditMode/Gameplay/UnitTests.cs` — 11 tests

**씬:**
- `Assets/_Project/Scenes/Game.unity` — UnitRegistry + H_TestSpawner 추가, DemoUnit 제거

---

## Conventions

- **컴파일 검증**: `mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)` → `mcp__UnityMCP__read_console(types=["error","warning"], count=10, format="plain")`
- **테스트 실행**: `mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="...")` (전체 회귀 시 filter 생략)
- **MCP 스키마 로드**: `ToolSearch query="select:mcp__UnityMCP__refresh_unity,..."` 먼저
- **커밋**: 각 task 끝 1회. 마지막 줄 `Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>`
- **TDD**: 코드 작성 task는 테스트 먼저 → 실패 확인 → 구현 → 통과 → 커밋

---

## Tasks

### Task 1: Faction enum + EnemyDefs

기반 데이터. 자동 테스트 없음 (enum + 상수).

**Files:**
- Modify: `Assets/_Project/Scripts/Data/Enums.cs`
- Create: `Assets/_Project/Scripts/Gameplay/EnemyDefs.cs`

- [ ] **Step 1: Enums.cs에 Faction enum 추가**

`Assets/_Project/Scripts/Data/Enums.cs` 끝(`MotionType` enum 뒤)에 추가:

```csharp
    public enum Faction
    {
        Player,
        Enemy
    }
```

전체 파일은 다음 5개 enum + Faction 1개 (총 6개)로 구성:
RaceType, JobType, TargetPriority, AttackPattern, LaneSelection, MotionType, **Faction (신규)**

- [ ] **Step 2: EnemyDefs.cs 작성**

Create `Assets/_Project/Scripts/Gameplay/EnemyDefs.cs`:

```csharp
namespace SiegeBreaker.Gameplay
{
    /// <summary>
    /// M1 적 진영 하드코딩 stats. M2에서 EnemyData ScriptableObject로 이관 예정.
    /// </summary>
    public static class EnemyDefs
    {
        public static class Footman
        {
            public const int Hp = 40;
            public const int Attack = 5;
            public const int Range = 1;
            public const float AttackIntervalSec = 1.2f;
            // moveSpeed는 I(이동)에서 의미, H에선 정지
        }
    }
}
```

- [ ] **Step 3: 컴파일 + 회귀 확인**

```
mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)
mcp__UnityMCP__read_console(action="get", types=["error","warning"], count=10, format="plain")
mcp__UnityMCP__run_tests(test_mode="editmode")
```

Expected: 0 errors. 71 EditMode 테스트 PASS (회귀 없음).

- [ ] **Step 4: 커밋**

```bash
cd "E:/Siege Breaker"
git add Assets/_Project/Scripts/Data/Enums.cs \
        Assets/_Project/Scripts/Gameplay/EnemyDefs.cs \
        Assets/_Project/Scripts/Gameplay/EnemyDefs.cs.meta
git commit -m "$(cat <<'EOF'
feat(data): add Faction enum and EnemyDefs.Footman stats

Faction { Player, Enemy } separates game-rule allegiance from RaceType
(which stays content/synergy-focused — 7 demon races only). EnemyDefs
hardcodes the single M1 enemy type (Footman: hp=40, atk=5, range=1,
interval=1.2s) per the spec decision to defer EnemyData SO to M2.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 2: UnitRegistry (TDD)

활성 유닛 목록 관리. TickManager 패턴.

**Files:**
- Test: `Assets/_Project/Tests/EditMode/Gameplay/UnitRegistryTests.cs`
- Create: `Assets/_Project/Scripts/Gameplay/UnitRegistry.cs`

- [ ] **Step 1: 실패하는 테스트 작성**

Create `Assets/_Project/Tests/EditMode/Gameplay/UnitRegistryTests.cs`:

```csharp
using System.Collections.Generic;
using NUnit.Framework;
using SiegeBreaker.Data;
using SiegeBreaker.Gameplay;
using UnityEngine;

namespace SiegeBreaker.Gameplay.Tests
{
    public class UnitRegistryTests
    {
        private GameObject _registryGo;
        private UnitRegistry _registry;
        private List<GameObject> _unitGos;

        [SetUp]
        public void SetUp()
        {
            _registryGo = new GameObject("TestUnitRegistry");
            _registry = _registryGo.AddComponent<UnitRegistry>();
            _unitGos = new List<GameObject>();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _unitGos)
                if (go != null) Object.DestroyImmediate(go);
            Object.DestroyImmediate(_registryGo);
        }

        private Unit NewUnit(Faction faction, int col = 0, int row = 0, int hp = 10)
        {
            var go = new GameObject("TestUnit");
            _unitGos.Add(go);
            var unit = go.AddComponent<Unit>();
            unit.Initialize(faction, new SiegeBreaker.Core.GridCoord(col, row),
                            maxHp: hp, attack: 1, range: 1,
                            attackIntervalSec: 1.0f, animator: null);
            return unit;
        }

        [Test]
        public void Register_AddsUnitToList()
        {
            var u = NewUnit(Faction.Player);
            _registry.Register(u);
            Assert.AreEqual(1, _registry.All.Count);
            Assert.AreSame(u, _registry.All[0]);
        }

        [Test]
        public void Unregister_RemovesUnit()
        {
            var u = NewUnit(Faction.Player);
            _registry.Register(u);
            _registry.Unregister(u);
            Assert.AreEqual(0, _registry.All.Count);
        }

        [Test]
        public void Register_DuplicateIgnored()
        {
            var u = NewUnit(Faction.Player);
            _registry.Register(u);
            _registry.Register(u);
            Assert.AreEqual(1, _registry.All.Count);
        }

        [Test]
        public void AliveEnemiesOf_FiltersByFactionAndAlive()
        {
            var p1 = NewUnit(Faction.Player);
            var p2 = NewUnit(Faction.Player);
            var e1 = NewUnit(Faction.Enemy);
            var e2 = NewUnit(Faction.Enemy);
            _registry.Register(p1);
            _registry.Register(p2);
            _registry.Register(e1);
            _registry.Register(e2);

            e2.TakeDamage(999);  // e2 사망 → IsAlive=false

            var enemiesOfPlayer = new List<ITargetable>(_registry.AliveEnemiesOf(Faction.Player));
            Assert.AreEqual(1, enemiesOfPlayer.Count);
            Assert.AreSame(e1, enemiesOfPlayer[0]);
        }
    }
}
```

- [ ] **Step 2: 테스트 실행 → 실패 확인**

```
mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)
mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="UnitRegistryTests")
```

Expected: 모든 테스트 FAIL — `UnitRegistry`, `Unit` 미존재 (CS0246).

- [ ] **Step 3: UnitRegistry 최소 구현**

Create `Assets/_Project/Scripts/Gameplay/UnitRegistry.cs`:

```csharp
using System.Collections.Generic;
using SiegeBreaker.Data;
using UnityEngine;

namespace SiegeBreaker.Gameplay
{
    /// <summary>
    /// 활성 Unit 목록 관리. TickManager 패턴 (정적 Instance + Awake 등록 + OnDestroy 정리).
    /// 결정성: 등록 순서가 곧 순회 순서.
    /// </summary>
    public class UnitRegistry : MonoBehaviour
    {
        public static UnitRegistry Instance { get; private set; }

        private readonly List<Unit> _units = new();

        public IReadOnlyList<Unit> All => _units;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError($"[UnitRegistry] 중복 인스턴스 감지. 새 인스턴스 폐기: {name}");
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Register(Unit u)
        {
            if (u == null) return;
            if (!_units.Contains(u)) _units.Add(u);
        }

        public void Unregister(Unit u)
        {
            if (u == null) return;
            _units.Remove(u);
        }

        /// <summary>self 진영과 다르고 alive인 ITargetable만 반환. lazy enumeration.</summary>
        public IEnumerable<ITargetable> AliveEnemiesOf(Faction self)
        {
            for (int i = 0; i < _units.Count; i++)
            {
                var u = _units[i];
                if (u == null) continue;
                if (u.Faction == self) continue;
                if (!u.IsAlive) continue;
                yield return u;
            }
        }
    }
}
```

- [ ] **Step 4: Unit 스켈레톤 작성 (UnitRegistry 테스트 빌드용 최소 구현)**

Create `Assets/_Project/Scripts/Gameplay/Unit.cs` (Task 3에서 채움, 지금은 컴파일 + UnitRegistry 테스트 통과만):

```csharp
using SiegeBreaker.Core;
using SiegeBreaker.Data;
using UnityEngine;

namespace SiegeBreaker.Gameplay
{
    /// <summary>
    /// M1 유닛 런타임 표현. ITickable + ITargetable. 스켈레톤 — Task 3/4/5에서 전투 로직 채움.
    /// </summary>
    public class Unit : MonoBehaviour, ITickable, ITargetable
    {
        public Faction Faction { get; private set; }
        public GridCoord Position { get; private set; }
        public bool IsAlive { get; private set; }
        public int CurrentHp { get; private set; }

        public void Initialize(
            Faction faction, GridCoord cell,
            int maxHp, int attack, int range,
            float attackIntervalSec, UnitAnimator animator)
        {
            Faction = faction;
            Position = cell;
            CurrentHp = maxHp;
            IsAlive = true;
        }

        public void TakeDamage(int amount)
        {
            if (!IsAlive) return;
            CurrentHp -= amount;
            if (CurrentHp <= 0) IsAlive = false;
        }

        public void Tick(int tickNumber)
        {
            // Task 3/4/5에서 채움
        }
    }
}
```

- [ ] **Step 5: 테스트 실행 → 통과 확인**

```
mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)
mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="UnitRegistryTests")
```

Expected: 4 tests PASS.

- [ ] **Step 6: 전체 회귀 확인**

```
mcp__UnityMCP__run_tests(test_mode="editmode")
```

Expected: 75 PASS (71 + 4).

- [ ] **Step 7: 커밋**

```bash
cd "E:/Siege Breaker"
git add Assets/_Project/Scripts/Gameplay/UnitRegistry.cs \
        Assets/_Project/Scripts/Gameplay/UnitRegistry.cs.meta \
        Assets/_Project/Scripts/Gameplay/Unit.cs \
        Assets/_Project/Scripts/Gameplay/Unit.cs.meta \
        Assets/_Project/Tests/EditMode/Gameplay/UnitRegistryTests.cs \
        Assets/_Project/Tests/EditMode/Gameplay/UnitRegistryTests.cs.meta
git commit -m "$(cat <<'EOF'
feat(gameplay): add UnitRegistry singleton and Unit skeleton (TDD)

UnitRegistry tracks active Unit instances with deterministic
iteration order (Register order = enumeration order). AliveEnemiesOf
filters by opposite faction + IsAlive. Unit is a skeleton with only
Initialize, TakeDamage transition, ITickable/ITargetable scaffolding —
combat behavior fleshed out in Tasks 3-5. 4 tests cover Register,
Unregister, duplicate-rejection, and the faction/alive filter.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 3: Unit 상태 머신 (TDD)

cooldown 카운트다운, Die 전이, dying countdown → Destroy. 발사 로직은 Task 4.

**Files:**
- Modify: `Assets/_Project/Scripts/Gameplay/Unit.cs`
- Test: `Assets/_Project/Tests/EditMode/Gameplay/UnitTests.cs` (신규)

- [ ] **Step 1: 실패하는 테스트 작성**

Create `Assets/_Project/Tests/EditMode/Gameplay/UnitTests.cs`:

```csharp
using NUnit.Framework;
using SiegeBreaker.Core;
using SiegeBreaker.Data;
using SiegeBreaker.Gameplay;
using UnityEngine;

namespace SiegeBreaker.Gameplay.Tests
{
    public class UnitTests
    {
        private GameObject _registryGo;
        private UnitRegistry _registry;

        [SetUp]
        public void SetUp()
        {
            _registryGo = new GameObject("TestUnitRegistry");
            _registry = _registryGo.AddComponent<UnitRegistry>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_registryGo);
        }

        private Unit NewUnit(Faction faction, int col, int row,
                             int hp = 100, int attack = 15, int range = 1,
                             float intervalSec = 1.0f)
        {
            var go = new GameObject($"Unit_{faction}_{col}_{row}");
            var unit = go.AddComponent<Unit>();
            unit.Initialize(faction, new GridCoord(col, row),
                            hp, attack, range, intervalSec, animator: null);
            _registry.Register(unit);
            return unit;
        }

        [Test]
        public void Initialize_SetsStatsAndPosition()
        {
            var u = NewUnit(Faction.Player, 1, 2, hp: 50);
            Assert.AreEqual(Faction.Player, u.Faction);
            Assert.AreEqual(new GridCoord(1, 2), u.Position);
            Assert.AreEqual(50, u.CurrentHp);
            Assert.IsTrue(u.IsAlive);
        }

        [Test]
        public void TakeDamage_DecrementsCurrentHp()
        {
            var u = NewUnit(Faction.Player, 0, 0, hp: 50);
            u.TakeDamage(20);
            Assert.AreEqual(30, u.CurrentHp);
            Assert.IsTrue(u.IsAlive);
        }

        [Test]
        public void TakeDamage_HpZeroOrBelow_TransitionsDying()
        {
            var u = NewUnit(Faction.Player, 0, 0, hp: 10);
            u.TakeDamage(15);
            Assert.LessOrEqual(u.CurrentHp, 0);
            Assert.IsFalse(u.IsAlive);
        }

        [Test]
        public void TakeDamage_AlreadyDead_Ignored()
        {
            var u = NewUnit(Faction.Player, 0, 0, hp: 10);
            u.TakeDamage(15);  // 사망
            int hpAfterDeath = u.CurrentHp;
            u.TakeDamage(5);   // 사후 피격
            Assert.AreEqual(hpAfterDeath, u.CurrentHp);  // 무변
            Assert.IsFalse(u.IsAlive);
        }

        [Test]
        public void Tick_Dying_CountdownAndDestroy()
        {
            // 적이 없으면 alive 유닛은 cooldown 그대로지만, dying 유닛은 매 tick 카운트다운
            // _dieMotionMaxTicks는 animator null이므로 default(예: 3 또는 0)
            // 사망 후 충분히 많은 tick 후 GameObject가 destroyed인지만 검증
            var u = NewUnit(Faction.Player, 0, 0, hp: 10);
            u.TakeDamage(15);  // 사망
            Assert.IsFalse(u.IsAlive);

            // animator null → _dieMotionMaxTicks=0 fallback (Mathf.Max(1, 0)=1 → 1 tick 후 destroy)
            // 정확한 tick 수는 구현에서 Mathf.Max(1, _dieMotionMaxTicks) 가드
            for (int i = 0; i < 10; i++) u.Tick(i);

            Assert.IsTrue(u == null || !u.gameObject.activeInHierarchy,
                "Unit should be destroyed after dying countdown");
        }
    }
}
```

- [ ] **Step 2: 테스트 실행 → 5개 중 일부 FAIL 확인**

```
mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="UnitTests")
```

Expected: 
- `Initialize_SetsStatsAndPosition` PASS (Task 2의 skeleton 이미 처리)
- `TakeDamage_DecrementsCurrentHp` PASS
- `TakeDamage_HpZeroOrBelow_TransitionsDying` PASS  
- `TakeDamage_AlreadyDead_Ignored` PASS
- `Tick_Dying_CountdownAndDestroy` FAIL (Tick 비어있음 → Destroy 안 됨)

- [ ] **Step 3: Unit 상태 머신 채우기**

Replace `Assets/_Project/Scripts/Gameplay/Unit.cs` content:

```csharp
using SiegeBreaker.Core;
using SiegeBreaker.Data;
using UnityEngine;

namespace SiegeBreaker.Gameplay
{
    /// <summary>
    /// M1 유닛 런타임 표현. ITickable + ITargetable.
    /// 전투 흐름: cooldown 0 → 발사 + 데미지 → cooldown 충전. HP≤0 → IsAlive=false → N틱 후 Destroy.
    /// 결정성: Tick 내부 모든 동작이 등록 순서 + 정수 카운트로만 진행.
    /// </summary>
    public class Unit : MonoBehaviour, ITickable, ITargetable
    {
        public Faction Faction { get; private set; }
        public GridCoord Position { get; private set; }
        public bool IsAlive { get; private set; }
        public int CurrentHp { get; private set; }

        private int _maxHp;
        private int _attack;
        private int _range;
        private int _attackCooldownMaxTicks;
        private int _attackMotionMaxTicks;
        private int _dieMotionMaxTicks;
        private int _cooldownTicks;
        private int _attackMotionTicks;
        private int _dyingTicksRemaining;
        private UnitAnimator _animator;

        public void Initialize(
            Faction faction, GridCoord cell,
            int maxHp, int attack, int range,
            float attackIntervalSec, UnitAnimator animator)
        {
            Faction = faction;
            Position = cell;
            _maxHp = maxHp;
            CurrentHp = maxHp;
            _attack = attack;
            _range = range;
            IsAlive = true;
            _animator = animator;

            float tickSec = ResolveTickIntervalSeconds();
            _attackCooldownMaxTicks = Mathf.Max(1, Mathf.RoundToInt(attackIntervalSec / tickSec));
            _attackMotionMaxTicks = ResolveMotionTicks(MotionType.Attack);
            _dieMotionMaxTicks = ResolveMotionTicks(MotionType.Die);
            _cooldownTicks = 0;  // front-loaded
            _attackMotionTicks = 0;
            _dyingTicksRemaining = 0;
        }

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
        }

        public void Tick(int tickNumber)
        {
            if (!IsAlive)
            {
                if (_dyingTicksRemaining > 0)
                {
                    _dyingTicksRemaining--;
                    if (_dyingTicksRemaining == 0)
                        Destroy(gameObject);
                }
                return;
            }

            if (_cooldownTicks > 0) _cooldownTicks--;

            if (_attackMotionTicks > 0)
            {
                _attackMotionTicks--;
                if (_attackMotionTicks == 0) _animator?.PlayMotion(MotionType.Idle);
            }

            // 발사 로직은 Task 4
        }

        private void OnEnable()
        {
            UnitRegistry.Instance?.Register(this);
            TickManager.Instance?.Register(this);
        }

        private void OnDisable()
        {
            UnitRegistry.Instance?.Unregister(this);
            TickManager.Instance?.Unregister(this);
        }

        private static float ResolveTickIntervalSeconds()
        {
            var cfg = GameData.Manifest?.gameConfig;
            return cfg != null ? cfg.tickIntervalMs / 1000f : 0.05f;
        }

        private int ResolveMotionTicks(MotionType motion)
        {
            if (_animator == null) return 0;
            var cfg = GameData.Manifest?.motionConfig;
            if (cfg == null) return 0;
            return cfg.TryGetRange(motion, out var range) ? range.frameCount : 0;
        }
    }
}
```

- [ ] **Step 4: 테스트 실행 → 통과 확인**

```
mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)
mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="UnitTests")
```

Expected: 5 tests PASS.

- [ ] **Step 5: 전체 회귀 확인**

```
mcp__UnityMCP__run_tests(test_mode="editmode")
```

Expected: 80 PASS (71 + 4 UnitRegistry + 5 Unit state).

- [ ] **Step 6: 커밋**

```bash
cd "E:/Siege Breaker"
git add Assets/_Project/Scripts/Gameplay/Unit.cs \
        Assets/_Project/Tests/EditMode/Gameplay/UnitTests.cs \
        Assets/_Project/Tests/EditMode/Gameplay/UnitTests.cs.meta
git commit -m "$(cat <<'EOF'
feat(gameplay): add Unit state machine — HP/Die/dying countdown (TDD)

Unit.Initialize converts attackIntervalSec → integer cooldown ticks
using GameData.Manifest.gameConfig (fallback 50ms). TakeDamage
decrements HP; HP≤0 triggers Die which sets IsAlive=false, plays Die
motion (if animator), and arms _dyingTicksRemaining. Each Tick of a
dying unit counts down and Destroys the GameObject at zero. Animator
is optional (null in tests). 5 tests cover init, damage, death,
post-death ignore, and the dying→destroy lifecycle.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 4: Unit 발사 로직 (TDD)

cooldown 0이면 적 검색 → SelectNearest → 사거리 안이면 발사. Task 3까지 cooldown 감소만 했음.

**Files:**
- Modify: `Assets/_Project/Scripts/Gameplay/Unit.cs`
- Modify: `Assets/_Project/Tests/EditMode/Gameplay/UnitTests.cs`

- [ ] **Step 1: 실패하는 테스트 5개 추가**

`Assets/_Project/Tests/EditMode/Gameplay/UnitTests.cs`의 `Tick_Dying_CountdownAndDestroy` 테스트 **뒤에** 추가 (TearDown 메서드 위):

```csharp
        [Test]
        public void Tick_CooldownZero_FiresAttack()
        {
            var attacker = NewUnit(Faction.Player, 1, 1, hp: 100, attack: 15,
                                   range: 1, intervalSec: 1.0f);
            var victim = NewUnit(Faction.Enemy, 2, 1, hp: 40);

            attacker.Tick(1);  // cooldown 0 → 발사

            Assert.AreEqual(25, victim.CurrentHp);
        }

        [Test]
        public void Tick_CooldownPositive_DecrementsNoFire()
        {
            var attacker = NewUnit(Faction.Player, 1, 1, hp: 100, attack: 15,
                                   range: 1, intervalSec: 1.0f);
            var victim = NewUnit(Faction.Enemy, 2, 1, hp: 40);

            attacker.Tick(1);  // 1st fire
            int hpAfter1st = victim.CurrentHp;  // 25
            attacker.Tick(2);  // cooldown 감소만

            Assert.AreEqual(hpAfter1st, victim.CurrentHp);  // 25 그대로
        }

        [Test]
        public void Tick_AttackInterval_HonorsTickSpacing()
        {
            // intervalSec 1.0s → tickSec 0.05s → cooldownMax 20 → 발사 간격 20틱
            var attacker = NewUnit(Faction.Player, 1, 1, hp: 100, attack: 15,
                                   range: 1, intervalSec: 1.0f);
            var victim = NewUnit(Faction.Enemy, 2, 1, hp: 200);

            // 1st 발사
            attacker.Tick(1);
            Assert.AreEqual(185, victim.CurrentHp, "1st hit");

            // tick 2..20: cooldown 감소만 (HP 무변)
            for (int t = 2; t <= 20; t++) attacker.Tick(t);
            Assert.AreEqual(185, victim.CurrentHp, "no fire between");

            // tick 21: 2nd 발사
            attacker.Tick(21);
            Assert.AreEqual(170, victim.CurrentHp, "2nd hit at tick 21");

            // tick 41: 3rd 발사
            for (int t = 22; t <= 40; t++) attacker.Tick(t);
            Assert.AreEqual(170, victim.CurrentHp, "no fire 22-40");
            attacker.Tick(41);
            Assert.AreEqual(155, victim.CurrentHp, "3rd hit at tick 41");
        }

        [Test]
        public void Tick_NoEnemiesRegistered_NoFire()
        {
            var solo = NewUnit(Faction.Player, 1, 1, hp: 100, attack: 15,
                               range: 5, intervalSec: 1.0f);
            // 적 없음
            solo.Tick(1);
            // 적이 없으므로 발사 안 됨. cooldown은 0 그대로 또는 무관.
            // 검증: solo.IsAlive=true + 자기 자신 HP 무변
            Assert.IsTrue(solo.IsAlive);
            Assert.AreEqual(100, solo.CurrentHp);
        }

        [Test]
        public void Tick_EnemyOutOfRange_NoFire()
        {
            var attacker = NewUnit(Faction.Player, 0, 0, hp: 100, attack: 15,
                                   range: 1, intervalSec: 1.0f);
            var farEnemy = NewUnit(Faction.Enemy, 5, 5, hp: 100);  // Chebyshev 5 > range 1

            attacker.Tick(1);

            Assert.AreEqual(100, farEnemy.CurrentHp, "out-of-range enemy not hit");
        }
```

- [ ] **Step 2: 테스트 실행 → 5개 FAIL 확인**

```
mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="UnitTests")
```

Expected: 새 5개 tests FAIL (Tick에 발사 로직 없음 → 데미지 적용 안 됨). 기존 5개는 PASS 유지.

- [ ] **Step 3: Unit.Tick에 발사 로직 추가**

`Assets/_Project/Scripts/Gameplay/Unit.cs`의 `Tick` 메서드 끝(`// 발사 로직은 Task 4` 주석)을 다음으로 교체:

```csharp
        public void Tick(int tickNumber)
        {
            if (!IsAlive)
            {
                if (_dyingTicksRemaining > 0)
                {
                    _dyingTicksRemaining--;
                    if (_dyingTicksRemaining == 0)
                        Destroy(gameObject);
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

            // 발사 시도
            var registry = UnitRegistry.Instance;
            if (registry == null) return;
            var enemies = registry.AliveEnemiesOf(Faction);
            var target = Targeting.SelectNearest(Position, enemies);
            if (target == null) return;
            if (Position.ChebyshevDistanceTo(target.Position) > _range) return;

            var victim = target as Unit;
            if (victim == null) return;

            victim.TakeDamage(_attack);
            _animator?.PlayMotion(MotionType.Attack);
            _cooldownTicks = _attackCooldownMaxTicks;
            _attackMotionTicks = _attackMotionMaxTicks;
        }
```

- [ ] **Step 4: 테스트 실행 → 통과 확인**

```
mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)
mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="UnitTests")
```

Expected: 10 tests PASS (5 Task 3 + 5 Task 4).

- [ ] **Step 5: 전체 회귀 확인**

```
mcp__UnityMCP__run_tests(test_mode="editmode")
```

Expected: 85 PASS (71 + 4 + 5 + 5).

- [ ] **Step 6: 커밋**

```bash
cd "E:/Siege Breaker"
git add Assets/_Project/Scripts/Gameplay/Unit.cs \
        Assets/_Project/Tests/EditMode/Gameplay/UnitTests.cs
git commit -m "$(cat <<'EOF'
feat(gameplay): add Unit firing — find enemy, range-gate, apply damage

When cooldown reaches 0, Unit queries UnitRegistry.AliveEnemiesOf,
runs Targeting.SelectNearest (D's existing helper), checks Chebyshev
range, then calls victim.TakeDamage and refills cooldown. Spec's
front-loaded timing (Q8): first attack happens at the first Tick
with cooldown 0, then 20 ticks elapse before the next. 5 new tests
verify single fire, no-double-fire, exact 20-tick rhythm, no-enemy
no-op, out-of-range no-op.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 5: 통합 시나리오 + 사망 중 필터링 (TDD)

스펙의 마지막 2 시나리오: TwoUnits 통합 + Tick_TargetDiesMidTick_AttackerSkipsDeadTarget.

**Files:**
- Modify: `Assets/_Project/Tests/EditMode/Gameplay/UnitTests.cs`

- [ ] **Step 1: 통합 테스트 2개 추가**

`UnitTests.cs`의 `Tick_EnemyOutOfRange_NoFire` 뒤(TearDown 위)에 추가:

```csharp
        [Test]
        public void TwoUnits_ExchangeDamage_KillFootmanIn3Hits()
        {
            // Spec 시나리오: Orc(hp=100,atk=15,interval=1.0s) vs Footman(hp=40,atk=5,interval=1.2s)
            // 거리 1, 양쪽 range 1. 3 hit에 Footman 사망.
            // Orc cooldown=20틱, Footman cooldown=24틱
            var orc = NewUnit(Faction.Player, 1, 1, hp: 100, attack: 15,
                              range: 1, intervalSec: 1.0f);
            var foot = NewUnit(Faction.Enemy, 2, 1, hp: 40, attack: 5,
                               range: 1, intervalSec: 1.2f);

            // tick 1: 양쪽 1st fire
            orc.Tick(1);
            foot.Tick(1);
            Assert.AreEqual(25, foot.CurrentHp, "1st: Footman 40→25");
            Assert.AreEqual(95, orc.CurrentHp, "1st: Orc 100→95");

            // tick 2-20: cooldown decay, 양쪽 발사 없음
            for (int t = 2; t <= 20; t++) { orc.Tick(t); foot.Tick(t); }
            Assert.AreEqual(25, foot.CurrentHp);
            Assert.AreEqual(95, orc.CurrentHp);

            // tick 21: Orc 2nd fire (Footman 25→10)
            orc.Tick(21);
            foot.Tick(21);
            Assert.AreEqual(10, foot.CurrentHp, "2nd: Footman 25→10");

            // tick 22-24: Foot cooldown 끝남, but Footman cooldown was 24 - we're at tick 25 now
            for (int t = 22; t <= 25; t++) { orc.Tick(t); foot.Tick(t); }
            // Foot의 2nd fire는 tick 25에 (cooldown 0 시점). Orc 95-5=90
            Assert.AreEqual(90, orc.CurrentHp, "Foot 2nd at tick 25: Orc 95→90");

            // tick 26-40
            for (int t = 26; t <= 40; t++) { orc.Tick(t); foot.Tick(t); }

            // tick 41: Orc 3rd fire (10→-5 → Footman 사망)
            orc.Tick(41);
            Assert.IsFalse(foot.IsAlive, "Footman dies on Orc's 3rd hit at tick 41");
        }

        [Test]
        public void Tick_TargetDiesMidTick_AttackerSkipsDeadTarget()
        {
            // 2 attackers 같이 Tick → 첫 attacker가 victim 죽이면, 두 번째 attacker는 dead target skip
            var a1 = NewUnit(Faction.Player, 0, 0, hp: 100, attack: 50,
                             range: 5, intervalSec: 1.0f);
            var a2 = NewUnit(Faction.Player, 1, 0, hp: 100, attack: 50,
                             range: 5, intervalSec: 1.0f);
            var victim = NewUnit(Faction.Enemy, 2, 0, hp: 30,
                                 attack: 1, range: 0, intervalSec: 99f);

            a1.Tick(1);  // victim 30-50=-20 → 사망
            Assert.IsFalse(victim.IsAlive);

            a2.Tick(1);  // dead target은 AliveEnemiesOf에서 필터됨 → 공격 안 함
            // a2의 cooldown은 0 그대로 (발사 안 했으니까)
            // 검증: 다른 적이 있으면 그쪽으로 가야 하는데 victim 하나뿐 → 단순히 무공격
            Assert.IsFalse(victim.IsAlive);  // 그대로 dead
            Assert.LessOrEqual(victim.CurrentHp, 0);  // HP 변동 없음 (이미 -20)
        }
```

- [ ] **Step 2: 테스트 실행 → 통과 확인 (이미 구현됨)**

```
mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="UnitTests")
```

Expected: 12 tests PASS (10 + 2). 통합 시나리오는 Task 3/4 로직으로 이미 만족됨.

만약 FAIL이라면: Task 3/4 구현에 누락. 콘솔 메시지 분석 후 Unit.cs 보정.

- [ ] **Step 3: 전체 회귀 확인**

```
mcp__UnityMCP__run_tests(test_mode="editmode")
```

Expected: **87 PASS (71 + 4 + 5 + 5 + 2)**. (스펙 목표 86 + 1 추가)

- [ ] **Step 4: 커밋**

```bash
cd "E:/Siege Breaker"
git add Assets/_Project/Tests/EditMode/Gameplay/UnitTests.cs
git commit -m "$(cat <<'EOF'
test(gameplay): add Unit integration scenarios

TwoUnits_ExchangeDamage walks the canonical spec example tick-by-
tick: Orc Warrior gr1 vs Footman, both alive at tick 0, three Orc
hits over ticks 1/21/41 kill the Footman; Orc takes 2 Footman hits
by tick 25. Tick_TargetDiesMidTick_AttackerSkipsDeadTarget verifies
that when attacker A1 kills a victim in its Tick, attacker A2's
later Tick at the same tickNumber sees the victim filtered out
(AliveEnemiesOf excludes IsAlive=false).

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 6: UnitSpawner + DemoUnit 제거

GameObject 합성 팩토리. UnitData(플레이어) / EnemyDefs(적) 양쪽 지원. 자동 테스트 없음 (Unity GameObject 생성 = scene 의존 → 시각 검증). DemoUnit 역할 종료로 제거.

**Files:**
- Create: `Assets/_Project/Scripts/Gameplay/UnitSpawner.cs`
- Delete: `Assets/_Project/Scripts/Systems/DemoUnit.cs` + .meta

- [ ] **Step 1: UnitSpawner.cs 작성**

Create `Assets/_Project/Scripts/Gameplay/UnitSpawner.cs`:

```csharp
using SiegeBreaker.Core;
using SiegeBreaker.Data;
using UnityEngine;

namespace SiegeBreaker.Gameplay
{
    /// <summary>
    /// 정적 팩토리. UnitData(플레이어)와 EnemyDefs(적)에서 런타임 Unit GameObject 합성.
    /// MotionConfig + UnitSpriteSet은 매니페스트에 있으면 사용, 없으면 synth (M1 placeholder).
    /// J(스폰 시스템)에서 확장될 자리.
    /// </summary>
    public static class UnitSpawner
    {
        private const int SpriteSize = 32;
        private const int PixelsPerUnit = 32;

        public static Unit SpawnPlayerUnit(UnitData data, int gradeIndex, GridCoord cell)
        {
            if (data == null) { Debug.LogError("[UnitSpawner] UnitData null"); return null; }
            if (gradeIndex < 0 || gradeIndex >= data.gradeStats.Length)
            {
                Debug.LogError($"[UnitSpawner] grade out of range: {gradeIndex}");
                return null;
            }
            var stat = data.gradeStats[gradeIndex];
            var grayPulse = new[]
            {
                new Color(1.0f, 1.0f, 1.0f),
                new Color(0.7f, 0.7f, 0.7f),
                new Color(0.4f, 0.4f, 0.4f),
            };
            return BuildUnit(data.name, Faction.Player, cell,
                             stat.hp, stat.attack, stat.range, stat.attackInterval, grayPulse);
        }

        public static Unit SpawnEnemyFootman(GridCoord cell)
        {
            var redPulse = new[]
            {
                new Color(1.0f, 0.4f, 0.4f),
                new Color(0.9f, 0.2f, 0.2f),
                new Color(0.7f, 0.1f, 0.1f),
            };
            return BuildUnit("Footman", Faction.Enemy, cell,
                             EnemyDefs.Footman.Hp, EnemyDefs.Footman.Attack,
                             EnemyDefs.Footman.Range, EnemyDefs.Footman.AttackIntervalSec,
                             redPulse);
        }

        private static Unit BuildUnit(string name, Faction faction, GridCoord cell,
                                      int hp, int attack, int range, float intervalSec,
                                      Color[] pulseColors)
        {
            var go = new GameObject(name);
            var renderer = go.AddComponent<SpriteRenderer>();
            var animator = go.AddComponent<UnitAnimator>();
            var unit = go.AddComponent<Unit>();

            var motionConfig = ResolveMotionConfig();
            var spriteSet = BuildSpriteSet(motionConfig, pulseColors);

            animator.Configure(renderer, motionConfig, spriteSet);
            animator.PlayMotion(MotionType.Idle);

            if (Board.Instance != null)
                go.transform.position = Board.Instance.CellToWorld(cell);

            unit.Initialize(faction, cell, hp, attack, range, intervalSec, animator);
            return unit;
        }

        private static MotionConfig ResolveMotionConfig()
        {
            var manifestCfg = GameData.Manifest?.motionConfig;
            if (manifestCfg != null) return manifestCfg;

            var synth = ScriptableObject.CreateInstance<MotionConfig>();
            synth.ranges[0] = new MotionRange { type = MotionType.Idle,   startFrame = 0, frameCount = 3, loop = true };
            synth.ranges[1] = new MotionRange { type = MotionType.Walk,   startFrame = 3, frameCount = 0, loop = true };
            synth.ranges[2] = new MotionRange { type = MotionType.Attack, startFrame = 3, frameCount = 3, loop = false };
            synth.ranges[3] = new MotionRange { type = MotionType.Hit,    startFrame = 6, frameCount = 0, loop = false };
            synth.ranges[4] = new MotionRange { type = MotionType.Die,    startFrame = 6, frameCount = 3, loop = false };
            return synth;
        }

        private static UnitSpriteSet BuildSpriteSet(MotionConfig config, Color[] pulseColors)
        {
            // 9프레임: Idle 3 + Attack 3 + Die 3. Walk/Hit는 0 frameCount.
            var set = ScriptableObject.CreateInstance<UnitSpriteSet>();
            set.frames = new Sprite[9];
            // Idle 0..2: 정상 pulse
            set.frames[0] = CreateColoredSprite(pulseColors[0]);
            set.frames[1] = CreateColoredSprite(pulseColors[1]);
            set.frames[2] = CreateColoredSprite(pulseColors[2]);
            // Attack 3..5: 밝게 깜빡 + 원색
            var bright = new Color(1.0f, 1.0f, 0.7f);
            set.frames[3] = CreateColoredSprite(bright);
            set.frames[4] = CreateColoredSprite(pulseColors[0]);
            set.frames[5] = CreateColoredSprite(bright);
            // Die 6..8: 점점 어둡게 (페이드)
            set.frames[6] = CreateColoredSprite(pulseColors[2]);
            set.frames[7] = CreateColoredSprite(new Color(0.3f, 0.3f, 0.3f));
            set.frames[8] = CreateColoredSprite(new Color(0.1f, 0.1f, 0.1f, 0.5f));
            return set;
        }

        private static Sprite CreateColoredSprite(Color color)
        {
            var tex = new Texture2D(SpriteSize, SpriteSize, TextureFormat.RGBA32, false);
            var pixels = new Color[SpriteSize * SpriteSize];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, SpriteSize, SpriteSize),
                                 new Vector2(0.5f, 0.5f), pixelsPerUnit: PixelsPerUnit);
        }
    }
}
```

- [ ] **Step 2: DemoUnit.cs 제거**

```bash
cd "E:/Siege Breaker"
rm -f Assets/_Project/Scripts/Systems/DemoUnit.cs \
      Assets/_Project/Scripts/Systems/DemoUnit.cs.meta
```

(씬 GameObject 제거는 Task 7에서.)

- [ ] **Step 3: 컴파일 + 회귀 확인**

```
mcp__UnityMCP__refresh_unity(mode="force", scope="all", compile="request", wait_for_ready=true)
mcp__UnityMCP__read_console(action="get", types=["error","warning"], count=20, format="plain")
mcp__UnityMCP__run_tests(test_mode="editmode")
```

Expected: 0 errors (Game 씬의 DemoUnit GameObject는 컴포넌트 missing 경고는 가능 — Task 7에서 제거 예정). 87/87 EditMode PASS.

만약 Game 씬에 DemoUnit 컴포넌트 missing 에러가 컴파일을 막으면: Task 7로 즉시 진행해서 GameObject까지 제거.

- [ ] **Step 4: 커밋**

```bash
cd "E:/Siege Breaker"
git add Assets/_Project/Scripts/Gameplay/UnitSpawner.cs \
        Assets/_Project/Scripts/Gameplay/UnitSpawner.cs.meta \
        Assets/_Project/Scripts/Systems/DemoUnit.cs \
        Assets/_Project/Scripts/Systems/DemoUnit.cs.meta
git commit -m "$(cat <<'EOF'
feat(gameplay): add UnitSpawner factory and remove DemoUnit

UnitSpawner.SpawnPlayerUnit/SpawnEnemyFootman build GameObjects with
SpriteRenderer + UnitAnimator + Unit, synthesizing placeholder
sprites and a fallback MotionConfig when GameData.Manifest.motionConfig
is unset (M1 still has no real motion config asset). Player units
get gray pulse, Footmen get red pulse — Attack frame brightens, Die
frames fade. DemoUnit served as the F-stage smoke test and is removed
now that real units exist; its scene GameObject is deleted in Task 7.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 7: Game.unity 씬 와이어링 + 시각 검증

UnitRegistry + H_TestSpawner GameObject 추가. DemoUnit GameObject 제거. Play 모드 시각 확인.

**Files:**
- Create: `Assets/_Project/Scripts/Systems/H_TestSpawner.cs`
- Modify: `Assets/_Project/Scenes/Game.unity`

- [ ] **Step 1: H_TestSpawner.cs 작성**

Create `Assets/_Project/Scripts/Systems/H_TestSpawner.cs`:

```csharp
using SiegeBreaker.Core;
using SiegeBreaker.Data;
using SiegeBreaker.Gameplay;
using UnityEngine;

namespace SiegeBreaker.Systems
{
    /// <summary>
    /// H 검증용 임시 스폰. Game 씬 Start에서 Orc Warrior 1 + Footman 1 배치.
    /// J(스폰 시스템) 도입 시 자연스럽게 대체.
    /// </summary>
    public class H_TestSpawner : MonoBehaviour
    {
        [SerializeField] private GridCoord _orcCell = new GridCoord(1, 1);
        [SerializeField] private GridCoord _footmanCell = new GridCoord(2, 1);

        private void Start()
        {
            var orcData = GameData.Manifest?.FindUnit("unit_orc_warrior");
            if (orcData != null)
                UnitSpawner.SpawnPlayerUnit(orcData, gradeIndex: 0, _orcCell);
            else
                Debug.LogWarning("[H_TestSpawner] unit_orc_warrior가 매니페스트에 없음");

            UnitSpawner.SpawnEnemyFootman(_footmanCell);
        }
    }
}
```

(주: `GridCoord`는 readonly struct이고 `[SerializeField]`로 직렬화는 가능하지만 Inspector에서 col/row 노출 안 됨. 코드 기본값으로 충분 — M1 검증 후 J에서 적절한 UI 도입.)

- [ ] **Step 2: 컴파일 확인**

```
mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)
mcp__UnityMCP__read_console(action="get", types=["error","warning"], count=10, format="plain")
```

Expected: 0 errors.

- [ ] **Step 3: Game.unity 로드 + 변경 작업**

Load Unity MCP 스키마:
```
ToolSearch query="select:mcp__UnityMCP__manage_scene,mcp__UnityMCP__find_gameobjects,mcp__UnityMCP__manage_gameobject,mcp__UnityMCP__manage_editor,mcp__UnityMCP__manage_camera,mcp__UnityMCP__read_console" max_results=6
```

```
mcp__UnityMCP__manage_scene(action="load", path="Assets/_Project/Scenes/Game.unity")
```

- [ ] **Step 4: 기존 DemoUnit GameObject 제거**

```
mcp__UnityMCP__find_gameobjects(search_term="DemoUnit", search_method="by_name")
```

instanceID 가져온 뒤:
```
mcp__UnityMCP__manage_gameobject(action="delete", target="<instanceID>", search_method="by_id")
```

- [ ] **Step 5: UnitRegistry GameObject 추가**

```
mcp__UnityMCP__manage_gameobject(
  action="create",
  name="UnitRegistry",
  components_to_add=["SiegeBreaker.Gameplay.UnitRegistry"]
)
```

- [ ] **Step 6: H_TestSpawner GameObject 추가**

```
mcp__UnityMCP__manage_gameobject(
  action="create",
  name="H_TestSpawner",
  components_to_add=["SiegeBreaker.Systems.H_TestSpawner"]
)
```

- [ ] **Step 7: 씬 저장**

```
mcp__UnityMCP__manage_scene(action="save")
```

- [ ] **Step 8: Bootstrap → Game Play 테스트**

```
mcp__UnityMCP__manage_scene(action="load", path="Assets/_Project/Scenes/Bootstrap.unity")
mcp__UnityMCP__read_console(action="clear")
mcp__UnityMCP__manage_editor(action="play")
```

5초 대기 (Footman 사망까지 약 3초 + 여유):
```bash
sleep 5
```

콘솔 확인:
```
mcp__UnityMCP__read_console(action="get", types=["error","warning"], count=20, format="plain")
```

Expected: 0 errors. (`[H_TestSpawner] unit_orc_warrior가 매니페스트에 없음` 경고도 없어야 함 — 매니페스트에 자산 있음.)

스크린샷 캡처:
```
mcp__UnityMCP__manage_camera(action="screenshot", include_image=true, max_resolution=800,
                              screenshot_file_name="h_combat_play.png")
```

Play 종료:
```
mcp__UnityMCP__manage_editor(action="stop")
```

- [ ] **Step 9: 전체 EditMode 회귀 확인**

```
mcp__UnityMCP__run_tests(test_mode="editmode")
```

Expected: 87/87 PASS.

- [ ] **Step 10: 수동 시각 검증 (사용자 직접)**

Unity Editor에서 Bootstrap.unity Play → Game 화면에서 다음 확인:

1. 좌측에 회색 사각형 (Orc, cell (1,1))
2. 우측에 적색 사각형 (Footman, cell (2,1))
3. 1초마다 양쪽 Attack 모션 (색 깜빡)
4. 약 3초 후 Footman의 Die 모션 → 점점 어둡게 → 사라짐
5. Orc 단독 남아 Idle 펄스 계속
6. 좌상단 HUD "Tick: N" 계속 증가
7. 콘솔 에러 0건

5~6번 확인 시점에 `Inspector` 에서 ScreenManager Count, TickManager TickNumber 정상 증가도 확인 가능.

- [ ] **Step 11: 커밋 (씬 + H_TestSpawner)**

```bash
cd "E:/Siege Breaker"
git add Assets/_Project/Scripts/Systems/H_TestSpawner.cs \
        Assets/_Project/Scripts/Systems/H_TestSpawner.cs.meta \
        Assets/_Project/Scenes/Game.unity
git commit -m "$(cat <<'EOF'
chore(scene): wire UnitRegistry + H_TestSpawner into Game.unity

Replaces the DemoUnit GameObject (removed in Task 6) with two new
root objects: UnitRegistry (Gameplay singleton tracking active Units)
and H_TestSpawner (Systems MonoBehaviour that, at Start, looks up
unit_orc_warrior in the manifest and spawns one Orc Warrior at (1,1)
plus one Footman at (2,1)). Verified Bootstrap → Game flow: gray
square attacks red square, red dies within 3s, gray idles solo,
HUD Tick counter unaffected. M1 본편 sub-project H complete.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

## Done Definition

H 완료 시 다음 모두 만족:

- [ ] `git log --oneline | head -7` — 7개 task 커밋 추가됨
- [ ] Unity 콘솔 에러/경고 0건 (Play 모드 포함)
- [ ] EditMode 테스트 **87/87 PASS** (71 + 4 UnitRegistry + 12 Unit = 12 신규 + 회귀 4 = 16... 정정: 71 baseline + **16 신규 = 87**)
- [ ] Game 씬에 UnitRegistry + H_TestSpawner GameObject 존재, DemoUnit 부재
- [ ] Bootstrap → Game Play 시: 회색 사각형 vs 적색 사각형 자동 전투, 적색이 ~3초 내 사망, 회색 단독 idle, HUD Tick 카운터 정상 (사용자 시각 확인)
- [ ] `Assets/_Project/Scripts/Systems/DemoUnit.cs` 부재 (제거됨)
- [ ] `git status -s`에 의도된 변경만 (누적 pre-existing untracked .meta 외 신규 untracked 없음)

## Out of Scope (Reminder)

이 plan에서 의도적으로 제외:
- 유닛 이동 (정지-공격-이동 사이클) → **I**
- 다수 유닛 동시 전투, 적 웨이브 → **J**
- 승패 판정, 재시작 → **K**
- 실제 스프라이트, HP bar, 데미지 popup → **L**
- TargetPriority 풀 구현 (Farthest/Weakest/etc) → 후속
- AttackPattern 풀 구현 (Splash/Cleave/Pierce) → 후속
- Hit 모션 → L에서 도입 검토
- UnitSpawner의 자동 테스트 (PlayMode 영역, 시각 검증으로 대체)
- 합성 sprite 색상/페이드 시각 품질 — placeholder임을 명시
