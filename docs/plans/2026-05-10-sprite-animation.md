# 스프라이트 애니메이션 시스템 구현 계획 (주제 E)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Spec(`docs/specs/2026-05-10-sprite-animation-design.md`)대로 스프라이트 애니메이션 시스템 구축 — `MotionType` enum, `MotionRange` struct, `MotionConfig`/`UnitSpriteSet` SO, `UnitAnimator` MonoBehaviour + UnitData/DataManifest 통합 + 12 EditMode 테스트.

**Architecture:** Data 어셈블리에 5개(enum 추가, struct, 2 SO, 2 SO 수정), Gameplay 어셈블리에 1개(UnitAnimator MonoBehaviour with `ITickable`). UnitAnimator는 Inspector나 런타임 `Configure(...)` 둘 다 지원. 1 tick = 1 frame (50ms). M1엔 실제 스프라이트 자산 0개.

**Tech Stack:** Unity 6000.2.7f2, C# .NET Standard 2.1, NUnit (EditMode), Unity MCP.

**Spec 참조:** `docs/specs/2026-05-10-sprite-animation-design.md`

---

## Repository State Assumed at Start

- Topic A/B/C/D 모두 완료. main HEAD: `96397cf docs: add sprite animation system design spec (topic E)`
- `Assets/_Project/Scripts/Data/Enums.cs` 존재 (RaceType, JobType, TargetPriority, AttackPattern, LaneSelection)
- `Assets/_Project/Scripts/Data/UnitData.cs` 존재
- `Assets/_Project/Scripts/Data/DataManifest.cs` 존재
- 53 EditMode 테스트 모두 PASS
- Test asmdefs (Core.Tests, Gameplay.Tests, Data.Tests) 모두 존재
- Unity Editor 실행 중 가정, MCP 연결됨

---

## File Structure

**Code:**
- Modify `Assets/_Project/Scripts/Data/Enums.cs` — `MotionType` enum 추가
- Create `Assets/_Project/Scripts/Data/MotionRange.cs` — `[Serializable] struct`
- Create `Assets/_Project/Scripts/Data/MotionConfig.cs` — SO + `TryGetRange`
- Create `Assets/_Project/Scripts/Data/UnitSpriteSet.cs` — SO + `Sprite[]`
- Modify `Assets/_Project/Scripts/Data/UnitData.cs` — `spriteSet` 필드 추가
- Modify `Assets/_Project/Scripts/Data/DataManifest.cs` — `motionConfig` 필드 추가
- Create `Assets/_Project/Scripts/Gameplay/UnitAnimator.cs` — MonoBehaviour, ITickable

**테스트:**
- Create `Assets/_Project/Tests/EditMode/Data/MotionConfigTests.cs` — 4 tests
- Create `Assets/_Project/Tests/EditMode/Gameplay/UnitAnimatorTests.cs` — 8 tests

**씬·자산: 변경 없음.**

---

## Conventions

- **컴파일 검증**: `mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)` → `mcp__UnityMCP__read_console(types=["error","warning"], count=10)`
- **테스트 실행**: `mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="...")`
- **커밋**: 각 task 끝 1회. 마지막 줄 `Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>`

---

## Tasks

### Task 1: MotionType enum + MotionRange struct + UnitSpriteSet SO

기본 데이터 형식 3개. 로직 없음. 테스트 없음 (구조 정의만).

**Files:**
- Modify: `Assets/_Project/Scripts/Data/Enums.cs`
- Create: `Assets/_Project/Scripts/Data/MotionRange.cs`
- Create: `Assets/_Project/Scripts/Data/UnitSpriteSet.cs`

- [ ] **Step 1: `Enums.cs`에 MotionType 추가**

기존 `Assets/_Project/Scripts/Data/Enums.cs`의 마지막 enum (`LaneSelection`) 다음에 추가. 기존 enum들은 그대로 유지:

```csharp
    public enum MotionType
    {
        Idle = 0,
        Walk = 1,
        Attack = 2,
        Hit = 3,
        Die = 4
    }
```

- [ ] **Step 2: `MotionRange.cs` 작성**

Create `Assets/_Project/Scripts/Data/MotionRange.cs`:

