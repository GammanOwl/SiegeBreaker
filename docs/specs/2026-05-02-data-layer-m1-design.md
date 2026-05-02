# M1 데이터 레이어 설계

**상태**: 진행 중 (WIP — 브레인스토밍 진행에 따라 계속 갱신)
**작성일**: 2026-05-02
**대상 마일스톤**: M1 (3×3 보드, 1종족 × 3직업 × 3등급, 사거리 단순화)

---

## 결정 이력

각 결정은 질문 → 옵션 → 선택 → 근거 순으로 기록.

### Q1. 데이터 레이어 설계 범위
- **옵션**: (1) M1 필수만 / (2) M1+M2 / (3) 7종 전체
- **선택**: **(1) M1 필수만** — `UnitData`, `StageData`, `Configs` 3종
- **근거**: 데이터 모델은 만들어 본 후 알게 되는 것이 많음. M2 미사용 추상은 부풀림. "Three similar lines is better than premature abstraction" (CLAUDE.md).

### Q2. 등급(Grade) 표현 방식
- **옵션**: (1) 등급별 개별 SO / (2) 단일 SO + 등급 배열 / (3) 베이스 + 등급 분리
- **선택**: **(2) 단일 SO + 등급 배열**
- **근거**: 머지=같은 정체성·스탯만 변경. 한 SO 묶기가 자연스러움. 파일 수 27→9. 머지 로직 `unit.GradeIndex++` 한 줄.

### Q3. UnitData 클래스 구조
- **옵션**: (1) Flat 단일 클래스 / (2) 직업별 서브클래스 / (3) Composition (전략 SO)
- **선택**: **(1) Flat**
- **근거**: 데이터 드리븐 원칙. 사거리·공격패턴·타깃우선순위 enum 5종으로 M1 직업 차이 표현 가능. 직업 추가 = SO 추가 (코드 무변경).

### Q4. M1 적 처리 방식
- **옵션**: (a) 샌드박스(적 없음) / (b) 적 1종 하드코딩 / (c) StageData 인라인
- **선택**: **(b) 하드코딩 1종**
- **근거**: M1 검증 목표(보드·사거리·머지)에 더미 적이면 충분. StageData 인라인하면 M2 EnemyData 도입 시 스키마 깨짐.

### Q5. Modifier 시스템 도입 시점
- **옵션**: (a) 도입 안 함 / (b) 스켈레톤 / (c) 풀 구현
- **선택**: **(a) 도입 안 함**
- **근거**: M1에 Modifier 소스 0개 — 사용처 없는 추상은 premature. M2에서 시너지 만들어보고 결정.

### Q6. WaveDef 라인 선택 표현
- **옵션**: (1) 매직 넘버 (-1 = 랜덤) / (2) 별도 enum 명시
- **선택**: **(2) enum 명시** — `LaneSelection { Specific, Random }` + `laneIndex` 분리
- **근거**: -1 매직 넘버는 의도 불명확. enum이 자기 문서화.

### Q7. Manifest + Registry 분리 vs Manifest 단독
- **옵션**: (A) 두 레이어 (Manifest + Registry) / (B) Manifest 단독 / (C) Registry만 / (D) SO에 직접 박기
- **선택**: **(B) Manifest 단독**
- **근거**: M1 자산 9개 규모면 `Array.Find` 충분. Registry의 Dictionary 캐시·async·LRU 모두 M1엔 불필요. M3+에서 자산 폭증 시 Registry 격상 (호출 사이트 변경 최소).

### Q8. CSV 등급 표현: 행 vs 열
- **옵션**: (1) 등급당 한 행 (multi-row, id로 그룹핑) / (2) 등급별 컬럼 (`hp_g1, hp_g2, ...`)
- **선택**: **(1) 행 분리**
- **근거**: 등급 추가/제거 유연 (M4 7등급 합성 대비 컬럼 폭증 회피). 단점인 메타필드 중복은 임포터의 일관성 검증으로 흡수.

