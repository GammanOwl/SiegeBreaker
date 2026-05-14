# K 적 웨이브 스폰 계획

날짜: 2026-05-14
설계 문서: `docs/specs/2026-05-14-k-enemy-wave-spawn-design.md`

## 목표

`WaveDef` 기반으로 적 보병을 틱 스폰하고, 스폰 셀이 막혀 있으면 생성을 보류한다.

## 작업

- [x] K 적 웨이브 스폰 설계 문서 작성
- [x] 틱 기반 적 웨이브 스폰러 추가
- [x] 스폰 셀 점유/경계 차단 적용
- [x] EditMode 테스트 추가
- [x] `H_TestSpawner`의 적 즉시 스폰을 웨이브 스폰으로 교체
- [x] UnitTests와 전체 EditMode 테스트 실행
- [x] Bootstrap -> Game 플레이 스모크 테스트
- [x] K 적 웨이브 스폰 업데이트 커밋

## 구현 메모

- 이번 단위에서는 적 보병만 생성한다.
- 라인 랜덤 선택은 `UnityEngine.Random`이 아니라 `GameRandom`을 사용한다.
- 스폰 보류는 큐 자료구조 없이 현재 웨이브의 다음 스폰을 재시도하는 방식으로 처리한다.