```csharp
using System;

namespace SiegeBreaker.Data
{
    /// <summary>
    /// MotionConfig 내부 사용. 한 모션의 프레임 인덱스 범위 + 반복 여부.
    /// startFrame: UnitSpriteSet.frames[] 글로벌 인덱스. frameCount: 0 가능 (프레임 없음 = null sprite).
    /// </summary>
    [Serializable]
    public struct MotionRange
    {
        public MotionType type;
        public int startFrame;
        public int frameCount;
        public bool loop;
    }
}
```

- [ ] **Step 3: `UnitSpriteSet.cs` 작성**

Create `Assets/_Project/Scripts/Data/UnitSpriteSet.cs`:

```csharp
using System;
using UnityEngine;

namespace SiegeBreaker.Data
{
    [CreateAssetMenu(menuName = "SiegeBreaker/Data/Unit Sprite Set", fileName = "UnitSpriteSet_New")]
    public class UnitSpriteSet : ScriptableObject
    {
        /// <summary>모든 모션 프레임을 글로벌 순서로 일렬. 길이는 MotionConfig 기준 프레임 합계 이상.</summary>
        public Sprite[] frames = Array.Empty<Sprite>();
    }
}
```

- [ ] **Step 4: 컴파일 확인**

Use Unity MCP. Load schemas first via ToolSearch:
```
ToolSearch query="select:mcp__UnityMCP__refresh_unity,mcp__UnityMCP__read_console" max_results=2
```

Then:
- `mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)`
- `mcp__UnityMCP__read_console(action="get", types=["error","warning"], count=10, format="plain")`

Expected: 0 에러, 0 경고.

- [ ] **Step 5: 커밋**

```bash
cd "E:/Siege Breaker"
git add Assets/_Project/Scripts/Data/Enums.cs \
        Assets/_Project/Scripts/Data/MotionRange.cs \
        Assets/_Project/Scripts/Data/MotionRange.cs.meta \
        Assets/_Project/Scripts/Data/UnitSpriteSet.cs \
        Assets/_Project/Scripts/Data/UnitSpriteSet.cs.meta
git commit -m "$(cat <<'EOF'
feat(data): add MotionType enum, MotionRange struct, UnitSpriteSet SO

Foundation pieces for sprite animation. MotionType lists 5 motions
(Idle/Walk/Attack/Hit/Die) used across all units per the common
motion-index spec. MotionRange describes one motion's global frame
range + loop flag. UnitSpriteSet holds the per-unit Sprite[] indexed
by global frame number.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 2: TDD — MotionConfig SO with TryGetRange

**Files:**
- Test: `Assets/_Project/Tests/EditMode/Data/MotionConfigTests.cs`
- Create: `Assets/_Project/Scripts/Data/MotionConfig.cs`

- [ ] **Step 1: 실패하는 테스트 작성 FIRST**

Create `Assets/_Project/Tests/EditMode/Data/MotionConfigTests.cs`:

```csharp
using NUnit.Framework;
using SiegeBreaker.Data;
using UnityEngine;

namespace SiegeBreaker.Data.Tests
{
    public class MotionConfigTests
    {
        private MotionConfig _cfg;

        [SetUp]
        public void SetUp()
        {
            _cfg = ScriptableObject.CreateInstance<MotionConfig>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_cfg);
        }

        [Test]
        public void DefaultRanges_HasAllFiveMotionTypes()
        {
            Assert.AreEqual(5, _cfg.ranges.Length);
            Assert.AreEqual(MotionType.Idle,   _cfg.ranges[0].type);
            Assert.AreEqual(MotionType.Walk,   _cfg.ranges[1].type);
            Assert.AreEqual(MotionType.Attack, _cfg.ranges[2].type);
            Assert.AreEqual(MotionType.Hit,    _cfg.ranges[3].type);
            Assert.AreEqual(MotionType.Die,    _cfg.ranges[4].type);
        }

        [Test]
        public void TryGetRange_KnownType_ReturnsTrueWithRange()
        {
            _cfg.ranges = new[]
            {
                new MotionRange { type = MotionType.Idle, startFrame = 0, frameCount = 8, loop = true },
                new MotionRange { type = MotionType.Walk, startFrame = 8, frameCount = 6, loop = true },
            };
            bool ok = _cfg.TryGetRange(MotionType.Walk, out var range);
            Assert.IsTrue(ok);
            Assert.AreEqual(8, range.startFrame);
            Assert.AreEqual(6, range.frameCount);
            Assert.IsTrue(range.loop);
        }

