# 부트스트랩 흐름 구현 계획 (주제 F)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Spec(`docs/specs/2026-05-10-bootstrap-flow-design.md`)대로 부트스트랩 흐름 구축 — `BootstrapFlow` MonoBehaviour (Bootstrap → Game 자동 전이), `DemoUnit` MonoBehaviour (런타임 합성 sprite + UnitAnimator 데모) + Build Settings 등록 + 두 씬 와이어링.

**Architecture:** 2개 신규 코드 (`SiegeBreaker.Systems` 어셈블리 첫 사용), 3개 씬 Build Settings 등록, Bootstrap 씬에 컴포넌트 추가, Game 씬에 GameObject 추가. 자동 테스트 없음 — 수동 시각 검증으로 M1 인프라 5개 + 흐름 동작 증명.

**Tech Stack:** Unity 6000.2.7f2, C# .NET Standard 2.1, UnityEngine.SceneManagement, Unity MCP (씬·자산·Build Settings 조작).

**Spec 참조:** `docs/specs/2026-05-10-bootstrap-flow-design.md`

---

## Repository State Assumed at Start

- Topic A/B/C/D/E 모두 완료. main HEAD: `24cb898 docs: add bootstrap flow design spec (topic F)`
- `Assets/_Project/Scripts/Systems/` 폴더 + `SiegeBreaker.Systems.asmdef` 존재 (셋업 시 생성, 비어있음, Core+Data+Gameplay 참조 설정됨)
- `Assets/_Project/Scenes/Bootstrap.unity` — `DataBootstrap` GameObject + 컴포넌트 존재 (A Task 14)
- `Assets/_Project/Scenes/MainMenu.unity` — 빈 씬
- `Assets/_Project/Scenes/Game.unity` — TickManager + Board GameObject 존재 (B Task 6, C Task 3)
- 모든 씬 Build Settings 미등록
- 65 EditMode 테스트 모두 PASS
- Unity Editor 실행 중 가정, MCP 연결됨

---

## File Structure

**Code (신규 2개, `SiegeBreaker.Systems` 어셈블리):**
- Create `Assets/_Project/Scripts/Systems/BootstrapFlow.cs` — 씬 전이 MonoBehaviour
- Create `Assets/_Project/Scripts/Systems/DemoUnit.cs` — 데모 GameObject 셋업

**씬 변경 (Inspector/MCP 작업):**
- Modify `Assets/_Project/Scenes/Bootstrap.unity` — DataBootstrap GameObject에 BootstrapFlow 컴포넌트 추가
- Modify `Assets/_Project/Scenes/Game.unity` — DemoUnit GameObject 신규 추가 (SpriteRenderer + UnitAnimator + DemoUnit 컴포넌트)

**Build Settings:**
- Modify `ProjectSettings/EditorBuildSettings.asset` — 3 씬 등록

**자산: 변경 없음** (sprite 모두 런타임 합성).
**테스트: 신규 없음** (manual verification).

---

## Conventions

- **컴파일 검증**: `mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)` → `mcp__UnityMCP__read_console(types=["error","warning"], count=10)`
- **회귀 테스트**: `mcp__UnityMCP__run_tests(test_mode="editmode")` — 기존 65개 PASS 유지 확인
- **커밋**: 각 task 끝 1회. 마지막 줄 `Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>`

---

## Tasks

### Task 1: BootstrapFlow + DemoUnit 코드 작성

두 신규 .cs 파일을 `Systems` 어셈블리에. TDD 아님 (외부 통합 의존, 수동 검증 사용).

**Files:**
- Create: `Assets/_Project/Scripts/Systems/BootstrapFlow.cs`
- Create: `Assets/_Project/Scripts/Systems/DemoUnit.cs`

- [ ] **Step 1: `BootstrapFlow.cs` 작성**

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

- [ ] **Step 2: `DemoUnit.cs` 작성**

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

- [ ] **Step 3: 컴파일 + 회귀 테스트 확인**

Use Unity MCP. Load schemas first via ToolSearch:
```
ToolSearch query="select:mcp__UnityMCP__refresh_unity,mcp__UnityMCP__read_console,mcp__UnityMCP__run_tests" max_results=3
```

Then:
- `mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)`
- `mcp__UnityMCP__read_console(action="get", types=["error","warning"], count=10, format="plain")`
- `mcp__UnityMCP__run_tests(test_mode="editmode")`

