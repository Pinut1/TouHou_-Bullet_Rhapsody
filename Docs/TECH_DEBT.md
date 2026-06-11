# 기술 부채 레지스터 — TouhouBullet Rhapsody

> 작성: 2026-06-10 (Opus 설계 세션) / 1인 개발
> **전략 판단**: 보스 5종(메이링·파츄리·사쿠야·레밀리아·플랑드르·유카리)을 더 쌓기 전에
> 지금이 기술 부채를 정리할 타이밍. 콘텐츠 양치기보다 구조 정리가 선행되어야
> 이후 제작 속도와 버그율이 잡힘.
>
> **작업 방식**: 이 문서가 설계의 단일 출처(single source of truth).
> 실제 구현은 Sonnet/Fable 등 저비용 모델로 "이 문서대로 받아쓰기" 진행 가능.
> 설계(비싼 부분)와 구현(싼 부분)을 분리해 비용 최소화.

## 우선순위

| 순위 | 항목 | 성격 | 위험/비용 |
|---|---|---|---|
| 1 | 보스 시스템 v2 (프리미티브 + 라이프사이클 일원화) | 제작속도 + 버그계열 제거 | 저위험, 즉시 회수 |
| 2 | 아이템/modifier 시스템 | "진짜 로그라이크인가" 코어 루프 | 신규 설계, 본질적 |
| 3 | 세이브/진행 시스템 추상화 | 스팀(클라우드·도전과제) 대비 | 마이그레이션 부채 |
| 4 | 결합도 (싱글턴 + Find 남발) | 씬 구조 변경 내성 | 낮음, 1·2 하며 자연 감소 |

---

## 1. 보스 시스템 v2 — 프리미티브 + 라이프사이클 일원화

### 증상
- 보스 파일 비대화: Rumia 17KB → Daiyousei 26KB → **Cirno 34KB**. 남은 보스는 더 복잡.
- 패턴 중복 3겹:
  - (a) 스펠카드끼리 거의 복붙 — `Boss_Cirno.cs:289-317`(SC0 freeze/converge) ≒ `:363-390`(SC1)
  - (b) 일반 패턴 복붙 — `:550-589`(IcicleStrike) ≒ `:494-533`(IcicleRainStrike), 차이는 읽는 필드뿐
  - (c) 추적 이중화 — `Boss._activeBullets` vs `Boss_Cirno.spawnedObjects`(`:158,753-754`), 수동 Track 누락 시 누수
- 조율 버그 계열: 탄막 2번 발사 / 등장 2번 / 무한 루프. 근본 원인 = **6개 코루틴이 ~5개 bool
  플래그를 공유하며 눈치로 조율**, `TakeDamage`→`BreakSpellCard`가 비동기로 끼어들어 플래그 desync.

### 설계 (3층 구조)
```
Layer 3 · 개별 보스   → 패턴 코루틴 + 스펠카드 "선언"만
Layer 2 · Boss(base)  → 라이프사이클/상태머신 단독 소유, 페이즈 전환 = 결정론적 코루틴 취소
Layer 1 · Danmaku     → Gun(발사 geometry) + BulletGroup(추적·조작 핸들)
```

**Layer 1 — Danmaku API (geometry 한 번만 작성·검증)**
```
gun.Ring(count, speed, layers=1, angleOffset=0, pierce=false) → BulletGroup
gun.Fan(centerAngle, count, spreadDeg, speed)                → BulletGroup
gun.Aimed(count=1, spreadDeg=0, speed)                        → BulletGroup  // player 자동 조준
gun.GroundStrike(pos, warnTime, fallSpeed, scale, puddleDur)             // 경고→낙하→웅덩이 1호출

BulletGroup:  .Stop()  .Converge(point, speed)  .Clear()
  // ★ base 단일 추적셋에 자동 등록 — 수동 Track 불필요
```
→ `BulletGroup`이 중복(a) 제거, `GroundStrike`가 중복(b) 제거.

**Layer 2 — base 소유권 표**

