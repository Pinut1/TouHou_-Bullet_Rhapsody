using UnityEngine;
using System.Collections.Generic;
public class RoomCotroller : MonoBehaviour
{   
    public GameObject[] doors;      // 문 (닫을 것들)
    public Transform enemyParent;   // 적들이 담긴 부모 (Enemies)
    
    
    private List<Enemy> enemies = new List<Enemy>(); // 적 리스트
    private bool isActive = false;  // 전투 중인가?
    private bool isCleared = false; // 이미 깬 방인가?

    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        OpenDoors();    
        Debug.Log("RoomController Start");
        // Enemies 자식들을 다 뒤져서 리스트에 넣고, 일단 끕니다.
        foreach (Transform child in enemyParent)
        {
            Enemy enemy = child.GetComponent<Enemy>();
            if (enemy != null)
            {
                enemies.Add(enemy);
                Debug.Log("적 발견: " + enemy.name);
                enemy.gameObject.SetActive(false); // 잠재우기
            }
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (!isActive || isCleared) return;

        // 적이 다 죽었는지 확인
        bool allDead = true;
        foreach (Enemy enemy in enemies)
        {
            if (enemy != null) // 하나라도 살아있으면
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

        OpenDoors(); // 문 열기
        
        Vector3 rewardPosition = transform.position;

        GetComponent<RewardManager>().SpawnReward(rewardPosition);     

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
        // 적들 모두 깨우기!
        foreach (Enemy enemy in enemies)
        {
            Debug.Log("적 깨우기: " + enemy.name);
            enemy.gameObject.SetActive(true);
        }

         CloseDoors(); // 문 닫기 (나중에 구현)
    }

}
