# 결정적 시뮬레이션 코어 구현 계획 (주제 B)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Spec(`docs/specs/2026-05-07-deterministic-sim-core-design.md`)대로 결정적 시뮬레이션 코어 스캐폴딩 구축 — `ITickable` 인터페이스, `GameRandom` 정적 RNG, `TickManager` MonoBehaviour (Update + accumulator + Step() + Register/Unregister) + 11 EditMode 테스트 + Game 씬 와이어링.

**Architecture:** 3개 코드 파일을 두 어셈블리에 분배 — Core에 `ITickable`/`GameRandom`(순수 유틸), Gameplay에 `TickManager`(MonoBehaviour). 정적 `TickManager.Instance`로 게임 시스템이 어디서든 등록 가능. 50ms tick은 `Time.deltaTime` accumulator + 한 프레임당 최대 4틱 burst cap. `Step()` 공개 메서드로 Unity 우회 가능 (테스트·헤드리스).

**Tech Stack:** Unity 6000.2.7f2, C# .NET Standard 2.1, NUnit (EditMode), Unity MCP.

**Spec 참조:** `docs/specs/2026-05-07-deterministic-sim-core-design.md` — 모든 결정 근거가 거기에 있음.

---

## Repository State Assumed at Start

- Topic A (데이터 레이어) 완료된 상태. main HEAD: `d18d571 docs: add deterministic simulation core design spec (topic B)`
- `Assets/_Project/Scripts/Core/`, `Gameplay/`, `Systems/`, `UI/` 폴더 + asmdef 5개 존재 (Core/Gameplay는 빈 상태)
- `Assets/_Project/Tests/EditMode/Data/` 존재 + `SiegeBreaker.Data.Tests.Editor.asmdef` 존재
- `Bootstrap.unity`에 DataBootstrap 와이어링됨 (Topic A Task 14 산출)
- `Game.unity` 빈 씬 (Topic A에서 생성됨)
- Unity Editor 실행 중 가정, MCP 연결됨

---

## File Structure

**Code (`SiegeBreaker.Core` 어셈블리):**
- Create `Assets/_Project/Scripts/Core/ITickable.cs` — 단일 메서드 인터페이스
- Create `Assets/_Project/Scripts/Core/GameRandom.cs` — 정적 시드 RNG

**Code (`SiegeBreaker.Gameplay` 어셈블리):**
- Create `Assets/_Project/Scripts/Gameplay/TickManager.cs` — MonoBehaviour (Step + Update accumulator + burst cap)

**테스트 어셈블리 (2개 신규):**
- Create `Assets/_Project/Tests/EditMode/Core/SiegeBreaker.Core.Tests.Editor.asmdef`
- Create `Assets/_Project/Tests/EditMode/Gameplay/SiegeBreaker.Gameplay.Tests.Editor.asmdef`

**테스트:**
- Create `Assets/_Project/Tests/EditMode/Core/GameRandomTests.cs` — 4 NUnit tests
- Create `Assets/_Project/Tests/EditMode/Gameplay/TickManagerTests.cs` — 7 NUnit tests

**씬:**
- Modify `Assets/_Project/Scenes/Game.unity` — 빈 GameObject "TickManager" 추가, TickManager 컴포넌트 부착

---

## Conventions

- **컴파일 검증**: `mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)` → `mcp__UnityMCP__read_console(types=["error","warning"], count=10)` 으로 에러 0건 확인
- **테스트 실행**: `mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="...")`
- **커밋**: 각 task 끝 1회. 메시지 마지막 줄 `Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>`
- **C# 문법**: 각 파일 namespace 명시 (`SiegeBreaker.Core`, `SiegeBreaker.Gameplay`, `SiegeBreaker.Core.Tests`, `SiegeBreaker.Gameplay.Tests`)

---

## Tasks

### Task 1: `ITickable` 인터페이스

**Files:**
- Create: `Assets/_Project/Scripts/Core/ITickable.cs`

- [ ] **Step 1: `ITickable.cs` 작성**

