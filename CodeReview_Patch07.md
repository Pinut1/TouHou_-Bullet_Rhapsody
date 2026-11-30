# CodeRabbit 코드 리뷰 — Patch07_HubFlow
> 브랜치: `Patch07_HubFlow` → base: `main`  
> 날짜: 2026-05-01  
> 총 14개 항목

---

## 🔴 Critical (2개)

### 1. `.claude/settings.local.json` — line 6
**닫히지 않은 따옴표 (잘못된 권한 패턴)**

현재:
```json
"Bash(git commit -m ' *)"
```
문제: 따옴표가 닫히지 않아 패턴이 깨져 있음.

수정:
```json
"Bash(git commit -m *)"
```

---

### 2. `.claude/settings.local.json` — line 10
**`Bash(sh)` 권한 — 임의 쉘 실행 허용**

현재:
```json
"Bash(sh)"
```
문제: 임의의 쉘 스크립트를 실행할 수 있어 보안상 매우 위험함.  
수정: 해당 항목 삭제 또는 구체적인 명령으로 대체.

---

## 🟠 Major (4개)

### 3. `.claude/settings.local.json` — lines 4-5
**`git checkout *`, `git add *` 와일드카드가 너무 광범위**

문제: 모든 브랜치/경로에 대한 checkout/add를 허용함.  
수정: 특정 브랜치/경로로 제한.
```json
"Bash(git checkout main)",
"Bash(git checkout Patch*)",
"Bash(git add Assets/*)"
```

---

### 4. `.claude/settings.local.json` — lines 16-17
**`wsl *`, `wait *` 와일드카드가 너무 광범위**

문제: wsl을 통한 임의 명령 실행 허용.  
수정: 사용하는 구체적인 명령만 명시.

---

### 5. `.claude/settings.local.json` — lines 21-23
**절대경로 하드코딩**

현재:
```text
/home/mbc-16/.local/bin/coderabbit
/mnt/c/Users/mbc-16/...
```
문제: 다른 PC에서 동작 안 함, 개인 경로가 버전 관리에 노출됨.  
수정: `$HOME` 또는 PATH 기반으로 변경. 또는 `.gitignore`에 추가 권장.

---

### 6. `Assets/Scripts/UI/BossHPBar.cs` — lines 63-79
**이벤트 핸들러 미구독 해제 (메모리 누수)**

현재:
```csharp
public void SetBoss(Boss boss, string bossName)
{
    currentBoss = boss;
    // ...
    boss.OnBossDeath += HideBossHP;  // 이전 구독 해제 안 함
}
```

수정:
```csharp
public void SetBoss(Boss boss, string bossName)
{
    if (currentBoss != null)
        currentBoss.OnBossDeath -= HideBossHP;  // 이전 구독 해제

    currentBoss = boss;
    // ...
    boss.OnBossDeath += HideBossHP;
}

private void OnDestroy()
{
    if (currentBoss != null)
        currentBoss.OnBossDeath -= HideBossHP;
}
```

---

## 🟡 Minor (8개)

### 7. `Assets/Prefabs/EnemyBullet/Enemy_Purple_Bullet_01 .prefab.meta`
**파일명에 공백 포함**

`Enemy_Purple_Bullet_01 .prefab` → `Enemy_Purple_Bullet_01.prefab`으로 rename 필요.  
에디터에서 직접 rename 후 .meta 파일도 함께 갱신해야 함.

---

### 8. `Assets/Scripts/Enemy/BossLaser.cs` — lines 69-71
**`Shader.Find()` null 반환 미처리**

현재:
```csharp
line.material = new Material(Shader.Find("Sprites/Default"));
```

수정:
```csharp
var shader = Shader.Find("Sprites/Default");
if (shader != null)
    line.material = new Material(shader);
else
    Debug.LogWarning("BossLaser: Sprites/Default shader not found");
```

---

### 9. `Assets/Scripts/UI/DamageVignette.cs` — lines 17-19
**`playerStats` null 체크 없음**

현재:
```csharp
playerStats = FindFirstObjectByType<PlayerStats>();
lastHP    = playerStats.currentHP;     // NullReferenceException 위험
lastArmor = playerStats.currentArmor;
```

수정:
```csharp
playerStats = FindFirstObjectByType<PlayerStats>();
if (playerStats == null)
{
    Debug.LogWarning("DamageVignette: PlayerStats not found");
    enabled = false;
    return;
}
lastHP    = playerStats.currentHP;
lastArmor = playerStats.currentArmor;
```