        [Test]
        public void TryGetRange_UnknownType_ReturnsFalse()
        {
            _cfg.ranges = new[]
            {
                new MotionRange { type = MotionType.Idle, startFrame = 0, frameCount = 4, loop = true },
            };
            bool ok = _cfg.TryGetRange(MotionType.Attack, out _);
            Assert.IsFalse(ok);
        }

        [Test]
        public void TryGetRange_EmptyRanges_ReturnsFalse()
        {
            _cfg.ranges = new MotionRange[0];
            bool ok = _cfg.TryGetRange(MotionType.Idle, out _);
            Assert.IsFalse(ok);
        }
    }
}
```

- [ ] **Step 2: 테스트 실행 → 실패 확인**

```
mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)
mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="MotionConfigTests")
```

Expected: 4 tests FAIL — `MotionConfig` 미존재 (CS0246).

- [ ] **Step 3: 최소 구현**

Create `Assets/_Project/Scripts/Data/MotionConfig.cs`:

```csharp
using UnityEngine;

namespace SiegeBreaker.Data
{
    [CreateAssetMenu(menuName = "SiegeBreaker/Data/Motion Config", fileName = "MotionConfig")]
    public class MotionConfig : ScriptableObject
    {
        // 미리 라벨된 default — Inspector에서 각 슬롯의 startFrame/frameCount/loop만 채우면 됨
        public MotionRange[] ranges =
        {
            new MotionRange { type = MotionType.Idle },
            new MotionRange { type = MotionType.Walk },
            new MotionRange { type = MotionType.Attack },
            new MotionRange { type = MotionType.Hit },
            new MotionRange { type = MotionType.Die }
        };

        public bool TryGetRange(MotionType type, out MotionRange range)
        {
            for (int i = 0; i < ranges.Length; i++)
            {
                if (ranges[i].type == type)
                {
                    range = ranges[i];
                    return true;
                }
            }
            range = default;
            return false;
        }
    }
}
```

- [ ] **Step 4: 테스트 실행 → 통과 확인**

```
mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)
mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="MotionConfigTests")
```

Expected: 4 tests PASS.

- [ ] **Step 5: 커밋**

```bash
cd "E:/Siege Breaker"
git add Assets/_Project/Scripts/Data/MotionConfig.cs \
        Assets/_Project/Scripts/Data/MotionConfig.cs.meta \
        Assets/_Project/Tests/EditMode/Data/MotionConfigTests.cs \
        Assets/_Project/Tests/EditMode/Data/MotionConfigTests.cs.meta
git commit -m "$(cat <<'EOF'
feat(data): add MotionConfig SO with TryGetRange (TDD)

Single global config (one asset per project) holding MotionRange[5]
pre-labeled with Idle/Walk/Attack/Hit/Die slots — Inspector only needs
to fill startFrame/frameCount/loop. TryGetRange does linear scan
(N=5, trivial); returns false for missing types so callers can degrade
gracefully (UnitAnimator shows null sprite).

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 3: UnitData/DataManifest 필드 추가 (회귀 확인 포함)

기존 두 SO에 ref 필드 1개씩 추가. 새 테스트 없음 (단순 필드 추가). 기존 53 테스트 전부 회귀 확인.

**Files:**
- Modify: `Assets/_Project/Scripts/Data/UnitData.cs`
- Modify: `Assets/_Project/Scripts/Data/DataManifest.cs`

- [ ] **Step 1: `UnitData.cs`에 spriteSet 필드 추가**

기존 `gradeStats` 필드 다음 줄에 추가:

```csharp
        public UnitSpriteSet spriteSet;  // M1엔 null 허용 (실제 sprite 에셋 없음)
```

OnValidate는 변경하지 않음. 다른 필드도 변경하지 않음.

- [ ] **Step 2: `DataManifest.cs`에 motionConfig 필드 추가**

기존 `gameConfig` 필드 다음 줄에 추가:

```csharp
        public MotionConfig motionConfig;  // 전역 1개. M1엔 null 허용.
```

다른 필드 / 메서드 변경 없음.

- [ ] **Step 3: 컴파일 확인**

```
mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)
mcp__UnityMCP__read_console(action="get", types=["error","warning"], count=10, format="plain")
```

Expected: 0 에러. 기존 `DataManifest.asset` 자산은 새 필드를 null로 자동 deserialize (Unity 표준 동작).

- [ ] **Step 4: 전체 EditMode 회귀 확인**

```
mcp__UnityMCP__run_tests(test_mode="editmode")
```