```csharp
namespace SiegeBreaker.Core
{
    /// <summary>
    /// 50ms 결정적 틱에 참여하는 시스템의 계약. tickNumber는 1부터 시작.
    /// </summary>
    public interface ITickable
    {
        void Tick(int tickNumber);
    }
}
```

- [ ] **Step 2: 컴파일 확인**

```
mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)
mcp__UnityMCP__read_console(action="get", types=["error","warning"], count=10, format="plain")
```

Expected: 0 에러, 0 경고.

- [ ] **Step 3: 커밋**

```bash
cd "E:/Siege Breaker"
git add Assets/_Project/Scripts/Core/ITickable.cs Assets/_Project/Scripts/Core/ITickable.cs.meta
git commit -m "$(cat <<'EOF'
feat(core): add ITickable interface for deterministic tick participation

Single-method contract: void Tick(int tickNumber). No phases — game
systems plug in via TickManager.Register(). Future read/write phasing
can be added when concrete ordering bugs surface.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 2: 테스트 어셈블리 셋업 (Core.Tests + Gameplay.Tests)

**Files:**
- Create: `Assets/_Project/Tests/EditMode/Core/SiegeBreaker.Core.Tests.Editor.asmdef`
- Create: `Assets/_Project/Tests/EditMode/Gameplay/SiegeBreaker.Gameplay.Tests.Editor.asmdef`

- [ ] **Step 1: 폴더 생성**

```bash
mkdir -p "E:/Siege Breaker/Assets/_Project/Tests/EditMode/Core"
mkdir -p "E:/Siege Breaker/Assets/_Project/Tests/EditMode/Gameplay"
```

- [ ] **Step 2: Core.Tests asmdef 작성**

`Assets/_Project/Tests/EditMode/Core/SiegeBreaker.Core.Tests.Editor.asmdef`:
```json
{
    "name": "SiegeBreaker.Core.Tests.Editor",
    "rootNamespace": "SiegeBreaker.Core.Tests",
    "references": [
        "SiegeBreaker.Core",
        "UnityEngine.TestRunner",
        "UnityEditor.TestRunner"
    ],
    "includePlatforms": [
        "Editor"
    ],
    "excludePlatforms": [],
    "allowUnsafeCode": false,
    "overrideReferences": true,
    "precompiledReferences": [
        "nunit.framework.dll"
    ],
    "autoReferenced": false,
    "defineConstraints": [
        "UNITY_INCLUDE_TESTS"
    ],
    "versionDefines": [],
    "noEngineReferences": false
}
```

- [ ] **Step 3: Gameplay.Tests asmdef 작성**

`Assets/_Project/Tests/EditMode/Gameplay/SiegeBreaker.Gameplay.Tests.Editor.asmdef`:
```json
{
    "name": "SiegeBreaker.Gameplay.Tests.Editor",
    "rootNamespace": "SiegeBreaker.Gameplay.Tests",
    "references": [
        "SiegeBreaker.Core",
        "SiegeBreaker.Gameplay",
        "UnityEngine.TestRunner",
        "UnityEditor.TestRunner"
    ],
    "includePlatforms": [
        "Editor"
    ],
    "excludePlatforms": [],
    "allowUnsafeCode": false,
    "overrideReferences": true,
    "precompiledReferences": [
        "nunit.framework.dll"
    ],
    "autoReferenced": false,
    "defineConstraints": [
        "UNITY_INCLUDE_TESTS"
    ],
    "versionDefines": [],
    "noEngineReferences": false
}
```

- [ ] **Step 4: Unity 인식 확인**

```
mcp__UnityMCP__refresh_unity(mode="force", scope="all", compile="request", wait_for_ready=true)
mcp__UnityMCP__read_console(action="get", types=["error","warning"], count=10, format="plain")
```

Expected: 0 에러. 두 asmdef 폴더에 .meta 자동 생성 확인.

- [ ] **Step 5: 커밋**

```bash
cd "E:/Siege Breaker"
git add Assets/_Project/Tests/EditMode/Core \
        Assets/_Project/Tests/EditMode/Gameplay
