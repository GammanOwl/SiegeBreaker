# UI 아키텍처 구현 계획 (주제 G)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Spec(`docs/specs/2026-05-11-ui-architecture-design.md`)대로 UI 아키텍처 구축 — `IScreen` 인터페이스, `ScreenManager` Stack MonoBehaviour, `TickHud` (TickNumber 실시간 표시) + Game 씬 Canvas/HUD 와이어링 + 6 ScreenManager 테스트.

**Architecture:** `SiegeBreaker.UI` 어셈블리 첫 사용. uGUI + TextMeshPro 기반. Stack 모델 ScreenManager (Push/Pop/Top). TickHud는 polling Update로 TickManager.TickNumber 표시. 신규 테스트 asmdef `SiegeBreaker.UI.Tests.Editor`. M1 deliverable: 좌상단 "Tick: NNN" 실시간 증가 + 기존 DemoUnit pulse + 그리드.

**Tech Stack:** Unity 6000.2.7f2, C# .NET Standard 2.1, UnityEngine.UI (uGUI), TextMeshPro, NUnit (EditMode), Unity MCP.

**Spec 참조:** `docs/specs/2026-05-11-ui-architecture-design.md`

---

## Repository State Assumed at Start

- Topic A/B/C/D/E/F 모두 완료. main HEAD: `337f8c1 docs: add UI architecture design spec (topic G)`
- `Assets/_Project/Scripts/UI/` 폴더 + `SiegeBreaker.UI.asmdef` 존재 (셋업 시 생성, 비어있음, Core+Data+Gameplay+Systems 의존)
- Bootstrap → Game 자동 전이 동작 (F 산출)
- Game 씬에 TickManager, Board, DemoUnit GameObject 존재
- 65 EditMode 테스트 모두 PASS
- TextMeshPro 패키지 가용 (Unity 6 기본)
- Unity Editor 실행 중 가정, MCP 연결됨

---

## File Structure

**Code (`SiegeBreaker.UI` 어셈블리):**
- Create `Assets/_Project/Scripts/UI/IScreen.cs` — 인터페이스 (Show/Hide)
- Create `Assets/_Project/Scripts/UI/ScreenManager.cs` — MonoBehaviour, 정적 Instance + Stack
- Create `Assets/_Project/Scripts/UI/TickHud.cs` — MonoBehaviour : IScreen, TMP_Text 갱신

**Test 어셈블리 (신규):**
- Create `Assets/_Project/Tests/EditMode/UI/SiegeBreaker.UI.Tests.Editor.asmdef`

**테스트:**
- Create `Assets/_Project/Tests/EditMode/UI/ScreenManagerTests.cs` — 6 tests

**씬:**
- Modify `Assets/_Project/Scenes/Game.unity` — ScreenManager GameObject + UI Canvas + HUD + TickText 추가

**자산:**
- TextMeshPro Essentials 자동 import (`Assets/TextMesh Pro/`) — 첫 TMP 사용 시

---

## Conventions

- **컴파일 검증**: `mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)` → `mcp__UnityMCP__read_console(types=["error","warning"], count=10)`
- **테스트 실행**: `mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="...")`
- **커밋**: 각 task 끝 1회. 마지막 줄 `Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>`

---

## Tasks

### Task 1: IScreen 인터페이스 + UI.Tests.Editor asmdef

기반 인터페이스 + 테스트 어셈블리 스캐폴딩. 테스트 코드 없음 (Task 2에서 채움).

**Files:**
- Create: `Assets/_Project/Scripts/UI/IScreen.cs`
- Create: `Assets/_Project/Tests/EditMode/UI/SiegeBreaker.UI.Tests.Editor.asmdef`

- [ ] **Step 1: `IScreen.cs` 작성**

Create `Assets/_Project/Scripts/UI/IScreen.cs`:

```csharp
namespace SiegeBreaker.UI
{
    /// <summary>
    /// 모든 UI 화면의 계약. Show/Hide만 노출 — 구현은 SetActive/CanvasGroup/animation 등 자유.
    /// ScreenManager가 Stack에 Push/Pop할 때 Show/Hide 호출.
    /// </summary>
    public interface IScreen
    {
        void Show();
        void Hide();
    }
}
```

- [ ] **Step 2: UI 테스트 폴더 + asmdef 작성**

폴더 생성:
```bash
mkdir -p "E:/Siege Breaker/Assets/_Project/Tests/EditMode/UI"
```

