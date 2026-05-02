# M1 데이터 레이어 구현 계획

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Spec(`docs/specs/2026-05-02-data-layer-m1-design.md`)대로 M1 데이터 레이어를 구축한다 — 9개 UnitData(3 unit × 3 grade), StageData, GameConfig + CSV 임포터 + 매니페스트 기반 로딩 + Bootstrap 씬 와이어링.

**Architecture:** 세 레이어 — (1) `SiegeBreaker.Data` 어셈블리의 ScriptableObject 데이터 클래스, (2) Editor 전용 `SiegeBreaker.Data.Editor` 어셈블리의 CSV 임포터, (3) Bootstrap MonoBehaviour가 정적 `GameData.Manifest`로 노출. M1은 직접 매니페스트 ref(Registry/Addressables 미사용).

**Tech Stack:** Unity 6000.2.7f2, C# .NET Standard 2.1, ScriptableObject, NUnit (EditMode 테스트), AssetDatabase, Unity MCP(선택, 자산/씬 조작 자동화).

**Spec 참조:** `docs/specs/2026-05-02-data-layer-m1-design.md` — 모든 결정 근거가 거기에 있음.

---

## Repository State Assumed at Start

- Unity 6000.2.7f2 프로젝트, Git 초기화됨, 4개 셋업 커밋 + 1 spec 커밋 완료
- `Assets/_Project/Scripts/Data/` 폴더 + `SiegeBreaker.Data.asmdef` 존재 (빈 상태, asmdef만)
- `Assets/_Project/Data/{Units,Stages,Configs,CSV,...}` 폴더 존재 (`.gitkeep`만)
- `Assets/_Project/Scenes/Bootstrap.unity` 존재 (빈 씬)
- Unity Editor 실행 중 가정, MCP 연결됨

---

## File Structure

**Code (`SiegeBreaker.Data` 어셈블리):**
- Create `Assets/_Project/Scripts/Data/Enums.cs` — RaceType, JobType, TargetPriority, AttackPattern, LaneSelection
- Create `Assets/_Project/Scripts/Data/UnitGradeStats.cs` — `[Serializable] struct`
- Create `Assets/_Project/Scripts/Data/UnitData.cs` — SO + OnValidate
- Create `Assets/_Project/Scripts/Data/WaveDef.cs` — `[Serializable] struct`
- Create `Assets/_Project/Scripts/Data/StageData.cs` — SO + OnValidate
- Create `Assets/_Project/Scripts/Data/GameConfig.cs` — SO
- Create `Assets/_Project/Scripts/Data/DataManifest.cs` — SO + finder 메서드
- Create `Assets/_Project/Scripts/Data/GameData.cs` — `static class`
- Create `Assets/_Project/Scripts/Data/DataBootstrap.cs` — MonoBehaviour

**Editor 코드 (`SiegeBreaker.Data.Editor` 어셈블리, 신규):**
- Create `Assets/_Project/Scripts/Data/Editor/SiegeBreaker.Data.Editor.asmdef`
- Create `Assets/_Project/Scripts/Data/Editor/CsvLineReader.cs` — 텍스트 → `List<string[]>`
- Create `Assets/_Project/Scripts/Data/Editor/UnitCsvRow.cs` — `struct` + `TryParse`
- Create `Assets/_Project/Scripts/Data/Editor/UnitDataValidator.cs` — 그룹 검증
- Create `Assets/_Project/Scripts/Data/Editor/UnitDataAssetBuilder.cs` — SO 생성/갱신
- Create `Assets/_Project/Scripts/Data/Editor/ManifestRebuilder.cs` — Manifest.units[] 재빌드
- Create `Assets/_Project/Scripts/Data/Editor/UnitDataImporter.cs` — `[MenuItem]` 진입점

**테스트 (`SiegeBreaker.Data.Tests.Editor` 어셈블리, 신규):**
- Create `Assets/_Project/Tests/EditMode/Data/SiegeBreaker.Data.Tests.Editor.asmdef`
- Create `Assets/_Project/Tests/EditMode/Data/CsvLineReaderTests.cs`
- Create `Assets/_Project/Tests/EditMode/Data/UnitCsvRowTests.cs`
- Create `Assets/_Project/Tests/EditMode/Data/UnitDataValidatorTests.cs`
- Create `Assets/_Project/Tests/EditMode/Data/UnitDataImporterE2ETests.cs`

**에셋:**
- Create `Assets/_Project/Data/CSV/units.csv` — M1 샘플 데이터 (3 unit × 3 grade = 9행)
- Create `Assets/_Project/Data/Configs/GameConfig.asset` (Inspector 또는 MCP)
- Create `Assets/_Project/Data/Stages/Stage_Test01.asset` (Inspector 또는 MCP)
- Create `Assets/_Project/Data/DataManifest.asset` (Inspector 또는 MCP)

**씬:**
- Modify `Assets/_Project/Scenes/Bootstrap.unity` — `DataBootstrap` GameObject 추가, `_manifest` 필드에 DataManifest.asset ref 할당

---

## Conventions

- **컴파일 검증**: 파일 작성/변경 후 Unity가 자동 감지·컴파일. Unity MCP 사용 시 `mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)` 호출 → `mcp__UnityMCP__read_console(types=["error","warning"])`로 에러 0건 확인.
- **테스트 실행**: Unity Editor → Window > General > Test Runner > EditMode 탭 → Run All. 또는 `mcp__UnityMCP__run_tests(test_mode="editmode")`.
- **커밋**: 각 task 끝에 1회. 메시지는 제공된 형식 사용 (마지막 줄 `Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>`).
- **C# 문법**: `using` 디렉티브는 각 파일 상단에 명시. `namespace SiegeBreaker.Data` (Editor 폴더는 `SiegeBreaker.Data.Editor`, 테스트는 `SiegeBreaker.Data.Tests`).

---

## Tasks

### Task 1: Enums와 직렬화 가능한 struct

**Files:**
- Create: `Assets/_Project/Scripts/Data/Enums.cs`
- Create: `Assets/_Project/Scripts/Data/UnitGradeStats.cs`
- Create: `Assets/_Project/Scripts/Data/WaveDef.cs`

- [ ] **Step 1: `Enums.cs` 작성**

```csharp
namespace SiegeBreaker.Data
{
    public enum RaceType
    {
        Demon, Skeleton, Ghost, Golem, Orc, Beastfolk, Insect
    }

    public enum JobType
    {
        Warrior, Archer, Wizard, Assassin, Guardian, Shaman
    }

    public enum TargetPriority
    {
        Nearest, Farthest, Weakest, Strongest, HighestGrade, MaxCluster, FlyingPriority
    }

    public enum AttackPattern
    {
        Single, Splash, Cleave, Pierce
    }

    public enum LaneSelection
    {
        Specific, Random
    }
}
```

- [ ] **Step 2: `UnitGradeStats.cs` 작성**

```csharp
using System;

namespace SiegeBreaker.Data
{
    [Serializable]
    public struct UnitGradeStats
    {
        public int hp;
        public int attack;
        public int range;            // 체비셰프 셀 수
        public float attackInterval; // 초. 런타임 tick 변환.
        public float moveSpeed;      // 셀/초. 런타임 tick/셀 변환.
    }
}
```

- [ ] **Step 3: `WaveDef.cs` 작성**

```csharp
using System;

namespace SiegeBreaker.Data
{
    [Serializable]
    public struct WaveDef
    {
        public float startDelaySeconds;
        public int enemyCount;
        public float spawnInterval;
        public LaneSelection laneSelection;
        public int laneIndex;        // laneSelection == Specific일 때만 사용.
    }
}
```

- [ ] **Step 4: 컴파일 확인**

Unity가 변경 감지 후 자동 컴파일. MCP 사용 시:
```
mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)
mcp__UnityMCP__read_console(types=["error","warning"], count=10)
```

Expected: 에러 0건, 경고 0건.

- [ ] **Step 5: 커밋**