Expected: 모든 EditMode 테스트 PASS — Topic A 18 + B 11 + C 11 + D 13 + E 4 (Task 2까지) = 57.

- [ ] **Step 5: 커밋**

```bash
cd "E:/Siege Breaker"
git add Assets/_Project/Scripts/Data/UnitData.cs \
        Assets/_Project/Scripts/Data/DataManifest.cs
git commit -m "$(cat <<'EOF'
feat(data): wire spriteSet into UnitData and motionConfig into DataManifest

Closes the deferred A-stage data integration: UnitData now references
the per-unit UnitSpriteSet (null in M1 — no sprite assets yet),
DataManifest references the global MotionConfig (null in M1). Existing
DataManifest.asset auto-migrates: new field deserializes as null on
next domain reload.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 4: TDD — UnitAnimator MonoBehaviour

**Files:**
- Test: `Assets/_Project/Tests/EditMode/Gameplay/UnitAnimatorTests.cs`
- Create: `Assets/_Project/Scripts/Gameplay/UnitAnimator.cs`

- [ ] **Step 1: 실패하는 테스트 작성 FIRST**

Create `Assets/_Project/Tests/EditMode/Gameplay/UnitAnimatorTests.cs`:

```csharp
using NUnit.Framework;
using SiegeBreaker.Data;
using SiegeBreaker.Gameplay;
using UnityEngine;

