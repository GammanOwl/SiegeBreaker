# 부트스트랩 흐름 설계 (주제 F)

**작성일**: 2026-05-10
**대상 마일스톤**: M1 (3×3 보드, 1종족 × 3직업 × 3등급, 사거리 단순화)
**선행 의존**: 주제 A-E 모두

---

## 결정 이력

### Q1. 스코프
- **옵션**: (1) 순수 씬 전이 / (2) 전이 + 데모 유닛 / (3) 전이 + MainMenu UI + 데모 유닛
- **선택**: **(2) 전이 + 데모 유닛**
- **근거**: M1 인프라 5개(데이터·시뮬·그리드·사거리·애니) 모두 한 화면에서 동작 증명 = "마일스톤 1 비주얼 데모". (1)은 시각 산출물 부재. (3)은 UI = G 영역 중복.

### Q2. MainMenu 처리 (M1 한정)
- **옵션**: (a) 건너뜀 / (b) 자동 통과 / (c) Build Settings 미등록
- **선택**: **(a) MainMenu 건너뜀** — Bootstrap → Game 직행. Build Settings엔 등록 (G에서 채울 슬롯).
- **근거**: M1엔 MainMenu 콘텐츠 0. 거치는 게 무의미. 1단계 전이가 가장 단순·디버깅 쉬움.

---

## 디자인

### Section 1: 아키텍처 개요 (✅ 합의됨)

2개 신규 컴포넌트 + Build Settings 등록 + Game 씬 GameObject 추가:

```
SiegeBreaker.Systems   (이번 단계에서 처음 사용)
├── BootstrapFlow.cs     - Bootstrap 씬 GameObject. Start에서 Game 씬 로드
└── DemoUnit.cs          - Game 씬 GameObject. UnitAnimator + 합성 sprite 데모

Bootstrap.unity          - 기존 DataBootstrap GameObject + BootstrapFlow 컴포넌트 추가
MainMenu.unity           - 변경 없음 (M1 unused, build settings에만 등록)
Game.unity               - DemoUnit GameObject 추가 (TickManager + Board와 함께)
```

**씬 흐름 (M1)**:
```
[Play 시작] (Bootstrap.unity, Build Index 0)
    │
    ▼
DataBootstrap.Awake → GameData.SetManifest(_manifest)
    │
    ▼ (Awake 끝, 모든 Start 시작)
BootstrapFlow.Start → SceneManager.LoadScene("Game")
    │
    ▼ (Game 씬 로드)
[Game.unity, Build Index 2]
    ├─ TickManager.Awake → Instance = this
    ├─ Board.Awake → Instance = this
    ├─ DemoUnit Start
    │   ├─ Sprite 3프레임 합성 (Texture2D + Sprite.Create)
    │   ├─ MotionConfig + UnitSpriteSet runtime instance 생성
    │   ├─ UnitAnimator.Configure(...)
    │   ├─ transform.position = Board.Instance.CellToWorld((1,1))
    │   └─ UnitAnimator.PlayMotion(Idle)
    │
    ▼ (이후 매 50ms TickManager.Step)
UnitAnimator.Tick → 다음 frame sprite → 회색조 펄스 시각 확인
```

**핵심 결정**:
- MainMenu 건너뜀 (Bootstrap → Game 직행)
- 두 컴포넌트 분리 (DataBootstrap = 데이터, BootstrapFlow = 씬 전이) — 같은 GameObject
- DemoUnit은 데모 전용. M2+ 정식 spawn 시스템 도입 시 자연스럽게 대체
- Sprite 런타임 합성 (자산 파일 0)
- Build Settings 3개 모두 등록 (Bootstrap=0, MainMenu=1, Game=2)

**`SiegeBreaker.Systems` 어셈블리 처음 사용 이유**: 씬 전이는 시스템급 동작 (Gameplay 아님). DemoUnit은 데모/검증 도구 (Gameplay 프로덕션 코드와 분리).

### Section 2: 구현 코드 상세 (✅ 합의됨)

#### `BootstrapFlow.cs` (신규, Systems)