```bash
cd "E:/Siege Breaker"
git add Assets/_Project/Scripts/Data/Enums.cs Assets/_Project/Scripts/Data/Enums.cs.meta \
        Assets/_Project/Scripts/Data/UnitGradeStats.cs Assets/_Project/Scripts/Data/UnitGradeStats.cs.meta \
        Assets/_Project/Scripts/Data/WaveDef.cs Assets/_Project/Scripts/Data/WaveDef.cs.meta
git commit -m "$(cat <<'EOF'
feat(data): add enums and serializable stat/wave structs

- 5 enums (RaceType, JobType, TargetPriority, AttackPattern, LaneSelection)
  declared with all matrix members; M1 uses subset (Orc + 3 jobs).
- UnitGradeStats: per-grade unit stats (hp/attack/range/interval/speed).
- WaveDef: per-wave spawn config with explicit LaneSelection enum.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 2: SO 데이터 클래스 (UnitData, StageData, GameConfig)

**Files:**
- Create: `Assets/_Project/Scripts/Data/UnitData.cs`
- Create: `Assets/_Project/Scripts/Data/StageData.cs`
- Create: `Assets/_Project/Scripts/Data/GameConfig.cs`

- [ ] **Step 1: `UnitData.cs` 작성**

```csharp
using System.Text.RegularExpressions;
using UnityEngine;

namespace SiegeBreaker.Data
{
    [CreateAssetMenu(menuName = "SiegeBreaker/Data/Unit", fileName = "Unit_New")]
    public class UnitData : ScriptableObject
    {
        public string id;
        public string displayName;
        public RaceType race;
        public JobType job;
        public TargetPriority targetPriority;
        public AttackPattern attackPattern;
        public UnitGradeStats[] gradeStats = new UnitGradeStats[3];

        private static readonly Regex IdPattern = new(@"^unit_[a-z][a-z0-9_]*$");

        private void OnValidate()
        {
            if (string.IsNullOrEmpty(id) || !IdPattern.IsMatch(id))
                Debug.LogWarning($"[{name}] id 형식 오류: '{id}'", this);
            if (gradeStats == null || gradeStats.Length != 3)
                Debug.LogWarning($"[{name}] gradeStats는 정확히 3개여야 함 (현재 {gradeStats?.Length ?? 0})", this);
        }
    }
}
```

- [ ] **Step 2: `StageData.cs` 작성**

```csharp
using System.Text.RegularExpressions;
using UnityEngine;

namespace SiegeBreaker.Data
{
    [CreateAssetMenu(menuName = "SiegeBreaker/Data/Stage", fileName = "Stage_New")]
    public class StageData : ScriptableObject
    {
        public string id;
        public string displayName;
        public int boardWidth = 3;
        public int boardHeight = 3;
        public int wallHp = 100;
        public WaveDef[] waves;

        private static readonly Regex IdPattern = new(@"^stage_[a-z][a-z0-9_]*$");

        private void OnValidate()
        {
            if (string.IsNullOrEmpty(id) || !IdPattern.IsMatch(id))
                Debug.LogWarning($"[{name}] id 형식 오류: '{id}'", this);
            if (boardWidth < 1 || boardHeight < 1)
                Debug.LogWarning($"[{name}] boardWidth/boardHeight는 1 이상이어야 함", this);
            if (wallHp < 1)
                Debug.LogWarning($"[{name}] wallHp는 1 이상이어야 함", this);
        }
    }
}
```

- [ ] **Step 3: `GameConfig.cs` 작성**

```csharp
using UnityEngine;