| base가 소유 (자식 손 못 댐) | 자식이 제공 |
|---|---|
| 페이즈 상태머신 Entrance→Normal→Spell→Die | 노멀 패턴 코루틴 목록 |
| 현재 실행 패턴 핸들 + 취소 | 스펠카드 코루틴 + HP |
| 등장 연출 (구조적 1회) | 페이즈 격파 훅 (선택) |
| 탄·오브젝트 단일 추적·정리 | HandleMovement |
| TakeDamage→스펠전환 결정론적 처리 | — |

**버그 계열 구조적 소멸**
- 탄막 2번 → 스펠 전환 시 base가 현재 패턴 핸들 즉시 취소 → 겹칠 코드가 안 돎
- 등장 2번 → 등장은 라이프사이클 단일 스텝(루프 밖) → 1회 고정
- 무한 루프 → `isExecutingPattern` 플래그 자체 제거, base가 핸들로 완료 직접 인지

**구현 주의점**: Unity는 바깥 코루틴 정지해도 `yield return StartCoroutine(inner)`의 안쪽은
안 죽음. base는 패턴을 `RunManaged()` 헬퍼로 돌려 하위 코루틴까지 핸들 등록해야 취소가 완전함.

### 기대 효과
Cirno 34KB → 10KB대. 패턴 작성 시 "밑단(plumbing) 재검증" 소멸, "느낌(타이밍·밀도)" 검증만 남음.

---

## 2. 아이템/Modifier 시스템 — 현재 "시스템이 없음"에 가까움 ⚠️

### 증상 (선언의 절반이 미작동)
- `ItemData.cs:27-43` enum엔 Speed/Attack/Defense/Critical/Luck/Exp/Stamina 선언.
  근데 `ItemApplier.cs:26-57`은 Health/Armor/Bomb/Key/Gold/Weapon **6개만** 처리,
  나머지는 `default`로 빠져 **그냥 프리팹을 바닥에 떨굼** → 공격력·이속·치명타·운 아이템은 무효과.
- `PlayerStats.cs:18-19`의 `moveSpeedMultiplier`, `luck`은 **아무도 안 건드리는 죽은 필드**.
- 아이템 효과 전부 즉발(`Heal`/`AddArmor`)뿐. 지속 modifier·스택·on-hit/on-kill 트리거·시너지 = 0.
- → 로그라이크의 코어 루프(빌드 구성)가 사실상 미구현. 스팀 리플레이성의 핵심 결손.

### 설계 (4층 구조)
```
Layer 4 · 아이템 데이터  ItemData → ItemEffect[] (합성, itemType enum switch 폐기)
Layer 3 · 효과          ItemEffect: StatEffect / TriggerEffect / InstantEffect
Layer 2 · 트리거 표면    RunEvents (OnKill/OnHit/OnRoomClear/OnDodge…) ← 시너지의 원천
Layer 1 · 스탯          StatSheet (base + modifier 합성 계산)
```

**Layer 1 — StatSheet (플레이어 1개)**
```
enum StatType { MaxHP, MoveSpeed, Damage, FireRate, CritChance, CritMult, Luck, Armor, … }
enum ModType  { Flat, PercentAdd, PercentMult }
struct StatModifier { StatType stat; float value; ModType type; object source; }

StatSheet:
  float Get(StatType)          // (base + ΣFlat) × (1 + ΣPercentAdd) × ΠPercentMult
  Add(StatModifier) / RemoveBySource(src)   // 변경 시 dirty→재계산
  event OnChanged              // HUD 갱신
```

**Layer 2 — RunEvents (트리거 표면, 4번 이벤트버스와 공유)**
```
OnEnemyKilled(Enemy) · OnPlayerHit · OnRoomCleared · OnDodge · OnShoot
```

**Layer 3 — ItemEffect 계층 (ScriptableObject)**
```
abstract ItemEffect:  OnAcquire(ctx)  /  OnRemove(ctx)
  ├ StatEffect    → 획득 시 StatModifier 등록 (Speed/Attack/Crit/Luck = 데이터로 해결, 코드 0)
  ├ TriggerEffect → RunEvents 구독 (예: OnEnemyKilled 5% 폭탄) — 시너지 발생원
  └ InstantEffect → 즉발·비보유 (Heal/Bomb/Key/Gold = 기존 소비형)
```