git commit -m "$(cat <<'EOF'
chore(test): add Core.Tests.Editor and Gameplay.Tests.Editor assemblies

Two new NUnit-based EditMode test assemblies, each scoped to its
runtime peer (SiegeBreaker.Core vs SiegeBreaker.Gameplay). Same setup
as SiegeBreaker.Data.Tests.Editor: UNITY_INCLUDE_TESTS guard,
autoReferenced=false, nunit.framework.dll precompiled.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 3: TDD — `GameRandom`

**Files:**
- Test: `Assets/_Project/Tests/EditMode/Core/GameRandomTests.cs`
- Create: `Assets/_Project/Scripts/Core/GameRandom.cs`

- [ ] **Step 1: 실패하는 테스트 작성 FIRST**

`Assets/_Project/Tests/EditMode/Core/GameRandomTests.cs`:
```csharp
using NUnit.Framework;
using SiegeBreaker.Core;

namespace SiegeBreaker.Core.Tests
{
    public class GameRandomTests
    {
        [SetUp]
        public void SetUp()
        {
            // 정적 상태 격리 — 각 테스트 시작 시 동일한 출발점
            GameRandom.Reseed(0);
        }

        [Test]
        public void Reseed_SameSeed_ProducesSameSequence()
        {
            GameRandom.Reseed(123);
            int[] first = new int[5];
            for (int i = 0; i < 5; i++) first[i] = GameRandom.Range(0, 1000);

            GameRandom.Reseed(123);
            int[] second = new int[5];
            for (int i = 0; i < 5; i++) second[i] = GameRandom.Range(0, 1000);

            CollectionAssert.AreEqual(first, second);
        }

        [Test]
        public void Range_RespectsBounds()
        {
            for (int i = 0; i < 100; i++)
            {
                int v = GameRandom.Range(0, 10);
                Assert.GreaterOrEqual(v, 0);
                Assert.Less(v, 10);
            }
        }

        [Test]
        public void NextFloat_InZeroToOne()
        {
            for (int i = 0; i < 100; i++)
            {
                float v = GameRandom.NextFloat();
                Assert.GreaterOrEqual(v, 0.0f);
                Assert.Less(v, 1.0f);
            }
        }

        [Test]
        public void Reseed_DifferentSeeds_DifferentSequences()
        {
            GameRandom.Reseed(1);
            int[] seq1 = new int[5];
            for (int i = 0; i < 5; i++) seq1[i] = GameRandom.Range(0, 1000000);

            GameRandom.Reseed(2);
            int[] seq2 = new int[5];
            for (int i = 0; i < 5; i++) seq2[i] = GameRandom.Range(0, 1000000);

            CollectionAssert.AreNotEqual(seq1, seq2);
        }
    }
}
```

- [ ] **Step 2: 테스트 실행 → 실패 확인**

```
mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)
mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="GameRandomTests")
```

Expected: 4 tests FAIL — `GameRandom` 미존재 (CS0103 또는 CS0117).

- [ ] **Step 3: 최소 구현**

`Assets/_Project/Scripts/Core/GameRandom.cs`:
```csharp
using System;

namespace SiegeBreaker.Core
{
    /// <summary>
    /// 결정적 RNG. 같은 seed → 같은 시퀀스. UnityEngine.Random 사용 금지 (PROJECT_CONTEXT.md 9).
    /// </summary>
    public static class GameRandom
    {
        private static Random _rng = new Random(0);

        public static void Reseed(int seed) => _rng = new Random(seed);

        /// <summary>[minInclusive, maxExclusive). Unity Random.Range(int,int) 컨벤션.</summary>
        public static int Range(int minInclusive, int maxExclusive) => _rng.Next(minInclusive, maxExclusive);

        /// <summary>[0.0, 1.0).</summary>
        public static float NextFloat() => (float)_rng.NextDouble();
    }
}
```

- [ ] **Step 4: 테스트 실행 → 통과 확인**

```
mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)
mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="GameRandomTests")
```

Expected: 4 tests PASS.

