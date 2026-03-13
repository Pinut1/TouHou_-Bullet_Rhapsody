# 절차적 맵 생성 시스템 구조

## 📁 파일 위치
`Assets/Scripts/MapGeneration/`

---

## 🔄 실행 흐름

```
[게임 시작 / 씬 로드]
        ↓
StageManager.Start()
        ↓
TilemapPainter.GenerateAndPaint()
        ↓
MapGenerator.Generate()  ← BSP 분할 + MST 복도 연결
        ↓
TilemapPainter → Tilemap에 Rule Tile 페인팅
        ↓
각 방에 RoomController 프리팹 배치
        ↓
[보스 클리어]
        ↓
StageManager.OnBossCleared()
        ↓
씬 재로드 → 새 맵 생성
```

---

## 📄 스크립트 설명

### `RoomNode.cs`
방 1개의 데이터를 담는 클래스 (MonoBehaviour 아님)

| 프로퍼티 | 설명 |
|---|---|
| `Bounds` | 방의 타일 좌표 + 크기 (벽 포함) `RectInt` |
| `InnerBounds` | Bounds에서 1칸 안쪽 (순수 바닥 영역) |
| `Center` | 방 중심 타일 좌표 |
| `RoomType` | Normal / Boss / Shop / Gamble / Secret / Start |
| `Neighbors` | 복도로 연결된 이웃 방 목록 |
| `OpenDoors` | 열려야 할 문 방향 (N/S/E/W) |
| `Controller` | 씬에 배치된 RoomController 참조 |

---

### `MapGenerator.cs`
BSP 알고리즘으로 방과 복도 좌표를 계산합니다. **타일만 계산하고 직접 칠하지 않습니다.**

**Inspector 주요 설정값:**

| 필드 | 기본값 | 설명 |
|---|---|---|
| `mapWidth / mapHeight` | 120 / 90 | 전체 맵 크기 (타일) |
| `roomMinWidth/MaxWidth` | 16 ~ 22 | 방 너비 범위 |
| `roomMinHeight/MaxHeight` | 12 ~ 18 | 방 높이 범위 |
| `corridorWidth` | 3 | 복도 너비 |
| `normalRoomCount` | 6 | 일반 전투방 수 |
| `shopRoomCount` | 1 | 상점방 수 |
| `gambleRoomCount` | 1 | 도박방 수 |
| `secretRoomCount` | 1 | 비밀방 수 |

**내부 알고리즘:**
1. **BSP 분할** — 맵 전체를 재귀적으로 이진 분할
2. **방 배치** — 각 분할 구역에 랜덤 크기 방 배치
3. **방 타입 배정** — 시작방(좌하단), 보스방(우상단), 나머지 타입 랜덤
4. **MST 복도 연결** — Prim's 알고리즘으로 모든 방을 최단 경로로 연결
5. **문 방향 설정** — 이웃 방 위치에 따라 N/S/E/W 방향 결정

---

### `TilemapPainter.cs`
MapGenerator 결과를 받아 실제 Tilemap에 페인팅합니다.

**Inspector 연결:**

| 필드 | 연결 대상 |
|---|---|
| `tilemap` | 숲 배경 Tilemap (단일) |
| `ruleTile` | Rule Tile 에셋 (단일) |
| `roomPrefab` | RoomController가 달린 빈 프리팹 |
| `tileSize` | `4` (64px ÷ 16PPU) |

**페인팅 방식:**
- 방 `Bounds` 전체(내부 + 테두리 1칸)를 Rule Tile로 통째로 칠함
- 복도는 복도 영역 + 1칸 패딩을 칠함
- 바닥/벽 구분은 **Rule Tile이 이웃 타일 유무로 자동 처리**
  - 사방이 꽉 찬 타일 → 바닥 스프라이트 (Collider: None)
  - 가장자리 타일 → 벽 스프라이트 (Collider: Grid)

---

### `StageManager.cs`
스테이지 흐름 총괄. Singleton.

| 메서드 | 호출 시점 |
|---|---|
| `GenerateStage()` | `Start()` — 씬 로드 시 자동 호출 |
| `OnBossCleared()` | 보스 RoomController에서 수동 호출 |
| `GetRoomByType(type)` | 특정 타입 방 찾기 (외부에서 사용) |

---

## 🔗 기존 스크립트 연동

### `RoomController.cs` 수정 사항
기존 `doors[]` 배열 → 방향별 필드로 교체

| 필드 | 설명 |
|---|---|
| `doorNorth` | 북(위) 방향 문 오브젝트 |
| `doorSouth` | 남(아래) 방향 문 오브젝트 |
| `doorEast` | 동(오른쪽) 방향 문 오브젝트 |
| `doorWest` | 서(왼쪽) 방향 문 오브젝트 |

`SetOpenDirections(List<Direction>)` — TilemapPainter가 방 생성 직후 호출, 연결된 방향의 문만 활성화

---

## 🎮 Unity 씬 셋업

```
[씬 Hierarchy]
Grid
└── Tilemap  ← Tilemap Collider 2D + Composite Collider 2D (Rigidbody2D: Static)

MapSystem (빈 오브젝트)
├── MapGenerator    ← 파라미터 설정
├── TilemapPainter  ← Inspector 연결
└── StageManager    ← TilemapPainter 연결

Room 프리팹
└── RoomController  ← doorNorth/South/East/West 연결
    └── BattleTrigger
    └── EnemySpawner
```
