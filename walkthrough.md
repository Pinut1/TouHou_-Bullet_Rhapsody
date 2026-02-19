# 🎮 Lunatic Red Eyes — Day 5 정리

## 오늘 완료한 작업

### ✅ 1. 무기 시스템 연동
- `WeaponController` → `WeaponInventory.currentWeapon`에서 무기 데이터 읽어오도록 변경
- `GetComponentInParent<WeaponInventory>()`로 부모-자식 계층 반영
- 무기 교체 시 `UpdateWeaponVisual()`로 스프라이트 자동 변경

### ✅ 2. 아이템 → 무기 획득
- `ItemData`에 `weaponData` 필드 추가
- `ItemPickup`에서 타입별 분기: Weapon → `AddWeapon()`, Health → 회복 (예정)

### ✅ 3. 구르기 (Dodge Roll)
- **방향 고정**: `rollDirection` 저장, 구르는 중 입력 변경 무시
- **애니메이션**: `IsRolling` Bool + Blend Tree (8방향, 19프레임 = 0.76초)
- **무적**: `isInvincible` 플래그 → `PlayerHealth.TakeDamage`에서 체크
- **불렛타임 보정 제외**: 구르기는 항상 고정 거리

### ✅ 4. 불렛타임 (Bullet Time)
- `TimeManager.cs` 싱글톤: Shift 꾹 누르면 게이지 소모하며 `Time.timeScale = 0.3`
- `Time.fixedDeltaTime` 동시 조절 → 물리 끊김 방지
- 플레이어 속도 보정: `speedMultiplier = 1 / Time.timeScale`
- 플레이어 애니메이터: `UnscaledTime` 모드

### ✅ 5. PlayerHealth + HP UI
- `PlayerHealth.cs`: maxHP, TakeDamage(), Heal(), 무적 체크
- `HPDisplay.cs`: 하트 칸 방식 UI (❤️/🖤 스프라이트, `HorizontalLayoutGroup`)

### ✅ 6. ShootingEnemy (총 쏘는 쫄몹)
- `ShootingEnemy.cs`: Enemy 상속, 플레이어 방향 발사 + 랜덤 배회
- `EnemyBullet.cs`: 플레이어 피격 시 `TakeDamage` 호출
- `rb.linearVelocity`로 이동 (벽 충돌 적용)
- 좌우 Flip으로 스프라이트 방향 전환

### ✅ 7. 충돌 시스템 정리
- 플레이어 총알: `OnCollision` → `OnTrigger`로 통일
- 태그 기반 필터링: Enemy → 데미지+삭제, Wall → 삭제, 그 외 → 무시
- Layer Collision Matrix로 적↔적총알 충돌 비활성화

---

## 현재 스크립트 구조 (18개)

```
Scripts/
├── Player/
│   ├── PlayerController.cs    ← 이동 + 구르기 + 불렛타임 보정
│   ├── PlayerHealth.cs        ← HP + 데미지 + 무적 체크 [NEW]
│   ├── WeaponController.cs    ← 조준 + 발사 (WeaponData)
│   └── WeaponInventory.cs     ← 3슬롯 + 교체 + 스프라이트 변경
├── Weapon/
│   └── WeaponData.cs          ← 무기 SO
├── Item/
│   ├── ItemData.cs            ← 아이템 SO
│   ├── ItemPickup.cs          ← 줍기 + 타입 분기
│   └── Health.cs              ← 체력 회복
├── Enemy/
│   ├── Enemy.cs               ← 베이스 클래스
│   ├── SandBag.cs             ← 테스트용
│   ├── ShootingEnemy.cs       ← 총 쏘는 쫄몹 [NEW]
│   └── EnemyBullet.cs         ← 적 총알 [NEW]
├── Room/
│   ├── RoomCotroller.cs       ← 방 전투 흐름
│   ├── BattleTrigger.cs       ← 진입 감지
│   └── RewardManager.cs       ← 보상 스폰
├── UI/
│   └── HPDisplay.cs           ← 하트 UI [NEW]
├── Camera/
│   └── CameraFollow.cs        ← 카메라
├── Bullet/
│   └── BulletController.cs    ← 플레이어 총알 (OnTrigger)
└── TimeManager.cs             ← 불렛타임 (싱글톤) [NEW]
```

---

## 내일 할 것
1. 탄약 수 UI
2. 불렛타임 게이지 UI
3. 피탄 지점 UI
4. → 치르노 보스 🧊