namespace SiegeBreaker.Data
{
    [CreateAssetMenu(menuName = "SiegeBreaker/Data/Game Config", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        public int tickIntervalMs = 50;
        public float graceTimeAfterMoveSeconds = 0.3f;

        private void OnValidate()
        {
            if (tickIntervalMs < 1)
                Debug.LogWarning($"[{name}] tickIntervalMs는 1 이상이어야 함", this);
            if (graceTimeAfterMoveSeconds < 0f)
                Debug.LogWarning($"[{name}] graceTimeAfterMoveSeconds는 0 이상이어야 함", this);
        }
    }
}
```

- [ ] **Step 4: 컴파일 확인**

```
mcp__UnityMCP__refresh_unity(mode="if_dirty", wait_for_ready=true)
mcp__UnityMCP__read_console(types=["error","warning"], count=10)
```

Expected: 에러 0건. (OnValidate 경고는 에셋 생성 전엔 안 뜸.)

- [ ] **Step 5: 커밋**

```bash
git add Assets/_Project/Scripts/Data/UnitData.cs Assets/_Project/Scripts/Data/UnitData.cs.meta \
        Assets/_Project/Scripts/Data/StageData.cs Assets/_Project/Scripts/Data/StageData.cs.meta \
        Assets/_Project/Scripts/Data/GameConfig.cs Assets/_Project/Scripts/Data/GameConfig.cs.meta
git commit -m "$(cat <<'EOF'
feat(data): add UnitData, StageData, GameConfig ScriptableObjects

Each SO carries OnValidate guards for id format / required ranges.
CreateAssetMenu attributes route Inspector creation under
"SiegeBreaker/Data/...".

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 3: DataManifest, GameData, DataBootstrap

**Files:**
- Create: `Assets/_Project/Scripts/Data/DataManifest.cs`
- Create: `Assets/_Project/Scripts/Data/GameData.cs`
- Create: `Assets/_Project/Scripts/Data/DataBootstrap.cs`

- [ ] **Step 1: `DataManifest.cs` 작성**

```csharp
using System;
using UnityEngine;

namespace SiegeBreaker.Data
{
    [CreateAssetMenu(menuName = "SiegeBreaker/Data/Data Manifest", fileName = "DataManifest")]
    public class DataManifest : ScriptableObject
    {
        public UnitData[] units = Array.Empty<UnitData>();
        public StageData[] stages = Array.Empty<StageData>();
        public GameConfig gameConfig;

        public UnitData FindUnit(string id) =>
            id == null ? null : Array.Find(units, u => u != null && u.id == id);

        public StageData FindStage(string id) =>
            id == null ? null : Array.Find(stages, s => s != null && s.id == id);
    }
}
```

- [ ] **Step 2: `GameData.cs` 작성**

```csharp
namespace SiegeBreaker.Data
{
    public static class GameData
    {
        public static DataManifest Manifest { get; private set; }

        internal static void SetManifest(DataManifest m) => Manifest = m;
    }
}
```

- [ ] **Step 3: `DataBootstrap.cs` 작성**

```csharp
using UnityEngine;

namespace SiegeBreaker.Data
{
    public class DataBootstrap : MonoBehaviour
    {
        [SerializeField] private DataManifest _manifest;

        private void Awake()
        {
            if (_manifest == null)
            {
                Debug.LogError("[DataBootstrap] DataManifest 미할당. 게임 시작 불가.");
                return;
            }
            GameData.SetManifest(_manifest);
            // 다음 씬 전이는 F(부트스트랩 흐름) 단계에서 추가.
        }
    }
}
```

- [ ] **Step 4: 컴파일 확인 (위와 동일 절차)**

Expected: 에러 0건.

- [ ] **Step 5: 커밋**

```bash
git add Assets/_Project/Scripts/Data/DataManifest.cs Assets/_Project/Scripts/Data/DataManifest.cs.meta \
        Assets/_Project/Scripts/Data/GameData.cs Assets/_Project/Scripts/Data/GameData.cs.meta \
        Assets/_Project/Scripts/Data/DataBootstrap.cs Assets/_Project/Scripts/Data/DataBootstrap.cs.meta
git commit -m "$(cat <<'EOF'
feat(data): add DataManifest, GameData, DataBootstrap

DataManifest aggregates units/stages/config with O(N) finders (M1 scale).
GameData exposes Manifest via static property; SetManifest is internal so
only same-assembly code (DataBootstrap) can install it.
DataBootstrap is the Awake-time installer in the Bootstrap scene.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 4: Editor 어셈블리 + 테스트 어셈블리 셋업

**Files:**
- Create: `Assets/_Project/Scripts/Data/Editor/SiegeBreaker.Data.Editor.asmdef`
- Create: `Assets/_Project/Tests/EditMode/Data/SiegeBreaker.Data.Tests.Editor.asmdef`

- [ ] **Step 1: Editor 폴더 생성 및 asmdef 작성**

폴더는 `Assets/_Project/Scripts/Data/Editor/`가 이미 없을 수 있음. Bash로 생성:

```bash
mkdir -p "E:/Siege Breaker/Assets/_Project/Scripts/Data/Editor"
mkdir -p "E:/Siege Breaker/Assets/_Project/Tests/EditMode/Data"
```

`Assets/_Project/Scripts/Data/Editor/SiegeBreaker.Data.Editor.asmdef`:
```json
{
    "name": "SiegeBreaker.Data.Editor",
    "rootNamespace": "SiegeBreaker.Data.Editor",
    "references": [
        "SiegeBreaker.Data"
    ],
    "includePlatforms": [
        "Editor"
    ],
    "excludePlatforms": [],
    "allowUnsafeCode": false,
    "overrideReferences": false,
    "precompiledReferences": [],
    "autoReferenced": true,
    "defineConstraints": [],
    "versionDefines": [],
    "noEngineReferences": false
}
```

- [ ] **Step 2: 테스트 asmdef 작성**

`Assets/_Project/Tests/EditMode/Data/SiegeBreaker.Data.Tests.Editor.asmdef`:
```json
{
    "name": "SiegeBreaker.Data.Tests.Editor",
    "rootNamespace": "SiegeBreaker.Data.Tests",
    "references": [
        "SiegeBreaker.Data",
        "SiegeBreaker.Data.Editor",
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

`overrideReferences: true` + `precompiledReferences: ["nunit.framework.dll"]`는 NUnit 사용을 위해 필수. `autoReferenced: false`는 테스트 어셈블리가 다른 어셈블리에 자동 참조되지 않도록 (테스트는 자체 격리).

- [ ] **Step 3: Unity 인식 확인**

```
mcp__UnityMCP__refresh_unity(mode="force", scope="all", compile="request", wait_for_ready=true)
mcp__UnityMCP__read_console(types=["error","warning"], count=10)
```

Expected: 에러 0건. 두 asmdef 폴더에 .meta 파일 자동 생성 확인.

- [ ] **Step 4: 커밋**

```bash
git add Assets/_Project/Scripts/Data/Editor \
        Assets/_Project/Tests/EditMode
git commit -m "$(cat <<'EOF'
chore(data): add editor and test assembly definitions

- SiegeBreaker.Data.Editor: editor-only assembly for CSV importer
  (Editor platform, references SiegeBreaker.Data).
- SiegeBreaker.Data.Tests.Editor: NUnit-based EditMode test assembly
  (UNITY_INCLUDE_TESTS guard, autoReferenced=false for isolation).

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 5: TDD — `CsvLineReader`

CSV 텍스트를 `List<string[]>`로 파싱하는 작은 유틸. M1엔 따옴표·이스케이프 미지원 (디자이너에게 "쉼표/줄바꿈은 셀 안에 쓰지 말 것" 규칙 안내).

**Files:**
- Test: `Assets/_Project/Tests/EditMode/Data/CsvLineReaderTests.cs`
- Create: `Assets/_Project/Scripts/Data/Editor/CsvLineReader.cs`

- [ ] **Step 1: 실패하는 테스트 작성**

```csharp
using NUnit.Framework;
using SiegeBreaker.Data.Editor;

namespace SiegeBreaker.Data.Tests
{
    public class CsvLineReaderTests
    {
        [Test]
        public void Parse_HeaderAndTwoRows_ReturnsThreeRows()
        {
            string csv = "id,hp\nunit_a,100\nunit_b,200";
            var rows = CsvLineReader.Parse(csv);
            Assert.AreEqual(3, rows.Count);
            CollectionAssert.AreEqual(new[] { "id", "hp" }, rows[0]);
            CollectionAssert.AreEqual(new[] { "unit_a", "100" }, rows[1]);
            CollectionAssert.AreEqual(new[] { "unit_b", "200" }, rows[2]);
        }

        [Test]
        public void Parse_TrailingNewlineOrWhitespace_Ignored()
        {
            string csv = "id,hp\nunit_a,100\n\n   \n";
            var rows = CsvLineReader.Parse(csv);
            Assert.AreEqual(2, rows.Count);
        }

        [Test]
        public void Parse_TrimsWhitespaceInCells()
        {
            string csv = "id, hp \n unit_a , 100 ";
            var rows = CsvLineReader.Parse(csv);
            CollectionAssert.AreEqual(new[] { "id", "hp" }, rows[0]);
            CollectionAssert.AreEqual(new[] { "unit_a", "100" }, rows[1]);
        }

        [Test]
        public void Parse_HandlesCrLfLineEndings()
        {
            string csv = "id,hp\r\nunit_a,100\r\nunit_b,200\r\n";
            var rows = CsvLineReader.Parse(csv);
            Assert.AreEqual(3, rows.Count);
        }
    }
}
```

- [ ] **Step 2: 테스트 실행 → 실패 확인**

Unity Test Runner (Window > General > Test Runner > EditMode) 또는:
```
mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="CsvLineReaderTests")
```

Expected: 4 tests FAIL — `CsvLineReader` 클래스 없음 (CS0103).

- [ ] **Step 3: 최소 구현**

`Assets/_Project/Scripts/Data/Editor/CsvLineReader.cs`:
```csharp
using System.Collections.Generic;

namespace SiegeBreaker.Data.Editor
{
    public static class CsvLineReader
    {
        public static List<string[]> Parse(string csv)
        {
            var result = new List<string[]>();
            if (string.IsNullOrEmpty(csv)) return result;

            string[] lines = csv.Split('\n');
            foreach (string raw in lines)
            {
                string line = raw.TrimEnd('\r');
                if (string.IsNullOrWhiteSpace(line)) continue;

                string[] cells = line.Split(',');
                for (int i = 0; i < cells.Length; i++)
                    cells[i] = cells[i].Trim();
                result.Add(cells);
            }
            return result;
        }
    }
}
```

- [ ] **Step 4: 테스트 실행 → 통과 확인**

```
mcp__UnityMCP__refresh_unity(wait_for_ready=true)
mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="CsvLineReaderTests")
```

Expected: 4 tests PASS.

- [ ] **Step 5: 커밋**

```bash
git add Assets/_Project/Scripts/Data/Editor/CsvLineReader.cs \
        Assets/_Project/Scripts/Data/Editor/CsvLineReader.cs.meta \
        Assets/_Project/Tests/EditMode/Data/CsvLineReaderTests.cs \
        Assets/_Project/Tests/EditMode/Data/CsvLineReaderTests.cs.meta
git commit -m "$(cat <<'EOF'
feat(data): add CsvLineReader with TDD

Parses comma-separated text into List<string[]>; trims cells, skips
blank lines, handles CRLF. M1 scope omits quoted/escaped values
(designer convention: no commas/newlines in cell values).

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 6: TDD — `UnitCsvRow.TryParse`

CSV 한 행(`string[]`)을 typed `UnitCsvRow`로 파싱하면서 행 단위 검증(ID 정규식, enum, 숫자 범위) 수행.

**Files:**
- Test: `Assets/_Project/Tests/EditMode/Data/UnitCsvRowTests.cs`
- Create: `Assets/_Project/Scripts/Data/Editor/UnitCsvRow.cs`

- [ ] **Step 1: 실패하는 테스트 작성 (happy path + 각 에러 타입)**

```csharp
using NUnit.Framework;
using SiegeBreaker.Data;
using SiegeBreaker.Data.Editor;

namespace SiegeBreaker.Data.Tests
{
    public class UnitCsvRowTests
    {
        // 헤더 인덱스 가정: id,display_name,race,job,target_priority,attack_pattern,grade,hp,attack,range,attack_interval,move_speed
        private static readonly string[] ValidRow = {
            "unit_orc_warrior", "오크 전사", "Orc", "Warrior", "Nearest", "Single",
            "1", "100", "15", "1", "1.0", "1.0"
        };

        [Test]
        public void TryParse_ValidRow_Succeeds()
        {
            bool ok = UnitCsvRow.TryParse(ValidRow, rowNumber: 2, out var row, out string error);
            Assert.IsTrue(ok, $"Expected success but got: {error}");
            Assert.AreEqual("unit_orc_warrior", row.id);
            Assert.AreEqual("오크 전사", row.displayName);
            Assert.AreEqual(RaceType.Orc, row.race);
            Assert.AreEqual(JobType.Warrior, row.job);
            Assert.AreEqual(TargetPriority.Nearest, row.targetPriority);
            Assert.AreEqual(AttackPattern.Single, row.attackPattern);
            Assert.AreEqual(1, row.grade);
            Assert.AreEqual(100, row.hp);
            Assert.AreEqual(15, row.attack);
            Assert.AreEqual(1, row.range);
            Assert.AreEqual(1.0f, row.attackInterval);
            Assert.AreEqual(1.0f, row.moveSpeed);
        }

        [Test]
        public void TryParse_WrongColumnCount_Fails()
        {
            string[] bad = { "unit_a", "100" };
            bool ok = UnitCsvRow.TryParse(bad, rowNumber: 2, out _, out string error);
            Assert.IsFalse(ok);
            StringAssert.Contains("12개 컬럼", error);
        }

        [Test]
        public void TryParse_BadIdFormat_Fails()
        {
            string[] bad = (string[])ValidRow.Clone();
            bad[0] = "BadID_caps";
            bool ok = UnitCsvRow.TryParse(bad, rowNumber: 2, out _, out string error);
            Assert.IsFalse(ok);
            StringAssert.Contains("id", error);
        }

        [Test]
        public void TryParse_UnknownEnum_Fails()
        {
            string[] bad = (string[])ValidRow.Clone();
            bad[2] = "Ork"; // race 컬럼
            bool ok = UnitCsvRow.TryParse(bad, rowNumber: 2, out _, out string error);
            Assert.IsFalse(ok);
            StringAssert.Contains("race", error);
        }

        [Test]
        public void TryParse_HpZero_Fails()
        {
            string[] bad = (string[])ValidRow.Clone();
            bad[7] = "0";
            bool ok = UnitCsvRow.TryParse(bad, rowNumber: 2, out _, out string error);
            Assert.IsFalse(ok);
            StringAssert.Contains("hp", error);
        }

        [Test]
        public void TryParse_NegativeAttackInterval_Fails()
        {
            string[] bad = (string[])ValidRow.Clone();
            bad[10] = "-0.1";
            bool ok = UnitCsvRow.TryParse(bad, rowNumber: 2, out _, out string error);
            Assert.IsFalse(ok);
            StringAssert.Contains("attack_interval", error);
        }
    }
}
```

- [ ] **Step 2: 테스트 실행 → 실패 확인**

```
mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="UnitCsvRowTests")
```

Expected: 6 tests FAIL — `UnitCsvRow` 없음.

- [ ] **Step 3: 최소 구현**

`Assets/_Project/Scripts/Data/Editor/UnitCsvRow.cs`:
```csharp
using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace SiegeBreaker.Data.Editor
{
    public struct UnitCsvRow
    {
        public string id;
        public string displayName;
        public RaceType race;
        public JobType job;
        public TargetPriority targetPriority;
        public AttackPattern attackPattern;
        public int grade;
        public int hp;
        public int attack;
        public int range;
        public float attackInterval;
        public float moveSpeed;

        private static readonly Regex IdPattern = new(@"^unit_[a-z][a-z0-9_]*$");

        public static bool TryParse(string[] cells, int rowNumber, out UnitCsvRow row, out string error)
        {
            row = default;
            error = null;

            if (cells == null || cells.Length != 12)
            {
                error = $"Row {rowNumber}: 12개 컬럼이 필요. 현재 {cells?.Length ?? 0}.";
                return false;
            }

            // id
            if (!IdPattern.IsMatch(cells[0]))
            {
                error = $"Row {rowNumber}: id가 형식 오류 (^unit_[a-z][a-z0-9_]*$): '{cells[0]}'";
                return false;
            }
            row.id = cells[0];

            // display_name (비어있지만 않으면 OK)
            if (string.IsNullOrWhiteSpace(cells[1]))
            {
                error = $"Row {rowNumber}: display_name이 비어있음.";
                return false;
            }
            row.displayName = cells[1];

            // enums
            if (!Enum.TryParse(cells[2], out RaceType race))
            { error = $"Row {rowNumber}: race가 알려지지 않은 값: '{cells[2]}'"; return false; }
            row.race = race;

            if (!Enum.TryParse(cells[3], out JobType job))
            { error = $"Row {rowNumber}: job가 알려지지 않은 값: '{cells[3]}'"; return false; }
            row.job = job;

            if (!Enum.TryParse(cells[4], out TargetPriority tp))
            { error = $"Row {rowNumber}: target_priority가 알려지지 않은 값: '{cells[4]}'"; return false; }
            row.targetPriority = tp;

            if (!Enum.TryParse(cells[5], out AttackPattern ap))
            { error = $"Row {rowNumber}: attack_pattern가 알려지지 않은 값: '{cells[5]}'"; return false; }
            row.attackPattern = ap;

            // numerics (모두 InvariantCulture로 파싱하여 ',' vs '.' 로케일 이슈 회피)
            if (!int.TryParse(cells[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out int grade) || grade < 1)
            { error = $"Row {rowNumber}: grade는 1 이상의 정수: '{cells[6]}'"; return false; }
            row.grade = grade;

            if (!int.TryParse(cells[7], NumberStyles.Integer, CultureInfo.InvariantCulture, out int hp) || hp < 1)
            { error = $"Row {rowNumber}: hp는 1 이상의 정수: '{cells[7]}'"; return false; }
            row.hp = hp;

            if (!int.TryParse(cells[8], NumberStyles.Integer, CultureInfo.InvariantCulture, out int atk) || atk < 0)
            { error = $"Row {rowNumber}: attack은 0 이상의 정수: '{cells[8]}'"; return false; }
            row.attack = atk;

            if (!int.TryParse(cells[9], NumberStyles.Integer, CultureInfo.InvariantCulture, out int range) || range < 0)
            { error = $"Row {rowNumber}: range는 0 이상의 정수: '{cells[9]}'"; return false; }
            row.range = range;

            if (!float.TryParse(cells[10], NumberStyles.Float, CultureInfo.InvariantCulture, out float interval) || interval <= 0f)
            { error = $"Row {rowNumber}: attack_interval은 0보다 큰 실수: '{cells[10]}'"; return false; }
            row.attackInterval = interval;

            if (!float.TryParse(cells[11], NumberStyles.Float, CultureInfo.InvariantCulture, out float speed) || speed <= 0f)
            { error = $"Row {rowNumber}: move_speed는 0보다 큰 실수: '{cells[11]}'"; return false; }
            row.moveSpeed = speed;

            return true;
        }

        public static readonly string[] ExpectedHeader =
        {
            "id", "display_name", "race", "job", "target_priority", "attack_pattern",
            "grade", "hp", "attack", "range", "attack_interval", "move_speed"
        };
    }
}
```

- [ ] **Step 4: 테스트 실행 → 통과 확인**

```
mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="UnitCsvRowTests")
```

Expected: 6 tests PASS.

- [ ] **Step 5: 커밋**

```bash
git add Assets/_Project/Scripts/Data/Editor/UnitCsvRow.cs \
        Assets/_Project/Scripts/Data/Editor/UnitCsvRow.cs.meta \
        Assets/_Project/Tests/EditMode/Data/UnitCsvRowTests.cs \
        Assets/_Project/Tests/EditMode/Data/UnitCsvRowTests.cs.meta
git commit -m "$(cat <<'EOF'
feat(data): add UnitCsvRow.TryParse with row-level validation (TDD)

Validates id regex, all 4 enums, numeric ranges (hp>=1, attack>=0,
range>=0, attack_interval>0, move_speed>0). Returns explicit error
message with row number for designer feedback. InvariantCulture for
numeric parsing to avoid locale issues.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 7: TDD — `UnitDataValidator` (그룹 검증)

행 단위 통과 후, 같은 ID끼리 그룹핑된 결과에 대해 그룹 무결성·메타 일관성 검증.

**Files:**
- Test: `Assets/_Project/Tests/EditMode/Data/UnitDataValidatorTests.cs`
- Create: `Assets/_Project/Scripts/Data/Editor/UnitDataValidator.cs`

- [ ] **Step 1: 실패하는 테스트 작성**

```csharp
using System.Collections.Generic;
using NUnit.Framework;
using SiegeBreaker.Data;
using SiegeBreaker.Data.Editor;

namespace SiegeBreaker.Data.Tests
{
    public class UnitDataValidatorTests
    {
        private static UnitCsvRow MakeRow(string id, int grade,
            string displayName = "오크 전사",
            RaceType race = RaceType.Orc, JobType job = JobType.Warrior,
            TargetPriority tp = TargetPriority.Nearest, AttackPattern ap = AttackPattern.Single)
        {
            return new UnitCsvRow
            {
                id = id, displayName = displayName, race = race, job = job,
                targetPriority = tp, attackPattern = ap, grade = grade,
                hp = 100, attack = 10, range = 1, attackInterval = 1f, moveSpeed = 1f
            };
        }

