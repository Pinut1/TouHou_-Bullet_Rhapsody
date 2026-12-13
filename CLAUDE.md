# Touhou Bullet Rhapsody — CLAUDE.md

## 프로젝트 개요

- **장르**: 탄막 로그라이크 (동방 팬게임)
- **엔진**: Unity 6000.3.6f1 (Unity 6, C#)
- **개발 형태**: 1인 개발 (Solo Indie)
- **목표**: 포트폴리오 + 스팀 출시
- **MCP**: Unity MCP 연동 중 — 씬 조립/오브젝트 생성/Inspector 연결 작업은 MCP로 처리 가능
- **⭐ 디자인 방향 단일 출처**: `Docs/DESIGN_DIRECTION_2026-07-14.md` — 무기 고정+퍽, 봄/데스봄, 맵 규칙, 3단 로드맵. 시스템 설계·기획 논의 전 반드시 읽을 것 (기술 부채는 `Docs/TECH_DEBT.md`)
- **⭐ 일정 단일 출처**: `Docs/MILESTONES_2026-07-14.md` — M0~M5, 북극성 = 2027-03 itch.io 데모. 작업 시작 시 현재 마일스톤 확인

---

## 🧭 작업 지침 (2026-12-13 확정 — 아래 다른 항목보다 우선)

### 폴더
| 폴더 | 용도 |
|---|---|
| `G:\Tohou\TouHou_Cirno` | **유일한 작업 폴더.** 개발자도 유니티 허브에서 이 폴더를 연다. 작업 브랜치(`Patch10_Meiling` 등)는 여기서 바꾼다 |
| `G:\Tohou\TouHou_WebGL_Build` | 웹 빌드 전용 (detached). 빌드용 수정(WebGLBuild.cs·TitleRestyle.cs·타이틀 씬·텍스처 크기)은 **커밋하지 않는다** |
| `C:\...\OneDrive\Documents\GitHub\TouHou_-Bullet_Rhapsody`, `G:\Tohou\TouHou_-Bullet_Rhapsody` | 쓰지 않는다 (옛 브랜치) |

### 유니티 CLI 적극 활용 (2026-12-14 변경)
열려 있는 에디터에는 **Unity CLI(`unity`)로 직접 명령**한다. 프로젝트에 `com.unity.pipeline` 패키지가 있어야 연결된다 (`Packages/manifest.json`).
- 연결 확인: `unity status` → `G:\Tohou\TouHou_Cirno`가 `ready`로 보이면 연결됨. 명령은 `cd G:/Tohou/TouHou_Cirno` 후 `unity command <이름> --인자 값`
- 자주 쓰는 명령
  - 메뉴 실행(자동 점검·에셋 생성): `unity command invoke_menu --path "Tools/Smoke Test/Stage Flow"`
  - 컴파일: `unity command recompile` → `unity command recompile_status` / 오류 확인: `unity command console.status`, `unity command get` (콘솔)
  - 씬: `unity command list_open`, `unity command open --path Assets/Scenes/DebugScene.unity`
  - 플레이 모드: `editor.playmode` 그룹의 `start` / `stop` / `pause`
  - 화면 캡처: `capture` 그룹의 `game_view` / `scene_view` (결과를 직접 보고 확인)
  - 전체 목록: `unity list`, 검색: `unity command --query <단어>`
- **씬을 여는 명령 전에** `list_open`으로 `isDirty`를 확인한다. 저장 안 된 변경이 있으면 개발자에게 먼저 묻는다. 점검이 끝나면 원래 열려 있던 씬으로 되돌린다
- **플레이 모드에 들어가는 점검**(Stage Flow·Cirno·Meiling·Perk·Meta)은 개발자가 에디터로 테스트하는 중이면 끊기므로, 돌리기 전에 한마디 하고 돌린다. 정적 점검(Hub Scene)과 Map Generation은 바로 돌려도 된다
  - 에디터 창이 포커스를 잃으면 플레이 모드가 멈춰 게임 시간이 0에서 안 움직인다 → 먼저 `unity command set_run_in_background --enabled true`, 끝나면 `--enabled false` (에디터 전용 덮어쓰기라 빌드에는 안 들어감)
  - 결과는 `Docs/Artifacts/*.txt` 수정 시각이 바뀌면 읽고, 중간에 `unity command game_view --output-path <png>`로 화면을 찍어 직접 본다
- 코드를 고친 뒤에는 개발자가 창을 누르기를 기다리지 말고 `recompile` → `console.status`로 컴파일 오류부터 확인한다
- 에디터가 **닫혀 있을 때만** 배치 모드(`Unity.exe -batchmode -executeMethod ...`)를 쓴다. `Temp/UnityLockfile`이 있거나 `unity status`에 프로젝트가 보이면 배치 모드 금지 (프로젝트 잠금)

### 테스트 → 배포 순서
1. **유니티 테스트 방(DebugScene)** 에서 개발자가 확인 — 보스는 디버그 패널로 바로 스폰, F1 치트 패널 · F3 무적 · F4 피해 100 · F5 보스방 이동
2. 자동 점검 통과 (StageFlow · Cirno/Meiling · Perk · MapGen · Meta · HubSceneCheck) — 에디터가 열려 있으면 Unity CLI로 메뉴 실행
3. 필요할 때만 WebGL 로컬 확인 (`python -m http.server 8765 -d G:\Tohou\TouHou_WebGL_Build\Builds\WebGL`)
4. **개발자 OK를 받은 뒤에만** PR 병합 → 웹 빌드 → 포트폴리오 사이트 배포. OK는 그때그때 받는다 (이전 OK가 다음 배포를 허락하지 않음)

### 빌드·배포 안전장치
- 빌드 폴더 체크아웃은 `&&`로 묶고, 빌드 전에 `git rev-parse --short HEAD`가 배포할 커밋과 같은지 확인한다. 체크아웃이 실패했는데 빌드가 진행되면 안 된다 (2026-12-13 메이링 빌드가 잘못 배포된 사고)
- 배포 뒤 실제 사이트에서 플레이 페이지의 커밋 표기와 `WebGL.data.unityweb` 크기가 로컬 빌드와 같은지 확인한다
- `vercel rollback`을 한 뒤에는 새 배포가 자동으로 사이트 주소에 붙지 않는다 → `vercel promote <배포 URL>`

### 일괄 수정 도구를 만들 때
- 씬·프리팹을 지우는 도구는 지우기 전에 대상 이름을 로그로 남기고, 플레이어·매니저처럼 지우면 안 되는 루트는 제외 조건을 둔다 (2026-12-13 영원정 레이센 삭제 사고: 무기 픽업의 최상위 프리팹 루트가 플레이어였음)

### 보고
- 무엇을 바꿨는지, 무엇으로 확인했는지, **확인하지 못한 것**을 나눠서 말한다

---

## ⚡ 작업 프로토콜 (자동화 핵심)

> 개발자가 큰 목표를 던지면, Claude는 아래 순서를 **자율적으로** 실행한다.
> 매 단계마다 승인을 구하지 말고, 완료 후 한 번에 보고한다.

### Step 1 — 계획 수립 (실행 전 출력)
목표를 받으면 즉시 작업을 분해해서 아래 형식으로 출력한다:
```
📋 작업 계획
1. [읽기] 노션 기획서 / 관련 .cs 파일 확인
2. [구현] {구체적인 파일명}.cs 수정/생성
3. [대사] 노션 대사집 읽기 → DialogueLine 배열 생성
4. [검증] 코딩 컨벤션 체크, 누락 항목 확인
예상 파일: Boss_XXX.cs, BossRegistry 업데이트 필요
```
계획 출력 후 바로 실행한다. 승인 대기하지 않는다.

### Step 2 — 자율 실행 순서
```
① 노션에서 기획/대사 읽기  →  ② 관련 .cs 파일 탐색
→  ③ 코드 작성/수정  →  ④ 대사 데이터 생성
→  ⑤ 컨벤션 자가검증  →  ⑥ 완료 보고
```

### Step 3 — 완료 보고 형식
```
✅ 완료 보고
- 수정된 파일: Boss_XXX.cs, BossRegistry.cs
- 추가된 기능: 스펠카드 N개, 노멀 패턴 M개
- 대사: N줄 추가 (노션 {페이지명} 기반)
- 주의사항: Inspector에서 {필드명} 연결 필요

❓ 다음 작업: {다음으로 할 것 제안} 할까요?
```

### 체크포인트 (이때만 멈추고 질문)
- 기획서에 내용이 없어서 패턴을 창작해야 할 때
- 기존 구조를 크게 변경해야 할 때 (파괴적 리팩토링)
- 에디터 작업(prefab/씬 조립)이 필요한 것을 발견했을 때

---

## 📚 작업 유형별 자동 참조 경로

### 보스 추가 요청 시 자동으로 할 것
```
1. 노션 「보스 패턴 기획서」읽기  →  ID: 3262391f-7a83-8159-b890-d5b407d8698f
2. 노션 「홍마관 루트 대사집」읽기  →  ID: 3262391f-7a83-81d4-8f2f-d55510f48f94
3. Assets/Scripts/Enemy/ 폴더 탐색  ← Boss 스크립트 위치 (Boss/ 아님)
4. Boss.cs 추상 클래스 상속해서 Boss_{Name}.cs 생성
5. BossRegistry.cs에 등록 코드 추가
6. 격파 대사 → SetDefeatDialogueLines() 주입
```

⚠️ 노션 보스 패턴 기획서에는 루미아·치르노만 상세 기재됨.
대요정 이후 보스는 기획서 미작성 → 패턴 창작 필요 → 반드시 개발자에게 확인 후 구현.

### 대사/텍스트 작업 요청 시 자동으로 할 것
```
- 미스티아 상점 대사  →  노션 ID: 33b2391f-7a83-81d3-a1c8-db19a1e5aa61
- 산뇨 겜블방 대사   →  노션 ID: 33c2391f-7a83-8174-87b9-cf98e2dce810
- 테위 영원정 대사   →  노션 ID: 33c2391f-7a83-81b2-8fd8-f737a2d80fbe
- 홍마관 루트 대사   →  노션 ID: 3262391f-7a83-81d4-8f2f-d55510f48f94

읽은 내용을 DialogueLine[] 배열로 변환해서 바로 코드에 주입한다.
```

### 버그 수정 요청 시 자동으로 할 것
```
1. 에러 메시지 / 증상으로 관련 .cs 파일 특정
2. 원인 분석 → 수정 → 같은 패턴의 다른 파일도 함께 수정
3. 컨벤션 위반(velocity, FindObjectOfType) 발견 시 함께 수정
4. 수정 이유를 완료 보고에 명시
```

### 리팩토링 요청 시 자동으로 할 것
```
1. 노션 「리팩토링 체크리스트」확인  →  ID: 33c2391f-7a83-8193-b97d-ce9075efab4f
2. 체크리스트 항목 순서대로 처리
3. 완료된 항목 체크 후 노션 업데이트
```

---

## 코딩 컨벤션 (반드시 준수)

```
✅ Rigidbody2D.linearVelocity       (velocity 사용 금지)
✅ FindFirstObjectByType<T>()        (FindObjectOfType 사용 금지)
❌ .unity / .prefab / .asset / .meta 파일 직접 수정 금지
```

**자가검증**: 코드 작성 후 위 3가지를 반드시 grep해서 위반 없는지 확인한다.

---

## 아키텍처 개요

### 씬 구성
```
MainMenuScene  → 타이틀
LoadingScene   → 씬 전환 중간 화면 (LoadingManager.cs)
StageScene     → 메인 게임 (탄막 로그라이크) ← 구 SampleScene (2026-05-12 rename)
EternalScene   → 영원정 허브 (업그레이드, 스테이지 선택)
StoryScene     → 스토리 연출
DebugScene     → 보스/기능 단독 테스트용 (Build Settings 미포함)
```

⚠️ "SampleScene"은 없음. 코드/Inspector에서 모두 "StageScene"으로 교체 완료.

### 핵심 싱글턴
```
GameData.cs               DontDestroyOnLoad — 런 데이터, 재화(Shards), 스테이지
PermanentData.cs          PlayerPrefs 기반 — 영구 업그레이드 (MD5 해시 보안)
SaveSlotManager.cs        DontDestroyOnLoad — 슬롯 선택/저장/삭제 (3슬롯)
StageManager.cs           맵 생성 + 플레이어 스폰 + 보스 클리어 처리
GameDirector.cs           스펠카드 컷씬 (timeScale 조작)
FieldBGMController.cs     필드 BGM 페이드인/아웃
DialogueSystem.cs         비주얼노벨 대화 시스템 (timeScale=0에서도 동작)
CinemachineTargetUpdater  StageScene 전용 — 플레이어 스폰 후 Cinemachine Follow 주입
```

### 카메라 구조
```
StageScene:
  Main Camera → CinemachineBrain + CinemachineTargetUpdater
  CinemachineCamera → Follow는 StageManager.SpawnPlayerAtStartRoom()에서 런타임 주입

EternalScene:
  Main Camera → CinemachineBrain
  CinemachineCamera → Follow = Player (Inspector 직접 연결, 고정)
```
⚠️ CameraFollow.cs (레거시 커스텀 팔로우)는 삭제됨. 절대 재생성하지 말 것.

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
Boss_Rumia.cs      루미아 (0.5면 튜토리얼)
  - 시야 제한 기믹 (GlobalLight intensity 조절)
  - 스펠카드 0: 어둠의 부호 「다크 사이드 오브 더 문」
  - 스펠카드 1: 경계 「어둠과 빛의 나선」
  - 탄막 프리팹 3종: darkBulletPrefab / moonBulletPrefab / spiralBulletPrefab

Boss_Cirno.cs      치르노 (1면)
  - 스펠카드 0: 퍼펙트 프리즈 (탄 발사 → 정지 → 수렴 → 재발사)
  - 스펠카드 1: ⑨식 프리즈 크로스 (링 → 수렴 → 십자(+) → X자)
  - 노멀 2구간: 아이시클 레인 백그라운드 추가

Boss_Daiyousei.cs  대요정 (2면) ← 2026-05-12 구현, DebugScene 테스트 필요
  - 기믹: 쫄몹 소환 (Nomal_Enemy_01), 생존 수에 따라 탄막 강도 변화
  - 노멀 패턴: 요정 소환 + 빛의 산탄 (3갈래)
  - 스펠카드 0: 요정「스타 오브 더 이너 문」(8방향 회전 방사탄 + 요정 3마리 소환)
  - 스펠카드 1: 우정「프리즘 서클」(삼각형 포메이션 요정 + 교차 탄막)
  - Inspector: bulletPrefab(Enemy_Purple_Bullet_01), fairyPrefab(Nomal_Enemy_01) 연결 필요
  - maxHP: 250 / SC0 HP: 300 / SC1 HP: 350 권장
  - ⚠️ BossRegistry 등록 + 프리팹 생성 아직 안 됨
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

## 현재 진행 상황

> 아래 내용은 2026-05-12의 레거시 스냅샷이다. 현재 작업 상태는 `Docs/CURRENT.md`,
> 일정과 완료 조건은 `Docs/MILESTONES_2026-07-14.md`를 단일 출처로 사용한다.

### 레거시 스냅샷 (2026-05-12)

### 완료
- [x] 맵 생성 (BSP) + 문 방향 버그 수정
- [x] 보스 시스템 (Boss.cs 추상 클래스 + 스펠카드 시스템)
- [x] Boss_Rumia.cs / Boss_Cirno.cs
- [x] BossHPBar.cs (노멀/스펠카드 슬라이더 분리)
- [x] 상점/겜블 시스템, 대화 시스템, 재화 시스템
- [x] 데모 시연 완료
- [x] **Patch06 (2026-04-14)**
  - 플레이어 런 상태 이월, DontDestroyOnLoad 정리
  - CinemachineTargetUpdater, SaveSlotManager, CharacterSelectUI 완성
- [x] **Patch07 (2026-05-12)**
  - SampleScene → StageScene 전체 rename (파일/코드/Inspector 전부)
  - CameraFollow.cs (레거시) 삭제
  - MainMenuScene: SaveSlotManager 오브젝트 생성 완료 (MCP)
  - EternalScene: SelectedNameText + Back_Button 생성 및 연결 완료 (MCP)
  - EternalScene: CinemachineBrain + CinemachineCamera(Player Follow) 추가 완료 (MCP)
  - StageScene: CinemachineTargetUpdater Main Camera 부착 확인 완료
  - CharacterSelectUI.cs 버그 수정: 잠긴 캐릭터 색상 RefreshUI 덮어쓰기
  - DebugCheats.cs 버그 수정: ScriptableObject 직접 변조 → Instantiate 복사본으로
  - Boss_Daiyousei.cs 구현 (소환 기믹, 스펠카드 2개)

### 다음 할 것 (우선순위 순)
- [ ] **Boss_Daiyousei 프리팹 + BossRegistry 등록** (DebugScene에서 테스트)
  - DOTween 설치 후 연출 개선 가능 (Asset Store에서 설치)
- [ ] 메이링 (3면) — 근접 돌진 기믹
- [ ] 파츄리 (4면) — 속성 전환 시스템
- [ ] 사쿠야 (5면) — 시간 정지 기믹
- [ ] 레밀리아 (6면) — 분신 소환
- [ ] EX 플랑드르 / 유카리
- [ ] 캐릭터별 플레이어 프리팹 분리
- [ ] 리팩토링 (TankEnemy, FindObjectOfType 정리)
- [ ] GitHub 공개 + itch.io / 스팀 출시 준비

### 알려진 미수정 항목 (낮은 우선순위)
- `DamageVignette.cs` — PlayerStats null 체크 없음
- `BossLaser.cs` — Shader.Find() null 미처리
- `CharacterRegistry.cs` — entries null 체크 없음
- `Enemy_Purple_Bullet_01 .prefab` — 파일명 공백 포함 (에디터에서 rename 필요)

---

## 주의사항

- `spellCards[]` 배열은 발동 순서대로 등록할 것
- 각 보스 `Start()`에서 `base.Start()`는 **반드시 마지막에** 호출
- 스펠카드 패턴 코루틴은 `while (isSpellActive && !isDead)` 로 감쌀 것
- `GlobalLight` 태그는 씬의 Global Light 2D 오브젝트에 달아야 루미아 기믹 동작
- 플레이어 태그: `"Player"` (대소문자 구분)
- 보스 스크립트 위치: `Assets/Scripts/Enemy/` (`Boss/` 폴더 아님)
- 씬 이름: `StageScene` (`SampleScene` 없음)
- DOTween: Asset Store 설치 예정 — 연출/이동/UI 애니메이션용, 탄막 루프는 코루틴 유지
- CameraFollow.cs 삭제됨 — 카메라는 Cinemachine만 사용
