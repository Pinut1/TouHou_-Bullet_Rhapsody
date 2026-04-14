# Touhou Bullet Rhapsody — CLAUDE.md

## 프로젝트 개요

- **장르**: 탄막 로그라이크 (동방 팬게임)
- **엔진**: Unity 2022.2+ (C#)
- **개발 형태**: 1인 개발 (Solo Indie)
- **목표**: 포트폴리오 + 스팀 출시

---

## 코딩 컨벤션 (반드시 준수)

```
✅ Rigidbody2D.linearVelocity       (velocity 사용 금지)
✅ FindFirstObjectByType<T>()        (FindObjectOfType 사용 금지)
❌ .unity / .prefab / .asset / .meta 파일 직접 수정 금지
```

---

## 아키텍처 개요

### 씬 구성
```
MainMenuScene  → 타이틀
LoadingScene   → 씬 전환 중간 화면 (LoadingManager.cs)
SampleScene    → 메인 게임 (탄막 로그라이크)
EternalScene   → 영원정 허브 (업그레이드, 스테이지 선택)
StoryScene     → 스토리 연출
```

### 핵심 싱글턴
```
GameData.cs          DontDestroyOnLoad — 런 데이터, 재화(Shards), 스테이지
PermanentData.cs     PlayerPrefs 기반 — 영구 업그레이드 (MD5 해시 보안)
StageManager.cs      맵 생성 + 플레이어 스폰 + 보스 클리어 처리
GameDirector.cs      스펠카드 컷씬 (timeScale 조작)
FieldBGMController.cs 필드 BGM 페이드인/아웃
DialogueSystem.cs    비주얼노벨 대화 시스템 (timeScale=0에서도 동작)
```

### 플레이어
```
PlayerController.cs  이동, 구르기(무적), 폭탄
PlayerStats.cs       HP, 아머, 피격 무적 (IDamageable)
PlayerInventory.cs   골드, 키, 폭탄
WeaponInventory.cs   무기 슬롯 3개, 교체
WeaponController.cs  조준, 발사, 재장전
PlayerLightController.cs  루미아 기믹용 Point Light 2D 제어
```

### 맵 생성
```
MapGenerator.cs      BSP 알고리즘으로 방/복도 생성
TilemapPainter.cs    타일맵 페인팅 + RoomController 생성
RoomInitializer.cs   문/배리어/적 스폰 포인트 배치
RoomController.cs    전투 흐름 (문 열고닫기, 보스 스폰, 클리어)
RoomNode.cs          방 데이터 (RoomType: Normal/Start/Boss/Shop/Gamble/Secret)
```

### 보스 시스템 (핵심)

#### Boss.cs (추상 기반 클래스)
```
스펠카드 시스템:
  - 노멀 HP / 스펠카드 HP 분리 관리 (원작 동방 방식)
  - TakeDamage() → 노멀/스펠카드 HP 분기
  - 노멀 HP 0 → TryTriggerNextSpellCard() → RunSpellCard()
  - 스펠카드 HP 0 → BreakSpellCard() [void, 즉시 실행]
  - 마지막 스펠카드 격파 → Die()

탄막 관리:
  - FireBullet() → _activeBullets 자동 추적
  - ClearAllBullets() → 스펠카드 진입/격파/사망 시 자동 호출
  - SummonEnemy() → 대요정/레밀리아 등 런타임 적 소환용

자식 클래스 구현 포인트:
  - Start() override 시 마지막에 base.Start() 호출 (초기화 순서 보장)
  - BossLoop()          노멀 패턴 루프
  - ExecuteSpellCard()  스펠카드 패턴 (while isSpellActive 루프)
  - OnSpellCardEnd()    격파 후 콜백
  - HandleMovement()    이동 로직

Inspector 설정:
  - maxHP              노멀 구간 HP
  - spellCards[]       스펠카드 목록 (이름/일러스트/시간/HP)
```

#### 구현된 보스
```
Boss_Rumia.cs   루미아 (0.5면 튜토리얼)
  - 시야 제한 기믹 (GlobalLight intensity 조절)
  - 스펠카드 0: 어둠의 부호 「다크 사이드 오브 더 문」
  - 스펠카드 1: 경계 「어둠과 빛의 나선」
  - 탄막 프리팹 3종: darkBulletPrefab / moonBulletPrefab / spiralBulletPrefab

Boss_Cirno.cs   치르노 (1면)
  - 스펠카드 0: 퍼펙트 프리즈 (탄 발사 → 정지 → 수렴 → 재발사)
  - 스펠카드 1: ⑨식 프리즈 크로스 (링 → 수렴 → 십자(+) → X자)
  - 노멀 2구간: 아이시클 레인 백그라운드 추가
```

#### BossRegistry.cs
```
ScriptableObject — 스테이지별 보스 프리팹 + 대화 데이터 등록
CharacterDialogueSet — 선택 캐릭터별 대사 분기
```

#### BossHPBar.cs
```
슬라이더 2개 구조:
  normalHPSlider    노멀 구간 HP 표시
  spellCardHPSlider 스펠카드 진행 중 표시 (isSpellActive 기준 전환)
Boss.IsSpellActive / CurrentSpellMaxHP 프로퍼티로 접근
```

### 상점/겜블 시스템
```
ShopRoom.cs + ShopUIManager.cs   미스티아 NPC 상점
GambleRoom.cs + GambleUIManager.cs  코마쿠사 산뇨 NPC 겜블방
LootTableData.cs  ScriptableObject — weight 기반 랜덤 아이템
ItemApplier.cs    아이템 효과 적용 공통 유틸
```

### 재화 시스템
```
Shards — 영구 재화 (런 이월, PlayerPrefs 저장)
Gold   — 런 내 소비 재화 (상점/겜블)
런 종료/사망 시 GameData.ResetRunData() → Gold 초기화, Shards 이월
```

### 대화 시스템
```
DialogueLine.cs      대사 1줄 데이터 (화자/스프라이트/위치/텍스트)
DialogueSystem.cs    비주얼노벨 UI (타임스케일 0에서도 동작)
BossRegistry에서 CharacterDialogueSet[]으로 캐릭터별 대사 주입
격파 대사: Boss.SetDefeatDialogueLines() → DieSequence()에서 재생
```

---

## 전투 흐름 (보스)

```
1. 노멀 패턴 반복 (maxHP 소진까지)
2. 노멀 HP 0 → 스펠카드 선언 (ClearAllBullets() 자동 호출)
3. 스펠카드 패턴 반복 (while isSpellActive)
4. 스펠카드 HP 0 → 격파 → ClearAllBullets() → 노멀 HP 리셋
5. 다시 노멀 패턴 (OnSpellCardEnd 콜백으로 구간 전환 처리)
6. 남은 스펠카드 없으면 → Die()
```

---

## 플레이어 DontDestroyOnLoad 구조

```
스테이지 진입 시 StageManager.SpawnPlayerAtStartRoom()
  → 기존 플레이어 있으면 위치만 이동 (인벤토리/무기 이월)
  → 없으면 새로 Instantiate + DontDestroyOnLoad

영원정 복귀 시 (사망/클리어):
  → GameOverUI.OnReturn() or RunResultUI.OnReturn()
  → GameObject.FindWithTag("Player") Destroy
  → EternalScene 로드 (영원정 씬의 별도 플레이어 오브젝트 사용)
```

---

## 노션 주요 페이지 ID

| 페이지 | ID |
|---|---|
| 프로젝트 루트 | `3252391f-7a83-808c-ac01-ef9e236327a7` |
| 보스 패턴 기획서 | `3262391f-7a83-8159-b890-d5b407d8698f` |
| 홍마관 루트 대사집 | `3262391f-7a83-81d4-8f2f-d55510f48f94` |
| 미스티아 대사집 | `33b2391f-7a83-81d3-a1c8-db19a1e5aa61` |
| 산뇨 겜블방 대사집 | `33c2391f-7a83-8174-87b9-cf98e2dce810` |
| 테위 영원정 대사집 | `33c2391f-7a83-81b2-8fd8-f737a2d80fbe` |
| 로드맵 | `3412391f-7a83-812b-b0f3-ec8b036a0380` |
| 리팩토링 체크리스트 | `33c2391f-7a83-8193-b97d-ce9075efab4f` |
| 치르노 스펠카드 기획 | `3412391f-7a83-810c-b2ee-dc55bfee658a` |

---

## 현재 진행 상황 (2026-04-14)

### 완료
- [x] 맵 생성 (BSP) + 문 방향 버그 수정
- [x] 보스 시스템 (Boss.cs 추상 클래스 + 스펠카드 시스템)
- [x] Boss_Rumia.cs (스펠카드 2개, 시야 제한 기믹)
- [x] Boss_Cirno.cs (스펠카드 2개, 퍼펙트 프리즈 개편)
- [x] BossHPBar.cs (노멀/스펠카드 슬라이더 분리)
- [x] 상점/겜블 시스템 (미스티아, 산뇨)
- [x] 대화 시스템 (비주얼노벨, 캐릭터별 대사 분기)
- [x] 재화 시스템 (Shards 영구 이월, Gold 런 내 소비)
- [x] DebugCheats.cs (F3 무적 모드)
- [x] 데모 시연 완료
- [x] **Patch06 (2026-04-14)**
  - 플레이어 런 상태 이월 (HP/무기/인벤토리) — GameData 저장 방식
  - PlayerController DontDestroyOnLoad 제거, 씬 로컬 플레이어 + GameData 보관
  - Boss.Update() → FixedUpdate() (진동/맵탈출 버그 수정)
  - CinemachineTargetUpdater — Cinemachine 3.x Follow 런타임 주입
  - UI 자동 참조 (HPDisplay, InventoryUI, AmmoDisplay, WeaponSlotUI) — 태그 탐색
  - SaveSlotManager / SaveSlotUI / CharacterSelectUI 스크립트 완성
  - PermanentData 슬롯별 키 prefix 분리 (s{n}_)

### 다음 세션 시작 전 에디터 작업 (코드 완료, UI 조립만 남음)

#### MainMenuScene
1. 빈 오브젝트 `SaveSlotManager` 생성 → `SaveSlotManager` 컴포넌트 추가
2. `SlotSelectPanel` UI 생성 (`SaveSlotUI` 컴포넌트 부착)
   - 슬롯 버튼 3개: SlotNameText, ShardsText, CharacterText, DateText, DeleteButton
   - BackButton
3. `TitleManager.saveSlotUI` 필드 → SlotSelectPanel 연결

#### EternalScene
1. `CharacterSelectPanel` UI 생성 (`CharacterSelectUI` 컴포넌트 부착)
   - 캐릭터 카드 (레이센만 `isUnlocked: true`, 나머지 false)
   - SelectedNameText / StartButton / BackButton
2. StartButton.OnClick → `HubManager.GoToStage()` 연결
3. `HubManager.characterSelectUI` 필드 → CharacterSelectPanel 연결

#### SampleScene
- CinemachineCamera 오브젝트에 `CinemachineTargetUpdater` 컴포넌트 추가

### 진행 예정 (코드 작업)
- [ ] 캐릭터별 플레이어 프리팹 분리
- [ ] 리팩토링 (TankEnemy, FindObjectOfType 정리)
- [ ] 대요정 (3면) — SummonEnemy() 활용 소환 기믹
- [ ] 메이링 (4면) — 근접 돌진 기믹
- [ ] 파츄리 (5면) — 속성 전환 시스템
- [ ] 사쿠야 (6면) — 시간 정지 기믹
- [ ] 레밀리아 (7면) — 분신 소환
- [ ] EX 유카리 — 메타픽션 연출
- [ ] GitHub 공개 + itch.io 배포
- [ ] 스팀 출시 준비

---

## 주의사항

- `spellCards[]` 배열은 발동 순서대로 등록할 것
- 각 보스 `Start()`에서 `base.Start()`는 **반드시 마지막에** 호출
- 스펠카드 패턴 코루틴은 `while (isSpellActive && !isDead)` 로 감쌀 것
- `GlobalLight` 태그는 씬의 Global Light 2D 오브젝트에 달아야 루미아 기믹 동작
- 플레이어 태그: `"Player"` (대소문자 구분)