        [Test]
        public void Validate_ThreeGradesConsistent_NoErrors()
        {
            var group = new List<UnitCsvRow>
            {
                MakeRow("unit_orc_warrior", 1),
                MakeRow("unit_orc_warrior", 2),
                MakeRow("unit_orc_warrior", 3),
            };
            var errors = new List<string>();
            UnitDataValidator.ValidateGroup("unit_orc_warrior", group, errors);
            Assert.IsEmpty(errors);
        }

        [Test]
        public void Validate_MissingGrade_Error()
        {
            var group = new List<UnitCsvRow>
            {
                MakeRow("unit_orc_warrior", 1),
                MakeRow("unit_orc_warrior", 3),
            };
            var errors = new List<string>();
            UnitDataValidator.ValidateGroup("unit_orc_warrior", group, errors);
            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("grade", errors[0]);
        }

        [Test]
        public void Validate_DuplicateGrade_Error()
        {
            var group = new List<UnitCsvRow>
            {
                MakeRow("unit_orc_warrior", 1),
                MakeRow("unit_orc_warrior", 1),
                MakeRow("unit_orc_warrior", 2),
            };
            var errors = new List<string>();
            UnitDataValidator.ValidateGroup("unit_orc_warrior", group, errors);
            Assert.IsTrue(errors.Count >= 1);
        }

