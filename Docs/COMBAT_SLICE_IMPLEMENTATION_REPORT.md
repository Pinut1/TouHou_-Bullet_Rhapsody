# 전투 검증 씬 구현·감독 보고

2026-09-08 · 구현 Sol, 감독·직접 수정·최종 검증 Astra

## 결과

- 정본 프로젝트의 `refactor/combat-slice` 브랜치에 독립 검증 씬 2개와 프리팹 variant 3개를 추가했다. 기존 프로젝트를 갈아엎거나 StageScene을 교체하지 않았다.
- Unity 메뉴 `Tools > Combat Validation > Open Combat Scene`으로 검증 씬을 열고 Play한다. 안전 방에는 첫 전투 재시작/현재 방 재로드 버튼, 사망 시에는 재시작 버튼이 있다. R은 기존 재장전 키로 유지한다.
- 루미아 원래 대사·스펠·패턴·에셋과 레이센 기본 전투 키트를 재사용한다. 검증 씬은 출시 Build Settings에 등록하지 않았다.
- 검증 런은 메모리에만 존재한다. 영구 재화·강화·슬롯·PlayerPrefs 경로를 차단하고 기존 실제 런 데이터가 있으면 진입을 거부한다.
- 커밋·푸시·병합은 하지 않았다.

## 구현 범위

- Boss 공통 사망 시작/완료를 한 번만 처리하고 루미아·치르노·대요정의 정리/연출을 별도 훅으로 이동했다. 기존 OnBossDeath 구독 API를 유지한다.
- 보스 바는 사망 시작 시 숨기고, 루미아 조명 복구·격파 대사 후 포탈을 생성한다. 중복 충돌/중복 전환을 막는다.
- 기존 LoadingScene을 거쳐 실제 비동기 전환한다. 검증 씬 준비 신호와 로딩 화면 종료를 기다리고, 로딩 시간은 unscaled time을 쓴다.
- HP·방어구·골드·탄약·능력 게이지·피격 여부·폭탄 용량을 이월한다. 다음 스테이지 폭탄 보충과 같은 스테이지 재로드를 구분한다.
- 대화·스펠·게임오버의 일시정지를 소유자별로 관리한다. 취소/비활성화/새 연출 시작 시 이전 코루틴이 새 연출의 정지를 해제하지 않도록 세대 번호를 검사한다.
- HUD는 1920×1080 기준 앵커, 기존 40px 픽셀 체력/방어구 아이콘, 좌상단 능력·골드, 우하단 폭탄·탄약·재장전·회피, 상단 보스 바를 사용한다. 디버그 정보는 F1로 표시한다.

## Astra 직접 수정과 검토

- 로딩 Fade/최소 표시 시간을 unscaled time으로 수정했다.
- 우하단 HUD 앵커와 패널 내부 좌표를 바로잡고 문자 하트를 기존 픽셀 아이콘/방어구 표시로 교체했다. 재장전 막대도 추가했다.
- 대화·스펠 취소 세대 번호 및 교체 연출의 pause 소유권을 수정하고 별도 회귀 검사 4개를 추가했다.
- 빈 초상화가 회색 사각형으로 보이지 않도록 대화 시작 시 미지정 초상화를 숨겼다.
- 검증 씬 사이 싱글턴 교체 보완을 플레이어 조명에도 적용하고 현재 플레이어 소유 여부를 반복 검사한다.
- 테스트의 이전 씬 객체 선택, 로딩 종료 전 버튼 호출, Unity 객체의 파괴 후 null 판정, 씬 복원 처리를 보완했다.
- 설치된 테스트 프레임워크 소스를 확인해 EditMode→PlayMode 경로의 백그라운드 실행 보장이 빠져 있음을 발견했다. 테스트 동안만 `Application.runInBackground=true`를 적용하고 종료 시 원복한다. 런타임 프레임 진행을 직접 확인했다.
- 검증 환경 문제를 게임 동작 변경으로 우회하지 않도록 Sol 실행을 중단하고 직접 마무리했다. 임시로 추가되던 수동 Boss.Start 호출과 대화 종료 이벤트만으로 인트로를 완료시키는 처리는 제거했다. 자연스러운 Unity Start/보스 코루틴 완료로 검증한다.

## 실행한 검증

| 검사 | 결과 | 근거 |
|---|---|---|
| 기본 도메인 리로드 설정, 전체 검사 | **26/26 통과, 최종 재실행도 26/26** | `Artifacts/combat_slice_all_26_passed.xml`, `Artifacts/combat_slice_final_26_passed.xml` |
| 기존 HUD EditMode 검사 | 15개 포함 | 위 전체 결과 |
| 취소·교체 pause 소유권 검사 | 4개 포함 | 위 전체 결과 |
| variant/씬/픽셀 HUD 연결 검사 | 3개 포함 | 위 전체 결과 |
| 실제 플레이 통합 검사 | 4개 포함 | 위 전체 결과 |
| 1280×720 실제 진입·전투 화면 | 확인 | `Artifacts/combat_validation_dialogue_720.png`, `Artifacts/combat_validation_focused_720.png` |
| 기존 StageScene 짧은 스모크 | 기존 Missing Script 오류 1건 | Sol의 7초 무입력 실행; 정상 통과로 분류하지 않음 |

