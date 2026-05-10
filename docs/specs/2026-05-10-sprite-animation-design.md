# 스프라이트 애니메이션 시스템 설계 (주제 E)

**작성일**: 2026-05-10
**대상 마일스톤**: M1 (3×3 보드, 1종족 × 3직업 × 3등급, 사거리 단순화)
**선행 의존**: 주제 A (M1 데이터 레이어), 주제 B (`ITickable`)

---

## 결정 이력

### Q1. 스코프
- **옵션**: (1) 시스템 골격만 / (2) + UnitData/DataManifest 통합 / (3) + 플레이스홀더 sprite 자산
- **선택**: **(2) 시스템 + 데이터 통합**
- **근거**: A에서 deferred됐던 `UnitData.spriteSet` / `DataManifest.motionConfig` 마무리 — 데이터 모델 닫음. (3) 플레이스홀더는 게임 객체 spawn 시스템이 없어 시각 데모 의미 없음. 자산 추가는 디자이너 작업 영역 (1인 개발자가 향후 직접).

### Q2. MotionConfig & UnitSpriteSet 구조
- **옵션**: (a) Per-motion `Sprite[]` 5개 필드 / (b) 단일 글로벌 `Sprite[]` (스펙 명시) / (c) Dictionary
- **선택**: **(b) 단일 글로벌 배열**
- **근거**: 스펙 "공통 모션 인덱스 매핑" 명시. SO 직렬화 자연스러움. 1인 개발이라 통일성 유지 부담 적음.

### Q3. UnitAnimator 프레임 진행 방식
- **옵션**: (a) ITickable / (b) Update + Time.deltaTime / (c) per-motion frameDuration
- **선택**: **(a) ITickable, 1 tick = 1 frame (50ms)**
- **근거**: 결정적 시뮬레이션 원칙(B) 일관. 50ms × 8프레임 = 400ms walk cycle 자연스러움. Pause/Speed 변경(M3+) 자동 연동. 20 fps 캡은 추후 필요 시 (b)/(c)로 상향.

---

## 디자인

### Section 1: 아키텍처 개요 (✅ 합의됨)

5개 컴포넌트 + 2개 기존 SO 수정:

```
SiegeBreaker.Data
├── Enums.cs (수정)              + MotionType
├── MotionRange.cs (신규)         struct
├── MotionConfig.cs (신규)        SO + TryGetRange
├── UnitSpriteSet.cs (신규)       SO + frames[]
├── UnitData.cs (수정)           + spriteSet
└── DataManifest.cs (수정)       + motionConfig

SiegeBreaker.Gameplay
└── UnitAnimator.cs (신규)        MonoBehaviour, ITickable
```

데이터 흐름:
```
UnitData.spriteSet → UnitSpriteSet.frames[]   (per unit)
DataManifest.motionConfig → MotionConfig       (전역 1개)
                  ↓
GameObject + UnitAnimator (game spawn 시 - M3+)
  ├─ _renderer = SpriteRenderer
  ├─ _motionConfig = GameData.Manifest.motionConfig
  └─ _spriteSet = unitData.spriteSet
                  ↓
TickManager.Tick → UnitAnimator.Tick(int)
                  ↓
_renderer.sprite = _spriteSet.frames[globalIdx] (또는 null)
```

핵심 결정:
- MotionConfig는 전역 1개 (DataManifest ref)
- UnitSpriteSet은 유닛별 (UnitData ref)
- UnitAnimator는 ITickable, 1 tick = 1 frame
- One-shot은 마지막 프레임 holding
- Missing sprite → null (스펙)

### Section 2: 데이터 클래스 상세 (✅ 합의됨)

#### `Enums.cs` 수정 — `MotionType` 추가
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

#### `MotionRange.cs` (신규)
```csharp
using System;

namespace SiegeBreaker.Data
{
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

#### `MotionConfig.cs` (신규)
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

#### `UnitSpriteSet.cs` (신규)
```csharp
using System;
using UnityEngine;

namespace SiegeBreaker.Data
{
    [CreateAssetMenu(menuName = "SiegeBreaker/Data/Unit Sprite Set", fileName = "UnitSpriteSet_New")]
    public class UnitSpriteSet : ScriptableObject
    {
        public Sprite[] frames = Array.Empty<Sprite>();
    }
}
```

#### `UnitData.cs` 수정 — `spriteSet` 필드 추가
`gradeStats` 필드 다음에:
```csharp
public UnitSpriteSet spriteSet;  // M1엔 null 허용
```
OnValidate 변경 없음.

#### `DataManifest.cs` 수정 — `motionConfig` 필드 추가
`gameConfig` 필드 다음에:
```csharp
public MotionConfig motionConfig;  // 전역 1개. M1엔 null 허용.
```

기존 자산 자동 마이그레이션: 새 필드는 null로 deserialize됨. 작업 불필요.

### Section 3: UnitAnimator MonoBehaviour (✅ 합의됨)

```csharp
using SiegeBreaker.Core;
using SiegeBreaker.Data;
using UnityEngine;

namespace SiegeBreaker.Gameplay
{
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

