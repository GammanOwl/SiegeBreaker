# 결정적 시뮬레이션 코어 설계 (주제 B)

**작성일**: 2026-05-07
**대상 마일스톤**: M1 (3×3 보드, 1종족 × 3직업 × 3등급, 사거리 단순화)
**선행 의존**: 주제 A (M1 데이터 레이어) — `GameData.Manifest`, `GameConfig.tickIntervalMs` 사용

---

## 결정 이력

### Q1. 스코프
- **옵션**: (1) 미니멀 스캐폴딩 / (2) 미니멀 + 입력 로그 인터페이스 / (3) 풀 리플레이 지원
- **선택**: **(1) 미니멀 스캐폴딩** — TickManager, GameRandom, ITickable만
- **근거**: M1 게임플레이가 0인 시점에 리플레이 인프라 만드는 건 입력·게임상태 형태 모르고 추상 빌드 = premature. 결정성 자체는 (1)만으로도 보장. 리플레이 직렬화는 게임플레이 안정 후 도입이 단단.

### Q2. Unity Update 루프 통합
- **옵션**: (a) MonoBehaviour Update + accumulator / (b) FixedUpdate / (c) Custom PlayerLoop / (d) Coroutine
- **선택**: **(a) Update + accumulator**, 추가로 (i) `Step()` 공개 메서드, (ii) 한 프레임당 burst cap (기본 4틱)
- **근거**: Update는 Unity 표준이고 학습 비용 0. FixedUpdate는 Physics와 묶여 "Unity Physics 회피" 원칙과 의미 충돌. Custom PlayerLoop는 M1 과한 복잡도. Step() 분리는 결정성의 핵심 (Unity 없이도 같은 결과).

### Q3. DeterministicRandom 접근 패턴
- **옵션**: (a) 정적 싱글톤 / (b) 서브시스템별 인스턴스 / (c) 명시적 전달
- **선택**: **(a) 정적 싱글톤** — `GameRandom.Range()`, `GameRandom.NextFloat()`, `GameRandom.Reseed(int)`
- **근거**: M1엔 random 호출 거의 없어 인프라 비용 ≫ 이득. 호출 사이트 모두 `GameRandom.X()`로 격리되어 향후 (b) 또는 xorshift 교체 시 외부 영향 없음.

### Q4. TickManager 인스턴스 노출
- **옵션**: 정적 `Instance` 패턴 / SerializeField ref 주입
- **선택**: **정적 `Instance`** — `TickManager.Instance.Register(this)` 식 접근
- **근거**: `GameData.Manifest` 패턴 동일. 게임 시스템이 어디서든 일관 접근. SerializeField는 등록할 시스템마다 ref 끌어대는 부담.

---

## 디자인

### Section 1: 아키텍처 개요 (✅ 합의됨)

3개 컴포넌트, 어셈블리 분리:

```
SiegeBreaker.Core
├── ITickable.cs       - 단일 메서드 인터페이스
└── GameRandom.cs      - 정적 시드 RNG (System.Random 래퍼)

SiegeBreaker.Gameplay
└── TickManager.cs     - MonoBehaviour. Update accumulator → Step()
```

런타임 흐름:
```
Unity Update (variable dt)
    │
    ▼
TickManager._accumulator += Time.deltaTime
    │
    ▼ accumulator >= 50ms ?
    │ yes (loop, max 4 times per frame)
    ▼
TickManager.Step()
    ├─ TickNumber++
    └─ foreach listener in _tickables: listener.Tick(TickNumber)
```

핵심 결정:
- **`Step()` 공개** — 외부 직접 호출 가능. 테스트·헤드리스에서 Unity 우회.
- **Burst cap 4틱/프레임** — 큰 lag 후 catch-up 폭주 방지. 잔여 accumulator 클램프.
- **시간 단위 = int tick number** — 게임 시스템에 노출되는 시간은 int. "초" 변환은 호출처 책임.
- **Pause 지원, Speed-up 미지원** — `IsPaused` 플래그만. 1x/2x/4x는 M3 이후.
- **System.Random 래퍼** — M1은 PC 단일 플랫폼이라 결정성 충분. 멀티플랫폼 시 xorshift 교체 (호출 사이트 격리됨).

### Section 2: 컴포넌트 구현 상세 (✅ 합의됨)