통합 검사는 실제 TakeDamage→루미아 2스펠 격파→사망 이벤트/보상/포탈 각각 1회→물리 충돌→LoadingScene→안전 방→같은 방 재로드→첫 전투 재시작을 **3회 반복**한다. 별도로 플레이어 사망 재시작, 대화/스펠 취소·비활성화·재활성화, 치르노/대요정 공통 사망 경로를 검사한다. 이벤트를 직접 강제 호출한 통과가 아니다.

초기 전체 묶음에는 실패가 있었다. 통합 단독 통과를 전체 통과라고 보고하지 않았으며, 위 26/26은 환경 보완과 우회 처리 제거 후의 실제 XML이다. 1280×720 UI는 활성 상태·사각형 범위·텍스트/게이지 값과 PNG 원본 픽셀도 대조했다. 캡처에는 검증용 무적 및 방어구 주입이 사용됐으며 씬 파일에는 저장하지 않았다.

## 보존 및 한계

- 작업 시작 백업: `C:\Users\김영욱\Documents\GitHub\TouHou_-Bullet_Rhapsody_backup_20260908_083822` (56개 변경/미추적 파일 SHA256 검증).
- StageScene, EternalScene, 공유 Player.prefab, EditorSettings는 작업 시작 백업과 SHA256이 같다. 기존 미저장 Git 변경을 HEAD 기준으로 되돌리지 않았다.
- 출시 Build Settings 및 ProjectSettings.asset 변경 없음. Unity YAML/.meta 수동 편집 없음. 새 에셋/메타는 Unity API로 생성했다.
- 작업 도중 나타난 `Assets/_Recovery/0 (3).unity`와 메타는 보존했다.
- 전체 `git diff --check`에서 나오는 공백 경고는 백업과 동일한 기존 Player.prefab/StageScene 변경이다. 이를 정리하려고 기존 에셋을 수정하지 않았다.
- StageScene의 Missing Script는 별도 추적이 필요하다. 본 작업은 기존 전체 스테이지 흐름이나 기존 그래픽을 완성본으로 교체한 작업이 아니다.
- 보스 이름의 기존 데이터 표기 `Rumai`, 어두운 임시 검증 아레나, 재사용 에셋은 유지했다. 장시간 조작감/밸런스/최종 아트 품질 승인은 하지 않았다.

## 도메인 리로드 비활성화 추가 확인

- 설치된 Unity Test Runner에서 EditMode 테스트의 EnterPlayMode(false)를 묶어 실행했을 때 러너 내부 `EditModeRunTask.cs:52` NullReferenceException 및 플레이 중 `RestoreSceneSetupTask` 예외가 발생했다. 이 실행은 결과 XML이 갱신되지 않아 **전체 26개 통과로 분류하지 않는다**.
- 러너를 거치지 않고 같은 옵션으로 깨끗하게 Play 진입했을 때 Context=True, Flow=Intro, GameData 존재를 확인했다.
- 동일한 `ActualRumiaDefeatLoadingSnapshotAndRestartRepeatThreeTimes` 본문을 런타임 프레임마다 진행하는 임시 Editor 업데이트 드라이버로 실행했다. 모든 원래 assertion을 유지한 3회 격파/전환/재로드/재시작이 완료됐고, 완료 상태 `passed`, 오류 없음, 마지막 씬 CombatValidationScene을 확인했다. 테스트는 원본 NUnit 검사 본문을 재사용했지만 Test Runner XML 결과는 아니다.
- 임시 드라이버는 완료 시 스스로 구독 해제했다. Play 종료 후 Context=False, GameData.Instance=null을 확인했다. 임시 SessionState 키, 백그라운드 실행, 도메인 리로드 옵션과 Game View 해상도 선택을 원복했다.
- 옵션 원복 후 기본 설정의 전체 회귀 검사를 다시 실행해 **26/26 통과**했다. 최종 증거는 `Artifacts/combat_slice_final_26_passed.xml`이다. 개별 통합 test-case 실행 시간은 2026-09-08 02:14:09~02:15:15 UTC이다. 러너의 최상위 test-run 시각은 이전 값을 유지했으므로, 파일 갱신 시각·개별 test-case 시각·변경된 SHA256으로 재실행 결과임을 확인했다.

## 최종 상태

- 최종 기본 설정 검사: 26 passed, 0 failed, 0 skipped. 기본 설정 전체 실행 두 번의 통과 XML을 각각 보존했다.
- 에디터 Play 종료, background=False, 검증 Context=False, GameData.Instance=null. Game View 해상도 선택과 도메인 옵션 원복.
- StageScene/EternalScene/Player.prefab/EditorSettings의 최종 SHA256은 시작 백업과 모두 동일하다. 출시 Build Settings와 ProjectSettings.asset에도 변경이 없다.
- 변경된 `Assets/Scripts` 범위의 `git diff --check` 통과. 전체 워크트리에는 앞서 명시한 기존 YAML 공백 경고만 남는다.
- 검증용 CombatValidationScene을 편집 모드로 열어 둔다. Sol 실행 프로세스는 종료되어 추가 백그라운드 수정은 없다.
- 기존 StageScene Missing Script 오류와 도메인 리로드 비활성화 상태의 Test Runner 내부 예외는 후속 조사 항목이다. 최종 보고의 26/26은 기본 설정의 자동 검사 결과이며, 이 두 항목까지 정상이라고 주장하지 않는다.