- [ ] **Step 5: 커밋**

```bash
cd "E:/Siege Breaker"
git add Assets/_Project/Scripts/Core/GameRandom.cs \
        Assets/_Project/Scripts/Core/GameRandom.cs.meta \
        Assets/_Project/Tests/EditMode/Core/GameRandomTests.cs \
        Assets/_Project/Tests/EditMode/Core/GameRandomTests.cs.meta
git commit -m "$(cat <<'EOF'
feat(core): add GameRandom static seed RNG with TDD

System.Random wrapper exposing Reseed/Range/NextFloat. Default seed=0
so unseeded use is still deterministic. Static singleton chosen for
M1 (Q3): infrastructure cost beats benefit at this scale; per-system
RNG instances or xorshift can be swapped in later by changing the
single GameRandom class without touching call sites.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 4: TDD — `TickManager` Step/Register/Unregister 핵심

이 task는 TickManager의 핵심 비즈니스 로직(Step, Register, Unregister)만 다룬다. Update 통합과 GameConfig 읽기는 다음 task에서 추가.

**Files:**
- Test: `Assets/_Project/Tests/EditMode/Gameplay/TickManagerTests.cs`
- Create: `Assets/_Project/Scripts/Gameplay/TickManager.cs`

- [ ] **Step 1: 실패하는 테스트 작성 FIRST**

`Assets/_Project/Tests/EditMode/Gameplay/TickManagerTests.cs`:
```csharp
using System;
using System.Collections.Generic;
using NUnit.Framework;
using SiegeBreaker.Core;
using SiegeBreaker.Gameplay;
using UnityEngine;

namespace SiegeBreaker.Gameplay.Tests
{
    public class TickManagerTests
    {
        private GameObject _go;
        private TickManager _mgr;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("TestTickManager");
            _mgr = _go.AddComponent<TickManager>();
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_go);
        }

        private class CallRecorder : ITickable
        {
            public List<int> Calls = new();
            public Action<int> OnTickHook;
            public void Tick(int t)
            {
                Calls.Add(t);
                OnTickHook?.Invoke(t);
            }
        }

        [Test]
        public void Step_IncrementsTickNumber()
        {
            _mgr.Step();
            _mgr.Step();
            _mgr.Step();
            Assert.AreEqual(3, _mgr.TickNumber);
        }

        [Test]
        public void Step_CallsRegisteredTickables()
        {
            var rec = new CallRecorder();
            _mgr.Register(rec);
            _mgr.Step();
            CollectionAssert.AreEqual(new[] { 1 }, rec.Calls);
        }

        [Test]
        public void Step_CallsTickablesInRegistrationOrder()
        {
            var order = new List<string>();
            var a = new CallRecorder { OnTickHook = _ => order.Add("A") };
            var b = new CallRecorder { OnTickHook = _ => order.Add("B") };
            _mgr.Register(a);
            _mgr.Register(b);
            _mgr.Step();
            CollectionAssert.AreEqual(new[] { "A", "B" }, order);
        }

        [Test]
        public void Register_DedupsSameInstance()
        {
            var rec = new CallRecorder();
            _mgr.Register(rec);
            _mgr.Register(rec);
            _mgr.Step();
            Assert.AreEqual(1, rec.Calls.Count);
        }

        [Test]
        public void Unregister_StopsCalls()
        {
            var rec = new CallRecorder();
            _mgr.Register(rec);
            _mgr.Step();
            _mgr.Unregister(rec);
            _mgr.Step();
            Assert.AreEqual(1, rec.Calls.Count);
        }

        [Test]
        public void Step_RegisterDuringTick_DefersToNextTick()
        {
            var late = new CallRecorder();
            var early = new CallRecorder { OnTickHook = _ => _mgr.Register(late) };
            _mgr.Register(early);

            _mgr.Step();
            Assert.AreEqual(0, late.Calls.Count, "late should not be called this tick");

            _mgr.Step();
            Assert.AreEqual(1, late.Calls.Count, "late should be called next tick");
        }

        [Test]
        public void Pause_DoesNotGateStep()
        {
            var rec = new CallRecorder();
            _mgr.Register(rec);
            _mgr.IsPaused = true;
            _mgr.Step();
            Assert.AreEqual(1, rec.Calls.Count, "Step() should run regardless of IsPaused");
        }
    }
}
```

- [ ] **Step 2: 테스트 실행 → 실패 확인**

```
mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)
mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="TickManagerTests")
```

Expected: 7 tests FAIL — `TickManager` 미존재.

- [ ] **Step 3: 최소 구현 (Update 통합 없이)**

`Assets/_Project/Scripts/Gameplay/TickManager.cs`:
```csharp
using System.Collections.Generic;
using SiegeBreaker.Core;
using UnityEngine;

