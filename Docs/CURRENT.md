# 현재 작업 상태 — 2026-12-09

## 2026-12-09 — Patch09_Perks: 퍽(런 성장) 시스템 MVP

M2(퍽/modifier)의 첫 단계. `Docs/TECH_DEBT.md` 2번 설계(StatSheet → 효과 → 데이터)를 MVP 크기로 줄여 구현했다.

- `PerkData`(SO, Resources/Perks): 이름·설명·희귀도·최대 중첩·StatModifier[]. 10종은 `Tools > Perks > Build Perk Assets`로 생성
  - 스탯 5: 강화 탄환(피해+20%), 속사(연사+15%), 가벼운 발걸음(이속+10%), 여분의 하트(최대HP+1), 고속탄(탄속+25%)
  - 탄 형태 4: 관통탄, 확산 사격(+2발, 피해-10%), 분열탄(명중 시 파편 2), 유도탄 / 회피 1: 재빠른 구르기(쿨-25%)
- `PlayerPerks`: 보유 퍽과 합산치. 소비자는 기본값을 바꾸지 않고 `PlayerPerks.Scale/Count`로 읽는다 (공유 SO 변조 없음)
  - 반영: WeaponController(피해·연사·탄속·추가 탄), BulletController(관통·분열·유도), PlayerController(이속·구르기), PlayerStats(최대 HP)
  - 런 이월: `GameData.ownedPerkIds`(에셋 이름), 다음 면 Awake에서 복원
- `PerkChoiceUI`: 적이 있던 일반 전투방을 정리하면 3택1 (클릭 또는 1·2·3), 고르는 동안 시간 정지, 왼쪽에 보유 퍽 목록
  - 선택창이 열려 있으면 사격·무기 교체(1·2·3) 입력을 막는다
- 자동 점검 `PerkSmokeTest`: 방 정리→선택창→선택→수치→실제 사격(3발·관통/분열/유도)→다음 면 유지 → 통과
  - 기존 `StageFlowSmokeTest`·`CirnoSmokeTest`도 재통과. 화면: `Docs/Artifacts/perk_choice.png`

### 이어서 (같은 날) — 권총 고정 · 칩 빌드 · 메타 성장 · 맵 버그
- **맵 생성 버그 수정**: 가장 큰 잎만 나누다 막히면 멈춰 맵의 52%가 목표 방 수 미달(최소 3개, 7%는 전투방 없음).
  나눌 수 있는 다음 잎을 나누고 모자라면 재분할 → `MapGenSmokeTest` 500회 0건
- **무기는 기본 권총 하나**: 루트 테이블·씬의 무기 픽업 제거 (`Tools > Perks > Remove Weapon Drops`), 슬롯 2·3 숨김
- **칩 빌드**: 퍽 20종 + 태그(화력/탄막/기동/생존/사냥) 2·4개 시너지, `RunEvents` 기반 트리거형(처치·피격·방 정리·구르기)
  - `Enemy.Die`가 한 프레임에 여러 번 불려 처치가 중복 집계되던 문제도 막음
- **메타 성장**: 영원정 강화 7종 — 기존 3종 + 시작 퍽, 다시 뽑기, 선택지 4장, 희귀 확률. 창은 `MetaUpgradeUI`(코드 생성)
- 자동 점검 5종: StageFlow · Cirno · Perk · MapGen · Meta (Meta는 슬롯 2 값을 백업·복원)
- 레퍼런스: Ascend to ZERO의 칩 빌드·메타 성장 (시간 정지·체력=시간은 채택하지 않음)

### 다음
- 퍽 밸런스는 직접 플레이로 조정 (특히 확산·분열 중첩 시 화력)
- 상점·겜블 품목을 퍽으로 교체, 트리거형 퍽(OnEnemyKilled 등)은 다음 단계

---

## 이전 기록 (2026-12-01)

## 2026-12-01 — Patch08_Cirno (Patch07_HubFlow 기준)