Expected: 0 에러, 0 경고. 65 EditMode 테스트 PASS (회귀 없음).

- [ ] **Step 4: 커밋**

```bash
cd "E:/Siege Breaker"
git add Assets/_Project/Scripts/Systems/BootstrapFlow.cs \
        Assets/_Project/Scripts/Systems/BootstrapFlow.cs.meta \
        Assets/_Project/Scripts/Systems/DemoUnit.cs \
        Assets/_Project/Scripts/Systems/DemoUnit.cs.meta
git commit -m "$(cat <<'EOF'
feat(systems): add BootstrapFlow and DemoUnit components

BootstrapFlow runs in Bootstrap scene Start (after DataBootstrap.Awake
installs GameData.Manifest) and transitions to Game scene via
SceneManager.LoadScene. DemoUnit synthesizes 3-frame grayscale sprites
at runtime, configures UnitAnimator with Idle motion (loop), and
positions itself at a Board cell — proving the full data → tick →
board → animator pipeline visually. First use of SiegeBreaker.Systems
assembly. No tests (integration glue verified manually in Tasks 3-4).

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 2: Build Settings — 3 씬 등록

3개 씬을 Build Settings에 등록 (Bootstrap=0, MainMenu=1, Game=2). `ProjectSettings/EditorBuildSettings.asset` 파일이 변경됨.

**Files:**
- Modify: `ProjectSettings/EditorBuildSettings.asset`

- [ ] **Step 1: Build Settings 등록 (Unity MCP 우선, fallback Unity Editor)**

Unity MCP `manage_build` 도구 사용 시도:
```
ToolSearch query="select:mcp__UnityMCP__manage_build" max_results=1
```

Then load and try:
```
mcp__UnityMCP__manage_build(action="scenes", subaction="add", scene_path="Assets/_Project/Scenes/Bootstrap.unity", build_index=0, enabled=true)
mcp__UnityMCP__manage_build(action="scenes", subaction="add", scene_path="Assets/_Project/Scenes/MainMenu.unity", build_index=1, enabled=true)
mcp__UnityMCP__manage_build(action="scenes", subaction="add", scene_path="Assets/_Project/Scenes/Game.unity", build_index=2, enabled=true)
```

(API 시그니처가 이와 다를 수 있음. `manage_build` 스키마 확인 후 적절한 호출.)

**Fallback (MCP 안 되면 Unity Editor 수동)**:
1. Unity Editor → File > Build Settings (Ctrl+Shift+B)
2. Scenes In Build 영역에 다음 3개 드래그 (또는 각 씬 열어서 "Add Open Scenes"):
   - Assets/_Project/Scenes/Bootstrap.unity
   - Assets/_Project/Scenes/MainMenu.unity
   - Assets/_Project/Scenes/Game.unity
3. Bootstrap이 인덱스 0인지 확인 (드래그로 위치 조정 가능). 모두 체크박스 ON.
4. 창 닫음 → ProjectSettings/EditorBuildSettings.asset 자동 갱신

- [ ] **Step 2: 등록 확인**

`ProjectSettings/EditorBuildSettings.asset` 파일에 3개 씬 경로가 들어갔는지 확인:

```bash
grep -A 20 "m_Scenes:" "E:/Siege Breaker/ProjectSettings/EditorBuildSettings.asset"
```

Expected: 3개 entry, 각각 enabled: 1, path가 위 순서대로.

- [ ] **Step 3: 커밋**

```bash
cd "E:/Siege Breaker"
git add ProjectSettings/EditorBuildSettings.asset
git commit -m "$(cat <<'EOF'
chore(build): register Bootstrap/MainMenu/Game scenes in build settings

Bootstrap=0 (entry point), MainMenu=1 (M1 unused, slot reserved for G),
Game=2 (gameplay scene, target of BootstrapFlow.LoadScene). Required
for SceneManager.LoadScene("Game") to work at runtime.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 3: Bootstrap.unity 와이어링 — BootstrapFlow 컴포넌트 추가

기존 `DataBootstrap` GameObject에 `BootstrapFlow` 컴포넌트 추가. 새 GameObject 만들지 않음.

**Files:**
- Modify: `Assets/_Project/Scenes/Bootstrap.unity`

- [ ] **Step 1: Bootstrap 씬 로드**

