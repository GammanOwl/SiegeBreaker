# N 게임 결과 상태 계획

날짜: 2026-05-14
설계 문서: `docs/specs/2026-05-14-n-game-result-state-design.md`

## 목표

성채 HP가 0이 되면 패배 상태로 전환하고 자동 틱 진행을 멈춘다.

## 작업

- [x] N 게임 결과 상태 설계 문서 작성
- [x] `GameResultController` 추가
- [x] `Fortress` 붕괴 시 패배 상태 연결
- [x] 패배 시 `TickManager.IsPaused` 설정
- [x] HUD에 결과 상태 표시
- [x] EditMode 테스트 추가
- [x] Game 씬에 `GameResultController` 연결
- [x] Gameplay/UI/전체 EditMode 테스트 실행
- [x] Bootstrap -> Game 플레이 스모크 테스트
- [x] N 게임 결과 상태 업데이트 커밋

## 구현 메모

- 이번 단위에서는 승리 조건을 구현하지 않고 enum 값만 둔다.
- 결과 상태는 Gameplay 어셈블리에 둔다.
- HUD는 기존 `TickHud` 텍스트를 계속 사용한다.