데모 흐름(1면 루미아 → 2면 치르노 → 런 클리어 결산)을 자동 점검으로 끝까지 통과시켰다.

### 고친 버그
- **루미아·대요정 격파 후 진행 불가**: 자식 `Die()`가 `isDead`를 먼저 켜고 `base.Die()`를 불러 `isDead` 가드에 막힘
  → `OnBossDeath`·포탈이 오지 않아 다음 면으로 갈 수 없었다. `Boss.FinishDeath()`를 분리해 해결.
- **스펠카드 컷신 도중 격파·사망 시 게임 정지**: 컷신 코루틴이 보스 위에서 돌아 보스의 Stop(All)Coroutines에
  같이 끊기면서 시간 복구가 실행되지 않아 `timeScale=0`에 고정. 컷신을 `GameDirector`에서 돌리도록 수정.
- **겹친 컷신이 서로 표시창을 끄는 문제**: 가장 최근 컷신만 표시창을 끄도록 `GameDirector`에 컷신 번호 추가.

### 자동 점검 (Tools > Smoke Test, 배치: `-executeMethod <이름>.Run`)
- `CirnoSmokeTest` — DebugScene 치르노: T1(스펠 전환 멈춤), T2(탄 풀 오염), T3(예외), OnBossDeath 1회 → 통과
- `StageFlowSmokeTest` — StageScene 1면→2면→결산, OnRunCleared 1회 → 통과
- 결과: `Docs/Artifacts/cirno_smoke.txt`, `Docs/Artifacts/stage_flow_smoke.txt`

### 남은 것
- T4(레이저 표시), T6(상점 골드), T8(대요정 재미 비교)은 사람이 직접 플레이로 확인
- 자동 점검은 HP를 직접 깎아 흐름만 본다. 조작감·밸런스는 검증하지 않음

---

## 이전 기록 (2026-07-15)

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

- [ ] Unity에서 JSON 보스 대화 시스템 컴파일 및 치르노 입장 대사 재생 확인
- [ ] 대화·스펠카드 컷씬 종료 후 기존 BulletTime의 `timeScale`/`fixedDeltaTime` 복원 확인
- [ ] T5 → T3 → T1 → T2 → T4 → T8(스펠 3종 재미 비교) → T6 → T7 순서로 플레이테스트
- [ ] 실패 항목 수정 후 해당 테스트 재실행
- [ ] T1~T8 전체 PASS 후 PR #11 병합 및 main 스모크 테스트

## 2026-07-15 인수인계

- `main`에 잘못 적용됐던 로컬 작업을 `Patch07_HubFlow`로 옮기고 충돌 3건을 해결했다.
- 기존 Inspector 기반 입장·격파 대사는 유지하고, `dialogueKey`가 있을 때만 JSON 입장 대사를 우선 재생한다.
- `Assets/Resources/Dialogues/boss_cirno.json`, `DialogueParser`, `CharacterSpriteRegistry`를 추가했다.
- `DialogueSystem`과 `GameDirector`의 일시정지를 `TimeManager`로 통합해 BulletTime 상태를 보존한다.
- 이 PC에는 .NET SDK가 없고 실행 중인 Unity는 다른 프로젝트였으므로 Unity 컴파일·플레이 검증은 아직 하지 않았다.
- 안전 백업 `stash@{0}`은 집 PC에만 남아 있으며 원격에는 포함되지 않는다.

## 다음 3개 작업

1. Unity에서 프로젝트를 열어 컴파일 오류가 없는지 확인하고 JSON 치르노 입장 대사를 재생한다.
2. DebugScene에서 T5(F1 패널·치트·BossCanvas)를 실행한다.
3. 나머지 M0 플레이테스트를 순서대로 돌리고 결과를 `TEST_PLAN_M0.md`에 기록한다.

## 이번 마일스톤에서 하지 않을 것

- 보스 시스템 v2 착수
- 퍽/modifier 시스템 착수
- 세이브 추상화 또는 전역 결합도 일괄 정리
- 최종 아트·사운드 교체