        [Test]
        public void Validate_MetaInconsistent_Error()
        {
            var group = new List<UnitCsvRow>
            {
                MakeRow("unit_orc_warrior", 1, displayName: "오크 전사"),
                MakeRow("unit_orc_warrior", 2, displayName: "오크 궁수"), // displayName 불일치
                MakeRow("unit_orc_warrior", 3),
            };
            var errors = new List<string>();
            UnitDataValidator.ValidateGroup("unit_orc_warrior", group, errors);
            Assert.IsTrue(errors.Count >= 1);
            StringAssert.Contains("display_name", errors[0]);
        }
    }
}
```

- [ ] **Step 2: 테스트 실행 → 실패 확인**

```
mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="UnitDataValidatorTests")
```

Expected: 4 tests FAIL.

- [ ] **Step 3: 최소 구현**

`Assets/_Project/Scripts/Data/Editor/UnitDataValidator.cs`:
```csharp
using System.Collections.Generic;

namespace SiegeBreaker.Data.Editor
{
    public static class UnitDataValidator
    {
        // 결과 errors에 발견된 모든 에러 누적 (mutating).
        public static void ValidateGroup(string id, List<UnitCsvRow> group, List<string> errors)
        {
            if (group == null || group.Count == 0)
            {
                errors.Add($"id '{id}': 행 0개.");
                return;
            }

            // grade 1·2·3 정확히 한 번씩
            var seen = new HashSet<int>();
            foreach (var r in group)
            {
                if (!seen.Add(r.grade))
                    errors.Add($"id '{id}': grade {r.grade} 중복.");
            }
            for (int g = 1; g <= 3; g++)
            {
                if (!seen.Contains(g))
                    errors.Add($"id '{id}': grade {g} 누락.");
            }

            // 메타 일관성 (첫 행 기준)
            var first = group[0];
            for (int i = 1; i < group.Count; i++)
            {
                var r = group[i];
                if (r.displayName != first.displayName)
                    errors.Add($"id '{id}': display_name 불일치 ('{first.displayName}' vs '{r.displayName}').");
                if (r.race != first.race)
                    errors.Add($"id '{id}': race 불일치 ({first.race} vs {r.race}).");
                if (r.job != first.job)
                    errors.Add($"id '{id}': job 불일치 ({first.job} vs {r.job}).");
                if (r.targetPriority != first.targetPriority)
                    errors.Add($"id '{id}': target_priority 불일치 ({first.targetPriority} vs {r.targetPriority}).");
                if (r.attackPattern != first.attackPattern)
                    errors.Add($"id '{id}': attack_pattern 불일치 ({first.attackPattern} vs {r.attackPattern}).");
            }
        }
    }
}
```

- [ ] **Step 4: 테스트 실행 → 통과 확인**

Expected: 4 tests PASS.

- [ ] **Step 5: 커밋**

```bash
git add Assets/_Project/Scripts/Data/Editor/UnitDataValidator.cs \
        Assets/_Project/Scripts/Data/Editor/UnitDataValidator.cs.meta \
        Assets/_Project/Tests/EditMode/Data/UnitDataValidatorTests.cs \
        Assets/_Project/Tests/EditMode/Data/UnitDataValidatorTests.cs.meta
git commit -m "$(cat <<'EOF'
feat(data): add UnitDataValidator group-level checks (TDD)

Validates: each id has grades 1/2/3 exactly once, no duplicates;
metadata fields (displayName, race, job, targetPriority, attackPattern)
match across the 3 rows of the same unit. Errors accumulate so designer
sees all issues at once.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 8: `UnitDataAssetBuilder` (SO 생성/갱신)

행 그룹을 받아 `UnitData.asset` 파일을 생성하거나 기존 파일을 업데이트(GUID 보존). AssetDatabase 호출이 들어가서 단위 테스트가 무거우므로 직접 구현 후 E2E 테스트(Task 11)에서 커버.

**Files:**
- Create: `Assets/_Project/Scripts/Data/Editor/UnitDataAssetBuilder.cs`

- [ ] **Step 1: 구현**

`Assets/_Project/Scripts/Data/Editor/UnitDataAssetBuilder.cs`:
```csharp
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace SiegeBreaker.Data.Editor
{
    public static class UnitDataAssetBuilder
    {
        // 그룹 행들을 모아 한 UnitData 에셋을 만들거나 갱신한다. 경로는 outputFolder 기준.
        public static UnitData BuildOrUpdate(string id, List<UnitCsvRow> group, string outputFolder)
        {
            string fileName = "Unit_" + IdToPascalCase(id) + ".asset";
            string assetPath = Path.Combine(outputFolder, fileName).Replace('\\', '/');

            var existing = AssetDatabase.LoadAssetAtPath<UnitData>(assetPath);
            UnitData asset = existing != null ? existing : ScriptableObject.CreateInstance<UnitData>();

            var first = group[0];
            asset.id = first.id;
            asset.displayName = first.displayName;
            asset.race = first.race;
            asset.job = first.job;
            asset.targetPriority = first.targetPriority;
            asset.attackPattern = first.attackPattern;
            asset.gradeStats = new UnitGradeStats[3];

            foreach (var r in group)
            {
                asset.gradeStats[r.grade - 1] = new UnitGradeStats
                {
                    hp = r.hp,
                    attack = r.attack,
                    range = r.range,
                    attackInterval = r.attackInterval,
                    moveSpeed = r.moveSpeed
                };
            }

            if (existing == null)
            {
                EnsureFolder(outputFolder);
                AssetDatabase.CreateAsset(asset, assetPath);
            }
            else
            {
                EditorUtility.SetDirty(asset);
            }
            return asset;
        }

        public static string IdToPascalCase(string id)
        {
            // "unit_orc_warrior" → "OrcWarrior"
            const string prefix = "unit_";
            string body = id.StartsWith(prefix) ? id.Substring(prefix.Length) : id;
            var sb = new StringBuilder();
            bool capitalizeNext = true;
            foreach (char c in body)
            {
                if (c == '_') { capitalizeNext = true; continue; }
                sb.Append(capitalizeNext ? char.ToUpperInvariant(c) : c);
                capitalizeNext = false;
            }
            return sb.ToString();
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            // 부모 폴더부터 재귀 생성
            string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            string leaf = Path.GetFileName(folder);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
```

- [ ] **Step 2: 컴파일 확인**

```
mcp__UnityMCP__refresh_unity(wait_for_ready=true)
mcp__UnityMCP__read_console(types=["error","warning"], count=10)
```

Expected: 에러 0건.

- [ ] **Step 3: 커밋**