`Assets/_Project/Tests/EditMode/UI/SiegeBreaker.UI.Tests.Editor.asmdef`:

```json
{
    "name": "SiegeBreaker.UI.Tests.Editor",
    "rootNamespace": "SiegeBreaker.UI.Tests",
    "references": [
        "SiegeBreaker.UI",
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

- [ ] **Step 3: 컴파일 + 회귀 확인**

Use Unity MCP. Load schemas first via ToolSearch:
```
ToolSearch query="select:mcp__UnityMCP__refresh_unity,mcp__UnityMCP__read_console,mcp__UnityMCP__run_tests" max_results=3
```

Then:
- `mcp__UnityMCP__refresh_unity(mode="force", scope="all", compile="request", wait_for_ready=true)`
- `mcp__UnityMCP__read_console(action="get", types=["error","warning"], count=10, format="plain")`
- `mcp__UnityMCP__run_tests(test_mode="editmode")`

Expected: 0 에러. 65 EditMode 테스트 PASS (회귀 없음).

- [ ] **Step 4: 커밋**

```bash
cd "E:/Siege Breaker"
git add Assets/_Project/Scripts/UI/IScreen.cs \
        Assets/_Project/Scripts/UI/IScreen.cs.meta \
        Assets/_Project/Tests/EditMode/UI
git commit -m "$(cat <<'EOF'
feat(ui): add IScreen interface and UI.Tests.Editor assembly

IScreen is the contract every UI screen implements — Show/Hide only,
implementation free (SetActive, CanvasGroup, anim). First use of
SiegeBreaker.UI assembly. New test assembly SiegeBreaker.UI.Tests.Editor
prepared for ScreenManager tests in the next task.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 2: TDD — ScreenManager

**Files:**
- Test: `Assets/_Project/Tests/EditMode/UI/ScreenManagerTests.cs`
- Create: `Assets/_Project/Scripts/UI/ScreenManager.cs`

- [ ] **Step 1: 실패하는 테스트 작성 FIRST**

Create `Assets/_Project/Tests/EditMode/UI/ScreenManagerTests.cs`:

```csharp
using System;
using NUnit.Framework;
using SiegeBreaker.UI;
using UnityEngine;

namespace SiegeBreaker.UI.Tests
{
    public class ScreenManagerTests
    {
        private GameObject _go;
        private ScreenManager _manager;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("TestScreenManager");
            _manager = _go.AddComponent<ScreenManager>();
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_go);
        }

        private class CallTracker : IScreen
        {
            public int ShowCount;
            public int HideCount;
            public void Show() => ShowCount++;
            public void Hide() => HideCount++;
        }

        [Test]
        public void Push_AddsToStackAndCallsShow()
        {
            var screen = new CallTracker();
            _manager.Push(screen);
            Assert.AreEqual(1, _manager.Count);
            Assert.AreEqual(1, screen.ShowCount);
            Assert.AreEqual(0, screen.HideCount);
        }

        [Test]
        public void Pop_RemovesTopAndCallsHide()
        {
            var screen = new CallTracker();
            _manager.Push(screen);

            var popped = _manager.Pop();

            Assert.AreSame(screen, popped);
            Assert.AreEqual(0, _manager.Count);
            Assert.AreEqual(1, screen.HideCount);
        }

        [Test]
        public void Pop_EmptyStack_ReturnsNull()
        {
            var popped = _manager.Pop();
            Assert.IsNull(popped);
        }

        [Test]
        public void Top_EmptyStack_ReturnsNull()
        {
            Assert.IsNull(_manager.Top);
        }

        [Test]
        public void Top_AfterPush_ReturnsLast()
        {
            var a = new CallTracker();
            var b = new CallTracker();
            _manager.Push(a);
            _manager.Push(b);
            Assert.AreSame(b, _manager.Top);
        }

        [Test]
        public void Push_Null_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _manager.Push(null));
        }
    }
}
```

- [ ] **Step 2: 테스트 실행 → 실패 확인**

```
mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)
mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="ScreenManagerTests")
```

Expected: 6 tests FAIL — `ScreenManager` 미존재 (CS0246).

- [ ] **Step 3: 최소 구현**

Create `Assets/_Project/Scripts/UI/ScreenManager.cs`:

```csharp
using System.Collections.Generic;
using UnityEngine;

namespace SiegeBreaker.UI
{
    /// <summary>
    /// UI 화면 스택. Push/Pop으로 화면 전이. 모달 오버레이 자연스러움.
    /// </summary>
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

        /// <summary>스택 top에 push + Show 호출. null 인자 시 ArgumentNullException.</summary>
        public void Push(IScreen screen)
        {
            if (screen == null) throw new System.ArgumentNullException(nameof(screen));
            _stack.Add(screen);
            screen.Show();
        }

        /// <summary>스택 top pop + Hide 호출. 빈 스택이면 null 반환.</summary>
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

- [ ] **Step 4: 테스트 실행 → 통과 확인**

```
mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)
mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="ScreenManagerTests")
```

Expected: 6 tests PASS.

- [ ] **Step 5: 전체 EditMode 회귀 확인**

```
mcp__UnityMCP__run_tests(test_mode="editmode")
```

Expected: 모든 EditMode 테스트 PASS — Topic A 18 + B 11 + C 11 + D 13 + E 12 + G 6 = 71.

- [ ] **Step 6: 커밋**

```bash
cd "E:/Siege Breaker"
git add Assets/_Project/Scripts/UI/ScreenManager.cs \
        Assets/_Project/Scripts/UI/ScreenManager.cs.meta \
        Assets/_Project/Tests/EditMode/UI/ScreenManagerTests.cs \
        Assets/_Project/Tests/EditMode/UI/ScreenManagerTests.cs.meta
git commit -m "$(cat <<'EOF'
feat(ui): add ScreenManager with Stack model (TDD)

Static Instance, IScreen stack with Push/Pop/Top. Push calls Show on
the screen, Pop calls Hide; previous top stays visible (modal overlay
intent — caller invokes Pop+Push if old screen should be hidden).
Null Push throws ArgumentNullException; empty Pop returns null
(fail-soft). 6 tests cover happy path, ordering, and edge cases.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 3: TickHud 구현

TickManager.TickNumber를 TMP_Text로 polling Update 표시하는 IScreen 구현체. 자동 테스트 없음 (TickManager.Instance 의존 + Update polling → PlayMode 영역).

**Files:**
- Create: `Assets/_Project/Scripts/UI/TickHud.cs`

- [ ] **Step 1: `TickHud.cs` 작성**

Create `Assets/_Project/Scripts/UI/TickHud.cs`:

```csharp
using SiegeBreaker.Gameplay;
using TMPro;
using UnityEngine;

namespace SiegeBreaker.UI
{
    /// <summary>
    /// M1 데모 HUD. TickManager의 TickNumber를 매 프레임 텍스트로 표시.
    /// 단순 polling — 이벤트 기반은 M2+ 필요 시.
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

- [ ] **Step 2: 컴파일 + 회귀 확인**

```
mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)
mcp__UnityMCP__read_console(action="get", types=["error","warning"], count=10, format="plain")
mcp__UnityMCP__run_tests(test_mode="editmode")
```

Expected: 0 에러, 0 경고. EditMode 71/71 PASS.

만약 `TMPro` 네임스페이스 누락 에러 발생 시: Unity Package Manager에서 TextMesh Pro 패키지 확인 (Unity 6 기본 포함되어 있어야 함).

- [ ] **Step 3: 커밋**

```bash
cd "E:/Siege Breaker"
git add Assets/_Project/Scripts/UI/TickHud.cs \
        Assets/_Project/Scripts/UI/TickHud.cs.meta
git commit -m "$(cat <<'EOF'
feat(ui): add TickHud demo screen

IScreen implementation that polls TickManager.TickNumber each Update
and updates a TMP_Text with "Tick: N". Auto-pushes itself into
ScreenManager on Start. All null cases guarded (no renderer, no
manager) — degrades silently to no-op. No automated tests (depends
on TickManager.Instance + Unity Update loop, PlayMode territory);
visual verification in Task 4.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 4: Game.unity 씬 와이어링 + 수동 시각 검증

ScreenManager GameObject + UI Canvas 계층 추가. TickHud + TickText 와이어링. Bootstrap → Game Play 모드 시각 확인.

**Files:**
- Modify: `Assets/_Project/Scenes/Game.unity`

- [ ] **Step 1: Game 씬 로드**

