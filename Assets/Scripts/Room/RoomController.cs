using UnityEngine;
using System.Collections.Generic;

public class RoomController : MonoBehaviour
{   
    public GameObject[] doors;           // 문 (닫을 것들)
    public EnemySpawner enemySpawner;    // 적 스폰 매니저
    
    [Header("Reward Settings")]
    public LootTableData roomLootTable;
    public int rewardCount = 1;
    
    private List<Enemy> enemies = new List<Enemy>();
    private bool isActive = false;
    private bool isCleared = false;

    void Start()
    {
        OpenDoors();    
    }

    void Update()
    {
        if (!isActive || isCleared) return;

        // 적이 다 죽었는지 확인
        bool allDead = true;
        foreach (Enemy enemy in enemies)
        {
            if (enemy != null)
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

    public void StartBattle()
    {
        Debug.Log("StartBattle");

        if (isCleared || isActive) return;
        
        isActive = true;

        // 스폰 매니저로 적 생성
        enemies = enemySpawner.SpawnEnemies();
        Debug.Log("적 " + enemies.Count + "마리 스폰!");

        CloseDoors();
    }
}

