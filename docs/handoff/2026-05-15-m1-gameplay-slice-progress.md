# 핸드오프: M1 게임플레이 슬라이스 진행상황 (2026-05-15)

다음 세션에서 현재 상태를 빠르게 복구하기 위한 진행 스냅샷.

## 현재 상태

**M1 초기 게임플레이 세로 슬라이스가 동작하는 상태.**

- 최신 기능 커밋: `0a15fe7 feat(gameplay): smooth unit movement between cells`
- 전체 EditMode 테스트: 121/121 PASS
- Gameplay EditMode 테스트: 76/76 PASS
- Unity 콘솔 에러 없음
- 현재 전투 스모크: Game 씬 직접 실행 기준으로 오크/풋맨 스폰, 웨이브, 사망 후 이동, 성채 도착 피해, 런타임 HUD, 패배 상태까지 확인됨

## 최근 완료 범위

| 단계 | 내용 | 대표 커밋 |
|---|---|---|
| H | 전투 코어: 유닛 HP/공격/쿨다운/사망 모션 흐름 | `H 전투 코어` 관련 이전 커밋 |
| I | 유닛 라인 이동: 진영별 전진, 타겟 없을 때 전진, 보드 경계 차단 | `I 유닛 이동` 관련 이전 커밋 |
| J | 라인 점유: 살아있는 유닛이 다음 셀을 막으면 이동 보류 | `d34dd59` |
| K | 적 웨이브 스폰: `WaveDef` 기반 틱 스폰, 막힌 스폰 셀 재시도 | `ed4bddc` |
| L | 성채 도착 피해: 적이 왼쪽 경계 밖으로 나가려 하면 성채 피해 후 퇴장 | `dbf091b` |
| M | 런타임 디버그 HUD: Tick, 유닛 수, 웨이브 진행, 성채 HP, 결과 상태 표시 | `ddbb726` |
| N | 패배 상태: 성채 HP 0이면 결과 상태 전환 및 틱 정지 | `f4b7a30` |
| 시각 테스트 | 풋맨이 오크 전사 스프라이트셋을 공유하고 틴트/방향으로 구분 | `4cde995` |
| O | 이동 보간: 전투용 셀 좌표는 즉시 갱신, 화면 위치는 셀 사이를 부드럽게 보간 | `0a15fe7` |

## 현재 동작 요약

- `Bootstrap.unity`는 데이터 부트스트랩 진입 씬이고, `Game.unity`가 현재 실전 테스트 씬이다.
- `H_TestSpawner`가 오크 전사를 생성하고, `EnemyWaveSpawner`가 풋맨 웨이브를 생성한다.
- 현재 풋맨은 임시 검증용으로 오크 전사의 스프라이트셋을 공유하고 붉은 틴트와 좌우 반전으로 구분한다.
- 이동은 `Unit.Position` 기준으로 결정론적 셀 단위 판정을 유지하되, `transform.position`만 이동 쿨다운 시간 동안 보간한다.
- 성채가 파괴되면 `GameResultController`가 패배 상태를 선언하고 `TickManager`를 정지한다.

## 문서 상태

최근 게임플레이 단계별 설계와 계획은 다음 문서에 정리되어 있다.

- `docs/specs/2026-05-14-i-unit-movement-design.md`
- `docs/specs/2026-05-14-j-lane-occupancy-design.md`
- `docs/specs/2026-05-14-k-enemy-wave-spawn-design.md`
- `docs/specs/2026-05-14-l-fortress-arrival-damage-design.md`
- `docs/specs/2026-05-14-m-runtime-debug-hud-design.md`
- `docs/specs/2026-05-14-n-game-result-state-design.md`
- `docs/specs/2026-05-14-o-smooth-unit-movement-design.md`

각 계획 문서는 `docs/plans/` 아래 같은 날짜/이름으로 존재하며, 현재 O까지 완료 상태다.

## 검증 기록

최근 검증:

- `SiegeBreaker.Gameplay.Tests.Editor`: 76 passed
- 전체 EditMode: 121 passed
- Game 씬 직접 Play 스모크:
  - 풋맨 스폰 확인
  - 풋맨 스프라이트 공유/틴트/방향 확인
  - 오크 사망 후 풋맨 이동 확인
  - 이동 중 `Unit.Position`과 `transform.position` 분리 확인

## 알려진 확인 필요 항목

- 마지막 이동 보간 스모크는 `Game.unity` 직접 실행으로 확인했다. MCP 플레이 샘플에서 `Bootstrap.unity`가 즉시 `Game`으로 전환되지 않는 상태가 한 번 관측되어, 다음에 Bootstrap 흐름을 별도로 재확인하는 것이 좋다.
- `.codex/`, `AGENTS.md`, 일부 `.meta` 파일이 untracked 상태로 남아 있다. 이번 진행상황 업데이트에서는 건드리지 않았다.
- 문서상 `PROJECT_CONTEXT.md`는 최신 진행상황만 갱신했고, 전체 기획 내용은 원문 유지.

## 추천 다음 작업

1. Bootstrap → Game 전환 스모크 재확인
2. 풋맨 임시 스프라이트 공유 세팅을 디버그 옵션/시각 정책으로 정리
3. 현재 전투 슬라이스 기준으로 승리 조건 또는 웨이브 완료 상태 추가
4. 적 보병 하드코딩을 `EnemyData` 또는 별도 적 정의로 분리할지 설계
5. 이동 보간과 공격 타이밍 사이의 그레이스 타임 적용 여부 검토