Use Unity MCP. Load schemas first:
```
ToolSearch query="select:mcp__UnityMCP__manage_scene,mcp__UnityMCP__manage_gameobject,mcp__UnityMCP__manage_components,mcp__UnityMCP__manage_editor,mcp__UnityMCP__execute_menu_item,mcp__UnityMCP__read_console" max_results=6
```

Then:
```
mcp__UnityMCP__manage_scene(action="load", scene_path="Assets/_Project/Scenes/Game.unity")
```

- [ ] **Step 2: ScreenManager GameObject 생성**

빈 GameObject + ScreenManager 컴포넌트:
```
mcp__UnityMCP__manage_gameobject(
  action="create",
  name="ScreenManager",
  components_to_add=["SiegeBreaker.UI.ScreenManager"]
)
```

- [ ] **Step 3: UI Canvas + EventSystem 생성**

Unity 메뉴 "GameObject > UI > Canvas" 사용 시 Canvas + CanvasScaler + GraphicRaycaster + EventSystem이 한 번에 자동 생성됨:
```
mcp__UnityMCP__execute_menu_item(menu_path="GameObject/UI/Canvas")
```

또는 MCP API로 명시적:
```
mcp__UnityMCP__manage_gameobject(
  action="create",
  name="UI",
  components_to_add=["UnityEngine.Canvas", "UnityEngine.UI.CanvasScaler", "UnityEngine.UI.GraphicRaycaster"]
)
mcp__UnityMCP__manage_gameobject(
  action="create",
  name="EventSystem",
  components_to_add=["UnityEngine.EventSystems.EventSystem", "UnityEngine.EventSystems.StandaloneInputModule"]
)
```

생성된 UI GameObject 이름이 "Canvas"라면 "UI"로 변경 가능 (선택).

Canvas Inspector 설정:
- Render Mode: Screen Space - Overlay (기본)
- CanvasScaler:
  - UI Scale Mode: Scale With Screen Size
  - Reference Resolution: 1080 × 1920
  - Match: 0.5

위 설정은 manage_components 또는 Inspector 수동.

- [ ] **Step 4: HUD GameObject 생성 (UI 자식)**

```
mcp__UnityMCP__manage_gameobject(
  action="create",
  name="HUD",
  parent="UI",
  components_to_add=["SiegeBreaker.UI.TickHud"]
)
```

(API 시그니처에 따라 parent 지정 방식 다를 수 있음. 안 되면 RectTransform이 자동 추가되도록 UI 자식으로 만든 후 컴포넌트 추가.)

- [ ] **Step 5: TickText GameObject 생성 (HUD 자식, TMP_Text)**

Unity 메뉴 "GameObject > UI > Text - TextMeshPro" 사용 (HUD 선택 후 자동 자식 추가):
```
mcp__UnityMCP__execute_menu_item(menu_path="GameObject/UI/Text - TextMeshPro")
```

처음 사용 시 "TMP Importer" 다이얼로그 뜨면 "Import TMP Essentials" 버튼 클릭 → `Assets/TextMesh Pro/` 자동 생성.

생성된 Text(TMP) GameObject를 "TickText"로 이름 변경, HUD 자식으로 이동.

TickText 설정 (Inspector 또는 MCP):
- 텍스트: "Tick: 0"
- Font Size: 36
- Color: white
- Anchor preset: top-left (Alt+클릭으로 위치도 함께)
- RectTransform: Pos X = 20, Pos Y = -20 (모서리 여백)

- [ ] **Step 6: TickHud._tickText 와이어링**

HUD GameObject 선택 → Inspector의 TickHud 컴포넌트 `_tickText` 필드에 TickText GameObject 드래그.

MCP로 시도:
```
mcp__UnityMCP__manage_components(
  action="set_property",
  target="HUD",
  search_method="by_name",
  component_type="SiegeBreaker.UI.TickHud",
  property_name="_tickText",
  property_value="<reference to TickText TMP_Text>"
)
```

API 시그니처에 따라 다름. 안 되면 Unity Editor 수동 드래그 → 씬 저장.

- [ ] **Step 7: 씬 저장**

```
mcp__UnityMCP__manage_scene(action="save")
```

- [ ] **Step 8: Bootstrap → Game 전체 흐름 Play**

```
mcp__UnityMCP__manage_scene(action="load", scene_path="Assets/_Project/Scenes/Bootstrap.unity")
mcp__UnityMCP__manage_editor(action="play")
```