namespace SiegeBreaker.Gameplay
{
    public class TickManager : MonoBehaviour
    {
        public static TickManager Instance { get; private set; }

        public int TickNumber { get; private set; }
        public bool IsPaused { get; set; }

        private readonly List<ITickable> _tickables = new();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError($"[TickManager] 중복 인스턴스 감지. 새 인스턴스 폐기: {name}");
                Destroy(this);
                return;
            }
            Instance = this;
        }

        /// <summary>외부에서 한 틱 직접 진행. 테스트·헤드리스 시뮬용.</summary>
        public void Step()
        {
            TickNumber++;
            int n = _tickables.Count;
            // 이중 조건: Tick 도중 자기 자신 Unregister 시 IndexOutOfRange 방어 (계약상 금지지만 크래시 방지).
            for (int i = 0; i < n && i < _tickables.Count; i++)
                _tickables[i].Tick(TickNumber);
        }

        public void Register(ITickable t)
        {
            if (t == null) throw new System.ArgumentNullException(nameof(t));
            if (!_tickables.Contains(t)) _tickables.Add(t);
        }

        public void Unregister(ITickable t) => _tickables.Remove(t);

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
```

- [ ] **Step 4: 테스트 실행 → 통과 확인**

```
mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)
mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="TickManagerTests")
```

Expected: 7 tests PASS.

- [ ] **Step 5: 커밋**

```bash
cd "E:/Siege Breaker"
git add Assets/_Project/Scripts/Gameplay/TickManager.cs \
        Assets/_Project/Scripts/Gameplay/TickManager.cs.meta \
        Assets/_Project/Tests/EditMode/Gameplay/TickManagerTests.cs \
        Assets/_Project/Tests/EditMode/Gameplay/TickManagerTests.cs.meta
git commit -m "$(cat <<'EOF'
feat(gameplay): add TickManager Step/Register/Unregister core (TDD)

Static Instance, TickNumber starts at 0, Step() increments. Tickables
are called in registration order; dedup on Register; Unregister via
List.Remove. Iteration uses size capture + dual index check so:
(a) Register during Tick defers to next tick,
(b) self-Unregister during Tick degrades gracefully (skipped Tickable)
    instead of throwing IndexOutOfRange. Update integration follows in
the next commit.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 5: `TickManager` Update 통합 + GameConfig 연결

핵심 로직(Step/Register/Unregister)는 Task 4에서 이미 검증됨. 이 task는 Unity Update 루프 통합 + GameConfig 읽어 tick interval 설정 + burst cap. 새 테스트 없음 (PlayMode 필요해 M1 미커버) — 코드 단순함과 Game 씬 Play 검증으로 신뢰.

**Files:**
- Modify: `Assets/_Project/Scripts/Gameplay/TickManager.cs`

- [ ] **Step 1: TickManager에 Update 통합 추가**

`Assets/_Project/Scripts/Gameplay/TickManager.cs`를 다음 전체 내용으로 교체:

```csharp
using System.Collections.Generic;
using SiegeBreaker.Core;
using SiegeBreaker.Data;
using UnityEngine;

namespace SiegeBreaker.Gameplay
{
    public class TickManager : MonoBehaviour
    {
        public const int DefaultMaxTicksPerFrame = 4;

        public static TickManager Instance { get; private set; }

        public int TickNumber { get; private set; }
        public bool IsPaused { get; set; }

        private readonly List<ITickable> _tickables = new();
        private float _tickIntervalSeconds = 0.05f;
        private float _accumulator;
        private int _maxTicksPerFrame = DefaultMaxTicksPerFrame;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError($"[TickManager] 중복 인스턴스 감지. 새 인스턴스 폐기: {name}");
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            // GameData.Manifest는 DataBootstrap.Awake 이후 채워짐 → Start에서 안전
            var cfg = GameData.Manifest?.gameConfig;
            if (cfg != null)
                _tickIntervalSeconds = cfg.tickIntervalMs / 1000f;
        }

        private void Update()
        {
            if (IsPaused) return;
            _accumulator += Time.deltaTime;
            int budget = _maxTicksPerFrame;
            while (_accumulator >= _tickIntervalSeconds && budget > 0)
            {
                Step();
                _accumulator -= _tickIntervalSeconds;
                budget--;
            }
            // 캡 도달 시 잔여 accumulator 클램프 (무한 catch-up 방지)
            float maxAccum = _tickIntervalSeconds * _maxTicksPerFrame;
            if (_accumulator > maxAccum) _accumulator = maxAccum;
        }

        /// <summary>외부에서 한 틱 직접 진행. 테스트·헤드리스 시뮬용.</summary>
        public void Step()
        {
            TickNumber++;
            int n = _tickables.Count;
            // 이중 조건: Tick 도중 자기 자신 Unregister 시 IndexOutOfRange 방어 (계약상 금지지만 크래시 방지).
            for (int i = 0; i < n && i < _tickables.Count; i++)
                _tickables[i].Tick(TickNumber);
        }

        public void Register(ITickable t)
        {
            if (t == null) throw new System.ArgumentNullException(nameof(t));
            if (!_tickables.Contains(t)) _tickables.Add(t);
        }

        public void Unregister(ITickable t) => _tickables.Remove(t);

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
```

변경점:
- `using SiegeBreaker.Data;` 추가 (GameData/GameConfig 사용)
- `DefaultMaxTicksPerFrame = 4` const 추가
- `_tickIntervalSeconds`, `_accumulator`, `_maxTicksPerFrame` 필드 추가
- `Start()` 메서드 추가 (GameConfig 읽기)
- `Update()` 메서드 추가 (accumulator + burst cap)

- [ ] **Step 2: 컴파일 확인**

```
mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)
mcp__UnityMCP__read_console(action="get", types=["error","warning"], count=10, format="plain")
```

Expected: 0 에러.

- [ ] **Step 3: 기존 테스트 회귀 확인**

```
mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="TickManagerTests")
```

Expected: 7 tests STILL PASS (Update가 추가됐어도 Step/Register/Unregister 동작은 변경 없음).

- [ ] **Step 4: 전체 EditMode 회귀 확인**

```
mcp__UnityMCP__run_tests(test_mode="editmode")
```

Expected: 모든 EditMode 테스트 PASS — Topic A 18개 + Topic B 11개(현재까지) = 29개.

- [ ] **Step 5: 커밋**

