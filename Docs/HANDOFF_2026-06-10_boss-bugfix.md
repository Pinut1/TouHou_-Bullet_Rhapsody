# 인수인계 — Boss 시스템 버그 수정 (2026-06-10)

> Fable 5 세션에서 Boss 관련 스크립트 취약점 분석 후 **심각 버그 4건만 수정**한 상태.
> 나머지는 아래 "남은 작업"에 우선순위와 함께 정리함. 이어서 작업할 것.

---

## ✅ 이번에 수정한 것 (코드 반영 완료, 테스트는 미실시)

### 1. 탄막 풀 이중 반환 가드 — `EnemyBullet.cs`
- **문제**: 수명 만료로 이미 풀에 반환된 탄을 `Boss._activeBullets` 리스트가 계속 들고 있다가
  `ClearAllBullets()`에서 `ReturnToPool()`을 또 호출 → 풀 Queue에 같은 오브젝트가 2번 등록
  → 이후 `Get()`이 같은 탄을 두 번 꺼내 탄 1개가 2발처럼 조종되는 풀 오염 발생 가능.
- **수정**: `_isPooled` 플래그 추가. `ReturnToPool()` 첫 줄에서 이중 호출 차단,
  `OnEnable()`에서 리셋 (풀 재사용 시 `SetActive(true)`로 자동 초기화됨).
- `Boss.cs`의 `_activeBullets` 리스트는 건드리지 않음 — 가드만으로 안전해짐.

### 2. 스펠카드 진입 시 노멀 패턴 중첩 — `Boss.cs` `RunSpellCard()`
- **문제**: 노멀 HP가 0이 되는 순간 진행 중이던 패턴 코루틴(예: `Pattern_IcicleFall`)은
  멈추지 않음. 컷씬(timeScale=0) 동안은 얼어 있다가 컷씬이 끝나면 **남은 탄을 스펠카드
  탄막 위에 겹쳐 발사**함. 세 보스 모두 `BossLoop` 상단에 `isSpellActive` 체크는 있지만
  이는 "새 패턴 시작"만 막고 "진행 중인 패턴"은 못 막음.
- **수정**: 컷씬 종료 후 `while (isExecutingPattern && !isDead) yield return null;`로
  패턴 종료 대기 → `ClearAllBullets()` 한 번 더 호출 → 그 다음 `ExecuteSpellCard()` 시작.
- ⚠️ **새 보스 작성 시 필수**: 패턴 코루틴은 끝날 때 반드시 `isExecutingPattern = false`로
  되돌릴 것. 빼먹으면 위 while이 영원히 안 빠져나와 스펠카드가 시작되지 않음 (위험도 3/10,
  플레이테스트에서 바로 드러남).
- ⚠️ **시도하지 말 것**: `BossLoop` 코루틴을 멈췄다 재시작하는 방식.
  세 보스 모두 `BossLoop` 첫 줄이 `EntranceAndDialogue()`라 재시작하면 등장 대사가 또 나옴.
  또한 Unity에서 바깥 코루틴을 `StopCoroutine`해도 `yield return StartCoroutine(inner)`로
  시작된 안쪽 코루틴은 죽지 않음 (이 프로젝트 전반에 해당되는 함정).

### 3. DebugScene NRE 크래시 — `Boss.cs` `SetDialogueLines()` / `SetDefeatDialogueLines()`
- **문제**: `GameData.Instance.selectedCharacter`를 null 체크 없이 접근.
  GameData가 없는 DebugScene에서 보스 테스트 시 즉시 NRE.
- **수정**: `GameData.Instance != null ? ... : default` 가드 추가.
- **대요정(Boss_Daiyousei) DebugScene 테스트가 다음 작업이므로 이 수정이 선행 조건이었음.**

### 4. BossLaser 셰이더 null + 머티리얼 누수 — `BossLaser.cs`
- **문제 A**: `Shader.Find("Sprites/Default")` — 빌드에서 셰이더 스트리핑 시 null → 크래시/핑크.
  → null 가드 + `Debug.LogError` 추가. **근본 해결은 에디터 작업 필요** (아래 남은 작업 참조).
- **문제 B**: `new Material(...)`이 레이저 생성마다 만들어지고 해제 안 됨 → 메모리 누수.
  → `_mat` 필드로 보관, `OnDestroy()`에서 `Destroy(_mat)`.

### 컨벤션 자가검증
`.velocity` / `FindObjectOfType` grep — Enemy 폴더 위반 0건 확인.

---

## 🧪 테스트 필요 (수정만 했고 실행 안 해봄)

1. **DebugScene에서 치르노 보스전** — 노멀 패턴 도중 노멀 HP를 0으로 만들었을 때
   (DebugCheats 활용) 스펠카드 컷씬 후 노멀 탄막이 섞여 나오지 않는지
2. **장시간 보스전** — 탄이 수명 만료로 사라진 뒤 스펠카드 전환을 반복해도
   탄막이 깨지지 않는지 (풀 오염 회귀 확인)
3. **DebugScene에서 보스 소환** — SetDialogueLines NRE 안 나는지
4. 레이저 패턴 (`BossLaser` 사용 보스) 정상 표시 확인

---

## 📋 남은 작업 (우선순위 순)

### 🟠 A. Always Included Shaders 등록 (에디터 작업 — 코드로 불가)
`Project Settings > Graphics > Always Included Shaders`에 `Sprites/Default` 추가.
스팀 출시 전 필수. BossLaser 외에 런타임 `Shader.Find` 쓰는 곳 grep해서 같이 확인할 것.

### 🟡 B. BossLaser GC 할당 제거
`BossLaser.cs` `Update()`의 `Physics2D.CircleCastAll` — 데미지 틱마다 배열 할당.
`static RaycastHit2D[]` 버퍼 + `Physics2D.CircleCast(..., ContactFilter2D, buffer)` 방식으로 교체.
탄막 게임이라 GC 스파이크 = 프레임 드랍 직결.

### 🟡 C. Debug.Log 빌드 제외
`Boss.TakeDamage()`가 피격마다 로그 출력 (연사 무기면 초당 수십 회).
`[System.Diagnostics.Conditional("UNITY_EDITOR")]` 래퍼 메서드 만들어 일괄 교체 권장.

### 🟡 D. `PlayerInventory.SpendGold` → `TrySpendGold(int): bool` 리팩토링
현재 잔액 검증을 호출자(`ShopItem.cs:67`, `GambleRoom.cs:129`)가 함.
지금은 둘 다 검증하고 있어 버그 없지만, 새 구매처 추가 시 빼먹으면 공짜 구매 가능.
검증을 인벤토리 안으로 이동.

### ⚪ E. 보류 (수정 불필요 판단)
- `PermanentData` MD5 — 싱글 게임이라 현상 유지. 스팀 도전과제/리더보드 붙일 때만 HMAC 검토.
- `player` 참조 stale — 보스전 중 플레이어 재생성 없는 현 구조에선 문제 없음.
- `DamageVignette` / `CharacterRegistry` null 체크 — CLAUDE.md 기존 목록 그대로 낮은 우선순위.

---

## 수정 파일 목록
```
Assets/Scripts/Enemy/EnemyBullet.cs   (_isPooled 가드)
Assets/Scripts/Enemy/Boss.cs          (RunSpellCard 패턴 대기 + SetDialogueLines null 가드)
Assets/Scripts/Enemy/BossLaser.cs     (셰이더 null 가드 + 머티리얼 해제)
```
커밋은 아직 안 함 — 테스트 통과 후 커밋할 것.
