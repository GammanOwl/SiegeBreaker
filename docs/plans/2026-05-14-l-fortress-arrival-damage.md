# L 성채 도착 피해 계획

날짜: 2026-05-14
설계 문서: `docs/specs/2026-05-14-l-fortress-arrival-damage-design.md`

## 목표

적이 왼쪽 보드 밖으로 전진하려 할 때 성채 HP를 깎고 전장에서 이탈하게 만든다.

## 작업

- [x] L 성채 도착 피해 설계 문서 작성
- [x] `Fortress` HP 컴포넌트 추가
- [x] 적 유닛의 왼쪽 경계 도착 피해 연결
- [x] EditMode 테스트 추가
- [x] Game 씬에 `Fortress` GameObject 연결
- [x] Gameplay/전체 EditMode 테스트 실행
- [x] Bootstrap -> Game 플레이 스모크 테스트
- [x] L 성채 도착 피해 업데이트 커밋

## 구현 메모

- 이번 단위에서는 성채 HP를 코드 기본값 100으로 둔다.
- 이후 스테이지 로딩 단위에서 `StageData.wallHp`를 `Fortress.Configure`로 주입한다.
- 성채에 도착한 적은 죽은 유닛과 동일하게 점유/타겟 대상에서 제외한다.