### Q9. CSV 임포트 범위
- **옵션**: 모든 SO 타입 / 다량 데이터만
- **선택**: **다량 데이터만 — Units만 CSV, Stage/Config는 Inspector 수기**
- **근거**: M1엔 stage 1개·config 1개 → CSV 인프라 만드는 비용 > Inspector 편집 비용. M2+에서 데이터 늘면 그때 추가.

### Q10. 검증 실패 처리
- **옵션**: 부분 적용 / 전체 취소
- **선택**: **전체 취소 (fail-fast)**
- **근거**: 부분 적용은 SO 일관성 깨짐. 디자이너 입장에서 "에러 모두 보고 한번에 고치는" UX가 더 명료.

---

## 디자인

### Section 1: 아키텍처 개요 (✅ 합의됨)

세 책임 분리:
- **Authoring**: Excel/Sheets → CSV (`Assets/_Project/Data/CSV/*.csv`)
- **Editor Importer**: 메뉴 클릭으로 CSV → SO 변환. `SiegeBreaker.Data.Editor` 어셈블리 (Editor 전용 asmdef 신규).
- **Asset Repository**: `Assets/_Project/Data/{Units,Stages,Configs}/*.asset` + 단일 `DataManifest.asset`
- **Runtime 접근점**: Bootstrap 씬의 `DataBootstrap` MonoBehaviour가 매니페스트 직접 ref 보유 → `GameData.Manifest`로 정적 노출. M1엔 별도 Registry 클래스 없음.

핵심 결정:
- **로딩**: M1은 DataManifest 단독 (Registry 미도입). Bootstrap에서 직렬화 ref로 한 번 잡고 정적 노출. Addressables는 M2+ 또는 자산 폭증 시점에.
- **데이터 단위**: 디자이너 친화 단위(float 초). 런타임에서 정수 tick 변환.
- **Editor 어셈블리 분리**: 임포터는 빌드 미포함.

### Section 2: SO 클래스 상세 (✅ 합의됨)

#### `UnitData`
```csharp
public class UnitData : ScriptableObject
{
    public string id;                       // snake_case, e.g. "unit_orc_warrior"
    public string displayName;              // e.g. "오크 전사"
    public RaceType race;                   // M1: Orc만 사용
    public JobType job;                     // M1: Warrior, Archer, Wizard
    public TargetPriority targetPriority;   // 7종 enum (스펙 6.3)
    public AttackPattern attackPattern;     // 4종 enum (스펙 6.4)
    public UnitGradeStats[] gradeStats;     // 길이 3, index = grade-1
}

[Serializable]
public struct UnitGradeStats
{
    public int hp;
    public int attack;
    public int range;                       // 체비셰프 셀 수
    public float attackInterval;            // 초. 런타임 tick 변환
    public float moveSpeed;                 // 셀/초. 런타임 tick/셀 변환
}
```

**Enum 7종**: `RaceType`, `JobType`, `TargetPriority`, `AttackPattern` 모두 7×6 매트릭스 전체 멤버 미리 선언. M1엔 일부만 사용. 향후 enum만 확장.

**스프라이트/모션 ref 미포함** — E 단계에서 `UnitSpriteSet`/`MotionConfig` 추가. M1 데모는 색상 사각형으로 시각화.

#### `StageData`
```csharp
public class StageData : ScriptableObject
{
    public string id;
    public string displayName;
    public int boardWidth;                  // M1: 3
    public int boardHeight;                 // M1: 3
    public int wallHp;                      // 0이면 패배
    public WaveDef[] waves;
}

[Serializable]
public struct WaveDef
{
    public float startDelaySeconds;
    public int enemyCount;
    public float spawnInterval;
    public LaneSelection laneSelection;     // Specific 또는 Random
    public int laneIndex;                   // laneSelection == Specific일 때만 의미 있음
}

public enum LaneSelection { Specific, Random }
```

M1 단순화: `enemyType` 필드 없음 (적 코드 하드코딩). 시간 기반 트리거만. 라인 선택은 enum으로 명시 (-1 매직 넘버 회피).

#### `GameConfig`
```csharp
public class GameConfig : ScriptableObject
{
    public int tickIntervalMs = 50;
    public float graceTimeAfterMoveSeconds = 0.3f;
}
```

