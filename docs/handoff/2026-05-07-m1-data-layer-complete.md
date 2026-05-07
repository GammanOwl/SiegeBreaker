# 핸드오프: M1 데이터 레이어 완료 (2026-05-07)

다음 세션을 새로 열어 작업을 이어갈 때 참조하는 상태 스냅샷.

## 현재 상태

**M1 데이터 레이어(주제 A) 구현 전체 완료.**

- 22 commits on `main`
- Unity 콘솔 클린, 18/18 EditMode 테스트 PASS
- `Bootstrap.unity` Play 모드 검증 완료 (DataBootstrap이 GameData.Manifest 정상 설치)

마지막 commit: `cef5fdf chore(scene): wire DataBootstrap into Bootstrap.unity`

## 작업 흐름 요약

브레인스토밍 스킬 → 디자인 spec → 구현 plan → subagent-driven 14 task 실행. 사용자 명시 동의로 main 직접 작업 (worktree 미사용).

| 단계 | 산출물 | 위치 |
|---|---|---|
| Brainstorming (Q1-Q10) | 결정 이력 + 4개 디자인 섹션 | `docs/specs/2026-05-02-data-layer-m1-design.md` |
| Plan | 14 task TDD 계획 | `docs/plans/2026-05-02-data-layer-m1.md` |
| Implementation | 22 commits (셋업 4 + 문서 2 + 14 task + 2 fix) | git log |

## 산출물

### 코드
**`Assets/_Project/Scripts/Data/`**
- `Enums.cs`, `UnitGradeStats.cs`, `WaveDef.cs`
- `UnitData.cs`, `StageData.cs`, `GameConfig.cs` (각 OnValidate 포함)
- `DataManifest.cs` (FindUnit/FindStage finder)
- `GameData.cs` (정적 접근점, internal SetManifest)
- `DataBootstrap.cs` (Bootstrap 씬 MonoBehaviour)

**`Assets/_Project/Scripts/Data/Editor/`** (새 어셈블리 `SiegeBreaker.Data.Editor`)
- `CsvLineReader.cs` — CSV 텍스트 → `List<string[]>`
- `UnitCsvRow.cs` — typed row + TryParse + 행단위 검증
- `UnitDataValidator.cs` — 그룹 무결성 + 메타 일관성
- `UnitDataAssetBuilder.cs` — SO 생성/갱신 (GUID 보존)
- `ManifestRebuilder.cs` — manifest.units[] 재빌드
- `UnitDataImporter.cs` — `[MenuItem("Tools/SiegeBreaker/Import Unit CSV")]` 오케스트레이터

**`Assets/_Project/Tests/EditMode/Data/`** (새 어셈블리 `SiegeBreaker.Data.Tests.Editor`)
- `CsvLineReaderTests.cs` (4)
- `UnitCsvRowTests.cs` (7, 1개는 enum 정수 우회 회귀)
- `UnitDataValidatorTests.cs` (4)
- `UnitDataImporterE2ETests.cs` (3)
- 합계 18 테스트 모두 PASS

### 자산
- `Assets/_Project/Data/Configs/GameConfig.asset` — tickIntervalMs=50, grace=0.3
- `Assets/_Project/Data/Stages/Stage_Test01.asset` — 3×3 보드, wallHp 100, 2 waves
- `Assets/_Project/Data/DataManifest.asset` — units(3 refs) + stages(1 ref) + gameConfig(1 ref)
- `Assets/_Project/Data/Units/Unit_OrcWarrior/Archer/Wizard.asset` — 임포터 산출물
- `Assets/_Project/Data/CSV/units.csv` — 9 행 (3 unit × 3 grade)

### 씬
- `Assets/_Project/Scenes/Bootstrap.unity` — DataBootstrap GameObject가 manifest ref 보유

## 핵심 결정 (정본은 spec 문서)

- 데이터 범위: M1엔 Unit/Stage/Config 3종 (M2 EnemyData·SynergyData 등은 그때 다시 설계)
- UnitData: flat 단일 클래스 + grade 배열 (3 entries per unit)
- M1 적: 코드 하드코딩 1종 (M2에서 EnemyData로 분리 예정)
- Modifier 시스템: M1 미도입 (M2 시너지 도입 후 결정)
- Loading: DataManifest 단독 (Registry 없음). M3+ 자산 폭증 시 Registry로 격상.
- CSV 임포트: Units만 CSV, Stage/Config는 Inspector 수기 편집. 검증 실패 시 전체 취소(fail-fast).

## Git 커밋 이력 (역순, 22개)

