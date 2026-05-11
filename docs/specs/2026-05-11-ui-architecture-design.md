# UI 아키텍처 설계 (주제 G)

**작성일**: 2026-05-11
**대상 마일스톤**: M1 (3×3 보드, 1종족 × 3직업 × 3등급, 사거리 단순화)
**선행 의존**: 주제 A-F 모두

---

## 결정 이력

### Q1. 스코프
- **옵션**: (1) 순수 아키텍처 결정 / (2) 아키텍처 + 스캐폴딩 / (3) + 미니멀 HUD / (4) 풀 M1 UI
- **선택**: **(3) 아키텍처 + 프레임워크 + TickHud**
- **근거**: 순수 docs는 추상 — 실제 사용해보지 않으면 결정의 옳고 그름 확인 불가. (3)은 1 사용자 보장 (TickHud) → 프레임워크 검증 + 시각 deliverable. 1인 개발자가 향후 M2~M5 UI 만들 때 명확한 본 보유. (4)는 UI 폴리싱 M2+ 영역.

### Q2. uGUI vs UI Toolkit
- **옵션**: (a) uGUI (UnityEngine.UI + TextMeshPro) / (b) UI Toolkit (UXML/USS)
- **선택**: **(a) uGUI**
- **근거**: 1인 개발 + 14개월 — 학습 곡선 낮은 게 빠른 M1에 유리. 2D 모바일 검증 영역. TextMeshPro 권장. 한국 커뮤니티 자료 풍부. UI Toolkit으로 전환 필요 시 점진 마이그레이션 가능.

### Q3. 스크린 관리 패턴
- **옵션**: (a) Switch / (b) Stack / (c) 매니저 없음
- **선택**: **(b) Stack 모델** — `Push/Pop/Top`
- **근거**: M1엔 화면 1개라 (a)도 동작하지만, Stack은 모달 오버레이(Pause·Settings) 자연스러움 — 모바일 게임 표준. 구현 복잡도 차이 미미. (c)는 G 목적("아키텍처 lock") 자체 무시.

### 부수 결정
- 데이터 바인딩 = polling Update (이벤트/observable은 M2+)
- 어셈블리 = `SiegeBreaker.UI` (셋업 시 만들어둔 빈 어셈블리 첫 사용)
- 텍스트 = TextMeshPro (TMP_Text)

---

## 디자인

### Section 1: 아키텍처 개요 (✅ 합의됨)

3개 코드 + Canvas 씬 와이어링:

```
SiegeBreaker.UI   (Core + Data + Gameplay + Systems 모두 의존)
├── IScreen.cs           - 인터페이스. Show()/Hide() 계약
├── ScreenManager.cs     - MonoBehaviour. 정적 Instance + IScreen Stack
└── TickHud.cs           - MonoBehaviour : IScreen. TickNumber TMP 표시
```

**씬 구조 (Game.unity 변경)**:
```
Game.unity (추가 후)
├── TickManager        (기존)
├── Board              (기존)
├── DemoUnit           (기존)
├── ScreenManager      (신규)
└── UI                 (신규 — Canvas 루트)
    └── HUD            (TickHud)
        └── TickText   (TMP_Text "Tick: 0")
```

**런타임 흐름**:
1. Bootstrap → Game 씬 로드 (F)
2. Awake: TickManager / Board / ScreenManager 모두 Instance 설치
3. Start: TickHud.Start → `ScreenManager.Instance.Push(this)` → Show() → SetActive(true)
4. Update: TickHud가 매 프레임 `TickManager.Instance.TickNumber` 읽어 TMP_Text 갱신
5. 사용자 시각: "Tick: 0" → "Tick: 1" → ... 실시간 증가

**핵심 결정**:
- uGUI + TextMeshPro (Q2)
- Stack 모델 (Q3) — 향후 모달 자연스러움
- IScreen 인터페이스 — Show/Hide만 노출, 구현 자유
- polling Update — 단순. 이벤트 패턴 M2+에서
- ScreenManager.Instance 정적 — TickManager/Board 동일
- TickHud auto-push — Start에서 자기 등록

### Section 2: 구현 코드 상세 (✅ 합의됨)

#### `IScreen.cs` (UI)

```csharp
namespace SiegeBreaker.UI
{
    /// <summary>
    /// 모든 UI 화면의 계약. Show/Hide만 노출 — 구현은 SetActive/CanvasGroup/animation 등 자유.
    /// </summary>
    public interface IScreen
    {
        void Show();
        void Hide();
    }
}
```

#### `ScreenManager.cs` (UI)

