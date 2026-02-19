# 1주일 개발 계획 (루나틱 레드 아이즈)

## ✅ 완료 (Day 1-2)

- [x] 플레이어 이동 & 애니메이션
- [x] 무기 회전 & 소팅 시스템
- [x] 발사 & 적(Enemy) 시스템
- [x] 방(Room) 기초 (입장 감지, 클리어 판정)

## ✅ 완료 (Day 3) 

- [x] 문(Door) 시스템 (Collider + 색상으로 Open/Close)
- [x] BattleTrigger 분리 (SRP 적용)
- [x] 카메라 추적 (CameraFollow)
- [x] ItemData (ScriptableObject) 아이템 데이터 시스템
- [x] ItemPickup - 아이템 습득 스크립트
- [x] RewardManager - 방 클리어 시 보상 드롭 (SRP 분리)
- [x] WeaponData (ScriptableObject) 무기 데이터 시스템
- [x] WeaponInventory - 3슬롯 무기 관리 (추가/교체/드롭)

## ✅ 완료 (Day 5)

### 무기 연동
- [x] WeaponController → WeaponInventory.currentWeapon 참조
- [x] GetComponentInParent로 부모-자식 계층 반영
- [x] 무기 교체 시 스프라이트 자동 변경 (UpdateWeaponVisual)
- [x] ItemPickup ↔ WeaponInventory 연결 (AddWeapon)

### 구르기 (Dodge Roll)
- [x] 8방향 구르기 + 방향 고정 (rollDirection)
- [x] 무적 처리 (isInvincible)
- [x] Blend Tree 연동 (IsRolling Bool, 19프레임 = 0.76초)
- [x] 불렛타임 보정 제외

### 불렛타임 (Bullet Time)
- [x] TimeManager 싱글톤 (Time.timeScale 조절)
- [x] 게이지 소모 방식 (Shift 꾹)
- [x] fixedDeltaTime 동시 조절 (물리 끊김 방지)
- [x] 플레이어 속도 보정 (speedMultiplier)
- [x] Animator UnscaledTime 모드

### HP & 전투 시스템
- [x] PlayerHealth (TakeDamage, Heal, 무적 체크)
- [x] HPDisplay - 하트 칸 UI (❤️/🖤)
- [x] ShootingEnemy - 총 쏘는 쫄몹 (Enemy 상속)
- [x] EnemyBullet - 적 총알 + 데미지 연동
- [x] 총알 OnTrigger 통일 + 태그 필터링
- [x] Layer Collision Matrix 설정

---

## 🏃 다음 작업 (Day 6)

### 1. 남은 UI
- [ ] 탄약 수 UI
- [ ] 불렛타임 게이지 UI
- [ ] 피탄 지점 UI

### 2. 치르노 보스
- [ ] 보스 기본 구조 (체력바, 페이즈 전환)
- [ ] 탄막 패턴 (5-Way, 원형)
- [ ] 보스 AI + 클리어 연출
