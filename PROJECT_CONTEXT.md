# SIEGE BREAKER - 프로젝트 컨텍스트

이 문서는 Claude Code 세션 시작 시 프로젝트 맥락을 제공하기 위한 인수인계 문서입니다.

## 1. 게임 개요

**SIEGE BREAKER** — 모바일 리버스 타워디펜스 게임. 플레이어는 마계의 군주로서 7종족 마족 군단을 구성해 인간 동맹의 성채를 격파한다.

**장르**: 머지 + 라인 푸시 + 사거리 중심 전투
**플랫폼**: PC 개발 → 후기에 모바일 빌드 (iOS/Android)
**플레이 모드**: PvE 싱글플레이 전용
**개발 규모**: 1인 개발 14개월

## 2. 기술 스택

- **엔진**: Unity 6000.2.7f2 (Unity 6.2 — LTS 아님)
- **렌더 파이프라인**: URP
- **언어**: C# (.NET Standard 2.1)
- **에셋 관리**: Addressables (Resources 사용 안 함)
- **트위닝**: DOTween (Asset Store)
- **입력**: Input System (구 Input Manager 사용 안 함)
- **저장**: 로컬 JSON + 클라우드 세이브 (예정)
- **버전 관리**: Git + Git LFS

## 3. 폴더 구조

```
Assets/
├── _Project/              <- 본 프로젝트 코드·에셋
│   ├── Art/
│   │   ├── Sprites/
│   │   ├── Animations/
│   │   ├── Materials/
│   │   └── Shaders/
│   ├── Audio/
│   │   ├── BGM/
│   │   └── SFX/
│   ├── Data/              <- ScriptableObject 인스턴스 (자동 생성)
│   │   ├── CSV/           <- 원본 CSV 파일
│   │   ├── Units/
│   │   ├── Buildings/
│   │   ├── Synergies/
│   │   ├── Caretakers/
│   │   ├── Enemies/
│   │   ├── Stages/
│   │   └── Configs/
│   ├── Prefabs/
│   │   ├── Units/
│   │   ├── UI/
│   │   └── VFX/
│   ├── Scenes/
│   │   ├── Bootstrap.unity
│   │   ├── MainMenu.unity
│   │   └── Game.unity
│   ├── Scripts/
│   │   ├── Core/          <- 코어 인프라
│   │   ├── Data/          <- ScriptableObject 클래스 정의
│   │   ├── Gameplay/      <- 게임플레이 로직
│   │   ├── Systems/       <- 매니저·시스템
│   │   ├── UI/            <- UI 코드
│   │   └── Utils/         <- 헬퍼
│   └── Settings/
│       ├── URPSettings/
│       └── InputActions/
├── Plugins/
└── ThirdParty/
```

**주의**: `Scripts/Data/`는 ScriptableObject 클래스 정의 (`UnitData.cs` 등), `Data/`는 ScriptableObject 인스턴스 파일 (`Unit_OrcWarrior.asset` 등). 둘은 다른 폴더.

## 4. 어셈블리 분할 (asmdef 5개)

```
SiegeBreaker.Core         <- 의존성 없음
SiegeBreaker.Data         <- Core만 의존
SiegeBreaker.Gameplay     <- Core, Data 의존
SiegeBreaker.Systems      <- Core, Data, Gameplay 의존
SiegeBreaker.UI           <- 모든 것 의존
```

## 5. 데이터 관리 방식

**하이브리드: 테이블 + ScriptableObject**

- **작성**: Google Sheets 또는 Excel
- **익스포트**: CSV (`Assets/_Project/Data/CSV/`)
- **변환**: Unity 에디터 스크립트로 ScriptableObject 자동 생성
- **런타임**: ScriptableObject + Addressables 라벨 기반 로딩

**파이프라인**:
```
[Google Sheets] → [CSV] → [Unity 에디터 메뉴 클릭] → [ScriptableObject 에셋]
```

**런타임 접근 패턴**:
```csharp
public class DataRegistry
{
    private static DataRegistry _instance;
    public static DataRegistry Instance => _instance ??= new DataRegistry();

    private Dictionary<string, UnitData> _units = new();
    
    public async Task InitializeAsync()
    {
        await LoadAllAsync<UnitData>("Units", _units);
        // ... 다른 데이터 타입들
    }

    public UnitData GetUnit(string id) => _units.TryGetValue(id, out var data) ? data : null;
}
```

## 6. 핵심 게임 시스템

### 6.1 그리드·라인
- 보드: 3×3 시작 → 5×5 최대 (3단계 확장)
- 라인 수: 3~5 (보드 행 수와 동일)
- 라인 매핑: 그리드 행 = 적 진형 라인 (1:1)