        public void PlayMotion(MotionType motion)
        {
            CurrentMotion = motion;
            CurrentFrameInMotion = 0;
            UpdateSprite();
        }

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
                if (range.loop) CurrentFrameInMotion = 0;
                else CurrentFrameInMotion = range.frameCount - 1;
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

#### Tick 타이밍

PlayMotion 직후 frame 0 즉시 표시. Tick마다 Advance (++) 후 UpdateSprite.

Loop 모션 (frameCount=8):
- t=0 (PlayMotion): frame 0
- t=1 (Tick): frame 1
- ...
- t=7: frame 7
- t=8: frame 0 (wrap)
→ 1 사이클 = 8 ticks = 400ms. 각 프레임 50ms.

Non-loop 모션 (frameCount=6):
- t=0..5: frames 0..5
- t=6+: frame 5 (hold)

#### 엣지 케이스 정책

| 상황 | 동작 |
|---|---|
| `_renderer == null` | UpdateSprite 무시 |
| `_motionConfig` 또는 `_spriteSet` null | renderer.sprite = null |
| MotionConfig에 현재 모션 없음 | renderer.sprite = null |
| frameCount == 0 | renderer.sprite = null |
| globalIdx 범위 초과 | renderer.sprite = null (스펙) |
| TickManager 없는 씬 | Register null-safe. 정적 frame 0만 표시 |

#### API 요약

| 메서드 | 책임 |
|---|---|
| Configure(renderer, config, spriteSet) | 런타임 ref 주입 |
| PlayMotion(MotionType) | 모션 전이 + frame 0 즉시 |
| SetFacing(bool faceRight) | 좌우 반전 (flipX 토글) |
| Tick(int) | 1프레임 진행 (TickManager 호출) |
| CurrentMotion / CurrentFrameInMotion (get) | 상태 조회 |

### Section 4: 테스트 전략 (✅ 합의됨)

#### 테스트 어셈블리 재사용
`SiegeBreaker.Gameplay.Tests.Editor` (Topic B에서 생성됨). UnitAnimatorTests.cs 신규 추가.

#### `Gameplay/UnitAnimatorTests.cs` — 8 tests

`[SetUp]`: GameObject + SpriteRenderer + UnitAnimator 생성.
`[TearDown]`: DestroyImmediate.

헬퍼 (테스트 파일 내부 static):
```csharp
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
```

| Test | 검증 |
|---|---|
| PlayMotion_SetsFrameZeroAndShowsFirstSprite | Configure, PlayMotion(Idle) → CurrentFrameInMotion==0, renderer.sprite == frames[startFrame] |
| Tick_LoopMotion_AdvancesFrame | loop=true frameCount=3; Tick → CurrentFrameInMotion==1 |
| Tick_LoopMotion_WrapsToZero | frameCount=3; Tick 3번 → CurrentFrameInMotion==0 (wrap) |
| Tick_NonLoopMotion_HoldsLastFrame | loop=false frameCount=3; Tick 5번 → CurrentFrameInMotion==2 |
| PlayMotion_SameMotion_ResetsToFrameZero | PlayMotion(Idle), Tick 2번, PlayMotion(Idle) → CurrentFrameInMotion==0 |
| SetFacing_TogglesFlipX | SetFacing(true) → flipX==false; SetFacing(false) → flipX==true |
| Tick_GlobalIndexOutOfRange_NullSprite | spriteSet 길이 2, range.startFrame=5 → renderer.sprite == null |
| UpdateSprite_NullConfig_NullSprite | Configure(renderer, null, null) → PlayMotion → renderer.sprite == null |

#### Tick 호출 — TickManager 없이 직접
테스트에선 `_animator.Tick(1)` 직접 호출. OnEnable의 TickManager.Instance?.Register는 null-safe.

#### 미커버 (의도적)

| 동작 | 미커버 이유 |
|---|---|
| TickManager 통합 (Register/Unregister 흐름) | TickManager 자체는 B에서 검증 |
| Inspector 직렬화 동작 | Unity 기본 |
| Sprite 시각 결과 | Game 뷰 렌더링, M1 자산 없음 |
| Frame 타이밍 정확도 (50ms) | TickManager 책임 |

#### 수동 검증 (M1)

**없음.** EditMode 테스트 통과가 전부. 자산·게임 객체 spawn 모두 후속.

향후 (스프라이트 에셋 작업 시):
1. MotionConfig.asset 생성, 5 ranges 채움 (Inspector)
2. UnitSpriteSet_*.asset 생성, frames 배열 채움
3. UnitData.spriteSet에 ref 할당
4. DataManifest.motionConfig에 ref 할당
5. GameObject + UnitAnimator + SpriteRenderer + Configure → Play 모드 시각 확인

---

## 구현 산출물 요약

코드 (5 신규 + 3 수정):
- 신규: `MotionRange.cs`, `MotionConfig.cs`, `UnitSpriteSet.cs` (Data); `UnitAnimator.cs` (Gameplay); `Enums.cs` 수정
- 수정: `Enums.cs` (+ MotionType), `UnitData.cs` (+ spriteSet), `DataManifest.cs` (+ motionConfig)

테스트 (1 신규):
- `Gameplay/UnitAnimatorTests.cs` — 8 tests

씬·자산 변경: 0.