```csharp
using System.Collections.Generic;
using UnityEngine;

namespace SiegeBreaker.UI
{
    /// <summary>UI 화면 스택. Push/Pop으로 화면 전이.</summary>
    public class ScreenManager : MonoBehaviour
    {
        public static ScreenManager Instance { get; private set; }

        private readonly List<IScreen> _stack = new();

        public int Count => _stack.Count;
        public IScreen Top => _stack.Count > 0 ? _stack[^1] : null;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError($"[ScreenManager] 중복 인스턴스 감지. 새 인스턴스 폐기: {name}");
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Push(IScreen screen)
        {
            if (screen == null) throw new System.ArgumentNullException(nameof(screen));
            _stack.Add(screen);
            screen.Show();
        }

        public IScreen Pop()
        {
            if (_stack.Count == 0) return null;
            var top = _stack[^1];
            _stack.RemoveAt(_stack.Count - 1);
            top.Hide();
            return top;
        }
    }
}
```

핵심:
- 비-modal-aware: Push가 이전 top을 Hide 안 함 (오버레이 의도). 호출처가 Pop+Push로 처리 가능.
- 빈 스택 Pop → null (fail-soft).
- null Push → throw (boundary 검증).

#### `TickHud.cs` (UI)

```csharp
using SiegeBreaker.Gameplay;
using TMPro;
using UnityEngine;

namespace SiegeBreaker.UI
{
    /// <summary>
    /// M1 데모 HUD. TickManager의 TickNumber를 매 프레임 텍스트로 표시.
    /// </summary>
    public class TickHud : MonoBehaviour, IScreen
    {
        [SerializeField] private TMP_Text _tickText;

        private void Start()
        {
            if (ScreenManager.Instance != null)
                ScreenManager.Instance.Push(this);
        }

        public void Show() => gameObject.SetActive(true);
        public void Hide() => gameObject.SetActive(false);

        private void Update()
        {
            if (_tickText == null) return;
            int tick = TickManager.Instance != null ? TickManager.Instance.TickNumber : 0;
            _tickText.text = $"Tick: {tick}";
        }
    }
}
```

핵심:
- `[SerializeField] _tickText` — Inspector에서 자식 TMP_Text 드래그
- Start에서 auto-push
- 모든 null 가드 — 설정 누락에도 크래시 없음

#### 테스트 — 신규 asmdef + 6 tests

신규 어셈블리: `Assets/_Project/Tests/EditMode/UI/SiegeBreaker.UI.Tests.Editor.asmdef`:

```json
{
    "name": "SiegeBreaker.UI.Tests.Editor",
    "rootNamespace": "SiegeBreaker.UI.Tests",
    "references": ["SiegeBreaker.UI", "UnityEngine.TestRunner", "UnityEditor.TestRunner"],
    "includePlatforms": ["Editor"],
    "excludePlatforms": [],
    "allowUnsafeCode": false,
    "overrideReferences": true,
    "precompiledReferences": ["nunit.framework.dll"],
    "autoReferenced": false,
    "defineConstraints": ["UNITY_INCLUDE_TESTS"],
    "versionDefines": [],
    "noEngineReferences": false
}
```

`UI/Tests/ScreenManagerTests.cs` — 6 tests:

| Test | 검증 |
|---|---|
| Push_AddsToStackAndCallsShow | Push 후 Count=1, ShowCount=1 |
| Pop_RemovesTopAndCallsHide | Push → Pop → Count=0, HideCount=1 |
| Pop_EmptyStack_ReturnsNull | 빈 스택 Pop → null |
| Top_EmptyStack_ReturnsNull | 빈 스택 Top → null |
| Top_AfterPush_ReturnsLast | A, B 차례로 Push → Top == B |
| Push_Null_ThrowsArgumentNullException | Push(null) → throws |

Mock 헬퍼:
```csharp
private class CallTracker : IScreen
{
    public int ShowCount;
    public int HideCount;
    public void Show() => ShowCount++;
    public void Hide() => HideCount++;
}
```

SetUp/TearDown: GameObject + ScreenManager 생성/파괴.

**TickHud 자동 테스트 없음** — TickManager.Instance 의존 + Update polling → PlayMode 필요. M1 PlayMode 미도입. 시각 검증으로 충분.

### Section 3: 씬 와이어링 + 수동 검증 (✅ 합의됨)

#### Game.unity 변경

```
Game.unity (변경 후)
├── TickManager        (기존)
├── Board              (기존)
├── DemoUnit           (기존)
├── ScreenManager      (신규 — 빈 GameObject + ScreenManager 컴포넌트)
├── EventSystem        (신규 — UI 입력 처리, Unity 자동 추가)
└── UI                 (신규 — Canvas 루트)
    ├── Canvas         - Render Mode: Screen Space - Overlay, Sort Order: 0
    ├── CanvasScaler   - Scale With Screen Size, Reference 1080×1920, Match 0.5
    └── GraphicRaycaster (자동)
        └── HUD        (자식 GameObject + TickHud 컴포넌트)
            └── TickText (자식 + TMP_Text "Tick: 0", Anchor top-left, Font 36, white)
```