M1 범위: 시뮬 핵심 값 2개. `GridConfig`(C), `MotionConfig`(E)는 그 시스템 설계 시 추가.

#### `DataManifest` (단순화: M1은 Registry 없음)
```csharp
public class DataManifest : ScriptableObject
{
    public UnitData[] units;
    public StageData[] stages;
    public GameConfig gameConfig;

    // M1 finder (9 unit 규모: Array.Find의 O(N)으로 충분)
    public UnitData FindUnit(string id) => Array.Find(units, u => u.id == id);
    public StageData FindStage(string id) => Array.Find(stages, s => s.id == id);
}
```

#### 정적 접근점: `GameData`
```csharp
public static class GameData
{
    public static DataManifest Manifest { get; private set; }
    internal static void SetManifest(DataManifest m) => Manifest = m;
}
```

Bootstrap 씬의 `DataBootstrap` MonoBehaviour가 직렬화 ref로 매니페스트를 들고 있다가 Awake/Start에서 `GameData.SetManifest(_manifest)` 호출. 이후 모든 게임플레이 코드는 `GameData.Manifest.FindUnit("unit_orc_warrior")` 식으로 접근.

**왜 Registry 안 두나 (M1 한정)**:
- 9개 unit, 1개 stage 규모면 `Array.Find`의 O(N)으로 충분
- Dictionary 캐시·async 로딩·LRU 등 Registry가 가져올 동작이 M1엔 모두 불필요
- Manifest의 finder 메서드 = 순수 함수, 상태/로직 없음 → "단일 책임 위반" 부담 미미
- M3-M5에서 자산 수가 폭증하면 Registry 도입 (Manifest finder를 Dictionary 기반으로 바꾸거나, GameData를 Registry로 격상). 호출 사이트 변경 최소.

### Section 3: CSV 임포터 + 파일 형식 (✅ 합의됨)

#### 임포트 범위 (M1 한정)

| 데이터 | 임포터 | 이유 |
|---|---|---|
| `UnitData` | ✅ CSV | 9개 stat rows. 등급 비교·일괄 수정 빈번. |
| `StageData` | ❌ Inspector 수기 | M1엔 스테이지 1개. |
| `GameConfig` | ❌ Inspector 수기 | 단일 인스턴스, 2 필드. |

원칙: 임포터는 *반복적·다량*인 데이터에만. M2+에서 스테이지 늘면 stages.csv 도입.

#### CSV 위치

```
Assets/_Project/Data/CSV/units.csv      ← UTF-8 인코딩 (한글 displayName)
```

#### 형식: 등급당 한 행 (Multi-row)

```csv
id,display_name,race,job,target_priority,attack_pattern,grade,hp,attack,range,attack_interval,move_speed
unit_orc_warrior,오크 전사,Orc,Warrior,Nearest,Single,1,100,15,1,1.0,1.0
unit_orc_warrior,오크 전사,Orc,Warrior,Nearest,Single,2,180,28,1,0.95,1.05
unit_orc_warrior,오크 전사,Orc,Warrior,Nearest,Single,3,300,50,2,0.9,1.1
unit_orc_archer,오크 궁수,Orc,Archer,Farthest,Single,1,70,12,3,0.8,1.0
...
```

행 분리 채택 근거: 등급 추가 시 컬럼 폭증 회피 (M4 7등급 합성 대비). 단점은 메타필드 중복 → 임포터가 첫 행만 채택 + 일관성 검증.

#### 임포터 구조

- 위치: `_Project/Scripts/Data/Editor/UnitDataImporter.cs`
- 어셈블리: 신규 `SiegeBreaker.Data.Editor.asmdef` (Editor 플랫폼 한정, `SiegeBreaker.Data` 참조)
- 메뉴: `Tools > SiegeBreaker > Import Unit CSV`