### 6.2 사정거리 시스템 (게임 핵심)
- 셀 단위 정사각형 사거리 (체비셰프 거리)
- 사거리 N = (2N+1) × (2N+1) 영역
- **정지-공격-이동 사이클**: 공격은 셀 정중앙에서만, 이동 중 공격 불가, 0.3초 그레이스 타임
- **라인 무관 타격**: 사거리 닿으면 다른 라인의 적도 공격
- **시야 차단 없음**: 다른 유닛이 가로막아도 공격 차단 안 됨
- **공간 분할**: Spatial Hashing으로 O(N²) 회피

### 6.3 타깃팅 우선순위 (유닛별 1개 고정)
- 가장 가까운 / 가장 먼 / 가장 약한 / 가장 강한 / 최고 등급 / 최대 군집 / 비행 우선

### 6.4 공격 방식
- 단일 (Single)
- 점 광역 (Splash)
- 자기 주변 광역 (Cleave)
- 선 관통 (Pierce)

### 6.5 시너지 시스템 (TFT 방식)
- **카운트 기준**: 같은 (종족 + 직업) 조합은 등급·개수 무관 1카운트
- **종족 시너지**: 7종 (4직업 종족은 3단계, 3직업 종족은 2단계)
- **직업 시너지**: 6종 (분포에 따라 1~4단계)
- **인접 시너지**: 4종 (호위·전열·저주의결속·야성의부름)

### 6.6 관리인 이동 시스템 (신규)
- 관리인 부착된 건물 이동 가능
- 패널티 2단계: (1) 즉시 비활성화 (2) 시너지 무효화 (지속)
- 다른 건물의 시너지는 받음 (빌드 붕괴 방지)
- 수치는 프로토타입에서 결정 (의도적 미정)

## 7. 7종족 × 6직업 매트릭스 (23종 유닛)

| 종족 \ 직업 | 전사 | 궁수 | 마법사 | 암살자 | 수호자 | 주술사 | 직업수 |
|---|---|---|---|---|---|---|---|
| 악마 | 전투마 | — | 화염술사 | — | 마군주 | 저주술사 | 4 |
| 해골 | 해골전사 | 해골궁수 | 리치 | — | — | 강령술사 | 4 |
| 유령 | — | — | 환영술사 | 그림자칼 | — | 망령 | 3 |
| 골렘 | 강철거인 | — | — | — | 거대골렘 | 마법코어 | 3 |
| 오크 | 오크전사 | — | — | 추적자 | 광전사 | 오크주술사 | 4 |
| 수인 | 늑대인간 | 호인궁수 | — | 표범자객 | — | — | 3 |
| 벌레 | 일벌레 | 침공벌레 | — | — | 여왕벌레 | — | 3 |

## 8. 적 진영 (인간 동맹)

- **인간 (5종)**: 보병·궁병·마법사·기사·사제
- **엘프 (3종)**: 궁수·마법사·정찰병
- **드워프 (4종)**: 전사·대포수·강철수호자·폭파병

**적 구성 (MVP)**: 랜덤 풀형 — 챕터·성마다 정해진 풀에서 랜덤 추첨
**출격 트리거 (MVP)**: 외성벽 격파 + 시간 (90초 → 30초)

## 9. 결정적 시뮬레이션 원칙

추후 리플레이·치트 방지·비동기 PvP 확장을 위해 처음부터 적용:

- **Time.deltaTime 회피** — 고정 50ms Tick 기반 시뮬레이션
- **UnityEngine.Random 회피** — 시드 기반 System.Random 단일 인스턴스
- **Unity Physics 회피** — 셀 기반 충돌 판정
- **부동소수점 오차 주의** — 가능한 정수 연산

## 10. 스프라이트 애니메이션 시스템

**공통 모션 인덱스 매핑** — 모든 유닛이 같은 프레임 인덱스 규칙 따름

```csharp
public enum MotionType
{
    Idle = 0,
    Walk = 1,
    Attack = 2,
    Hit = 3,
    Die = 4,
}
```

**프레임 범위는 MotionConfig (전역 1개)에 정의**:
- Idle: 0~8 등 (예시, 실제 값은 결정 필요)

**구현**:
- `UnitSpriteSet`: 유닛별 스프라이트 배열 (ScriptableObject)
- `UnitAnimator`: MonoBehaviour, MotionConfig + UnitSpriteSet 참조해 재생
- 빠진 스프라이트는 `renderer.sprite = null`로 1프레임 투명 처리 (에러 회피)
- 방향: `SpriteRenderer.flipX`로 좌우 반전

## 11. 코딩 규칙 — 매우 중요

### 11.1 회사 코드 분리

본 개발자는 Funnygloo에서 라그나로크 모바일 작업 경험이 있다. 다음을 엄격히 준수:

**금지**:
- 회사 코드 일부 복사 또는 재현
- 회사의 유틸리티 클래스·아키텍처 패턴 그대로 사용
- 회사 코드의 클래스 이름·구조·메서드 시그니처 복제
- 회사 노하우가 담긴 최적화 기법 적용

**허용**:
- 일반적으로 알려진 디자인 패턴 (MVP, Observer, Object Pool 등)
- Unity 공식 문서·튜토리얼 기법
- 오픈소스 라이브러리

**경계선 (주의)**:
- 회사에서 배운 패턴은 본인이 처음부터 새로 설계해야 함
- 비슷해 보여도 의식적으로 다르게 짜기
- 변수명·클래스명·메서드 구조 모두 본작용으로 새로 작성

### 11.2 데이터 드리븐 원칙

- 모든 수치는 ScriptableObject로 외부화
- 코드에 하드코딩 절대 금지
- 시너지·디버프·관리인 효과는 모두 Modifier 형태로 통일

### 11.3 명명 규칙

- 데이터 ID: snake_case (예: `unit_orc_warrior`)
- 클래스: PascalCase (예: `UnitData`, `DataRegistry`)
- 변수: camelCase (private), PascalCase (public property)
- ScriptableObject 에셋 파일: `Unit_OrcWarrior.asset` 같은 형식

## 12. 현재 작업 단계

**단계**: M1 초기 게임플레이 세로 슬라이스 진행 중

**완료된 작업**:
- Unity 프로젝트 기본 셋업, 폴더 구조, asmdef 분리
- M1 데이터 레이어: Unit/Stage/Config ScriptableObject, CSV 임포터, DataManifest, DataBootstrap
- 결정적 시뮬레이션 코어: 50ms TickManager, 시드 기반 GameRandom
- 그리드/보드 시스템: 3×3 보드, 셀↔월드 좌표 변환
- 타깃팅: 체비셰프 거리 기반 사거리/가까운 적 선택
- 스프라이트 애니메이션: MotionConfig, UnitSpriteSet, UnitAnimator
- 부트스트랩 흐름과 기본 UI 아키텍처
- 전투 코어: HP, 공격, 쿨다운, 사망 처리
- 유닛 라인 이동, 점유 차단, 적 웨이브 스폰
- 성채 도착 피해, 패배 상태, 런타임 디버그 HUD
- 임시 시각 검증: 풋맨이 오크 전사 스프라이트셋을 공유하고 색/방향으로 구분
- 이동 보간: 셀 판정은 결정론적으로 유지하고 화면 이동은 부드럽게 처리

**현재 기준 검증**:
- 전체 EditMode 테스트 121/121 PASS
- Gameplay EditMode 테스트 76/76 PASS
- Game 씬 직접 Play 기준 전투 스모크 확인

**현재 작업 메모**:
- 최신 진행상황 인수인계 문서: `docs/handoff/2026-05-15-m1-gameplay-slice-progress.md`
- 최신 기능 커밋: `0a15fe7 feat(gameplay): smooth unit movement between cells`
- 일부 untracked 메타/로컬 파일은 별도 정리 필요

**다음 작업 후보**:
1. Bootstrap → Game 전환 스모크 재확인
2. 풋맨 임시 스프라이트 공유 세팅을 디버그 옵션/시각 정책으로 정리
3. 승리 조건 또는 웨이브 완료 상태 추가
4. 적 보병 하드코딩을 EnemyData 또는 별도 적 정의로 분리할지 설계
5. 이동 보간과 공격 타이밍 사이의 그레이스 타임 적용 여부 검토

## 13. 마일스톤 계획

| 마일스톤 | 기간 | 주요 작업 |
|---|---|---|
| M1 | 1.5~2개월 | 최소 게임 — 3×3 보드, 3라인, 1종족(오크) × 3직업 × 3등급, 사거리 단순화 |
| M2 | 1.5~2개월 | 확장과 시너지 — 보드 4×4, 시너지 도입, 적 인간 5종 추가 |
| M3 | 1.5~2개월 | 종족 확장 — 4종족까지, 인접 시너지 4종, 관리인 이동 |
| M4 | 1.5~2개월 | 7등급 합성, 관리인 시스템 |
| M5 | 1.5~2개월 | 7종족 완성, 캠페인 챕터 1~3 |
| M6 | 1.5~2개월 | 캠페인 4~5, 무한 모드 |
| M7 | 1.5~2개월 | 폴리싱, 출시 준비 |

## 14. 기획 문서 위치

본 프로젝트의 전체 기획서는 별도 문서로 존재. 필요 시 참조.

- `SIEGE_BREAKER_기획서_v1.3.docx` — 메인 기획서
- `SIEGE_BREAKER_시너지시스템_v2_마계7종족.docx` — 시너지 상세
- `SIEGE_BREAKER_적진영설계.docx` — 적 진영 상세