```csharp
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SiegeBreaker.Systems
{
    /// <summary>
    /// Bootstrap 씬에서 데이터 초기화 후 다음 씬으로 전이.
    /// DataBootstrap.Awake가 GameData.Manifest 설치 (Awake → Start 순서)
    /// 후 이 컴포넌트의 Start가 SceneManager.LoadScene 호출.
    /// </summary>
    public class BootstrapFlow : MonoBehaviour
    {
        [SerializeField] private string _nextScene = "Game";

        private void Start()
        {
            SceneManager.LoadScene(_nextScene);
        }
    }
}
```

핵심: Unity 표준 Awake → Start 순서 활용. SerializeField로 Inspector tunable. Sync `LoadScene` (M1 씬 작음).

#### `DemoUnit.cs` (신규, Systems)

```csharp
using SiegeBreaker.Core;
using SiegeBreaker.Data;
using SiegeBreaker.Gameplay;
using UnityEngine;

namespace SiegeBreaker.Systems
{
    /// <summary>
    /// M1 데모: 합성 sprite + UnitAnimator로 인프라 동작 시각 확인.
    /// 자산 파일 없이 런타임 합성. Game 씬에 1개 GameObject로 배치.
    /// 향후 spawn 시스템(M2+) 도입 시 자연스럽게 대체.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(UnitAnimator))]
    public class DemoUnit : MonoBehaviour
    {
        [SerializeField] private int _col = 1;
        [SerializeField] private int _row = 1;

        private void Start()
        {
            var renderer = GetComponent<SpriteRenderer>();
            var animator = GetComponent<UnitAnimator>();

            // 1. Board 셀 위치로 이동
            if (Board.Instance != null)
                transform.position = Board.Instance.CellToWorld(new GridCoord(_col, _row));
            else
                Debug.LogWarning("[DemoUnit] Board.Instance 없음. 위치 설정 건너뜀.");

            // 2. 3프레임 합성 sprite (회색조 펄스)
            var spriteSet = ScriptableObject.CreateInstance<UnitSpriteSet>();
            spriteSet.frames = new[]
            {
                CreateColoredSprite(new Color(1.0f, 1.0f, 1.0f)),  // white
                CreateColoredSprite(new Color(0.7f, 0.7f, 0.7f)),  // light gray
                CreateColoredSprite(new Color(0.4f, 0.4f, 0.4f)),  // dark gray
            };

            // 3. MotionConfig: Idle = 3프레임 loop
            var config = ScriptableObject.CreateInstance<MotionConfig>();
            config.ranges[0] = new MotionRange
            {
                type = MotionType.Idle,
                startFrame = 0,
                frameCount = 3,
                loop = true
            };

            // 4. UnitAnimator 설정 + Idle 재생
            animator.Configure(renderer, config, spriteSet);
            animator.PlayMotion(MotionType.Idle);
        }

        private static Sprite CreateColoredSprite(Color color)
        {
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
            tex.SetPixels(pixels);
            tex.Apply();
            // PPU=32 → 32px 스프라이트 = 1 world unit (Board.cellSize=1과 일치)
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), pixelsPerUnit: 32);
        }
    }
}
```

핵심:
- `[RequireComponent]` × 2 — 부착 시 SpriteRenderer + UnitAnimator 자동 추가
- `MotionConfig`/`UnitSpriteSet` 런타임 생성 (자산 파일 0)
- 32px sprite + PPU 32 → 1 world unit 정확. cellSize=1 정합.
- TickManager.OnEnable이 UnitAnimator 자동 등록 → 매 50ms Tick → 회색조 펄스 (~6.7 Hz)

**메모리·성능**: Texture 12KB total, trivial. Sprite 3개. 씬 unload 시 GC.

#### `SiegeBreaker.Systems.asmdef` (기존, 변경 없음)
참조: Core, Data, Gameplay (이미 셋업 시 구성). SceneManager는 UnityEngine 빌트인.

### Section 3: Build Settings + 씬 와이어링 + 검증 (✅ 합의됨)

#### Build Settings 등록

| Build Index | 씬 경로 |
|---|---|
| 0 | `Assets/_Project/Scenes/Bootstrap.unity` |
| 1 | `Assets/_Project/Scenes/MainMenu.unity` |
| 2 | `Assets/_Project/Scenes/Game.unity` |

방법: File > Build Settings → Add Open Scenes 또는 드래그. 또는 Unity MCP `manage_build` 자동화.

인덱스 0이 Bootstrap인 이유: 빌드 시 인덱스 0이 게임 시작 시 자동 로드 (Unity 기본).

