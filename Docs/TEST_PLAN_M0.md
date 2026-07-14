# M0 테스트 플랜 — Patch07 머지 전 검증

> 근거: `HANDOFF_2026-06-10_boss-bugfix.md`(핵심 4종) + 7/9 커밋 3건 회귀 + 대요정 신규.
> 전부 통과하면 → Patch07_HubFlow → main 머지 → M1(보스 v2) 착수.
> 예상 소요: 2시간 × 2세션. 실패 항목은 맨 아래 「실패 기록」에 증상 적고 계속 진행 (한 번에 다 돌고 몰아서 수정).

---

## 0. 선행 에디터 작업 (테스트 전에 끝낼 것)

- [x] **E1.** Project Settings > Graphics > Always Included Shaders에 `Sprites/Default` 추가
      (T4 레이저 테스트의 근본 해결 — 등록 전엔 빌드에서만 터지는 문제라 에디터 테스트로 못 잡음)
- [x] **E2.** `Enemy_Purple_Bullet_01 .prefab` 공백 rename (에디터에서, 파일 직접 수정 금지)
- [x] **E3.** Boss_Daiyousei 프리팹 생성 + BossRegistry 등록 + Inspector 연결
      (bulletPrefab = Enemy_Purple_Bullet_01, fairyPrefab = Nomal_Enemy_01 / maxHP 250, SC0 300, SC1 350)
      → T8의 선행 조건
      ⚠️ 대요정 스프라이트/애니메이션 없음 (Image/Character·Animation에 부재 확인, 2026-07-14)
      → **플레이스홀더로 진행** (Nomal_Enemy_01 스케일업 or 치르노 임시). T8은 기믹 검증이지 외형 검증이 아님.
      정식 스프라이트는 빌려온 에셋 수급 목록에 추가.
- [x] **E4.** EternalScene의 StagePortal → Inspector `Stage1 Scene Name`: `SampleScene` → `StageScene` 수정 + 씬 저장
      (씬에 직렬화된 구값이 코드 기본값을 덮어씀 — 현재 스테이지 진입 시 씬 로드 실패. **T6의 선행 조건**)

---

## 1. 핵심 4종 (HANDOFF 버그 수정 검증)

### T1. 스펠카드 전환 시 노멀 패턴 중첩 — `Boss.cs RunSpellCard()`
1. DebugScene에서 치르노 소환 (F1 DebugCheats 패널 사용)
2. 노멀 패턴(아이시클 계열)이 **한창 발사 중일 때** 치트로 노멀 HP 0
3. 스펠카드 컷씬 종료 후 관찰

- [ ] PASS 조건: 스펠카드 탄막 위에 노멀 탄이 섞여 나오지 않음
- [ ] PASS 조건: 스펠카드가 **정상적으로 시작됨** — 컷씬 후 보스가 아무것도 안 쏘고 멈춰 있으면
      `isExecutingPattern`이 false로 안 돌아온 것 (HANDOFF 경고한 무한 대기, 위험도 3/10)
- 반복: 스펠 0→1 전환에서도 동일 확인 (총 2회)

### T2. 탄막 풀 오염 회귀 — `EnemyBullet._isPooled`
1. DebugScene 치르노전을 **일부러 길게** — 탄이 수명 만료로 자연 소멸할 때까지 방치
2. 그 상태에서 스펠카드 전환(= ClearAllBullets)을 치트로 2~3회 반복
3. 이후 탄막 관찰

- [ ] PASS 조건: 탄 1개가 2발처럼 움직이는 현상 없음 (같은 탄이 순간이동/겹침/깜빡임 = 풀 오염 신호)
- [ ] PASS 조건: 콘솔에 풀 관련 에러/경고 없음

### T3. DebugScene NRE — `SetDialogueLines()` null 가드
1. **MainMenuScene 거치지 말고** DebugScene 바로 Play (GameData.Instance == null 상태 보장)
2. 보스 소환 (루미아·치르노 각 1회)

