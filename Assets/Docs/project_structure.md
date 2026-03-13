# 🏗️ TouHou Bullet Rhapsody — 프로젝트 구조도

## 📂 폴더 구조 & 스크립트 목록

```
Assets/Scripts/
│
├── 📁 Interfaces/          ─── 공통 계약(인터페이스)
│   ├── IDamageable.cs           피격 가능 (Enemy, Boss, Player)
│   └── IExplodable.cs           폭발 피격 가능 (DestructibleObject)
│
├── 📁 Player/              ─── 플레이어 관련
│   ├── PlayerController.cs      이동, 구르기, 폭탄 투척
│   ├── PlayerStats.cs           HP, 아머, 피격 판정 (IDamageable)
│   ├── PlayerHitbox.cs          충돌 → PlayerStats.TakeDamage 중계
│   ├── PlayerInventory.cs       골드, 열쇠, 폭탄 보유량
│   ├── WeaponController.cs      조준, 발사, 재장전, 히트스캔
│   └── WeaponInventory.cs       무기 3슬롯 관리, 교체
│
├── 📁 Enemy/               ─── 적 (잡몹 + 보스)
│   ├── Enemy.cs                 잡몹 기본 클래스 (IDamageable)
│   ├── EnemyData.cs             잡몹 설정값 (ScriptableObject)
│   ├── EnemyBullet.cs           적 탄환 (호밍, 바운스 지원)
│   ├── TankEnemy.cs             탱크형 잡몹
│   ├── SandBag.cs               테스트용 샌드백
│   ├── Boss.cs                  보스 추상 기반 클래스
│   └── Boss_Cirno.cs            1면 보스 치르노
│
├── 📁 Bullet/              ─── 플레이어 총알
│   └── BulletController.cs      발사 후 이동, 적 피격 시 IDamageable 호출
│
├── 📁 Item/                ─── 아이템 & 폭탄
│   ├── ItemData.cs              아이템 설정값 (ScriptableObject)
│   ├── ItemPickup.cs            바닥 아이템 습득
│   └── BombProjectile.cs        폭탄 투척 + 범위 폭발
│
├── 📁 Weapon/              ─── 무기 데이터
│   └── WeaponData.cs            무기 설정값 (ScriptableObject)
│
├── 📁 Room/                ─── 방 & 전투 관리
│   ├── RoomController.cs        적 추적, 문 잠금/해제, 보스 등록
│   ├── BattleTrigger.cs         방 진입 시 전투 시작 트리거
│   ├── RewardManager.cs         클리어 보상 스폰
│   ├── DestructibleObject.cs    파괴 가능 오브젝트 (IExplodable)
│   └── LootTableData.cs        드롭 테이블 (ScriptableObject)
│
├── 📁 Stage/               ─── 스테이지 & 스폰
│   ├── StageData.cs             스테이지 설정 (ScriptableObject)
│   └── EnemySpawner.cs          적 생성기
│
├── 📁 Manager/             ─── 중앙 관리자
│   ├── GameDirector.cs          컷씬 연출 (스펠카드, 입력 차단)
│   └── GameManager.cs           게임 전체 상태 관리
│
├── 📁 Audio/               ─── 오디오
│   └── BossBGMController.cs     보스 BGM 재생/페이드아웃
│
├── 📁 Camera/              ─── 카메라
│   └── CameraFollow.cs          플레이어 추적 카메라
│
├── 📁 UI/                  ─── UI 스크립트
│   ├── HPDisplay.cs             체력/아머 동적 하트 UI
│   ├── AmmoDisplay.cs           탄약 표시
│   ├── ReloadUI.cs              재장전 게이지
│   ├── WeaponSlotUI.cs          무기 슬롯 3칸
│   ├── InventoryUI.cs           골드/열쇠/폭탄 표시
│   ├── BulletTimeGauge.cs       불렛타임 게이지
│   ├── DamageVignette.cs        피격 시 화면 빨갛게
│   ├── GameOverUI.cs            게임오버 화면
│   └── SpellCardDisplay.cs      스펠카드 선언 연출 UI
│
└── TimeManager.cs           ─── 불렛타임 (Time.timeScale 제어)
```

---

## 🔗 클래스 관계도

```mermaid
classDiagram
    direction TB

    class IDamageable {
        <<interface>>
        +TakeDamage(int damage)
    }
    class IExplodable {
        <<interface>>
        +OnExplosionHit(int explDamage)
    }

    class Enemy {
        +EnemyData data
        +TakeDamage()
        +Die()
    }
    class Boss {
        <<abstract>>
        +InitBoss()
        +BossLoop()*
        +CheckPhase()*
        +FireBullet()
    }
    class Boss_Cirno {
        +Pattern1_IcicleFall()
        +Pattern1_FreezeBolt()
        +Pattern1_FreezeBurst()
        +Phase2_FreezeNova()
        +Phase2_BounceLaser()
    }
    class PlayerStats {
        +currentHP
        +currentArmor
        +TakeDamage()
    }
    class DestructibleObject {
        +OnExplosionHit()
    }

    IDamageable <|.. Enemy
    IDamageable <|.. Boss
    IDamageable <|.. PlayerStats
    IExplodable <|.. DestructibleObject
    Enemy <|-- TankEnemy
    Boss <|-- Boss_Cirno

    Boss_Cirno --> GameDirector : 스펠카드 연출 위임
    Boss_Cirno --> RoomController : 보스 등록
    BulletController --> IDamageable : TakeDamage 호출
    BombProjectile --> IDamageable : 범위 데미지
    BombProjectile --> IExplodable : 폭발 피격
    EnemyBullet --> PlayerStats : 충돌 시 데미지
    GameDirector --> SpellCardDisplay : UI 제어
    GameDirector --> PlayerController : 입력 차단
    GameDirector --> WeaponController : 입력 차단
    RoomController --> EnemySpawner : 적 생성 요청
    RoomController --> RewardManager : 클리어 보상
```

---

## 🔄 게임 흐름 (데이터 플로우)

```mermaid
flowchart LR
    A["🎮 플레이어 입력"] --> B["PlayerController\n이동/구르기"]
    A --> C["WeaponController\n사격/재장전"]
    C --> D["BulletController\n탄환 생성"]
    D --> E{"IDamageable\n충돌 감지"}
    E -->|적| F["Enemy.TakeDamage"]
    E -->|보스| G["Boss.TakeDamage"]
    G --> H["CheckPhase\n페이즈 전환 체크"]
    H -->|HP 40% 이하| I["GameDirector\n스펠카드 연출"]
    I --> J["SpellCardDisplay\nUI 팝업"]
    G -->|HP 0| K["Die → RoomController\n문 열림 + 보상"]
    F -->|HP 0| K
```