```
cef5fdf chore(scene): wire DataBootstrap into Bootstrap.unity
a03b51c chore(data): add M1 unit CSV and import-generated UnitData assets
086173d chore(data): add GameConfig, Stage_Test01, DataManifest assets
6388e5f test(data): add E2E tests for UnitDataImporter
f6c2272 feat(data): add UnitDataImporter menu entry and orchestration
c3376a0 fix(data): guard ManifestRebuilder.RebuildUnits against null/empty folder
65aac41 feat(data): add ManifestRebuilder for Manifest.units[] sync
7636982 feat(data): add UnitDataAssetBuilder for SO create/update
65f053a feat(data): add UnitDataValidator group-level checks (TDD)
fda98bb fix(data): reject numeric strings parsed as enum values
1232813 feat(data): add UnitCsvRow.TryParse with row-level validation (TDD)
8b2c9ca feat(data): add CsvLineReader with TDD
9f3040b chore(data): add editor and test assembly definitions
62de375 feat(data): add DataManifest, GameData, DataBootstrap
f38e805 feat(data): add UnitData, StageData, GameConfig ScriptableObjects
69cf1a8 feat(data): add enums and serializable stat/wave structs
544fb46 docs: add M1 data layer implementation plan
4565a92 docs: add M1 data layer design spec
2cf9ef5 chore: create initial scenes (Bootstrap, MainMenu, Game)
83ac66a chore: remove Unity template remnants and capture folder metadata
78383ad chore: add assembly definitions for layered architecture
0416707 chore: initialize project structure
```

## 다음 세션 재개 가이드

### 1. (선택) A 마무리 — 미실행 단계
subagent-driven-development 스킬의 마지막 단계인 "전체 구현에 대한 final code reviewer" 미실행. main 직접 작업이라 `superpowers:finishing-a-development-branch`는 사실상 불필요. final review는 가치 있으면 따로 돌리고, 아니면 바로 B로 진입.

### 2. 주제 B 시작 — 결정적 시뮬레이션 코어
원래 흐름: **A → B → C → D → E → F → G**
- A: 데이터 레이어 ✅
- B: 결정적 시뮬레이션 코어 ← 다음
- C: 그리드/보드 시스템
- D: 사거리·타깃팅 시스템
- E: 스프라이트 애니메이션 시스템
- F: 부트스트랩 흐름
- G: UI 아키텍처 (사용자 추가 항목)

**B 시작 방법**:
1. `/superpowers:brainstorming` 호출
2. 주제: "결정적 시뮬레이션 코어 — Tick 시스템, 시드 기반 Random, 시뮬레이션 루프 골격"
3. Q1-QN multiple choice 진행 → 디자인 섹션별 합의 → spec/plan 문서 → subagent-driven 실행

### 3. 사용자 협업 방식 재확인
- 주제 전환은 자동 진행 OK ("재질문 없이 다음작업 시작하면돼")
- 단 brainstorm 내부 결정·실행 방식은 항목별로 확인 받음
- main 직접 작업 (worktree 회피) 동의함
- 글로벌 git identity 그대로 사용

## 알려진 미정리 항목 (저우선)

### 기술 잔여
- `Assets/_Project/Scripts/Data/Editor.meta`, `Tests.meta`, `Tests/EditMode.meta` — Task 4 시 빠진 폴더 .meta가 untracked일 수 있음. 다음 작업 중 staging 시 함께 추가.

### 코드 리뷰 deferred 항목 (M1 동작 무관)
- `UnitCsvRow.ExpectedHeader`가 mutable `string[]` — `IReadOnlyList<string>` 또는 readonly로 보강 검토
- `UnitCsvRowTests.ValidRow` static readonly array의 element mutability — `[SetUp]` 팩토리화 검토
- `UnitDataValidator.Validate_DuplicateGrade_Error` 테스트가 content 검증 없음 — `StringAssert.Contains` 추가 검토
- 공개 필드 vs 프로퍼티 컨벤션 — 현 프로젝트 패턴은 public field 통일이라 deferred

### M2+로 미룬 설계 사항
- EnemyData ScriptableObject (현재 적은 코드 하드코딩)
- Modifier 시스템 (시너지/디버프/관리인 효과 통합)
- StageData·GameConfig CSV 임포터 (현재는 Inspector 수기)
- Addressables 비동기 로딩
- Registry (자산 폭증 시 Manifest finder를 Dictionary 기반으로 격상)
- UnitData 스프라이트/모션 ref (E 단계에서 추가)
- 씬 전이 흐름 (F 단계)

## 참조 문서

- 기획 컨텍스트: `E:\Siege Breaker\PROJECT_CONTEXT.md` (CLAUDE.md에서 자동 import)
- M1 spec: `E:\Siege Breaker\docs\specs\2026-05-02-data-layer-m1-design.md`
- M1 plan: `E:\Siege Breaker\docs\plans\2026-05-02-data-layer-m1.md`
- 본 핸드오프: 진행 상태만 기록. 설계 결정은 spec, 작업 절차는 plan을 정본으로.