- [ ] PASS 조건: 콘솔에 NullReferenceException 0건, 대사가 default 캐릭터 분기로 정상 진행

### T4. BossLaser 표시 + 머티리얼
1. 레이저 패턴 쓰는 보스 소환 → 레이저 발사 확인

- [ ] PASS 조건: 레이저 정상 표시 (핑크/투명이면 셰이더 문제 — E1 확인)
- [ ] PASS 조건: 레이저 반복 생성-소멸 후 콘솔 에러 없음 (OnDestroy 머티리얼 해제 경로)

---

## 2. 7/9 커밋 회귀 3종

### T5. DebugCheats F1 패널
- [ ] F1로 열리고 닫힘, 치트(HP 조작 등)가 실제 반영됨 — T1·T2의 도구이므로 사실상 제일 먼저 검증됨
- [ ] BossCanvas 프리팹화 이후 보스 HP바(노멀/스펠 슬라이더 전환) 정상 표시

### T6. TrySpendGold — 상점/겜블
1. StageScene 런에서 상점방 진입, 골드를 가격 미만으로 만든 뒤 구매 시도
2. 겜블방에서도 동일

- [ ] PASS 조건: 구매/겜블 안 되고, 골드가 음수로 깎이지 않고, UI 잔액 일치

### T7. DevLog + 레이저 GC (가벼운 확인)
- [ ] 에디터 Play 중 DevLog 로그 정상 출력 (Conditional 래퍼가 에디터에서 삼키지 않는지)
- [ ] (선택) Profiler 켜고 레이저 패턴 중 GC.Alloc 스파이크 없는지 — 시간 없으면 스킵, M1에서 재확인

---

## 3. 신규 — 대요정 첫 플레이테스트 (E3 이후)

### T8. Boss_Daiyousei 전체 사이클
1. DebugScene에서 대요정 소환
2. 등장 대사 → 노멀 패턴(가장자리 요정 2마리 + 네이처 스파크 7발 + 약한 유도탄 2발) 실행
3. 스펠 0 「스타 오브 더 이너 문」 → 스펠 1 「프리즘 서클」 → 스펠 2 「루미너스 스톰」 → 격파

- [ ] 등장/격파 대사 1회씩만 재생 (2번 나오면 BossLoop 재시작 계열 desync)
- [ ] 소환된 요정 생존 수에 따라 탄막 강도 변화 체감됨
- [ ] 네이처 스파크가 플레이어 방향 60도 부채꼴 7발로 읽힘
- [ ] 루미너스 체이스 2발이 0.6초 후 한 번만 약하게 유도되고 약 3초 후 사라짐
- [ ] 스펠 전환 3회 모두 T1과 동일 기준 통과 (노멀 탄 중첩 X, 스펠 정상 시작)
- [ ] 루미너스 스톰의 수렴 2초 → 폭발 → 공격 기회 1.5초 리듬이 명확하고 공정함
- [ ] 격파 시 소환 요정/잔탄 정리됨, Die() 이후 에러 없음

#### T8 재미 비교 기록

| 스펠 | 가독성(1~5) | 회피 재미(1~5) | 공격 기회(1~5) | 소환물 판단(1~5) | 한 줄 메모 |
|---|---:|---:|---:|---:|---|
| 스타 오브 더 이너 문 |  |  |  |  |  |
| 프리즘 서클 |  |  |  |  |  |
| 루미너스 스톰 |  |  |  | 해당 없음 |  |

- [ ] 세 스펠의 점수와 메모를 비교해 최종 유지·수정·제거 결정을 기록

---

## 4. 마무리

- [x] `Utils.meta` / `DevLog.cs.meta` 커밋 (기계 간 GUID 불일치 방지)
- [ ] 실패 항목 수정 → 해당 테스트만 재실행
- [ ] 전부 PASS → Patch07_HubFlow → main 머지 → **M0 완료, M1 착수** 🎉

## 실패 기록

| 테스트 | 증상 | 콘솔 에러 | 비고 |
|---|---|---|---|
| | | | |
