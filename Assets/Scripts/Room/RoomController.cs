using UnityEngine;
using System.Collections.Generic;

public class RoomController : MonoBehaviour
{   
    public GameObject[] doors;           // 문 (닫을 것들)
    public EnemySpawner enemySpawner;    // 잡몹 스폰 매니저 (없으면 생략)

    [Header("Boss Settings")]
    public GameObject   bossPrefab;      // 보스 프리팹 (없으면 보스 없는 방)
    public Transform    bossSpawnPoint;  // 보스 스폰 위치 (null이면 방 중앙)

    [Header("Reward Settings")]
    public LootTableData roomLootTable;
    public int rewardCount = 1;
    
    // 잡몹 + 보스 + 미니보스 모두 하나의 리스트로 관리
    private List<ITrackableEnemy> trackedEnemies = new List<ITrackableEnemy>();
    private bool isActive = false;
    private bool isCleared = false;

    void Start()
    {
        OpenDoors();    
    }

    void Update()
    {
        if (!isActive || isCleared) return;

        // 모든 추적 대상이 죽었는지 한 번에 확인
        bool allDead = true;
        foreach (var enemy in trackedEnemies)
        {
            // Destroy된 MonoBehaviour는 == null로 비교 가능
            MonoBehaviour mb = enemy as MonoBehaviour;
            if (mb != null && !enemy.IsDead)
            {
                allDead = false;
                break;
            }
        }

        if (allDead)
        {
            EndBattle();
        }
    }
    
    void EndBattle()
    {
        isActive = false;
        isCleared = true;

        Debug.Log("방 클리어! 문이 열립니다.");
        OpenDoors();
        
        Vector3 basePos = transform.position;
        for (int i = 0; i < rewardCount; i++)
        {
            Vector3 spawnPos = basePos + new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f);
            if(RewardManager.Instance != null && roomLootTable != null)
            {
                RewardManager.Instance.SpawnReward(roomLootTable, spawnPos);
            }
        }     
    }

    void OpenDoors()
    {   
        foreach (GameObject door in doors)
        {   
            door.GetComponent<Collider2D>().enabled = false; 
            door.GetComponent<SpriteRenderer>().color = Color.green;
        }
    }   

    void CloseDoors()
    {
        foreach (GameObject door in doors)
        {
            door.GetComponent<Collider2D>().enabled = true; 
            door.GetComponent<SpriteRenderer>().color = Color.red;
        }
    }   

    /// <summary>
    /// 잡몹, 보스, 미니보스 등 ITrackableEnemy를 구현한 모든 적을 등록합니다.
    /// </summary>
    public void RegisterEnemy(ITrackableEnemy enemy)
    {
        if (enemy != null && !trackedEnemies.Contains(enemy))
            trackedEnemies.Add(enemy);
    }

    public void StartBattle()
    {
        Debug.Log("StartBattle");

        if (isCleared || isActive) return;
        
        isActive = true;

        // 잡몹 스폰 → 리스트에 등록
        if (enemySpawner != null)
        {
            List<Enemy> spawned = enemySpawner.SpawnEnemies();
            foreach (var enemy in spawned)
                RegisterEnemy(enemy);
            Debug.Log("적 " + spawned.Count + "마리 스폰!");
        }

        // 보스 스폰 → 리스트에 등록
        if (bossPrefab != null)
        {
            Vector3    spawnPos = bossSpawnPoint != null ? bossSpawnPoint.position : transform.position;
            GameObject bossObj  = Instantiate(bossPrefab, spawnPos, Quaternion.identity);

            // ITrackableEnemy를 구현한 컴포넌트를 자동으로 찾아서 등록
            ITrackableEnemy trackable = bossObj.GetComponent<ITrackableEnemy>();
            if (trackable != null) RegisterEnemy(trackable);
        }

        CloseDoors();
    }
}