namespace SiegeBreaker.Gameplay.Tests
{
    public class UnitAnimatorTests
    {
        private GameObject _go;
        private SpriteRenderer _renderer;
        private UnitAnimator _animator;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("TestAnimator");
            _renderer = _go.AddComponent<SpriteRenderer>();
            _animator = _go.AddComponent<UnitAnimator>();
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_go);
        }

        // 헬퍼
        private static MotionConfig MakeConfig(params MotionRange[] ranges)
        {
            var cfg = ScriptableObject.CreateInstance<MotionConfig>();
            cfg.ranges = ranges;
            return cfg;
        }

        private static UnitSpriteSet MakeSpriteSet(int frameCount)
        {
            var set = ScriptableObject.CreateInstance<UnitSpriteSet>();
            set.frames = new Sprite[frameCount];
            for (int i = 0; i < frameCount; i++)
                set.frames[i] = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.zero);
            return set;
        }

        [Test]
        public void PlayMotion_SetsFrameZeroAndShowsFirstSprite()
        {
            var cfg = MakeConfig(new MotionRange { type = MotionType.Idle, startFrame = 0, frameCount = 3, loop = true });
            var set = MakeSpriteSet(3);
            _animator.Configure(_renderer, cfg, set);

            _animator.PlayMotion(MotionType.Idle);

            Assert.AreEqual(MotionType.Idle, _animator.CurrentMotion);
            Assert.AreEqual(0, _animator.CurrentFrameInMotion);
            Assert.AreSame(set.frames[0], _renderer.sprite);
        }

        [Test]
        public void Tick_LoopMotion_AdvancesFrame()
        {
            var cfg = MakeConfig(new MotionRange { type = MotionType.Walk, startFrame = 0, frameCount = 3, loop = true });
            var set = MakeSpriteSet(3);
            _animator.Configure(_renderer, cfg, set);
            _animator.PlayMotion(MotionType.Walk);

            _animator.Tick(1);

            Assert.AreEqual(1, _animator.CurrentFrameInMotion);
            Assert.AreSame(set.frames[1], _renderer.sprite);
        }

        [Test]
        public void Tick_LoopMotion_WrapsToZero()
        {
            var cfg = MakeConfig(new MotionRange { type = MotionType.Walk, startFrame = 0, frameCount = 3, loop = true });
            var set = MakeSpriteSet(3);
            _animator.Configure(_renderer, cfg, set);
            _animator.PlayMotion(MotionType.Walk);

            _animator.Tick(1); // → 1
            _animator.Tick(2); // → 2
            _animator.Tick(3); // → wrap to 0

            Assert.AreEqual(0, _animator.CurrentFrameInMotion);
            Assert.AreSame(set.frames[0], _renderer.sprite);
        }

        [Test]
        public void Tick_NonLoopMotion_HoldsLastFrame()
        {
            var cfg = MakeConfig(new MotionRange { type = MotionType.Attack, startFrame = 0, frameCount = 3, loop = false });
            var set = MakeSpriteSet(3);
            _animator.Configure(_renderer, cfg, set);
            _animator.PlayMotion(MotionType.Attack);

            _animator.Tick(1); // → 1
            _animator.Tick(2); // → 2 (last)
            _animator.Tick(3); // → still 2 (hold)
            _animator.Tick(4); // → still 2 (hold)
            _animator.Tick(5); // → still 2 (hold)

            Assert.AreEqual(2, _animator.CurrentFrameInMotion);
            Assert.AreSame(set.frames[2], _renderer.sprite);
        }

        [Test]
        public void PlayMotion_SameMotion_ResetsToFrameZero()
        {
            var cfg = MakeConfig(new MotionRange { type = MotionType.Idle, startFrame = 0, frameCount = 4, loop = true });
            var set = MakeSpriteSet(4);
            _animator.Configure(_renderer, cfg, set);
            _animator.PlayMotion(MotionType.Idle);
            _animator.Tick(1);
            _animator.Tick(2);
            Assert.AreEqual(2, _animator.CurrentFrameInMotion);

            _animator.PlayMotion(MotionType.Idle); // 같은 모션 재호출

            Assert.AreEqual(0, _animator.CurrentFrameInMotion);
            Assert.AreSame(set.frames[0], _renderer.sprite);
        }

        [Test]
        public void SetFacing_TogglesFlipX()
        {
            _animator.Configure(_renderer, null, null);

            _animator.SetFacing(true);
            Assert.IsFalse(_renderer.flipX);

            _animator.SetFacing(false);
            Assert.IsTrue(_renderer.flipX);
        }

        [Test]
        public void Tick_GlobalIndexOutOfRange_NullSprite()
        {
            // startFrame=5, frameCount=3 → 인덱스 5,6,7 필요. spriteSet 길이 2면 모두 범위 초과.
            var cfg = MakeConfig(new MotionRange { type = MotionType.Idle, startFrame = 5, frameCount = 3, loop = true });
            var set = MakeSpriteSet(2);
            _animator.Configure(_renderer, cfg, set);
            _animator.PlayMotion(MotionType.Idle);

            Assert.IsNull(_renderer.sprite, "PlayMotion 직후 frame 0 = globalIdx 5, set 길이 2 → null");

            _animator.Tick(1);
            Assert.IsNull(_renderer.sprite);
        }

        [Test]
        public void UpdateSprite_NullConfig_NullSprite()
        {
            // 시작 sprite 설정 후 null로 재설정 시 sprite null
            var cfg = MakeConfig(new MotionRange { type = MotionType.Idle, startFrame = 0, frameCount = 1, loop = true });
            var set = MakeSpriteSet(1);
            _animator.Configure(_renderer, cfg, set);
            _animator.PlayMotion(MotionType.Idle);
            Assert.IsNotNull(_renderer.sprite); // sanity: 정상 표시 중

            _animator.Configure(_renderer, null, null);
            _animator.PlayMotion(MotionType.Idle); // null config로 재호출

            Assert.IsNull(_renderer.sprite);
        }
    }
}
```

- [ ] **Step 2: 테스트 실행 → 실패 확인**

```
mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)
mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="UnitAnimatorTests")
```

Expected: 8 tests FAIL — `UnitAnimator` 미존재 (CS0246).

- [ ] **Step 3: 최소 구현**

Create `Assets/_Project/Scripts/Gameplay/UnitAnimator.cs`:

```csharp
using SiegeBreaker.Core;
using SiegeBreaker.Data;
using UnityEngine;

namespace SiegeBreaker.Gameplay
{
    /// <summary>
    /// 스프라이트 프레임 애니메이션 재생. ITickable로 TickManager에 등록 — 1 tick (50ms) = 1 frame.
    /// MotionConfig + UnitSpriteSet 참조해 글로벌 인덱스 변환.
    /// </summary>
    public class UnitAnimator : MonoBehaviour, ITickable
    {
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private MotionConfig _motionConfig;
        [SerializeField] private UnitSpriteSet _spriteSet;

        public MotionType CurrentMotion { get; private set; } = MotionType.Idle;
        public int CurrentFrameInMotion { get; private set; }

        private void OnEnable()
        {
            TickManager.Instance?.Register(this);
            UpdateSprite();
        }

        private void OnDisable()
        {
            if (TickManager.Instance != null)
                TickManager.Instance.Unregister(this);
        }

        /// <summary>테스트 + 런타임 spawn 코드용. ref 주입.</summary>
        public void Configure(SpriteRenderer renderer, MotionConfig config, UnitSpriteSet spriteSet)
        {
            _renderer = renderer;
            _motionConfig = config;
            _spriteSet = spriteSet;
        }

