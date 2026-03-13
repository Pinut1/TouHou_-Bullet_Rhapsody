# 🧠 핵심 로직 가이드 (Must-Know)

이 문서는 시스템의 원활한 유지보수 및 확장을 위해 **개발자가 반드시 완벽하게 이해하고 있어야 하는** 메인 파이프라인 흐름을 설명합니다.

---

## 🏗️ 1. 방 전체 생성 파이프라인 (Life Cycle)

게임 시작(또는 스테이지 로드) 지점부터 방이 동작하기까지의 흐름입니다. 이 흐름의 **순서**를 아는 것이 제일 중요합니다.

1. **`StageManager.GenerateStage()` 호출**
   - 게임이 시작되거나 스테이지가 전환될 때 최초 호출됩니다.
2. **`MapGenerator.Generate()` 실행 (데이터 생성)**
   - Tile이나 GameObject는 **아무것도 없는 상상 속의 수학 좌표 공간**에서 방 사각형(RectInt)과 복도를 만듭니다. 결과물은 `List<RoomNode>` 좌표 데이터뿐입니다.
3. **`TilemapPainter.PaintAll()` (지형 그리기)**
   - `RoomNode` 좌표들을 순회하며 `Tilemap`에 `Rule Tile`을 직사각형으로 칠합니다.
4. **`TilemapPainter.SpawnRoomControllers()` (빈 방 뼈대 만들기)**
   - 방 중앙에 빈 GameObject를 생성.
   - 방 바닥 크기에 딱 맞는 `BoxCollider2D`를 계산(`CellToWorld` 사용)해서 붙이고, `BattleTrigger`와 `RoomController`를 AddComponent 합니다.
5. **`RoomInitializer.Initialize()` (가구 들이고 세팅하기) [핵심]**
   - 방금 만든 뼈대에 생명을 넣습니다.
   - 적을 조종할 `EnemySpawner` 추가 및 타일 영역 안쪽에 스폰 가능 좌표들 자동 생성해 연결.
   - 보상 테이블 `RoomData` 생성 및 연결.
   - 뚫려있는 방향(OpenDoors)에 문(`DoorPrefab`) 생성 후 `RoomController`에 등록.
6. **`StageManager.SpawnPlayerAtStartRoom()` (마무리)**
   - 모든 세팅이 끝난 맵에서 1번 방(Start Room)을 찾아 플레이어를 떨어뜨립니다.

---

## 🎯 2. 동적 컴포넌트 주입의 이해 (Why AddComponent?)

가장 생소할 수 있는 부분입니다. 우리는 왜 에디터에서 `Room` 프리팹을 만들어서 `Instantiate` 하지 않고, 구태여 빈 게임오브젝트를 코드로 만들어서 컴포넌트를 붙여(`AddComponent`) 넣을까요?

**이유: 방의 크기와 모양이 '런타임'에 절차적으로 정해지기 때문입니다.**

- **콜라이더 크기:** 방마다 크기가 다르기 때문에 미리 그려둔 BoxCollider를 쓸 수 없습니다. 코드에서 타일맵의 가로세로 폭을 측정한 뒤 그에 맞는 코딩된 BoxCollider를 생성해야 완벽하게 들어맞습니다.
- **적 스폰 포인트:** 방 크기가 다르니 몬스터가 등장할 좌표(스폰 포인트) 배치도 유동적이어야 합니다. 프리팹으로 구워져 있다면 적이 벽 바깥에서 태어날 수 있습니다. 코드는 현재 생성된 방의 바닥(InnerBounds) 안쪽에 랜덤으로 스폰 지점들을 찍어줍니다.

**👉 반드시 기억할 점:**
방과 관련된 컴포넌트(Ex. `BattleTrigger`)를 수정할 때, **Inspector에서 미리 값을 드래그해서 넣는 방식은 작동하지 않을 확률이 큽니다.** `RoomInitializer` 단계에서 코드로 주입되는 로직과 부딪히지 않는지 항상 고려해야 합니다.

---

## 🚪 3. RoomController 전투 연동 이벤트 루프

방 안에 들어간 후의 사이클입니다. `RoomController` 코드 내에 집중된 핵심 전투 사이클입니다.

1. **진입 (`BattleTrigger.OnTriggerEnter2D`)** -> `roomController.StartBattle()` 호출
2. **개시 (`StartBattle()`)**
   - 몬스터 생성 (`EnemySpawner`)
   - 방에 달린 모든 문 상태 변경 -> **`CloseDoors()`** (`Collider` 켜져서 나갈 수 없음)
   - 생성된 몬스터 리스트 등록 (`trackedEnemies`)
3. **교전 중 추적 (`Update()`)**
   - 등록된 적들이 모두 `IsDead` 인지 매 프레임 검사.
4. **전투 종료 (`EndBattle()`)**
   - 모든 문 락다운 해제 -> **`OpenDoors()`**
   - `SpawnRewards()` 호출 -> 여기서 `RewardManager` 가 `LootTable` 값을 받아와 드랍.
   - 만약 방이 `Boss` 룸이었다면? -> `StageManager.OnBossCleared()` 호출하여 다음 스테이지 진입 프로세스 발동.
