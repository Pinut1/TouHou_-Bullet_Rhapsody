using UnityEngine;
using System.Collections.Generic;

public class EnemySpawner : MonoBehaviour
{
    [Header("현재 스테이지")]
    public StageData stageData;

    [Header("스폰 포인트")]
    public Transform[] spawnPoints;  // 방 안에 미리 배치한 빈 오브젝트들

    /// <summary>
    /// 방 입장 시 호출. 적을 생성하고 리스트로 반환.
    /// </summary>
    public List<Enemy> SpawnEnemies()
    {
        List<Enemy> spawnedEnemies = new List<Enemy>();

        if (stageData == null || stageData.enemyPrefabs.Length == 0)
        {
            Debug.LogWarning("StageData 또는 적 프리팹이 없습니다!");
            return spawnedEnemies;
        }

        // 스폰 수 결정
        int count = Random.Range(stageData.minEnemies, stageData.maxEnemies + 1);
        // 스폰 포인트 수를 초과하지 않도록
        count = Mathf.Min(count, spawnPoints.Length);

        // 스폰 포인트를 셔플 (겹치지 않게)
        List<int> indices = new List<int>();
        for (int i = 0; i < spawnPoints.Length; i++) indices.Add(i);
        Shuffle(indices);

        for (int i = 0; i < count; i++)
        {
            // 랜덤 적 선택
            GameObject prefab = stageData.enemyPrefabs[Random.Range(0, stageData.enemyPrefabs.Length)];
            Vector3 pos = spawnPoints[indices[i]].position;

            GameObject enemyObj = Instantiate(prefab, pos, Quaternion.identity, transform);
            Enemy enemy = enemyObj.GetComponent<Enemy>();

            if (enemy != null)
            {
                // 체력 배율 적용
                enemy.maxHealth = Mathf.RoundToInt(enemy.maxHealth * stageData.healthMultiplier);
                spawnedEnemies.Add(enemy);
            }
        }

        return spawnedEnemies;
    }

    // Fisher-Yates 셔플
    void Shuffle(List<int> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            int temp = list[i];
            list[i] = list[j];
            list[j] = temp;
        }
    }
}