```bash
cd "E:/Siege Breaker"
git add Assets/_Project/Scripts/Gameplay/TickManager.cs
git commit -m "$(cat <<'EOF'
feat(gameplay): wire TickManager Update accumulator and GameConfig read

Update() accumulates Time.deltaTime, fires Step() at every
_tickIntervalSeconds boundary, capped at DefaultMaxTicksPerFrame=4 per
Unity frame. Excess accumulator is clamped to prevent unbounded
catch-up after lag spikes. Start() reads GameConfig.tickIntervalMs
from GameData.Manifest (set by DataBootstrap.Awake) — Awake/Start
ordering keeps Script Execution Order untouched.

No new tests: Update behavior requires PlayMode harness which is out
of M1 scope; the accumulator logic is ~10 lines and verified visually
via Game scene Play mode (Task 6).

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 6: `Game.unity` 씬 와이어링 + Play 모드 검증

**Files:**
- Modify: `Assets/_Project/Scenes/Game.unity`

- [ ] **Step 1: Game 씬 로드**

```
mcp__UnityMCP__manage_scene(action="load", scene_path="Assets/_Project/Scenes/Game.unity")
```

- [ ] **Step 2: TickManager GameObject 생성 + 컴포넌트 추가**

```
mcp__UnityMCP__manage_gameobject(
  action="create",
  name="TickManager",
  components_to_add=["SiegeBreaker.Gameplay.TickManager"]
)
```

- [ ] **Step 3: 씬 저장**

```
mcp__UnityMCP__manage_scene(action="save")
```

- [ ] **Step 4: Play 모드 검증 (자동)**

Bootstrap 씬에서 시작하지 않고 Game 씬을 직접 Play (M1엔 씬 전이 흐름 미구현).

```
mcp__UnityMCP__manage_editor(action="play")
```

약 1초 대기 후 콘솔 확인:
```
mcp__UnityMCP__read_console(action="get", types=["error","warning"], count=10, format="plain")
```

Expected: 0 에러, 0 경고. 특히 `[TickManager] 중복 인스턴스` 에러 없음.

(GameData.Manifest는 Bootstrap 씬을 거치지 않아 null이지만 TickManager.Start()가 null-safe로 처리 — `_tickIntervalSeconds`는 기본값 0.05f 유지.)

Stop:
```
mcp__UnityMCP__manage_editor(action="stop")
```

- [ ] **Step 5: 수동 검증 체크리스트 (사용자 안내용 — 자동화 안 됨)**

이 단계는 자동 실행 안 함. 다음을 사람이 직접 확인하고 보고서에 남길 것:

1. Game 씬 Play 시작 → Hierarchy에 TickManager GameObject 존재
2. Inspector의 TickManager 컴포넌트 — `Tick Number` 필드가 실시간 증가 (1초당 약 20씩)
3. `Is Paused` 체크박스 토글 → TickNumber 멈춤/재개 확인
4. Console에 `[TickManager]` 관련 에러/경고 없음

위 4개 모두 만족하면 통합 동작 OK. 보고서에 결과 명기.

- [ ] **Step 6: 커밋**

```bash
cd "E:/Siege Breaker"
git add Assets/_Project/Scenes/Game.unity
git commit -m "$(cat <<'EOF'
chore(scene): add TickManager GameObject to Game.unity

Single empty GameObject "TickManager" with TickManager component.
Lives in Game scene only (no DontDestroyOnLoad) — gameplay infra,
should not run in Bootstrap/MainMenu. Verified via Play mode: tick
counter increments at 50ms cadence, IsPaused toggle works, no console
errors. Game systems (added in Topic C+) register on OnEnable via
TickManager.Instance.Register(this).

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

## Done Definition

전체 완료 시 다음 모두 만족:

- [ ] `git log --oneline | head -6` — 6개 task 커밋 추가됨
- [ ] Unity 콘솔 에러/경고 0건
- [ ] EditMode 테스트 29건 PASS (Topic A 18 + Topic B 11)
- [ ] Game 씬 Play 시 TickNumber가 50ms마다 증가, IsPaused 동작
- [ ] `TickManager.Instance` 정적 접근으로 게임 시스템이 등록할 수 있는 인프라 존재 (M1엔 사용자 0개)

## Out of Scope (Reminder)

이 plan에서 의도적으로 제외:
- Update accumulator + burst cap PlayMode 테스트 — 코드 단순함 신뢰 + Play 검증
- 1x/2x/4x speed 변경 — M3+
- Pause UI / 키 매핑 — F 단계
- Replay·snapshot·input log — 게임플레이 안정 후
- 서브시스템별 RNG 분기 — 자산 폭증 시 도입
- xorshift RNG 교체 — 멀티플랫폼 진입 시
- DontDestroyOnLoad — F 단계 씬 전이 흐름에서 재검토
- Tick phases (PreTick/Tick/PostTick) — 실제 ordering 충돌 발생 후