**Layer 4 — ItemData 변화**
```
ItemData { name, icon, desc, rarity, ItemEffect[] effects }   // itemType enum + switch 폐기
획득 = foreach effect: effect.OnAcquire(ctx)                   // ItemApplier switch 제거
```

**소비자 (StatSheet를 읽도록 전환)**
| 현재 | v2 |
|---|---|
| WeaponController가 `WeaponData.weaponDamage`(flat SO) 직접 | `stats.Get(Damage)`·`Get(CritChance)`·`Get(FireRate)` |
| PlayerController 이속 하드코딩 | `stats.Get(MoveSpeed)` — 죽은 `moveSpeedMultiplier` 부활 |
| `PlayerStats.maxHP += Permanent보너스` | `base + stats.Get(MaxHP)` (영구 업글과 통합) |

→ WeaponData는 불변 base로 유지, 런타임 강화는 StatSheet에 → 공유 SO 변조 함정 해소.

**마이그레이션 (점진·저위험, 4단계)**
1. StatSheet + StatType 추가, 소비자들이 여기서 읽게 배선 (base=현재값 → 동작 변화 0)
2. 작동하던 6타입을 InstantEffect로 이전, `ItemApplier` switch 삭제
3. 죽은 enum(Speed/Attack/Crit/Luck)을 StatEffect 에셋으로 저작 → 즉시 작동
4. RunEvents + TriggerEffect 추가 → 첫 시너지 아이템

### 비고
이게 "상점이 있다"와 "로그라이크다"를 가르는 지점. 위 4단계는 1단계만 해도 동작 변화 없이
배선이 끝나고, 3단계에서 죽은 enum 절반이 즉시 살아남. 스팀 출시 전 마일스톤급이지만
점진 적용이라 한 번에 안 해도 됨.

---

## 3. 세이브/진행 시스템 — PlayerPrefs + MD5

### 증상
- `PermanentData.cs` 전반: PlayerPrefs 키별 저장 + MD5 무결성. `SECRET`(`:19`)은 평문 상수.
- 스팀 클라우드 세이브·도전과제를 붙이려면 PlayerPrefs(레지스트리) 기반은 확장이 깨지기 쉬움
  (단일 세이브 파일 동기화·도전과제 훅 부재).
- 싱글 게임이라 변조 위험 자체는 낮으나(본인 손해), 구조적 확장성이 문제.

### 방향
- 저장을 `ISaveBackend` 인터페이스 뒤로 추상화 (지금 PlayerPrefs, 나중 Steam Cloud/파일).
- 키별 MD5 → 직렬화 세이브 모델(JSON 등) 1파일로 전환 → 클라우드 동기화·도전과제 연동 용이.
- 무결성이 진짜 필요해지는 시점(리더보드 등)에만 HMAC-SHA256 검토. 지금은 과투자 금지.

### 우선순위
당장 아님. 스팀 SDK 붙이기 직전 단계에서 착수. 지금은 "부채 등록"만.

---

## 4. 결합도 — 싱글턴 + FindObjectByType 남발

### 증상
- `Find*` 계열 **32회 / 18파일**. 보스마다 `FindFirstObjectByType<RoomController>`,
  `<BossBGMController>`를 Start에서 직접 캠(`Boss_Cirno.cs:175,179`). UI도 플레이어를 Find로 탐색.
- 씬 구조·오브젝트 이름 바뀔 때마다 깨질 지점.

### 방향
- 횡단 관심사(플레이어 사망·방 클리어·재화 변동)에 경량 이벤트 버스 or 서비스 로케이터.
- 참조 방향 역전: 보스가 RoomController를 찾는 대신, 스폰 측이 보스에 주입/등록.
- 2번 트리거 시스템과 같은 이벤트 표면을 공유하면 일석이조.

### 우선순위
낮음. 1·2번 리팩토링하며 자연 감소분으로 흡수하고, 남는 것만 별도 정리.

---

## 관련 문서
- `Docs/HANDOFF_2026-06-10_boss-bugfix.md` — Fable 세션의 보스 버그 4건 수정(미테스트). v2 착수 전 테스트·커밋 선행.
