# 🗺️ MapGeneration Flowchart & Sequence

이 문서는 `MapGeneration` 파이프라인이 어떻게 동작하는지 설명하는 시각적 머메이드(Mermaid) 다이어그램입니다.

## 1. 맵 생성 파이프라인 (Flowchart)

```mermaid
graph TD
    %% 노드 스타일 정의
    classDef manager fill:#f9f,stroke:#333,stroke-width:2px;
    classDef generator fill:#bbf,stroke:#333,stroke-width:2px;
    classDef painter fill:#bfb,stroke:#333,stroke-width:2px;
    classDef init fill:#fbf,stroke:#333,stroke-width:2px;
    
    A[StageManager.GenerateStage]:::manager --> B[MapGenerator.Generate]:::generator
    
    subgraph MapGenerator [MapGenerator: 맵 구조 수학적 연산]
        B --> B1[BSP 분할로 맵 공간 구획]
        B1 --> B2[각 구역 내부에 사각형 방 Bounds 생성]
        B2 --> B3[프림 알고리즘 MST 기반 방 연결]
        B3 --> B4[연결 정보를 바탕으로 통로 Corridor 좌표 생성]
        B4 --> B5[보스방, 상점방 등 RoomType 결정 및 Door 방향 세팅]
    end
    
    B5 --> C[TilemapPainter.GenerateAndPaint]:::painter
    
    subgraph TilemapPainter [TilemapPainter: 렌더링 및 뼈대 조립]
        C --> C1[기존 타일 Clear]
        C1 --> C2[방 Bounds 및 Corridor 위치에 Rule Tile 칠하기]
        C2 --> C3[각 방에 빈 게임오브젝트 생성]
        C3 --> C4[해당 공간에 맞는 BoxCollider2D 크기 계산 후 부착]
        C4 --> C5[BattleTrigger 및 RoomController 컴포넌트 부착]
    end
    
    C5 --> D[RoomInitializer.Initialize]:::init
    
    subgraph RoomInitializer [RoomInitializer: 게임 데이터 및 엔티티 세팅]
        D --> D1[전투방일 경우 EnemySpawner 추가]
        D1 --> D2[방 InnerBounds 안쪽으로 랜덤 스폰 좌표 8개 계산]
        D2 --> D3[전투방에 해당하는 LootTableData 연결 RoomData 세팅]
        D3 --> D4[열린 공간 OpenDoors 위치에 DoorPrefab 스폰]
        D4 --> D5[생성된 문 인스턴스들을 RoomController에 AddDoor 등록]
    end
    
    D5 --> E{TilemapPainter: Collider 업데이트}:::painter
    E -->|완료| F[StageManager.SpawnPlayerAtStartRoom]:::manager
```

---

## 2. 런타임 전투 라이프사이클 (State Sequence)

방 하나에 들어갔을 때 어떤 순서로 동작하는지 보여주는 흐름도입니다.

```mermaid
sequenceDiagram
    actor Player as 플레이어
    participant BT as BattleTrigger
    participant RC as RoomController
    participant DC as DoorController
    participant ES as EnemySpawner
    participant RM as RewardManager

    Player->>BT: 방에 진입 (OnTriggerEnter2D)
    BT->>RC: StartBattle() 호출
    
    activate RC
    RC->>DC: 모든 문 닫기 (CloseDoors)
    RC->>ES: 적 생성 (SpawnEnemies)
    ES-->>RC: 생성한 적 목록 반환 (trackedEnemies 담기)
    
    loop 매 프레임
        RC->>RC: 적 생존 여부 확인
    end
    
    Player->>ES: 모든 적 처치 (IsDead = true)
    
    RC->>RC: EndBattle() 호출
    RC->>DC: 모든 문 열기 (OpenDoors)
    RC->>RM: SpawnRewards() 요쳥
    RM-->>Player: 아이템 획득 기회 제공
    deactivate RC
```