#### 작업 순서

1. Game.unity 열기
2. ScreenManager GameObject 생성 + ScreenManager 컴포넌트
3. UI GameObject 생성 (Hierarchy 우클릭 → UI → Canvas, 자동으로 Canvas+CanvasScaler+GraphicRaycaster+EventSystem 추가)
4. HUD 자식 추가 (빈 GameObject + TickHud 컴포넌트)
5. TickText 자식 추가 (UI → Text - TextMeshPro)
6. 첫 TMP 사용 시 "Import TMP Essential Resources" 프롬프트 → Import
7. Inspector 와이어링: HUD의 TickHud._tickText에 TickText 드래그
8. 씬 저장

#### CanvasScaler 설정 근거
- Reference 1080×1920 = 모바일 세로
- Match 0.5 = 가로/세로 균형
- Scale With Screen Size = 다양한 해상도 자동 대응

#### TextMeshPro 첫 사용

처음 TMP_Text 추가 시 "Import TMP Essential Resources" 다이얼로그 → Import 클릭. `Assets/TextMesh Pro/`에 기본 폰트(LiberationSans SDF) 등 생성. M1 시각 검증 목적상 권장. Examples & Extras는 skip.

#### 수동 검증 체크리스트

**A. 컴파일 + 테스트**
1. Console 클린 (0 에러)
2. EditMode 71/71 PASS (기존 65 + 신규 6)

**B. Bootstrap → Game 흐름**
3. Bootstrap.unity Play → 자동 Game 씬 전이
4. Console에 ScreenManager/TickHud 관련 에러 없음

**C. HUD 시각 확인**
5. Game 화면 좌상단 "Tick: 0" 표시
6. "Tick: 1", "Tick: 2", ... 빠르게 증가 (1초당 ~20)
7. DemoUnit pulse도 그대로 (시각 충돌 없음)

**D. ScreenManager 동작**
8. Inspector → ScreenManager.Count = 1 (Play 중)
9. HUD GameObject Active 체크 ON

**E. Pause 통합**
10. TickManager.IsPaused = true → pulse + HUD 정지
11. = false → 재개

**F. 회귀**
12. EditMode 71/71 재확인

위 12개 모두 만족 = **M1 인프라 7개 + 부트스트랩 + UI 아키텍처 모두 동작 증명**.

#### M1 deliverable (G 완료 후)

```
Bootstrap.unity Play
    ↓ (자동 전이)
Game.unity 표시:
    - 회색 그리드 3×3 (Board)
    - 중앙 셀 회색조 사각형 pulse (DemoUnit + UnitAnimator)
    - 좌상단 "Tick: NNN" 실시간 증가 (TickHud)
    - 모든 시스템 50ms tick에 맞춰 동작 (TickManager)
    - 데이터 매니페스트 정상 로드 (DataBootstrap)
```

마일스톤 1 "최소 게임" 인프라 완성형. 실제 게임 콘텐츠(spawn, 전투, 사거리 실사용, sprite 자산)는 후속.

---

## 구현 산출물 요약

코드 (3 신규):
- `Assets/_Project/Scripts/UI/IScreen.cs`
- `Assets/_Project/Scripts/UI/ScreenManager.cs`
- `Assets/_Project/Scripts/UI/TickHud.cs`

테스트 (1 신규 asmdef + 1 테스트 파일):
- `Assets/_Project/Tests/EditMode/UI/SiegeBreaker.UI.Tests.Editor.asmdef`
- `Assets/_Project/Tests/EditMode/UI/ScreenManagerTests.cs` (6 tests)

씬 변경:
- `Assets/_Project/Scenes/Game.unity` — ScreenManager + UI Canvas + HUD + TickText GameObject들 추가

자산:
- TextMeshPro Essentials 첫 import 시 `Assets/TextMesh Pro/` 폴더 자동 생성

총 6 신규 EditMode 테스트, 3개 코드 파일, 1개 신규 테스트 asmdef, 1개 씬 수정.

## 의도적 비포함

| 기능 | 미포함 이유 |
|---|---|
| MainMenu Start 버튼 | F에서 MainMenu 건너뛰는 흐름 결정 |
| Pause/Settings 모달 | M1 게임 루프 안정 후 |
| UI 디자인 (테마·폰트 커스텀) | 폴리싱 영역 |
| Result 화면 | win/lose 판정 후 |
| 다국어 지원 | 출시 폴리싱 |
| UniRx/R3 reactive 바인딩 | polling으로 M1 충분 |
| 자동 PlayMode 테스트 | EditMode 71 + 시각 검증으로 충분 |
| TickHud 자동 단위 테스트 | TickManager.Instance 의존, PlayMode 영역 |