```csharp
[MenuItem("Tools/SiegeBreaker/Import Unit CSV")]
public static void ImportUnitsCsv()
{
    // 1. CSV 읽기 (UTF-8)
    // 2. 행 단위 검증
    // 3. id로 그룹핑 → 각 그룹 정확히 3행 (grade 1,2,3) 검증
    // 4. 그룹별로 UnitData 에셋 생성/업데이트
    //    - 경로: Assets/_Project/Data/Units/Unit_<PascalCase>.asset
    //    - 기존 에셋 있으면 GUID 보존 후 SerializedObject로 필드 갱신
    // 5. DataManifest.units[] 재빌드 — Assets/_Project/Data/Units/ 폴더 전체 스캔 결과로 채움
    //    (CSV에 없지만 폴더에 남은 SO가 있으면 그것도 manifest에 포함됨. 자동 삭제 안 함.)
    // 6. AssetDatabase.SaveAssets()
}
```

**경로 컨벤션 (임포터 하드코딩)**:
- 입력 CSV: `Assets/_Project/Data/CSV/units.csv`
- 출력 SO: `Assets/_Project/Data/Units/Unit_<PascalCase>.asset` — `unit_orc_warrior` → `Unit_OrcWarrior.asset`
- DataManifest: `Assets/_Project/Data/DataManifest.asset` (단일 인스턴스, **수기 1회 생성** 후 임포터가 갱신)

**고아 SO 처리**: CSV에서 어떤 unit이 빠지면 해당 SO 파일은 자동 삭제하지 **않음** (안전 우선). 디자이너가 의도적으로 제거하려면 SO 파일을 직접 삭제. 임포터는 다음 실행에서 폴더 스캔으로 manifest를 재구성.

**`stages[]`, `gameConfig` 필드**: 임포터가 건드리지 않음. **Inspector에서 수기로 DataManifest에 드래그**해 ref 등록. (M2+에서 Stage CSV 임포터 도입 시 자동화 추가.)

#### 검증 규칙

1. 헤더 일치 (12개 컬럼)
2. ID 포맷 `^unit_[a-z][a-z0-9_]*$`
3. enum 값 모두 알려진 값
4. 각 ID는 정확히 3행, grade 1·2·3 중복 없이
5. 같은 ID의 3행에서 메타필드(displayName/race/job/targetPriority/attackPattern) 일치
6. 숫자 범위: `hp >= 1`, `attack >= 0`, `range >= 0`, `attack_interval > 0`, `move_speed > 0`

**실패 처리**: 모든 에러 수집 → 1건이라도 있으면 임포트 전체 취소(부분 적용 안 함). Unity Console에 행번호·필드명 명시.

#### 의도적으로 안 하는 것 (M1)
- 자동 watch (파일 변경 감지)
- 양방향 sync (SO → CSV)
- Diff 미리보기 UI
- Stage/Config CSV 임포터

### Section 4: 런타임 + ID/검증 (✅ 합의됨)

#### 부트스트랩 흐름

`Bootstrap.unity`에 단일 GameObject `DataBootstrap` (MonoBehaviour) 배치. Inspector에서 `DataManifest.asset` 직접 ref.

```csharp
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
```

의도적 단순함: 비동기 로드 없음, 에러 복구 없음, 씬 전이 없음 — F 단계에서 채움.

#### `GameData` 정적 접근점

```csharp
public static class GameData
{
    public static DataManifest Manifest { get; private set; }
    internal static void SetManifest(DataManifest m) => Manifest = m;
}
```

`SetManifest`는 `internal` — 같은 어셈블리(`SiegeBreaker.Data` — DataBootstrap 위치)에서만 호출. 외부 코드의 사고적 매니페스트 교체 방지.

> 주의: `DataBootstrap`을 다른 어셈블리에 두려면 `public` 또는 `[InternalsVisibleTo]` 필요. 현재는 `SiegeBreaker.Data`에 포함이 자연스러움.

#### ID 규칙 (정리)

| 항목 | 규칙 | 예시 |
|---|---|---|
| 데이터 ID (CSV/SO 필드) | snake_case, `unit_` 접두 | `unit_orc_warrior` |
| ID 정규식 | `^unit_[a-z][a-z0-9_]*$` | (강제) |
| 에셋 파일명 | `Unit_<PascalCase>.asset` | `Unit_OrcWarrior.asset` |
| 클래스명 | PascalCase | `UnitData`, `UnitGradeStats` |

