# 개발 일지 (Dev Journal) - 루나틱 레드 아이즈

## 📅 Day 1: 프로젝트 설정 및 플레이어 이동
### 🎯 목표
- 8방향 이동 + Blend Tree 애니메이션

### 💡 핵심 학습
- `Input.GetAxisRaw` + `normalized`로 대각선 속도 보정
- Blend Tree로 8방향 스프라이트 자동 전환

---

## 📅 Day 2: 무기 시스템과 수학적 회전
### 🎯 목표
- 마우스 따라 회전하는 무기 + Sorting Order 동적 처리

### 💡 핵심 학습
- `Camera.ScreenToWorldPoint` + `Mathf.Atan2`로 마우스 각도 계산
- Scale Y 반전으로 좌우 스프라이트 처리

---

## 📅 Day 3: 발사 시스템 및 방(Room) 구조
### 🎯 목표
- 총알 발사 + 적 피격 + 방 시스템 기초

### 💡 핵심 학습
- `virtual`/`override`로 Enemy 상속 구조 설계
- `RoomCotroller`로 입장→전투→클리어 사이클 완성

---

## 📅 Day 4: 아이템 & 무기 인벤토리 대공사
### 🎯 목표
- 문 시스템, 아이템 드롭, 무기 인벤토리 구축

### 💡 해결 과정 (Problem & Solution)

1. **문(Door) 시스템**:
   - `SetActive`로 껐다 켜면 문이 보이지 않아 UX가 나쁨
   - **해결**: `Collider2D.enabled`로 물리만 제어 + 색상(빨강/초록)으로 시각 피드백
   - **학습**: 유저 입장에서 "상태가 보이는" 디자인이 중요

2. **BattleTrigger 분리 (SRP)**:
   - 플레이어가 문에 닿자마자 전투가 시작되는 버그 발생
   - **해결**: Room 전체 트리거 대신, 방 중앙에 별도의 `BattleTrigger` 오브젝트 배치
   - **학습**: SRP - 감지(BattleTrigger)와 관리(RoomCotroller)를 분리

3. **ScriptableObject 아이템 시스템**:
   - 50개 이상의 아이템을 코드 없이 관리하기 위해 `ItemData` SO 도입
   - `RewardManager`를 `RoomCotroller`에서 분리하여 보상 로직 독립
   - **학습**: 데이터와 로직의 분리, 확장성 있는 설계

4. **무기 인벤토리 시스템**:
   - 3슬롯 고정, 1번 권총 보호, 가득 차면 교체+드롭
   - `WeaponData` SO로 무기별 데이터 관리 (총알, 연사, 데미지)
   - **학습**: 배열 인덱스(0-based), 방어적 프로그래밍(null 체크)

### 📁 오늘 생성한 스크립트
| 스크립트 | 역할 | 패턴 |
|----------|------|------|
| `BattleTrigger.cs` | 전투 영역 감지 | SRP |
| `CameraFollow.cs` | 카메라 플레이어 추적 | LateUpdate |
| `ItemData.cs` | 아이템 설계도 | ScriptableObject |
| `ItemPickup.cs` | 아이템 습득 | Trigger |
| `RewardManager.cs` | 보상 드롭 관리 | SRP |
| `WeaponData.cs` | 무기 설계도 | ScriptableObject |
| `WeaponInventory.cs` | 무기 슬롯 관리 | Array + Index |

---

## 📅 Day 5: 전투 시스템 완성의 날
### 🎯 목표
- 무기 연동, 구르기, 불렛타임, HP 시스템, 쫄몹 전투까지 모두 완성

### 💡 해결 과정 (Problem & Solution)

1. **WeaponController ↔ WeaponInventory 연동**:
   - 부모-자식 계층(Player → WeaponHolder)에서 `GetComponent` 실패
   - **해결**: `GetComponentInParent<WeaponInventory>()`
   - **학습**: 계층 구조에 따라 Get 방식을 선택해야 함

2. **구르기 방향 고정**:
   - 구르는 중에 방향키 바꾸면 방향이 바뀌는 문제
   - **해결**: `rollDirection` 변수에 시작 시 방향 저장
   - **학습**: 스킬 시전 중 입력 Lock의 중요성

3. **불렛타임 물리 끊김**:
   - `Time.timeScale`만 바꾸면 FixedUpdate 호출 빈도 감소 → 끊김
   - **해결**: `Time.fixedDeltaTime = 0.02f * timeScale` 동시 조절
   - **학습**: timeScale과 fixedDeltaTime은 항상 같이 움직여야 함

4. **불렛타임 중 구르기 날아감**:
   - `speedMultiplier = 1/0.3 = 3.33배`가 구르기에도 적용
   - **해결**: 구르기는 보정 제외, 일반 이동만 보정
   - **학습**: 속도 보정의 범위를 명확히 제한해야

5. **적 총알 자기 자신 맞음**:
   - **해결**: Layer Collision Matrix에서 Enemy ↔ EnemyBullet 비활성화
   - **학습**: 코드 대신 물리 엔진 레벨에서 충돌 제어

6. **적 벽 뚫기**:
   - `transform.Translate`는 물리 무시 → Collider 관통
   - **해결**: `rb.linearVelocity`로 변경
   - **학습**: 물리 충돌이 필요하면 반드시 Rigidbody 이동 사용

7. **총알 OnCollision → OnTrigger 통일**:
   - OnCollision은 물리 밀어냄 발생 → 부자연스러움
   - **해결**: OnTrigger + 태그 필터링 (Enemy/Wall만 반응)
   - **학습**: 총알류는 OnTrigger + 태그 검사가 표준

### 📁 오늘 생성한 스크립트
| 스크립트 | 역할 | 패턴 |
|----------|------|------|
| `PlayerHealth.cs` | HP + 데미지 + 무적 | TakeDamage/Heal |
| `ShootingEnemy.cs` | 총 쏘는 쫄몹 | Enemy 상속 |
| `EnemyBullet.cs` | 적 총알 | OnTrigger |
| `HPDisplay.cs` | 하트 칸 UI | UI Image + List |
| `TimeManager.cs` | 불렛타임 | Singleton + timeScale |
