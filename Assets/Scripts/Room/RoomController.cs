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
    
    private List<Enemy> enemies = new List<Enemy>();
    private List<Boss>  bosses  = new List<Boss>();  // 보스방 지원
    private bool isActive = false;
    private bool isCleared = false;

    void Start()
    {
        OpenDoors();    
    }

    void Update()
    {
        if (!isActive || isCleared) return;

        // 잡몹 + 보스 모두 처치됐는지 확인
        bool allDead = true;
        foreach (Enemy enemy in enemies)
        {
            if (enemy != null) { allDead = false; break; }
        }
        if (allDead)
        {
            foreach (Boss boss in bosses)
            {
                if (boss != null) { allDead = false; break; }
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

    /// <summary>보스가 자신의 Start()에서 이 메서드를 호출해 클리어 조건에 등록합니다.</summary>
    public void RegisterBoss(Boss boss)
    {
        if (boss != null && !bosses.Contains(boss))
            bosses.Add(boss);
        Debug.Log("[RoomController] 보스 등록: " + boss.name);
    }

    public void StartBattle()
    {
        Debug.Log("StartBattle");

        if (isCleared || isActive) return;
        
        isActive = true;

        // 잡몹 스폰
        if (enemySpawner != null)
        {
            enemies = enemySpawner.SpawnEnemies();
            Debug.Log("적 " + enemies.Count + "마리 스폰!");
        }

        // 보스 스폰 (프리팹이 연결된 경우에만)
        if (bossPrefab != null)
        {
            Vector3    spawnPos = bossSpawnPoint != null ? bossSpawnPoint.position : transform.position;
            GameObject bossObj  = Instantiate(bossPrefab, spawnPos, Quaternion.identity);

            // Boss 컴포넌트를 꺼내서 바로 등록 (Start() 보다 먼저 등록해 타이밍 문제 방지)
            Boss boss = bossObj.GetComponent<Boss>();
            if (boss != null) RegisterBoss(boss);
        }

        CloseDoors();
    }
}

