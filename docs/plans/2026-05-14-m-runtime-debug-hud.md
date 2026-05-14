# M 런타임 확인 HUD 계획

날짜: 2026-05-14
설계 문서: `docs/specs/2026-05-14-m-runtime-debug-hud-design.md`

## 목표

기존 `TickHud`를 확장해 플레이 중 성채 HP, 유닛 수, 스폰 상태를 바로 확인할 수 있게 한다.

## 작업

- [x] M 런타임 확인 HUD 설계 문서 작성
- [x] `UnitRegistry`에 살아있는 유닛 수 조회 추가
- [x] `EnemyWaveSpawner`에 전체 스폰 예정 수 노출
- [x] `TickHud` 다중 상태 텍스트 구현
- [x] EditMode 테스트 추가
- [x] Gameplay/UI/전체 EditMode 테스트 실행
- [x] Bootstrap -> Game 플레이 스모크 테스트
- [x] M 런타임 확인 HUD 업데이트 커밋

## 구현 메모

- 이번 단위는 최종 UI가 아니라 디버그 HUD다.
- 기존 TMP 텍스트 하나를 재사용해 씬 수정 범위를 줄인다.
- 표시 문자열 생성은 테스트 가능한 정적 메서드로 분리한다.