Use Unity MCP. Load schemas first:
```
ToolSearch query="select:mcp__UnityMCP__manage_scene,mcp__UnityMCP__manage_components,mcp__UnityMCP__find_gameobjects,mcp__UnityMCP__read_console" max_results=4
```

Then:
```
mcp__UnityMCP__manage_scene(action="load", scene_path="Assets/_Project/Scenes/Bootstrap.unity")
```

- [ ] **Step 2: DataBootstrap GameObject에 BootstrapFlow 컴포넌트 추가**

먼저 기존 DataBootstrap GameObject를 찾기:
```
mcp__UnityMCP__find_gameobjects(search_method="by_name", name="DataBootstrap")
```

그 다음 컴포넌트 추가:
```
mcp__UnityMCP__manage_components(
  action="add",
  target="DataBootstrap",
  search_method="by_name",
  components_to_add=["SiegeBreaker.Systems.BootstrapFlow"]
)
```

(MCP API가 정확히 이렇지 않을 수 있음. 안 되면 Unity Editor 수동: Hierarchy의 DataBootstrap 선택 → Inspector → Add Component → "Bootstrap Flow" 검색 추가.)

- [ ] **Step 3: 씬 저장**

```
mcp__UnityMCP__manage_scene(action="save")
```

- [ ] **Step 4: 콘솔 확인**

```
mcp__UnityMCP__read_console(action="get", types=["error","warning"], count=10, format="plain")
```

Expected: 0 에러, 0 경고.

- [ ] **Step 5: 커밋**

```bash
cd "E:/Siege Breaker"
git add Assets/_Project/Scenes/Bootstrap.unity
git commit -m "$(cat <<'EOF'
chore(scene): add BootstrapFlow component to Bootstrap.unity

Adds BootstrapFlow to the existing DataBootstrap GameObject (no new
GO). _nextScene field defaults to "Game" so on Play, after
DataBootstrap.Awake installs GameData.Manifest, BootstrapFlow.Start
loads the Game scene via SceneManager.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 4: Game.unity 와이어링 (DemoUnit GameObject) + 수동 검증

신규 GameObject `DemoUnit` 추가. SpriteRenderer + UnitAnimator는 `[RequireComponent]`로 자동 추가됨. 그 후 Bootstrap → Game Play 흐름 시각 검증.

**Files:**
- Modify: `Assets/_Project/Scenes/Game.unity`

- [ ] **Step 1: Game 씬 로드**

```
mcp__UnityMCP__manage_scene(action="load", scene_path="Assets/_Project/Scenes/Game.unity")
```

- [ ] **Step 2: DemoUnit GameObject 생성 + 컴포넌트 추가**

```
mcp__UnityMCP__manage_gameobject(
  action="create",
  name="DemoUnit",
  components_to_add=["SiegeBreaker.Systems.DemoUnit"]
)
```

`[RequireComponent]` 어트리뷰트로 SpriteRenderer + UnitAnimator가 자동 추가될 것. 추가 안 되면 명시적으로:
```
mcp__UnityMCP__manage_components(
  action="add",
  target="DemoUnit",
  search_method="by_name",
  components_to_add=["UnityEngine.SpriteRenderer", "SiegeBreaker.Gameplay.UnitAnimator"]
)
```

- [ ] **Step 3: 씬 저장**

```
mcp__UnityMCP__manage_scene(action="save")
```

- [ ] **Step 4: Game 씬 단독 Play 검증 (간단)**

먼저 Game 씬에서 직접 Play해서 DemoUnit 동작 확인 (Bootstrap 거치지 않음, 더 빠른 디버그):

```
mcp__UnityMCP__manage_editor(action="play")
```

콘솔 확인:
```
mcp__UnityMCP__read_console(action="get", types=["error","warning"], count=10, format="plain")
```

Expected: 0 에러. `[DemoUnit] Board.Instance 없음` 경고 없음 (Board 같은 씬에 있으니까).

```
mcp__UnityMCP__manage_editor(action="stop")
```

- [ ] **Step 5: Bootstrap 씬 단독 Play 검증 (전체 흐름)**

이제 본격적인 Bootstrap → Game 전이 흐름 검증:

```
mcp__UnityMCP__manage_scene(action="load", scene_path="Assets/_Project/Scenes/Bootstrap.unity")
mcp__UnityMCP__manage_editor(action="play")
```

약 1초 대기 (씬 전이 + DemoUnit Start 완료).

콘솔 확인:
```
mcp__UnityMCP__read_console(action="get", types=["error","warning"], count=10, format="plain")
```

Expected: 0 에러, 0 경고. 특히:
- `[DataBootstrap] DataManifest 미할당` 없음
- `[BootstrapFlow]` 관련 에러 없음
- `[DemoUnit] Board.Instance 없음` 없음 (Board 있는 Game 씬으로 잘 전이됨)
- `[TickManager] 중복 인스턴스` 없음 (Game 씬에 1개만)

```
mcp__UnityMCP__manage_editor(action="stop")
```

- [ ] **Step 6: 수동 시각 검증 체크리스트**

자동화 안 됨. 사람이 직접 확인하고 보고서에 결과 기록:

**A. 컴파일 + 회귀**
1. EditMode 테스트 65/65 PASS
2. Console에 에러/경고 0건

**B. Build Settings**
3. File > Build Settings → Bootstrap (0), MainMenu (1), Game (2) 등록 + 모두 체크 ON

**C. Bootstrap → Game 전이**
4. Bootstrap.unity Play → 자동으로 Hierarchy가 Game 씬으로 변함 (씬 이름 표시도 변경)
5. Console에 에러 없음

**D. Game 씬 시각 확인**
6. 그리드 (회색 라인 3×3) 보임
7. 그리드 중앙 셀 (col=1, row=1) 위치에 사각형 흰→연회색→어두운회색 깜빡임 (~6.7 Hz)
8. Inspector에서 DemoUnit GameObject 선택 → UnitAnimator 컴포넌트:
   - `Current Motion` = Idle
   - `Current Frame In Motion` = 0/1/2 빠르게 변화

**E. Pause 동작**
9. Inspector에서 TickManager.IsPaused 체크박스 ON → DemoUnit 깜빡임 멈춤
10. OFF → 다시 깜빡임

**F. 다른 셀 (선택)**
11. Stop → DemoUnit Inspector에서 `_col=2, _row=0` 변경 → Play
12. DemoUnit이 보드 우하단 셀에 표시됨 (Y축 위 방향 = row 증가, 따라서 row=0은 가장 아래 행)

위 12개 모두 만족 = M1 인프라 5개 + 부트스트랩 흐름 모두 동작 증명.

- [ ] **Step 7: 커밋**

```bash
cd "E:/Siege Breaker"
git add Assets/_Project/Scenes/Game.unity
git commit -m "$(cat <<'EOF'
chore(scene): add DemoUnit GameObject to Game.unity