        /// <summary>모션 변경 + frame 0으로 리셋. 같은 모션 호출도 리셋.</summary>
        public void PlayMotion(MotionType motion)
        {
            CurrentMotion = motion;
            CurrentFrameInMotion = 0;
            UpdateSprite();
        }

        /// <summary>방향 설정. faceRight=false → SpriteRenderer.flipX=true (좌우 반전).</summary>
        public void SetFacing(bool faceRight)
        {
            if (_renderer != null)
                _renderer.flipX = !faceRight;
        }

        public void Tick(int tickNumber)
        {
            Advance();
            UpdateSprite();
        }

        private void Advance()
        {
            if (_motionConfig == null) return;
            if (!_motionConfig.TryGetRange(CurrentMotion, out var range)) return;
            if (range.frameCount == 0) return;

            CurrentFrameInMotion++;
            if (CurrentFrameInMotion >= range.frameCount)
            {
                if (range.loop)
                    CurrentFrameInMotion = 0;
                else
                    CurrentFrameInMotion = range.frameCount - 1;  // hold last
            }
        }

        private void UpdateSprite()
        {
            if (_renderer == null) return;
            if (_motionConfig == null || _spriteSet == null)
            {
                _renderer.sprite = null;
                return;
            }
            if (!_motionConfig.TryGetRange(CurrentMotion, out var range))
            {
                _renderer.sprite = null;
                return;
            }
            int globalIdx = range.startFrame + CurrentFrameInMotion;
            _renderer.sprite = (globalIdx >= 0 && globalIdx < _spriteSet.frames.Length)
                ? _spriteSet.frames[globalIdx]
                : null;
        }
    }
}
```

- [ ] **Step 4: 테스트 실행 → 통과 확인**

```
mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)
mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="UnitAnimatorTests")
```

Expected: 8 tests PASS.

- [ ] **Step 5: 전체 EditMode 회귀 확인**

```
mcp__UnityMCP__run_tests(test_mode="editmode")
```

Expected: 모든 EditMode 테스트 PASS — Topic A 18 + B 11 + C 11 + D 13 + E 12 = 65.

- [ ] **Step 6: 커밋**

```bash
cd "E:/Siege Breaker"
git add Assets/_Project/Scripts/Gameplay/UnitAnimator.cs \
        Assets/_Project/Scripts/Gameplay/UnitAnimator.cs.meta \
        Assets/_Project/Tests/EditMode/Gameplay/UnitAnimatorTests.cs \
        Assets/_Project/Tests/EditMode/Gameplay/UnitAnimatorTests.cs.meta
git commit -m "$(cat <<'EOF'
feat(gameplay): add UnitAnimator MonoBehaviour with TDD

ITickable-based, 1 tick (50ms) = 1 frame. PlayMotion resets to frame 0
and shows sprite immediately; Tick advances and re-renders. Loop
motions wrap; non-loop motions hold the last frame. Configure() sets
refs at runtime (Inspector also works via [SerializeField]). All null
cases (no renderer, no config, no spriteSet, missing motion, index OOB)
gracefully resolve to renderer.sprite = null per spec.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

## Done Definition

전체 완료 시 다음 모두 만족:

- [ ] `git log --oneline | head -4` — 4개 task 커밋 추가됨
- [ ] Unity 콘솔 에러/경고 0건
- [ ] EditMode 테스트 65건 PASS (Topic A 18 + B 11 + C 11 + D 13 + E 12)
- [ ] `MotionConfig.asset` / `UnitSpriteSet_*.asset` 자산 미생성 (M1 의도)
- [ ] DataManifest.asset의 motionConfig 필드 = null (자산 미생성이라 자연스러움)

## Out of Scope (Reminder)

이 plan에서 의도적으로 제외:
- 실제 스프라이트 자산 — 사용자가 향후 직접 생성
- 플레이스홀더 색상 사각형 — 게임 객체 spawn 시스템 없어 사용 못 함
- MotionConfig.asset / UnitSpriteSet_*.asset 생성 — 자산 작업 시점에
- 가변 frameDuration — M2+
- 애니메이션 이벤트 콜백 — 전투 시스템과 함께
- 씬 와이어링 — UnitAnimator는 spawn된 GameObject에 부착 (M1 spawn 시스템 없음)