---

### 10. `Assets/Scripts/Data/CharacterRegistry.cs` — lines 25-32
**`entries` null 체크 없음**

`GetPrefab()`, `GetEntry()`, `GetDisplayName()` 세 메서드 모두 `entries`가 null이면 NullReferenceException 발생.  
각 메서드 상단에 추가:
```csharp
if (entries == null || entries.Length == 0)
{
    Debug.LogWarning($"CharacterRegistry: entries가 비어 있습니다.");
    return null;
}
```

---

### 11. `Assets/Scripts/MapGeneration/StageManager.cs` — lines 160-166
**`wInv` null 체크 누락**

현재:
```csharp
if (wCtrl != null)
{
    wCtrl.savedAmmo[wInv.currentWeaponIndex] = wCtrl.currentAmmo;  // wInv null 위험
```

수정:
```csharp
if (wCtrl != null && wInv != null)
{
    wCtrl.savedAmmo[wInv.currentWeaponIndex] = wCtrl.currentAmmo;
```

---

### 12. `Assets/Scripts/Manager/DebugCheats.cs` — lines 69-81
**`MaxWeaponDamage`가 ScriptableObject를 영구 변조**

문제: `inventory.currentWeapon.weaponDamage = 100`은 SO 에셋 자체를 수정해서  
에디터 종료 후에도 값이 유지됨 (플레이모드 종료 후에도 100 유지).

수정:
```csharp
private int _originalDamage = -1;

private void MaxWeaponDamage()
{
    var inventory = FindFirstObjectByType<WeaponInventory>();
    if (inventory != null && inventory.currentWeapon != null)
    {
        if (_originalDamage < 0)
            _originalDamage = inventory.currentWeapon.weaponDamage;
        inventory.currentWeapon = Instantiate(inventory.currentWeapon); // SO 복사
        inventory.currentWeapon.weaponDamage = 100;
    }
}
```

---

### 13. `Assets/Scripts/UI/CharacterSelectUI.cs` — lines 161-178
**`RefreshUI()`에서 잠긴 캐릭터 실루엣 색상 덮어씀**

현재: Awake에서 잠긴 캐릭터를 `Color.black`으로 설정해도 `RefreshUI()` 호출 시 덮어써짐.

수정:
```csharp
foreach (var entry in characterEntries)
{
    if (entry.portraitImage == null) continue;

    if (!entry.isUnlocked)
    {
        entry.portraitImage.color = Color.black;  // 잠긴 캐릭터 유지
        continue;
    }
    bool isSelected = _hasSelected && entry.characterType == _currentSelected;
    entry.portraitImage.color = isSelected ? selectedColor : normalColor;
}
```

---

### 14. `Assets/Scripts/Enemy/Boss_Rumia.cs` — lines 385-410
**`Die()` 재진입 가능 — 코루틴 중복 실행 위험**

문제: `isDead`가 `base.Die()` 내부에서 설정되는데, 그 전에 `Die()`가 다시 호출되면  
`RestoreLightThenDie()` 코루틴이 중복 실행됨.

수정:
```csharp
protected override void Die()
{
    if (isDead) return;
    isDead = true;  // 재진입 차단을 위해 맨 먼저 설정
    bgm?.FadeOut();
    StartCoroutine(RestoreLightThenDie());
}
```

---

## 수정 우선순위 요약

| 우선순위 | 파일 | 이유 |
|---|---|---|
| ★★★ | `Boss_Rumia.cs` | 실제 전투에서 Die() 중복 실행 버그 |
| ★★★ | `BossHPBar.cs` | 이벤트 누수, 보스 전환 시 오작동 가능 |
| ★★☆ | `CharacterSelectUI.cs` | 잠긴 캐릭터 UI 버그 |
| ★★☆ | `StageManager.cs` | wInv null 크래시 가능 |
| ★☆☆ | `DamageVignette.cs` | 씬 전환 시 크래시 가능 |
| ★☆☆ | `DebugCheats.cs` | SO 영구 변조 (개발 중 혼란 유발) |
| ★☆☆ | `BossLaser.cs` | 빌드 시 shader null 경고 |
| ★☆☆ | `CharacterRegistry.cs` | 방어적 null 체크 |