#### `ITickable.cs` (Core)
```csharp
namespace SiegeBreaker.Core
{
    public interface ITickable
    {
        void Tick(int tickNumber);
    }
}
```

단일 메서드, no phases. 미래에 read/write 분리 필요해지면 phase 도입.

#### `GameRandom.cs` (Core)
```csharp
using System;

namespace SiegeBreaker.Core
{
    public static class GameRandom
    {
        private static Random _rng = new Random(0);

        public static void Reseed(int seed) => _rng = new Random(seed);

        /// [minInclusive, maxExclusive). Unity Random.Range(int,int) 컨벤션.
        public static int Range(int minInclusive, int maxExclusive) => _rng.Next(minInclusive, maxExclusive);

        /// [0.0, 1.0).
        public static float NextFloat() => (float)_rng.NextDouble();
    }
}
```

기본 seed = 0 (unseeded 사용도 결정적). 호출 사이트는 모두 `GameRandom.X()`로 격리.

#### `TickManager.cs` (Gameplay)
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
            float maxAccum = _tickIntervalSeconds * _maxTicksPerFrame;
            if (_accumulator > maxAccum) _accumulator = maxAccum;
        }

        /// 외부에서 한 틱 직접 진행. 테스트·헤드리스 시뮬용.
        public void Step()
        {
            TickNumber++;
            int n = _tickables.Count; // size 캡처: Tick 안에서 Register 시 새 항목은 다음 틱부터
            // 이중 조건: Tick 도중 자기 자신 Unregister 시 IndexOutOfRange 방어. (계약상 금지지만 크래시 방지)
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

핵심 설계 선택:
- 정적 `Instance` (GameData 패턴 동일)
- Awake self-init, Start config read (DataBootstrap.Awake 선행 활용)
- 인덱스 + size 캡처 iteration (Tick 중 Register 안전)
- `Unregister`는 List.Remove. **약속**: Tick 도중 자기 자신 Unregister 금지.

### Section 3: 라이프사이클 & 씬 와이어링 (✅ 합의됨)

#### TickManager GameObject 위치
**`Game.unity` 씬**에 단일 GameObject. `DontDestroyOnLoad` 미사용.

근거:
- 게임플레이 인프라 — Bootstrap·MainMenu에서 틱 돌 이유 없음
- 씬 진입 = 새 게임 세션 — TickNumber 0부터 자연스러움
- M1 단순함 우선. F 단계(부트스트랩 흐름)에서 재검토.

#### 라이프사이클
```
Bootstrap.unity (M1 진입점)
  └─ DataBootstrap.Awake → GameData.SetManifest

  ↓ (F 단계에서 자동 전이; M1엔 수동)

Game.unity
  └─ TickManager
       Awake:    Instance = this
       Start:    GameConfig 읽어 _tickIntervalSeconds 설정
       Update:   accumulator → Step() loop (burst cap 4)
       OnDestroy: Instance = null
```

#### 시스템 등록 패턴 (향후 C/D에서 사용)
```csharp
public class SomeGameSystem : MonoBehaviour, ITickable
{
    private void OnEnable()  => TickManager.Instance?.Register(this);
    private void OnDisable() {
        if (TickManager.Instance != null)
            TickManager.Instance.Unregister(this);
    }
    public void Tick(int tickNumber) { /* 게임 로직 */ }
}
```

`OnEnable/OnDisable` 사용은 SetActive 토글 대응 위함.

#### 엣지 케이스 정책

| 상황 | 동작 |
|---|---|
| TickManager 없는 씬에서 코드 실행 | `Instance?.Register(...)` null-safe |
| Tick() 중 Register 호출 | 이번 틱 미참여, 다음 틱부터 |
| Tick() 중 Unregister(self) | 계약상 금지 — 일부 Tickable 호출 누락. 코드는 IndexOutOfRange 방어 (이중 인덱스 체크). 죽이려면 마킹 후 다음 틱에 외부 처리. |
| 도메인 리로드 (Editor) | static Instance null로 리셋. Unity 표준. |
| Pause 중 Step() 직접 호출 | IsPaused는 Update만 게이트. Step()은 무시 안 함. |
| 큰 lag catch-up | 4틱 캡, 잔여 accumulator 클램프. 시뮬은 "최대 4틱 보존, 나머지 버림". |

#### GameRandom 시딩 라이프사이클
- 기본: seed = 0
- 명시적 재시드 호출처: 향후 `StageRunner` 또는 게임 시작 진입점에서 추가. 이번 B에는 인프라만.

### Section 4: 테스트 전략 (✅ 합의됨)

#### 테스트 어셈블리 (2개 신규)
- `Assets/_Project/Tests/EditMode/Core/SiegeBreaker.Core.Tests.Editor.asmdef`
- `Assets/_Project/Tests/EditMode/Gameplay/SiegeBreaker.Gameplay.Tests.Editor.asmdef`

각 asmdef: 대응 런타임 어셈블리 참조 + NUnit 활성, autoReferenced=false, includePlatforms=Editor.

#### `Core/GameRandomTests.cs` — 4 tests

| Test | 검증 |
|---|---|
| Reseed_SameSeed_ProducesSameSequence | Reseed(123) → 5개, Reseed(123) → 5개, 동일 |
| Range_RespectsBounds | Range(0, 10) 100회 모두 [0, 10) |
| NextFloat_InZeroToOne | 100회 모두 [0.0, 1.0) |
| Reseed_DifferentSeeds_DifferentSequences | seed 1 vs seed 2 → 시퀀스 다름 |

`[SetUp]`에서 `GameRandom.Reseed(0)`로 정적 상태 격리.

#### `Gameplay/TickManagerTests.cs` — 7 tests

| Test | 검증 |
|---|---|
| Step_IncrementsTickNumber | 3회 Step → TickNumber == 3 |
| Step_CallsRegisteredTickables | 등록 → Step → Tick(1) 호출 |
| Step_CallsTickablesInRegistrationOrder | A→B 등록, A.Tick 먼저, B.Tick 나중 |
| Register_DedupsSameInstance | 같은 인스턴스 2회 Register → 1회만 호출 |
| Unregister_StopsCalls | Register → Step → Unregister → Step → 미호출 |
| Step_RegisterDuringTick_DefersToNextTick | A.Tick 안에서 B 등록 → 이번 틱 B 미호출, 다음 틱 호출 |
| Pause_DoesNotGateStep | IsPaused=true 후 Step() 직접 호출 → 정상 동작 |

`[SetUp]`에서 GameObject + TickManager, `[TearDown]`에서 `Object.DestroyImmediate`.

Mock helper (테스트 파일 내부 private):
```csharp
private class CallRecorder : ITickable
{
    public List<int> Calls = new();
    public Action<int> OnTickHook;
    public void Tick(int t) { Calls.Add(t); OnTickHook?.Invoke(t); }
}
```

#### M1엔 미커버 (의도적)

| 동작 | 미커버 이유 | 검증 방법 |
|---|---|---|
| Update accumulator → Step() 발화 | PlayMode 필요 | 육안 (Inspector TickNumber) |
| Burst cap | 위와 동일 | 코드 단순함 신뢰 |
| GameConfig 읽기 → _tickIntervalSeconds | DataBootstrap 셋업 의존 | Play 모드 Inspector 확인 |

#### 수동 검증 체크리스트
1. EditMode 테스트 11개 PASS (4 Core + 7 Gameplay)
2. Game.unity 열기 → TickManager GameObject 추가
3. Play → Inspector의 TickNumber가 매 50ms 증가 (1초당 ~20)
4. IsPaused 토글 → 멈춤/재개 확인

---

## 구현 산출물 요약

코드 (`SiegeBreaker.Core`):
- `Assets/_Project/Scripts/Core/ITickable.cs`
- `Assets/_Project/Scripts/Core/GameRandom.cs`

코드 (`SiegeBreaker.Gameplay`):
- `Assets/_Project/Scripts/Gameplay/TickManager.cs`

테스트 어셈블리 (신규):
- `Assets/_Project/Tests/EditMode/Core/SiegeBreaker.Core.Tests.Editor.asmdef`
- `Assets/_Project/Tests/EditMode/Gameplay/SiegeBreaker.Gameplay.Tests.Editor.asmdef`

테스트:
- `Assets/_Project/Tests/EditMode/Core/GameRandomTests.cs` (4)
- `Assets/_Project/Tests/EditMode/Gameplay/TickManagerTests.cs` (7)

씬:
- `Assets/_Project/Scenes/Game.unity`에 빈 GameObject "TickManager" + TickManager 컴포넌트 추가

총 11개 신규 EditMode 테스트, 3개 코드 파일, 2개 신규 asmdef, 1개 씬 수정.