```bash
git add Assets/_Project/Scripts/Data/Editor/UnitDataAssetBuilder.cs \
        Assets/_Project/Scripts/Data/Editor/UnitDataAssetBuilder.cs.meta
git commit -m "$(cat <<'EOF'
feat(data): add UnitDataAssetBuilder for SO create/update

Maps row group to UnitData asset; preserves existing GUID via
LoadAssetAtPath + SetDirty path. ID-to-filename rule:
unit_orc_warrior -> Unit_OrcWarrior.asset. EnsureFolder helper
creates output folder if missing. E2E coverage in Task 11.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 9: `ManifestRebuilder`

`Assets/_Project/Data/Units/` 폴더 전체 스캔 → DataManifest.units[] 갱신.

**Files:**
- Create: `Assets/_Project/Scripts/Data/Editor/ManifestRebuilder.cs`

- [ ] **Step 1: 구현**

`Assets/_Project/Scripts/Data/Editor/ManifestRebuilder.cs`:
```csharp
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SiegeBreaker.Data.Editor
{
    public static class ManifestRebuilder
    {
        public static void RebuildUnits(DataManifest manifest, string unitsFolder)
        {
            if (manifest == null) throw new System.ArgumentNullException(nameof(manifest));

            string[] guids = AssetDatabase.FindAssets("t:UnitData", new[] { unitsFolder });
            var units = new List<UnitData>(guids.Length);
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var unit = AssetDatabase.LoadAssetAtPath<UnitData>(path);
                if (unit != null) units.Add(unit);
            }
            // id 알파벳 정렬 — 결정적 순서 보장
            units.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            manifest.units = units.ToArray();
            EditorUtility.SetDirty(manifest);
        }
    }
}
```

- [ ] **Step 2: 컴파일 확인**

Expected: 에러 0건.

- [ ] **Step 3: 커밋**

```bash
git add Assets/_Project/Scripts/Data/Editor/ManifestRebuilder.cs \
        Assets/_Project/Scripts/Data/Editor/ManifestRebuilder.cs.meta
git commit -m "$(cat <<'EOF'
feat(data): add ManifestRebuilder for Manifest.units[] sync

Scans the units folder via AssetDatabase.FindAssets and rebuilds the
DataManifest.units[] array in alphabetical id order (deterministic
output for git diffs). Stages and gameConfig fields are NOT touched —
designer wires those manually.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 10: `UnitDataImporter` (오케스트레이터 + 메뉴)

전체를 묶는 상위 진입점. 메뉴 클릭 → CSV 읽기 → 행 파싱 → 그룹 검증 → 에셋 빌드 → 매니페스트 갱신.

**Files:**
- Create: `Assets/_Project/Scripts/Data/Editor/UnitDataImporter.cs`

- [ ] **Step 1: 구현**

`Assets/_Project/Scripts/Data/Editor/UnitDataImporter.cs`:
```csharp
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace SiegeBreaker.Data.Editor
{
    public static class UnitDataImporter
    {
        // 경로 컨벤션 (spec 명시)
        public const string CsvPath       = "Assets/_Project/Data/CSV/units.csv";
        public const string UnitsFolder   = "Assets/_Project/Data/Units";
        public const string ManifestPath  = "Assets/_Project/Data/DataManifest.asset";

        [MenuItem("Tools/SiegeBreaker/Import Unit CSV")]
        public static void ImportFromMenu()
        {
            string csv = File.Exists(CsvPath) ? File.ReadAllText(CsvPath, Encoding.UTF8) : null;
            if (csv == null)
            {
                Debug.LogError($"[UnitDataImporter] CSV not found: {CsvPath}");
                return;
            }
            var manifest = AssetDatabase.LoadAssetAtPath<DataManifest>(ManifestPath);
            if (manifest == null)
            {
                Debug.LogError($"[UnitDataImporter] DataManifest not found: {ManifestPath}. Inspector에서 미리 생성하세요.");
                return;
            }

            var errors = new List<string>();
            int created = ImportCsv(csv, manifest, UnitsFolder, errors);

            if (errors.Count > 0)
            {
                foreach (var e in errors) Debug.LogError($"[UnitDataImporter] {e}");
                Debug.LogError($"[UnitDataImporter] {errors.Count}개 에러로 임포트 취소.");
                return;
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[UnitDataImporter] 완료. {created}개 unit 갱신/생성.");
        }

        // 테스트에서 직접 호출하는 진입점 — 부분 적용 안 함 (errors 비어있을 때만 호출처가 SaveAssets).
        public static int ImportCsv(string csv, DataManifest manifest, string unitsFolder, List<string> errors)
        {
            var rows = CsvLineReader.Parse(csv);
            if (rows.Count < 2)
            {
                errors.Add("CSV에 데이터 행이 없음.");
                return 0;
            }

            // 헤더 검증
            var header = rows[0];
            if (!HeaderMatches(header, UnitCsvRow.ExpectedHeader))
            {
                errors.Add($"헤더 불일치. 기대: [{string.Join(",", UnitCsvRow.ExpectedHeader)}], 받음: [{string.Join(",", header)}]");
                return 0;
            }

            // 행 파싱 (행 번호는 1-based, 헤더가 row 1, 데이터는 row 2부터)
            var parsed = new List<UnitCsvRow>();
            for (int i = 1; i < rows.Count; i++)
            {
                if (UnitCsvRow.TryParse(rows[i], rowNumber: i + 1, out var row, out string err))
                    parsed.Add(row);
                else
                    errors.Add(err);
            }
            if (errors.Count > 0) return 0; // 행 단위 에러 있으면 중단

            // 그룹핑
            var byId = new Dictionary<string, List<UnitCsvRow>>();
            foreach (var r in parsed)
            {
                if (!byId.TryGetValue(r.id, out var list))
                {
                    list = new List<UnitCsvRow>();
                    byId[r.id] = list;
                }
                list.Add(r);
            }

            // 그룹 검증
            foreach (var (id, group) in byId)
                UnitDataValidator.ValidateGroup(id, group, errors);
            if (errors.Count > 0) return 0;

            // 에셋 빌드/갱신
            int count = 0;
            foreach (var (id, group) in byId)
            {
                UnitDataAssetBuilder.BuildOrUpdate(id, group, unitsFolder);
                count++;
            }

            // 매니페스트 갱신
            ManifestRebuilder.RebuildUnits(manifest, unitsFolder);
            return count;
        }

        private static bool HeaderMatches(string[] actual, string[] expected)
        {
            if (actual.Length != expected.Length) return false;
            for (int i = 0; i < expected.Length; i++)
                if (actual[i] != expected[i]) return false;
            return true;
        }
    }
}
```

- [ ] **Step 2: 컴파일 확인**

Expected: 에러 0건. `Tools > SiegeBreaker > Import Unit CSV` 메뉴가 Unity 상단에 나타나는지 확인.

- [ ] **Step 3: 커밋**

```bash
git add Assets/_Project/Scripts/Data/Editor/UnitDataImporter.cs \
        Assets/_Project/Scripts/Data/Editor/UnitDataImporter.cs.meta
git commit -m "$(cat <<'EOF'
feat(data): add UnitDataImporter menu entry and orchestration

Wires CsvLineReader -> UnitCsvRow.TryParse -> UnitDataValidator ->
UnitDataAssetBuilder -> ManifestRebuilder. Menu: Tools > SiegeBreaker
> Import Unit CSV. Fail-fast: any error aborts the entire import,
nothing is saved. ImportCsv exposed as testable static for E2E.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 11: E2E 테스트 — `UnitDataImporterE2ETests`

합성 CSV 문자열로 임포터 호출 → 임시 폴더에 SO 생성 검증 → cleanup.

**Files:**
- Test: `Assets/_Project/Tests/EditMode/Data/UnitDataImporterE2ETests.cs`

- [ ] **Step 1: 테스트 작성**

```csharp
using System.Collections.Generic;
using NUnit.Framework;
using SiegeBreaker.Data;
using SiegeBreaker.Data.Editor;
using UnityEditor;
using UnityEngine;

namespace SiegeBreaker.Data.Tests
{
    public class UnitDataImporterE2ETests
    {
        private const string TempFolder = "Assets/_TempTestUnits";
        private DataManifest _manifest;

        [SetUp]
        public void SetUp()
        {
            if (!AssetDatabase.IsValidFolder(TempFolder))
                AssetDatabase.CreateFolder("Assets", "_TempTestUnits");
            _manifest = ScriptableObject.CreateInstance<DataManifest>();
        }

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(TempFolder);
            Object.DestroyImmediate(_manifest);
        }