향후 데이터 타입 추가 시 동일 패턴: `stage_*` ID + `Stage_*.asset` 등.

#### 에디터 시점 검증 (`OnValidate`)

각 SO 클래스에 `OnValidate()` 추가하여 Inspector 편집 시 즉시 경고:

```csharp
public class UnitData : ScriptableObject
{
    // ... fields ...
    private void OnValidate()
    {
        if (string.IsNullOrEmpty(id) || !Regex.IsMatch(id, @"^unit_[a-z][a-z0-9_]*$"))
            Debug.LogWarning($"[{name}] id 형식 오류: '{id}'");
        if (gradeStats == null || gradeStats.Length != 3)
            Debug.LogWarning($"[{name}] gradeStats는 정확히 3개여야 함 (현재 {gradeStats?.Length ?? 0})");
    }
}
```

`StageData`/`GameConfig`도 동일 패턴.

#### 런타임 에러 처리 (M1 정책)

| 상황 | 정책 | 이유 |
|---|---|---|
| `GameData.Manifest == null`에서 호출 | NullReferenceException 그대로 throw | 부트스트랩 누락은 개발 단계 버그. 빠르게 깨져야 함. |
| `FindUnit("unknown")` 결과 null | 호출처에서 처리 (메서드는 null 반환) | 정책은 호출처가 결정. |
| `gradeStats[3]` 인덱스 초과 | IndexOutOfRangeException 그대로 | 호출처 버그. |

원칙(CLAUDE.md): "내부 코드와 프레임워크 보장은 신뢰. 시스템 경계에서만 검증." 데이터 레이어 내부는 신뢰, 외부 입력(CSV)만 임포트 시점에 강검증.

#### 테스트 (M1 권장 최소)

EditMode 테스트 1개:
- `UnitDataImporterTests.ImportsValidCsv_ProducesExpectedAssets()` — 합성 CSV → 임포터 → 임시 위치 SO 생성 검증 → cleanup

위치: `Assets/_Project/Tests/EditMode/Data/UnitDataImporterTests.cs`.

신규 asmdef `SiegeBreaker.Data.Tests.Editor.asmdef` 필요 — 참조: `SiegeBreaker.Data`, `SiegeBreaker.Data.Editor`, `UnityEngine.TestRunner`, `UnityEditor.TestRunner`. precompiledReferences에 `nunit.framework.dll`. includePlatforms에 `Editor`만.

PlayMode 테스트는 M1엔 미도입 — Bootstrap+GameData는 trivial. B(시뮬레이션 코어)부터 PlayMode 가치 생김.

---

## 구현 산출물 요약

코드 (모두 `_Project/Scripts/Data/`):
- `Enums.cs` (RaceType, JobType, TargetPriority, AttackPattern, LaneSelection)
- `UnitGradeStats.cs` (struct)
- `UnitData.cs` (SO + OnValidate)
- `WaveDef.cs` (struct)
- `StageData.cs` (SO + OnValidate)
- `GameConfig.cs` (SO + OnValidate)
- `DataManifest.cs` (SO + finder)
- `GameData.cs` (static)
- `DataBootstrap.cs` (MonoBehaviour)
- `Editor/UnitDataImporter.cs` (Editor-only) — 신규 `SiegeBreaker.Data.Editor.asmdef` 필요

에셋:
- `Assets/_Project/Data/Configs/GameConfig.asset` (수기)
- `Assets/_Project/Data/Stages/Stage_Test01.asset` (수기, M1 검증용)
- `Assets/_Project/Data/Units/Unit_OrcWarrior.asset` 외 2개 (CSV 임포터 산출물)
- `Assets/_Project/Data/DataManifest.asset` (수기 생성, 임포터가 units[] 채움)
- `Assets/_Project/Data/CSV/units.csv` (디자이너 작성)

씬:
- `Bootstrap.unity`에 `DataBootstrap` GameObject 추가, `_manifest` Inspector 할당

테스트 (선택):
- `Assets/_Project/Tests/EditMode/` 폴더 + asmdef + `UnitDataImporterTests.cs`
