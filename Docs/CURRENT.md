# 현재 작업 상태 — 2026-07-14

> Codex와 개발자가 작업을 시작할 때 가장 먼저 확인하는 현재 상태 문서.
> 일정은 `MILESTONES_2026-07-14.md`, 설계는 `DESIGN_DIRECTION_2026-07-14.md`와 `TECH_DEBT.md`를 따른다.

## 현재 위치

- 브랜치: `Patch07_HubFlow`
- PR: GitHub PR #11 (OPEN)
- 활성 마일스톤: **M0 — Patch07 마무리**
- 머지 규칙: T1~T8이 전부 PASS일 때만 일반 Merge commit으로 `main`에 병합

## 완료

- [x] E1 — Always Included Shaders에 `Sprites/Default` 포함 확인
- [x] E2 — `Enemy_Purple_Bullet_01.prefab` 공백 제거
- [x] E3 — `Daiyousei_0` 프리팹, `Daiyousei_Data`, BossRegistry stage 3 등록
- [x] 대요정 비교 프로토타입 — 네이처 스파크·루미너스 체이스·루미너스 스톰 추가
- [x] E4 — EternalScene StagePortal 씬 이름을 `StageScene`으로 수정
- [x] `Utils.meta` / `DevLog.cs.meta` 커밋
- [x] Unity 컴파일 오류 0건 및 대요정 프리팹 구성 정적 확인

## 남은 검증

- [ ] T5 → T3 → T1 → T2 → T4 → T8(스펠 3종 재미 비교) → T6 → T7 순서로 플레이테스트
- [ ] 실패 항목 수정 후 해당 테스트 재실행
- [ ] T1~T8 전체 PASS 후 PR #11 병합 및 main 스모크 테스트

## 다음 3개 작업

1. DebugScene에서 T5(F1 패널·치트·BossCanvas)를 실행한다.
2. 나머지 M0 플레이테스트를 순서대로 돌리고 결과를 `TEST_PLAN_M0.md`에 기록한다.
3. 전부 PASS면 PR #11을 일반 Merge commit으로 병합한다.

## 이번 마일스톤에서 하지 않을 것

- 보스 시스템 v2 착수
- 퍽/modifier 시스템 착수
- 세이브 추상화 또는 전역 결합도 일괄 정리
- 최종 아트·사운드 교체