        [Test]
        public void ImportCsv_ValidRows_CreatesAssetsAndPopulatesManifest()
        {
            string csv =
                "id,display_name,race,job,target_priority,attack_pattern,grade,hp,attack,range,attack_interval,move_speed\n" +
                "unit_orc_warrior,오크 전사,Orc,Warrior,Nearest,Single,1,100,15,1,1.0,1.0\n" +
                "unit_orc_warrior,오크 전사,Orc,Warrior,Nearest,Single,2,180,28,1,0.95,1.05\n" +
                "unit_orc_warrior,오크 전사,Orc,Warrior,Nearest,Single,3,300,50,2,0.9,1.1\n";

            var errors = new List<string>();
            int count = UnitDataImporter.ImportCsv(csv, _manifest, TempFolder, errors);

            Assert.IsEmpty(errors, "Expected no errors. Got: " + string.Join("; ", errors));
            Assert.AreEqual(1, count);

            string assetPath = TempFolder + "/Unit_OrcWarrior.asset";
            var asset = AssetDatabase.LoadAssetAtPath<UnitData>(assetPath);
            Assert.IsNotNull(asset, $"Expected asset at {assetPath}");
            Assert.AreEqual("unit_orc_warrior", asset.id);
            Assert.AreEqual(3, asset.gradeStats.Length);
            Assert.AreEqual(100, asset.gradeStats[0].hp);
            Assert.AreEqual(180, asset.gradeStats[1].hp);
            Assert.AreEqual(300, asset.gradeStats[2].hp);

            Assert.AreEqual(1, _manifest.units.Length);
            Assert.AreSame(asset, _manifest.units[0]);
            Assert.AreSame(asset, _manifest.FindUnit("unit_orc_warrior"));
        }

        [Test]
        public void ImportCsv_InvalidRow_NoAssetCreated()
        {
            string csv =
                "id,display_name,race,job,target_priority,attack_pattern,grade,hp,attack,range,attack_interval,move_speed\n" +
                "unit_orc_warrior,오크 전사,Ork,Warrior,Nearest,Single,1,100,15,1,1.0,1.0\n"; // race "Ork" 오타

            var errors = new List<string>();
            int count = UnitDataImporter.ImportCsv(csv, _manifest, TempFolder, errors);

            Assert.AreEqual(0, count);
            Assert.IsNotEmpty(errors);
            string assetPath = TempFolder + "/Unit_OrcWarrior.asset";
            Assert.IsNull(AssetDatabase.LoadAssetAtPath<UnitData>(assetPath));
        }

        [Test]
        public void ImportCsv_MissingGrade_NoAssetCreated()
        {
            string csv =
                "id,display_name,race,job,target_priority,attack_pattern,grade,hp,attack,range,attack_interval,move_speed\n" +
                "unit_orc_warrior,오크 전사,Orc,Warrior,Nearest,Single,1,100,15,1,1.0,1.0\n" +
                "unit_orc_warrior,오크 전사,Orc,Warrior,Nearest,Single,3,300,50,2,0.9,1.1\n"; // grade 2 누락

            var errors = new List<string>();
            int count = UnitDataImporter.ImportCsv(csv, _manifest, TempFolder, errors);

            Assert.AreEqual(0, count);
            Assert.IsNotEmpty(errors);
        }
    }
}
```

- [ ] **Step 2: 테스트 실행 → 통과 확인**

```
mcp__UnityMCP__run_tests(test_mode="editmode", test_filter="UnitDataImporterE2ETests")
```

Expected: 3 tests PASS.

- [ ] **Step 3: 전체 테스트 실행 (회귀 확인)**

```
mcp__UnityMCP__run_tests(test_mode="editmode")
```

Expected: 모든 테스트(약 17건) PASS.

- [ ] **Step 4: 커밋**

```bash
git add Assets/_Project/Tests/EditMode/Data/UnitDataImporterE2ETests.cs \
        Assets/_Project/Tests/EditMode/Data/UnitDataImporterE2ETests.cs.meta
git commit -m "$(cat <<'EOF'
test(data): add E2E tests for UnitDataImporter

Three scenarios: valid 3-grade group creates asset and populates
manifest; invalid row (bad enum) aborts with no side effects; missing
grade aborts. Uses Assets/_TempTestUnits/ for isolation; SetUp/TearDown
ensure cleanup.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 12: 실 자산 생성 — GameConfig, Stage_Test01, DataManifest

이제 임포터가 동작하니 실 게임용 자산을 만든다. Inspector에서 직접 또는 Unity MCP로.

**Files (assets):**
- Create: `Assets/_Project/Data/Configs/GameConfig.asset`
- Create: `Assets/_Project/Data/Stages/Stage_Test01.asset`
- Create: `Assets/_Project/Data/DataManifest.asset`

- [ ] **Step 1: GameConfig 에셋 생성**

Unity MCP:
```
mcp__UnityMCP__manage_asset(
  action="create",
  path="Assets/_Project/Data/Configs/GameConfig.asset",
  asset_type="SiegeBreaker.Data.GameConfig"
)
```

또는 Unity Editor: Project 창에서 `_Project/Data/Configs/` 우클릭 → Create > SiegeBreaker > Data > Game Config → 이름 `GameConfig` 확인. 기본값(tickIntervalMs=50, graceTimeAfterMoveSeconds=0.3) 그대로 사용.

- [ ] **Step 2: Stage_Test01 에셋 생성 + 필드 채우기**

Unity MCP (생성):
```
mcp__UnityMCP__manage_asset(
  action="create",
  path="Assets/_Project/Data/Stages/Stage_Test01.asset",
  asset_type="SiegeBreaker.Data.StageData"
)
```

Inspector에서 다음 값으로 편집 (또는 MCP `manage_asset action="modify"` + `properties`):
- id: `stage_test_01`
- displayName: `테스트 스테이지`
- boardWidth: `3`
- boardHeight: `3`
- wallHp: `100`
- waves (배열 길이 2):
  - waves[0]: startDelaySeconds=2.0, enemyCount=3, spawnInterval=1.0, laneSelection=Random, laneIndex=0
  - waves[1]: startDelaySeconds=15.0, enemyCount=5, spawnInterval=0.8, laneSelection=Specific, laneIndex=1

- [ ] **Step 3: DataManifest 에셋 생성**

Unity MCP:
```
mcp__UnityMCP__manage_asset(
  action="create",
  path="Assets/_Project/Data/DataManifest.asset",
  asset_type="SiegeBreaker.Data.DataManifest"
)
```

Inspector에서 `gameConfig` 필드에 GameConfig.asset 드래그, `stages` 배열 길이 1로 늘리고 Stage_Test01.asset 드래그. `units`는 임포터가 채울 것 — 비워둠.

- [ ] **Step 4: 콘솔 확인**

```
mcp__UnityMCP__read_console(types=["error","warning"], count=10)
```

Expected: 에러 0건. OnValidate 경고도 없어야 함 (id가 형식 맞으면).

- [ ] **Step 5: 커밋**

