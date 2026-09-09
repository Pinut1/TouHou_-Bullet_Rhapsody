using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

public class CombatValidationAssetEditModeTests
{
    private const string HudPath = "Assets/Prefabs/Validation/CombatValidationHUD.prefab";

    [Test]
    public void ValidationPrefabsAreVariantsAndHudUsesApprovedPixelLayout()
    {
        string[] variantPaths =
        {
            "Assets/Prefabs/Validation/CombatValidationPlayer.prefab",
            "Assets/Prefabs/Validation/CombatValidationRumia.prefab",
            HudPath
        };
        foreach (string path in variantPaths)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(asset, path);
            Assert.AreEqual(PrefabAssetType.Variant, PrefabUtility.GetPrefabAssetType(asset), path);
        }

        GameObject root = PrefabUtility.LoadPrefabContents(HudPath);
        try
        {
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            Assert.IsNotNull(scaler);
            Assert.AreEqual(CanvasScaler.ScaleMode.ScaleWithScreenSize, scaler.uiScaleMode);
            Assert.AreEqual(new Vector2(1920f, 1080f), scaler.referenceResolution);

            Transform layout = root.transform.Find("ValidationLayout");
            Assert.IsNotNull(layout);
            RectTransform playerPanel = RequireRect(layout, "PlayerPanel");
            RectTransform combatPanel = RequireRect(layout, "CombatPanel");
            RectTransform bossPanel = RequireRect(layout, "BossPanel");
            Assert.AreEqual(new Vector2(32f, -32f), playerPanel.anchoredPosition);
            Assert.AreEqual(new Vector2(-32f, 32f), combatPanel.anchoredPosition);
            Assert.AreEqual(640f, bossPanel.sizeDelta.x);

            HPDisplay health = layout.GetComponentInChildren<HPDisplay>(true);
            Assert.IsNotNull(health);
            Assert.IsNotNull(health.heartPrefab);
            Assert.AreEqual(new Vector2(40f, 40f), health.GetComponent<GridLayoutGroup>().cellSize);
            AssertSprite(health.fullHeart, "0b8339c795fd0b94fa5f437fbdc87b2b", -8630923909508717717L);
            AssertSprite(health.emptyHeart, "12dc56401a2c1d54c817cfa3bb8c4ba2", 3410598336720043677L);
            AssertSprite(health.armorHeart, "bd9b4e423fed1f747a6f3aaeb8638c21", -2757887451555568444L);

            Image reload = layout.GetComponentsInChildren<Image>(true)
                .FirstOrDefault(image => image.name == "ReloadProgress");
            Assert.IsNotNull(reload);
            Assert.AreEqual(Image.Type.Filled, reload.type);
            Assert.IsNotNull(layout.GetComponentsInChildren<Button>(true)
                .FirstOrDefault(button => button.name == "RestartButton"));
            Assert.IsNotNull(layout.GetComponentsInChildren<Button>(true)
                .FirstOrDefault(button => button.name == "ReloadButton"));

            TMP_FontAsset approvedFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/Font/경기천년제목_Bold SDF.asset");
            Assert.IsNotNull(approvedFont);
            Assert.IsTrue(layout.GetComponentsInChildren<TextMeshProUGUI>(true)
                .All(text => text.font == approvedFont));

            // These anchor/pivot pairs keep the 32 px reference margins and all fixed-size
            // HUD panels inside a 1280x720 scaled viewport.
            Assert.AreEqual(Vector2.up, playerPanel.anchorMin);
            Assert.AreEqual(Vector2.up, playerPanel.pivot);
            Assert.AreEqual(Vector2.right, combatPanel.anchorMin);
            Assert.AreEqual(Vector2.right, combatPanel.pivot);
            Assert.That(playerPanel.sizeDelta.x, Is.LessThan(1280f));
            Assert.That(combatPanel.sizeDelta.x, Is.LessThan(1280f));
            Assert.That(bossPanel.sizeDelta.x, Is.LessThan(1280f));
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    [Test]
    public void ForestReferenceRoomUsesAuthoredRuleTileAndPreservesArenaPhysics()
    {
        const string scenePath = "Assets/Scenes/CombatValidationScene.unity";
        const string rulePath = "Assets/Rule Tile.asset";
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        try
        {
            GameObject[] roots = scene.GetRootGameObjects();
            Assert.IsFalse(roots.Any(root => root.name == "VisualBenchmark_Isolated"));
            GameObject forest = roots.Single(root => root.name == "ForestReferenceRoom");
            Grid grid = forest.GetComponentInChildren<Grid>(true);
            Assert.IsNotNull(grid);
            Assert.AreEqual(Vector3.one, grid.cellSize, "Keep the source sprite and local cell matched.");
            Assert.AreEqual(new Vector3(0.32f, 0.32f, 1f), grid.transform.lossyScale,
                "Only the decorative grid uses the approved 0.32 world-unit tile size.");

            Tilemap tilemap = forest.GetComponentsInChildren<Tilemap>(true)
                .Single(map => map.name == "ForestFloorTilemap");
            TileBase expectedRuleTile = AssetDatabase.LoadAssetAtPath<TileBase>(rulePath);
            Assert.IsNotNull(expectedRuleTile);
            int tileCount = 0;
            foreach (Vector3Int cell in tilemap.cellBounds.allPositionsWithin)
            {
                if (!tilemap.HasTile(cell)) continue;
                tileCount++;
                Assert.AreSame(expectedRuleTile, tilemap.GetTile(cell));
            }
            Assert.AreEqual(63 * 38, tileCount);
            Assert.AreEqual(new Vector3Int(63, 38, 1), tilemap.cellBounds.size);
            Vector3 cornerMin = grid.CellToWorld(Vector3Int.zero);
            Vector3 cornerMax = grid.CellToWorld(new Vector3Int(63, 38, 0));
            Assert.That(cornerMin.x, Is.EqualTo(-10.08f).Within(0.001f));
            Assert.That(cornerMin.y, Is.EqualTo(-6.08f).Within(0.001f));
            Assert.That(cornerMax.x, Is.EqualTo(10.08f).Within(0.001f));
            Assert.That(cornerMax.y, Is.EqualTo(6.08f).Within(0.001f));
            // Rule Tile output must occupy exactly one cell: no overlaps or gutters.
            tilemap.RefreshAllTiles();
            Sprite centerSprite = tilemap.GetSprite(new Vector3Int(31, 19, 0));
            Assert.IsNotNull(centerSprite);
            Assert.That(centerSprite.bounds.size.x * grid.transform.lossyScale.x,
                Is.EqualTo(0.32f).Within(0.001f));
            Assert.That(centerSprite.bounds.size.y * grid.transform.lossyScale.y,
                Is.EqualTo(0.32f).Within(0.001f));
            Assert.AreEqual(Color.white, tilemap.color, "The forest palette must render at authored brightness.");
            Assert.AreEqual("Universal Render Pipeline/2D/Sprite-Lit-Default",
                tilemap.GetComponent<TilemapRenderer>().sharedMaterial.shader.name);
            TilemapCollider2D tileCollider = tilemap.GetComponent<TilemapCollider2D>();
            Assert.IsNotNull(tileCollider);
            Assert.IsFalse(tileCollider.enabled, "Legacy wall colliders remain the canonical arena boundary.");

            UnityEngine.Object ruleTileObject = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(rulePath);
            SerializedObject ruleTile = new SerializedObject(ruleTileObject);
            SerializedProperty rules = ruleTile.FindProperty("m_TilingRules");
            Assert.AreEqual(16, rules.arraySize, "All authored cardinal-neighbor combinations must remain present.");
            var signatures = new System.Collections.Generic.HashSet<string>();
            var colliderTypes = new System.Collections.Generic.HashSet<int>();
            for (int i = 0; i < rules.arraySize; i++)
            {
                SerializedProperty rule = rules.GetArrayElementAtIndex(i);
                SerializedProperty neighbors = rule.FindPropertyRelative("m_Neighbors");
                SerializedProperty positions = rule.FindPropertyRelative("m_NeighborPositions");
                Assert.AreEqual(4, neighbors.arraySize);
                var entries = new System.Collections.Generic.List<string>();
                for (int j = 0; j < neighbors.arraySize; j++)
                    entries.Add(positions.GetArrayElementAtIndex(j).vector3IntValue + ":" +
                                 neighbors.GetArrayElementAtIndex(j).intValue);
                signatures.Add(string.Join(";", entries.OrderBy(entry => entry, System.StringComparer.Ordinal)));
                colliderTypes.Add(rule.FindPropertyRelative("m_ColliderType").enumValueIndex);
            }
            Assert.AreEqual(16, signatures.Count, "Straight joins plus and inner/outer corners need unique topology rules.");
            CollectionAssert.IsSubsetOf(new[] { 0, 2 }, colliderTypes);

            Camera camera = roots.SelectMany(root => root.GetComponentsInChildren<Camera>(true)).Single();
            Assert.That(camera.orthographicSize, Is.EqualTo(6f).Within(0.001f));
            Light2D globalLight = roots.SelectMany(root => root.GetComponentsInChildren<Light2D>(true))
                .Single(light => light.lightType == Light2D.LightType.Global);
            Assert.That(globalLight.intensity, Is.EqualTo(1f).Within(0.001f));

            CoverObstacle[] covers = forest.GetComponentsInChildren<CoverObstacle>(true);
            Assert.AreEqual(3, covers.Length);
            foreach (CoverObstacle cover in covers)
            {
                Assert.IsTrue(cover.gameObject.activeSelf);
                Assert.AreEqual("Wall", LayerMask.LayerToName(cover.gameObject.layer));
                Assert.IsTrue(cover.CompareTag("Wall"));
                BoxCollider2D collider = cover.GetComponent<BoxCollider2D>();
                Assert.IsNotNull(collider);
                Assert.IsFalse(collider.isTrigger);
                Assert.That(collider.size.x, Is.EqualTo(0.4f).Within(0.001f));
                Assert.That(collider.size.y, Is.InRange(0.14f, 0.18f));
                Assert.AreEqual(Vector2.zero, collider.offset, "The visible cover base and solid collider must share a center.");
            }

            Assert.AreEqual(4, roots.Where(root => root.name.StartsWith("Wall"))
                .Count(root => root.GetComponent<BoxCollider2D>() != null));
            Assert.IsFalse(Physics2D.GetIgnoreLayerCollision(LayerMask.NameToLayer("Player"), LayerMask.NameToLayer("Wall")));
            Assert.IsFalse(Physics2D.GetIgnoreLayerCollision(LayerMask.NameToLayer("Enemy"), LayerMask.NameToLayer("Wall")));
            Assert.IsFalse(Physics2D.GetIgnoreLayerCollision(LayerMask.NameToLayer("Player_Bullet"), LayerMask.NameToLayer("Wall")));
            Assert.IsFalse(Physics2D.GetIgnoreLayerCollision(LayerMask.NameToLayer("Enemy_Bullet"), LayerMask.NameToLayer("Wall")));
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    [TestCase("CombatValidationScene", false)]
    [TestCase("CombatValidationNextScene", true)]
    public void ValidationSceneHasIndependentArenaAndIsUnlisted(string sceneName, bool expectedSafeRoom)
    {
        string path = $"Assets/Scenes/{sceneName}.unity";
        Assert.IsFalse(EditorBuildSettings.scenes.Any(scene => scene.path == path),
                       "Development validation scenes must remain out of release Build Settings.");

        Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            GameObject[] roots = scene.GetRootGameObjects();
            CombatValidationFlow flow = roots.SelectMany(root => root.GetComponentsInChildren<CombatValidationFlow>(true))
                .Single();
            SerializedObject serializedFlow = new SerializedObject(flow);
            Assert.AreEqual(expectedSafeRoom, serializedFlow.FindProperty("safeRoom").boolValue);
            Assert.AreEqual(1, roots.SelectMany(root => root.GetComponentsInChildren<Camera>(true)).Count());
            Assert.AreEqual(1, roots.SelectMany(root => root.GetComponentsInChildren<Light2D>(true))
                .Count(light => light.lightType == Light2D.LightType.Global));
            Assert.AreEqual(4, roots.SelectMany(root => root.GetComponentsInChildren<BoxCollider2D>(true))
                .Count(collider => collider.CompareTag("Wall") && collider.GetComponentInParent<CoverObstacle>() == null));
            Assert.AreEqual(expectedSafeRoom ? 0 : 3,
                roots.SelectMany(root => root.GetComponentsInChildren<CoverObstacle>(true)).Count());

            string[] forbidden = { "StageManager", "MapGenerator", "TilemapPainter" };
            string[] behaviours = roots.SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true))
                .Where(component => component != null)
                .Select(component => component.GetType().Name)
                .ToArray();
            CollectionAssert.IsEmpty(behaviours.Intersect(forbidden));
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static RectTransform RequireRect(Transform parent, string name)
    {
        Transform child = parent.Find(name);
        Assert.IsNotNull(child, name);
        return (RectTransform)child;
    }

    private static void AssertSprite(Sprite sprite, string expectedGuid, long expectedLocalId)
    {
        Assert.IsNotNull(sprite);
        Assert.IsTrue(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(sprite, out string guid, out long localId));
        Assert.AreEqual(expectedGuid, guid);
        Assert.AreEqual(expectedLocalId, localId);
    }
}