#### Bootstrap.unity 와이어링

기존 `DataBootstrap` GameObject에 `BootstrapFlow` 컴포넌트 추가만 (새 GO 안 만듦).

```
Bootstrap.unity (변경 후)
└── DataBootstrap (GameObject, 기존)
    ├── DataBootstrap (Component, 기존)
    └── BootstrapFlow (Component, 신규) — _nextScene = "Game"
```

#### Game.unity 와이어링

신규 GameObject `DemoUnit` 추가 (TickManager, Board와 함께).

```
Game.unity (변경 후)
├── TickManager (기존)
├── Board (기존)
└── DemoUnit (신규)
    ├── Transform
    ├── SpriteRenderer (Auto-add via [RequireComponent])
    ├── UnitAnimator (Auto-add via [RequireComponent])
    └── DemoUnit (이 컴포넌트, _col=1, _row=1 default)
```

UnitAnimator의 Inspector ref 필드는 비워둠 — DemoUnit.Start에서 Configure로 주입.

#### 테스트 전략

**자동 테스트 없음** (M1 한정):
- BootstrapFlow는 SceneManager 호출 1줄 — PlayMode 필요
- DemoUnit은 외부 의존 많음 (Board, UnitAnimator) — 단위 테스트 가치 < 비용
- 기존 65 EditMode 테스트는 변경 없이 PASS 유지

#### 수동 검증 체크리스트

**A. 컴파일 + 콘솔 에러 없음**
1. Unity refresh 후 Console 클린 (0 에러, 0 경고)
2. EditMode 테스트 65/65 PASS (회귀 없음)

**B. Build Settings 확인**
3. File > Build Settings → Bootstrap (0), MainMenu (1), Game (2) 모두 체크박스 ON
4. "Scenes In Build" 영역에 3개 모두 표시

**C. Bootstrap 씬 단독 Play**
5. Bootstrap.unity 열고 Play 시작
6. 자동으로 Game 씬으로 전환 (Hierarchy가 Game 씬 GameObject들로 바뀜)
7. Console에 에러 없음

**D. Game 씬 시각 검증**
8. Game 씬에서 회색 그리드 (Board) 보임 (3×3)
9. 그리드 중앙 (col=1, row=1) 위치에 흰색→연회색→어두운회색 사각형 깜빡임 (DemoUnit, 약 6.7 Hz pulse)
10. Inspector에서 DemoUnit GameObject 선택 → UnitAnimator 컴포넌트의 `Current Motion` = Idle, `Current Frame In Motion` = 0/1/2 반복

**E. Pause 테스트**
11. UnitAnimator의 Tick은 TickManager가 호출 → TickManager의 IsPaused 체크 → DemoUnit pulse 정지
12. Inspector에서 TickManager.IsPaused 토글 → DemoUnit pulse 멈춤/재개 확인

**F. 다른 셀 테스트 (선택)**
13. Stop → DemoUnit Inspector에서 `_col=2, _row=0` 변경 → Play
14. DemoUnit이 우하단 셀에 표시됨

위 14개 모두 만족 = M1 인프라 5개 + 부트스트랩 흐름 모두 동작 증명.

---

## 구현 산출물 요약

코드 (2 신규):
- `Assets/_Project/Scripts/Systems/BootstrapFlow.cs`
- `Assets/_Project/Scripts/Systems/DemoUnit.cs`

씬 변경:
- `Assets/_Project/Scenes/Bootstrap.unity` — DataBootstrap GameObject에 BootstrapFlow 컴포넌트 추가
- `Assets/_Project/Scenes/Game.unity` — DemoUnit GameObject 추가

Build Settings:
- 3개 씬 모두 등록 (인덱스 0/1/2)

자산 변경: 없음 (sprite 모두 런타임 합성).

테스트: 없음 (수동 검증).

## 의도적 비포함

| 기능 | 미포함 이유 |
|---|---|
| MainMenu UI / 시작 버튼 | G(UI 아키텍처) 영역 |
| Async scene load + 로딩 화면 | M1 게임 크기 작음 |
| Win/lose 판정 | 후속 (실제 전투 시스템) |
| 적 spawn / 웨이브 진행 | 후속 (M2+) |
| Pause/Restart 메뉴 | G + 후속 |
| 자동 PlayMode 테스트 | 시각 검증 + EditMode 65건으로 충분 |