```bash
git add Assets/_Project/Data/Configs/GameConfig.asset \
        Assets/_Project/Data/Configs/GameConfig.asset.meta \
        Assets/_Project/Data/Stages/Stage_Test01.asset \
        Assets/_Project/Data/Stages/Stage_Test01.asset.meta \
        Assets/_Project/Data/DataManifest.asset \
        Assets/_Project/Data/DataManifest.asset.meta
git commit -m "$(cat <<'EOF'
chore(data): add GameConfig, Stage_Test01, DataManifest assets

GameConfig with M1 defaults (tick=50ms, grace=0.3s).
Stage_Test01: 3x3 board, 100 HP wall, 2 waves (random + specific lane).
DataManifest with manual refs to gameConfig and stages[]; units[] left
empty for the importer to fill in next task.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 13: `units.csv` 작성 + 임포터 실행

M1 샘플 데이터로 9행 CSV 작성 → 메뉴 클릭 → 9유닛 SO 자동 생성 + DataManifest.units 채워짐.

**Files:**
- Create: `Assets/_Project/Data/CSV/units.csv`
- Created by importer: `Assets/_Project/Data/Units/Unit_OrcWarrior.asset` 외 2개

- [ ] **Step 1: CSV 작성**

`Assets/_Project/Data/CSV/units.csv` (UTF-8, no BOM):
```csv
id,display_name,race,job,target_priority,attack_pattern,grade,hp,attack,range,attack_interval,move_speed
unit_orc_warrior,오크 전사,Orc,Warrior,Nearest,Single,1,100,15,1,1.0,1.0
unit_orc_warrior,오크 전사,Orc,Warrior,Nearest,Single,2,180,28,1,0.95,1.05
unit_orc_warrior,오크 전사,Orc,Warrior,Nearest,Single,3,300,50,2,0.9,1.1
unit_orc_archer,오크 궁수,Orc,Archer,Farthest,Single,1,70,12,3,0.8,1.0
unit_orc_archer,오크 궁수,Orc,Archer,Farthest,Single,2,120,22,3,0.75,1.05
unit_orc_archer,오크 궁수,Orc,Archer,Farthest,Single,3,200,38,4,0.7,1.1
unit_orc_wizard,오크 마법사,Orc,Wizard,MaxCluster,Splash,1,60,18,2,1.2,0.9
unit_orc_wizard,오크 마법사,Orc,Wizard,MaxCluster,Splash,2,110,32,2,1.15,0.95
unit_orc_wizard,오크 마법사,Orc,Wizard,MaxCluster,Splash,3,180,55,3,1.1,1.0
```

PowerShell로 UTF-8(no BOM) 보장:
```powershell
$content = Get-Content "E:\Siege Breaker\Assets\_Project\Data\CSV\units.csv" -Raw
[System.IO.File]::WriteAllText("E:\Siege Breaker\Assets\_Project\Data\CSV\units.csv", $content, (New-Object System.Text.UTF8Encoding $false))
```

(Write 도구로 작성하면 보통 UTF-8 no BOM이라 추가 변환 불필요. 위는 의심될 때만.)

- [ ] **Step 2: 임포터 실행**

Unity Editor: 메뉴 `Tools > SiegeBreaker > Import Unit CSV` 클릭.

또는 MCP:
```
mcp__UnityMCP__execute_menu_item(menu_path="Tools/SiegeBreaker/Import Unit CSV")
```

- [ ] **Step 3: 결과 확인**

```
mcp__UnityMCP__read_console(types=["all"], count=20)
```

Expected: `[UnitDataImporter] 완료. 3개 unit 갱신/생성.` 같은 로그. 에러 없음.

`Assets/_Project/Data/Units/`에 3개 SO 파일:
```
mcp__UnityMCP__manage_asset(action="search", path="Assets/_Project/Data/Units", filter_type="UnitData")
```

Expected: Unit_OrcWarrior.asset, Unit_OrcArcher.asset, Unit_OrcWizard.asset.

DataManifest.units에 3개 ref 채워짐 — Inspector 또는:
```
mcp__UnityMCP__manage_asset(action="get_info", path="Assets/_Project/Data/DataManifest.asset")
```

- [ ] **Step 4: 커밋**

```bash
git add Assets/_Project/Data/CSV/units.csv Assets/_Project/Data/CSV/units.csv.meta \
        "Assets/_Project/Data/Units/Unit_OrcWarrior.asset" "Assets/_Project/Data/Units/Unit_OrcWarrior.asset.meta" \
        "Assets/_Project/Data/Units/Unit_OrcArcher.asset" "Assets/_Project/Data/Units/Unit_OrcArcher.asset.meta" \
        "Assets/_Project/Data/Units/Unit_OrcWizard.asset" "Assets/_Project/Data/Units/Unit_OrcWizard.asset.meta" \
        Assets/_Project/Data/DataManifest.asset
git commit -m "$(cat <<'EOF'
chore(data): add M1 unit CSV and import-generated UnitData assets

units.csv carries 3 Orc units (Warrior, Archer, Wizard) x 3 grades each.
Importer ran via Tools > SiegeBreaker > Import Unit CSV; output is
Unit_OrcWarrior/Archer/Wizard.asset and DataManifest.units[] populated.

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

### Task 14: Bootstrap.unity 와이어링

`Bootstrap.unity` 씬에 `DataBootstrap` GameObject를 추가하고 `_manifest` 필드에 DataManifest.asset을 할당.

**Files:**
- Modify: `Assets/_Project/Scenes/Bootstrap.unity`

- [ ] **Step 1: 씬 로드**

```
mcp__UnityMCP__manage_scene(action="load", scene_path="Assets/_Project/Scenes/Bootstrap.unity")
```

또는 Unity Editor에서 더블클릭으로 열기.

- [ ] **Step 2: DataBootstrap GameObject 생성 + 컴포넌트 추가**

Unity MCP:
```
mcp__UnityMCP__manage_gameobject(
  action="create",
  name="DataBootstrap",
  components_to_add=["SiegeBreaker.Data.DataBootstrap"]
)
```

또는 Unity Editor: Hierarchy 우클릭 > Create Empty → 이름 `DataBootstrap` → Inspector > Add Component > "Data Bootstrap" 검색·추가.

- [ ] **Step 3: `_manifest` 필드에 ref 할당**

Unity Editor: Hierarchy의 DataBootstrap 선택 → Inspector의 Data Bootstrap 컴포넌트의 `_Manifest` 필드 옆 동그라미 클릭 → DataManifest.asset 선택. 또는 Project 창에서 DataManifest.asset 드래그.

또는 Unity MCP:
```
mcp__UnityMCP__manage_components(
  action="set_property",
  target="DataBootstrap",
  search_method="by_name",
  component_type="SiegeBreaker.Data.DataBootstrap",
  property_name="_manifest",
  property_value="Assets/_Project/Data/DataManifest.asset"
)
```
(MCP 시그니처가 다를 수 있음. 첫 시도가 실패하면 Unity Editor 사용 권장.)

- [ ] **Step 4: 씬 저장**

```
mcp__UnityMCP__manage_scene(action="save")
```

또는 Unity Editor: Ctrl+S.

- [ ] **Step 5: Play 모드 검증**

Unity Editor에서 Play 버튼 클릭 → Bootstrap 씬이 로드되며 콘솔에 `[DataBootstrap] DataManifest 미할당...` 같은 에러가 **없어야** 함. Stop으로 빠져나옴.

또는 MCP:
```
mcp__UnityMCP__manage_editor(action="play")
mcp__UnityMCP__read_console(types=["error","warning"], count=10)
mcp__UnityMCP__manage_editor(action="stop")
```

Expected: Play 중 에러/경고 0건.

- [ ] **Step 6: 커밋**

```bash
git add Assets/_Project/Scenes/Bootstrap.unity
git commit -m "$(cat <<'EOF'
chore(scene): wire DataBootstrap into Bootstrap.unity

Adds DataBootstrap GameObject with DataManifest reference assigned.
Awake-time install: GameData.Manifest is set before any other scene
work begins. Verified via Play mode (no console errors).

Co-Authored-By: Claude Opus 4.7 (1M context) <noreply@anthropic.com>
EOF
)"
```

---

## Done Definition

전체 완료 시 다음 모두 만족:

- [ ] `git log --oneline | head -14` — 14개 커밋(Task별 1개) 추가됨
- [ ] Unity 콘솔 에러/경고 0건
- [ ] EditMode 테스트 17건 모두 PASS
- [ ] `Tools > SiegeBreaker > Import Unit CSV` 메뉴 동작 — units.csv 수정 후 재실행 시 9개 SO 갱신
- [ ] Play 모드 진입 시 `GameData.Manifest != null` (Bootstrap의 Awake에서 채워짐)
- [ ] `_Project/Data/Units/`에 3개 Unit_*.asset 존재
- [ ] `DataManifest.asset`의 units[]가 3개, stages[]가 1개, gameConfig 할당됨

## Out of Scope (Reminder)

이 plan에서 의도적으로 제외:
- EnemyData (M2 진입 시 추가)
- Modifier 시스템 (M2)
- StageData/GameConfig CSV 임포터 (M2+, 자산 수 늘 때)
- Addressables 비동기 로딩 (M2+)
- 자동 file-watch (메뉴 클릭만)
- PlayMode 테스트 (B 단계부터 가치 생김)
- 씬 전이 (F 단계에서 추가)
- UnitData 스프라이트/모션 ref (E 단계)