약 2초 대기 후 콘솔 확인:
```
mcp__UnityMCP__read_console(action="get", types=["error","warning"], count=10, format="plain")
```

Expected: 0 에러, 0 경고. 특히 다음 모두 없음:
- `[ScreenManager] 중복 인스턴스`
- `[TickHud]` 관련 에러
- TMP_Text font missing 경고 (Essentials import 완료라면 없음)

```
mcp__UnityMCP__manage_editor(action="stop")
```

- [ ] **Step 9: 전체 EditMode 회귀 확인**

```
mcp__UnityMCP__run_tests(test_mode="editmode")
```

Expected: 71/71 PASS.

- [ ] **Step 10: 수동 시각 검증 체크리스트 (사용자가 직접 확인)**

자동화 안 됨. 사용자가 직접 확인하고 보고서에 결과 기록:

**A. 컴파일 + 테스트**
1. EditMode 71/71 PASS
2. Console 에러 0건

**B. Bootstrap → Game 흐름**
3. Bootstrap.unity Play → 자동 Game 씬 전이
4. Console에 ScreenManager/TickHud 관련 에러 없음

**C. HUD 시각 확인**
5. Game 화면 좌상단 "Tick: 0" 텍스트 표시 (Play 직후)
6. "Tick: 1", "Tick: 2", ... 빠르게 증가 (1초당 ~20)
7. DemoUnit pulse도 그대로 보임 (시각 충돌 없음)

**D. ScreenManager 동작**
8. Inspector → ScreenManager 선택 → Play 중 Count 필드 = 1
9. HUD GameObject Active 체크 ON (TickHud.Show() 호출됨)

**E. Pause 통합**
10. TickManager.IsPaused = true → DemoUnit pulse + HUD 숫자 모두 정지
11. = false → 다시 재개

위 11개 모두 만족 = **M1 인프라 7개 + 부트스트랩 + UI 아키텍처 모두 동작 증명**.

- [ ] **Step 11: 커밋 (Game.unity + TMP Essentials 자산)**

TextMesh Pro Essentials 자산도 함께 커밋 (`Assets/TextMesh Pro/` 폴더). 명시적 staging:

```bash
cd "E:/Siege Breaker"
git add Assets/_Project/Scenes/Game.unity \
        "Assets/TextMesh Pro" 2>/dev/null
# TMP Essentials 폴더가 생성되어 있으면 함께 staging됨. 없어도 OK (TMP import skip한 경우).
git status -s
```

`git status` 확인 후 의도된 파일만 staging 됐는지 확인.

```bash
git commit -m "$(cat <<'EOF'
chore(scene): wire ScreenManager + Canvas + HUD into Game.unity

Adds 4 GameObject branches: ScreenManager (singleton MonoBehaviour),
EventSystem (UI input), UI Canvas (Screen Space Overlay,
1080x1920 reference scale, Match 0.5), and HUD with TickText TMP_Text
child. TickHud._tickText wired to the TickText. TMP Essentials assets
imported on first use. Verified Bootstrap -> Game flow: live "Tick: N"
counter in top-left, DemoUnit pulse intact, pause works.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

## Done Definition

전체 완료 시 다음 모두 만족:

- [ ] `git log --oneline | head -4` — 4개 task 커밋 추가됨
- [ ] Unity 콘솔 에러/경고 0건
- [ ] EditMode 테스트 71/71 PASS (Topic A 18 + B 11 + C 11 + D 13 + E 12 + G 6)
- [ ] Game 씬에 ScreenManager + EventSystem + UI Canvas + HUD + TickText GameObject 모두 존재
- [ ] Bootstrap → Game Play 시 좌상단 "Tick: NNN" 실시간 증가 (사용자 시각 확인)
- [ ] DemoUnit pulse 함께 보이고, TickManager.IsPaused 시 둘 다 정지
- [ ] **M1 인프라 7개 (A~G) 모두 통합 동작 증명**

## Out of Scope (Reminder)

이 plan에서 의도적으로 제외:
- MainMenu Start 버튼 (F에서 흐름 결정)
- Pause/Settings 모달 UI
- UI 디자인 (테마·폰트 커스텀)
- Result 화면 (win/lose 판정 후)
- 다국어 지원
- Reactive 바인딩 라이브러리 (polling으로 충분)
- TickHud 자동 테스트 (PlayMode 영역)
- UI Toolkit (uGUI 선택)
