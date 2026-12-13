using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 무기는 기본 권총 하나로 고정한다 — 성장은 퍽으로만 한다.
/// 모든 루트 테이블에서 무기 항목을 빼고, 빌드 씬에 놓인 무기 픽업을 지운다.
/// 메뉴: Tools > Perks > Remove Weapon Drops / 배치: -executeMethod PistolOnlyCleanup.Run
/// </summary>
public static class PistolOnlyCleanup
{
    [MenuItem("Tools/Perks/Remove Weapon Drops")]
    public static void Run()
    {
        int removedEntries = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:LootTableData"))
        {
            var table = AssetDatabase.LoadAssetAtPath<LootTableData>(AssetDatabase.GUIDToAssetPath(guid));
            if (table.lootTable == null) continue;
            var kept = table.lootTable.Where(e => e.item == null || e.item.itemType != ItemData.ItemType.Weapon).ToArray();
            if (kept.Length == table.lootTable.Length) continue;
            removedEntries += table.lootTable.Length - kept.Length;
            table.lootTable = kept;
            EditorUtility.SetDirty(table);
            Debug.Log($"[PistolOnlyCleanup] {table.name}: 무기 항목 제거 → {kept.Length}개 남음");
        }
        AssetDatabase.SaveAssets();

        int removedPickups = 0;
        foreach (var scenePath in EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path))
        {
            var scene = EditorSceneManager.OpenScene(scenePath);
            // 플레이어 프리팹 안의 시작 권총은 픽업이 아니다 — 지우면 플레이어째 사라진다 (허브 레이센 실종 버그)
            var pickups = Object.FindObjectsByType<ItemPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(p => p.itemData != null && p.itemData.itemType == ItemData.ItemType.Weapon)
                .Where(p => p.GetComponentInParent<PlayerController>(true) == null).ToList();
            if (pickups.Count == 0) continue;
            foreach (var pickup in pickups)
            {
                Debug.Log($"[PistolOnlyCleanup] {scene.name}: 무기 픽업 '{pickup.name}' 삭제");
                var root = PrefabUtility.GetOutermostPrefabInstanceRoot(pickup.gameObject) ?? pickup.gameObject;
                Object.DestroyImmediate(root);
            }
            removedPickups += pickups.Count;
            EditorSceneManager.SaveScene(scene);
        }
        Debug.Log($"[PistolOnlyCleanup] 완료: 루트 테이블 무기 항목 {removedEntries}개, 씬 무기 픽업 {removedPickups}개 제거");
    }
}