New GameObject "DemoUnit" with SpriteRenderer + UnitAnimator + DemoUnit
components. [RequireComponent] auto-adds SpriteRenderer and UnitAnimator
when DemoUnit is added. _col=1, _row=1 defaults place it at the center
of the 3x3 board. Verified end-to-end flow via Play mode: Bootstrap
auto-transitions to Game, DemoUnit pulses gray at cell (1,1), pausing
TickManager pauses the pulse. M1 infrastructure (data + tick + board +
animator + sprite) all proven working visually.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

## Done Definition

전체 완료 시 다음 모두 만족:

- [ ] `git log --oneline | head -4` — 4개 task 커밋 추가됨
- [ ] Unity 콘솔 에러/경고 0건
- [ ] EditMode 테스트 65/65 PASS (회귀 없음)
- [ ] Build Settings에 3 씬 모두 등록 (Bootstrap=0, MainMenu=1, Game=2)
- [ ] Bootstrap.unity Play → Game 씬 자동 전이 + DemoUnit 회색조 펄스 시각 확인
- [ ] M1 인프라 5개 (데이터·시뮬·그리드·사거리·애니) + 부트스트랩 흐름 모두 동작

## Out of Scope (Reminder)

이 plan에서 의도적으로 제외:
- MainMenu UI / 시작 버튼 — G(UI 아키텍처) 영역
- Async scene load + 로딩 화면 — M1 게임 크기 작음
- Win/lose 판정 — 후속
- 적 spawn / 웨이브 진행 — M2+
- Pause/Restart 메뉴 UI — G + 후속
- 자동 PlayMode 테스트 — 시각 검증 + EditMode 65건으로 충분
- Sprite 자산 파일 — 런타임 합성으로 대체
