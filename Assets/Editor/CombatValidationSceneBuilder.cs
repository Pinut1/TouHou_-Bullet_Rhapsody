#if UNITY_EDITOR
using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

public static class CombatValidationSceneBuilder
{
    private const string PlayerSource = "Assets/Prefabs/Player/Player.prefab";
    private const string RumiaSource = "Assets/Prefabs/Enemy/Rumia_0.prefab";
    private const string HudSource = "Assets/BossCanvas.prefab";
    private const string PortalSource = "Assets/Sprite/UI/Boss_Portal.prefab";
    private const string RegistryPath = "Assets/Scriptble Object/BossRegistry.asset";
    private const string FontPath = "Assets/Font/경기천년제목_Bold SDF.asset";
    private const string ValidationFolder = "Assets/Prefabs/Validation";
    private const string PlayerVariantPath = ValidationFolder + "/CombatValidationPlayer.prefab";
    private const string RumiaVariantPath = ValidationFolder + "/CombatValidationRumia.prefab";
    private const string HudVariantPath = ValidationFolder + "/CombatValidationHUD.prefab";
    private const string BenchmarkRootName = "VisualBenchmark_Isolated";
    private const string BenchmarkScenePath = "Assets/Scenes/CombatValidationScene.unity";
    private const string BenchmarkFloorTexture = "Assets/Tiles/Fairy_Forest/Tiles.png";
    private const string ForestRootName = "ForestReferenceRoom";
    private const string ForestRuleTilePath = "Assets/Rule Tile.asset";
    private const float ForestTileWorldSize = 0.32f;
    private const string RockPath = "Assets/Sprite/Environment/Forest/small_rock_v02.png";
    private const string StumpPath = "Assets/Sprite/Environment/Forest/stump_v01.png";

    [MenuItem("Tools/Combat Validation/Forest Reference Room/Apply Approved Cover Sprites Only")]
    public static void ApplyApprovedCoverSpritesOnly()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != BenchmarkScenePath || scene.isDirty)
            throw new InvalidOperationException("Open a saved CombatValidationScene in Edit mode first.");
        RequireAsset<Sprite>(RockPath);
        RequireAsset<Sprite>(StumpPath);
        RequireAsset<GameObject>(PlayerSource);
        string[] names = { "MossyStone_Left", "ForestStump_Right", "RootStone_UpperLeft" };
        CoverObstacle[] covers = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<CoverObstacle>(true)).ToArray();
        if (covers.Length != 3 || names.Any(name => covers.Count(cover => cover.name == name) != 1))
            throw new InvalidOperationException("Expected exactly the three existing forest covers.");
        foreach (CoverObstacle cover in covers)
        {
            if (cover.GetComponent<BoxCollider2D>() == null) throw new InvalidOperationException("Missing cover collider.");
            foreach (Transform child in cover.transform)
                if (child.name != "RootedCover_Placeholder" && child.name != "ApprovedCoverArt")
                    throw new InvalidOperationException("Unexpected cover child; preserve and review manually: " + child.name);
        }
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Replace forest cover artwork");
        try
        {
            foreach (CoverObstacle cover in covers)
            {
                Undo.RecordObject(cover, "Resize cover fade region");
                Undo.RecordObject(cover.GetComponent<BoxCollider2D>(), "Fit cover base collider");
                foreach (Transform child in cover.transform.Cast<Transform>().ToArray())
                    Undo.DestroyObjectImmediate(child.gameObject);
                ConfigureApprovedCover(cover, cover.name == "ForestStump_Right");
            }
            Undo.FlushUndoRecordObjects();
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save cover placement.");
            Undo.CollapseUndoOperations(group);
        }
        catch { Undo.FlushUndoRecordObjects(); Undo.RevertAllDownToGroup(group); throw; }
        Debug.Log("[CombatValidation] Saved two rocks and one stump; camera, floor and cover positions preserved.");
    }

    private static void ConfigureApprovedCover(CoverObstacle cover, bool stump)
    {
        Sprite sprite = RequireAsset<Sprite>(stump ? StumpPath : RockPath);
        SpriteRenderer player = RequireAsset<GameObject>(PlayerSource).GetComponent<SpriteRenderer>();
        BoxCollider2D collider = cover.GetComponent<BoxCollider2D>();
        collider.size = new Vector2(0.4f, stump ? 0.18f : 0.14f);
        collider.offset = Vector2.zero;
        GameObject art = new GameObject("ApprovedCoverArt");
        art.transform.SetParent(cover.transform, false);
        art.transform.localPosition = new Vector3(0f, -collider.size.y * 0.5f, 0f);
        Undo.RegisterCreatedObjectUndo(art, "Create approved cover artwork");
        SpriteRenderer renderer = art.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sharedMaterial = player.sharedMaterial;
        renderer.sortingLayerID = player.sortingLayerID;
        renderer.sortingOrder = player.sortingOrder + 1;
        cover.ConfigureFade(0.34f, stump ? 0.45f : 0.35f, 0.38f);
    }

    [MenuItem("Tools/Combat Validation/Open Combat Scene")]
    public static void OpenCombatScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit play mode before opening the validation scene.");
        Scene active = SceneManager.GetActiveScene();
        if (active.isDirty)
            throw new InvalidOperationException($"Active scene has unsaved changes: {active.path}");
        EditorSceneManager.OpenScene($"Assets/Scenes/{ValidationRuntimeContext.CombatSceneName}.unity",
                                     OpenSceneMode.Single);
    }

    [MenuItem("Tools/Combat Validation/Visual Benchmark/Apply to Combat Scene")]
    public static void ApplyVisualBenchmark()
    {
        EditVisualBenchmark(true);
    }

    [MenuItem("Tools/Combat Validation/Visual Benchmark/Remove from Combat Scene")]
    public static void RemoveVisualBenchmark()
    {
        EditVisualBenchmark(false);
    }

    [MenuItem("Tools/Combat Validation/Forest Reference Room/Apply Phase 1 to Combat Scene")]
    public static void ApplyForestReferenceRoomPhase1()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit play mode before applying the forest reference room.");

        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != BenchmarkScenePath)
            throw new InvalidOperationException("Open CombatValidationScene before applying the forest reference room.");
        if (scene.isDirty)
            throw new InvalidOperationException($"Active scene has unsaved changes: {scene.path}");

        // Resolve every required dependency before touching the saved scene.
        RequireAsset<TileBase>(ForestRuleTilePath);
        RequireAsset<Sprite>(RockPath);
        RequireAsset<Sprite>(StumpPath);
        Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(BenchmarkFloorTexture).OfType<Sprite>().ToArray();
        if (sprites.Length < 221) throw new InvalidOperationException("Forest atlas sprites are unavailable.");
        if (LayerMask.NameToLayer("Wall") < 0 || !UnityEditorInternal.InternalEditorUtility.tags.Contains("Wall"))
            throw new InvalidOperationException("The Wall tag and layer are required.");
        Camera camera = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Camera>(true)).Single();
        CombatValidationFlow flow = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<CombatValidationFlow>(true)).Single();
        if (new SerializedObject(flow).FindProperty("covers") == null)
            throw new InvalidOperationException("Combat flow cover bindings are unavailable.");

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Apply forest reference room");
        try
        {
            Undo.RecordObject(camera, "Set forest camera");
            Undo.RecordObject(flow, "Bind forest covers");
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == ForestRootName || root.name == BenchmarkRootName)
                    Undo.DestroyObjectImmediate(root);
                else if (root.name == "ArenaBackground" || root.name.StartsWith("Wall", StringComparison.Ordinal))
                {
                    SpriteRenderer renderer = root.GetComponent<SpriteRenderer>();
                    if (renderer != null) Undo.RecordObject(renderer, "Hide legacy arena visuals");
                }
            }
            CreateForestReferenceRoom(scene);
            camera.orthographicSize = 6f;
            Undo.FlushUndoRecordObjects();
            if (!EditorSceneManager.SaveScene(scene, BenchmarkScenePath))
                throw new InvalidOperationException($"Could not save forest reference room: {BenchmarkScenePath}");
            Undo.CollapseUndoOperations(undoGroup);
        }
        catch
        {
            Undo.FlushUndoRecordObjects();
            Undo.RevertAllDownToGroup(undoGroup);
            throw;
        }
        Debug.Log("[CombatValidationSceneBuilder] Applied and saved forest reference room phase 1.");
    }

    private static void CreateForestReferenceRoom(Scene scene)
    {
        TileBase ruleTile = RequireAsset<TileBase>(ForestRuleTilePath);
        Sprite[] atlasSprites = AssetDatabase.LoadAllAssetsAtPath(BenchmarkFloorTexture).OfType<Sprite>().ToArray();
        if (atlasSprites.Length < 221)
            throw new InvalidOperationException($"Forest atlas sprites are unavailable: {BenchmarkFloorTexture}");

        GameObject root = new GameObject(ForestRootName);
        SceneManager.MoveGameObjectToScene(root, scene);
        Undo.RegisterCreatedObjectUndo(root, "Create forest reference room");

        GameObject gridObject = new GameObject("ForestGrid");
        gridObject.transform.SetParent(root.transform, false);
        Grid grid = gridObject.AddComponent<Grid>();
        grid.cellSize = Vector3.one;
        // Scale only this visual grid, so the original 16 PPU Rule Tile sprite and
        // its cell shrink together. Gameplay bounds, cover and source assets stay unchanged.
        gridObject.transform.localScale = new Vector3(ForestTileWorldSize, ForestTileWorldSize, 1f);
        int columns = Mathf.CeilToInt(20f / ForestTileWorldSize);
        int rows = Mathf.CeilToInt(12f / ForestTileWorldSize);
        gridObject.transform.localPosition = new Vector3(
            -columns * ForestTileWorldSize * 0.5f, -rows * ForestTileWorldSize * 0.5f, 0f);

        GameObject floorObject = new GameObject("ForestFloorTilemap");
        floorObject.transform.SetParent(gridObject.transform, false);
        Tilemap floor = floorObject.AddComponent<Tilemap>();
        TilemapRenderer floorRenderer = floorObject.AddComponent<TilemapRenderer>();
        floorRenderer.sortingOrder = -20;
        floor.color = Color.white;
        for (int x = 0; x < columns; x++)
        for (int y = 0; y < rows; y++)
            floor.SetTile(new Vector3Int(x, y, 0), ruleTile);
        floor.CompressBounds();

        // The Rule Tile keeps its authored collider metadata for topology previews,
        // while the established four wall colliders remain the room's physical bounds.
        // Decorative tile edges must not redefine the playable arena.
        TilemapCollider2D floorCollider = floorObject.AddComponent<TilemapCollider2D>();
        floorCollider.enabled = false;

        DisableLegacyArenaRenderers(scene);
        // The atlas's tree has an opaque cyan backing. Use its genuinely transparent
        // rooted landforms as provisional edge props; never change the shared importer.
        CreateAtlasCluster("RootClump_Right_Placeholder", root.transform, atlasSprites,
            0f, 192f, 96f, 128f, new Vector3(7.7f, -4.9f, 0f), 0.32f, -4);
        CreateAtlasCluster("RootClump_LeftTop_Placeholder", root.transform, atlasSprites,
            0f, 192f, 96f, 128f, new Vector3(-8.7f, 3.4f, 0f), 0.25f, -3);
        CreateAtlasCluster("RootClump_RightTop_Placeholder", root.transform, atlasSprites,
            0f, 192f, 96f, 128f, new Vector3(7.4f, 3.6f, 0f), 0.22f, -3);

        CoverObstacle[] covers =
        {
            CreateCover("MossyStone_Left", root.transform, atlasSprites, new Vector3(-4.35f, -1.25f, 0f),
                        false),
            CreateCover("ForestStump_Right", root.transform, atlasSprites, new Vector3(4.45f, -1.4f, 0f),
                        true),
            CreateCover("RootStone_UpperLeft", root.transform, atlasSprites, new Vector3(-4.9f, 3.25f, 0f),
                        false)
        };

        CombatValidationFlow flow = scene.GetRootGameObjects()
            .SelectMany(sceneRoot => sceneRoot.GetComponentsInChildren<CombatValidationFlow>(true)).Single();
        SerializedObject serializedFlow = new SerializedObject(flow);
        SerializedProperty serializedCovers = serializedFlow.FindProperty("covers");
        serializedCovers.arraySize = covers.Length;
        for (int i = 0; i < covers.Length; i++)
            serializedCovers.GetArrayElementAtIndex(i).objectReferenceValue = covers[i];
        serializedFlow.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void DisableLegacyArenaRenderers(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == "ArenaBackground" || root.name.StartsWith("Wall", StringComparison.Ordinal))
            {
                SpriteRenderer renderer = root.GetComponent<SpriteRenderer>();
                if (renderer != null) renderer.enabled = false;
            }
        }
    }

    private static void CreateAtlasCluster(string name, Transform parent, Sprite[] sprites,
                                           float sourceX, float sourceY, float sourceWidth, float sourceHeight,
                                           Vector3 position, float scale, int sortingOrder)
    {
        GameObject cluster = new GameObject(name);
        cluster.transform.SetParent(parent, false);
        cluster.transform.position = position;
        cluster.transform.localScale = new Vector3(scale, scale, 1f);
        foreach (Sprite sprite in sprites)
        {
            Rect rect = sprite.rect;
            if (rect.x < sourceX || rect.x >= sourceX + sourceWidth ||
                rect.y < sourceY || rect.y >= sourceY + sourceHeight) continue;
            GameObject part = new GameObject(sprite.name);
            part.transform.SetParent(cluster.transform, false);
            part.transform.localPosition = new Vector3((rect.x - sourceX) / 16f, (rect.y - sourceY) / 16f, 0f);
            SpriteRenderer renderer = part.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = Color.white;
            renderer.sortingOrder = sortingOrder;
        }
    }

    private static CoverObstacle CreateCover(string name, Transform parent, Sprite[] sprites, Vector3 position,
                                             bool bareRoot)
    {
        GameObject cover = new GameObject(name);
        cover.transform.SetParent(parent, false);
        cover.transform.position = position;
        cover.tag = "Wall";
        cover.layer = LayerMask.NameToLayer("Wall");
        BoxCollider2D collider = cover.AddComponent<BoxCollider2D>();
        CoverObstacle marker = cover.AddComponent<CoverObstacle>();
        ConfigureApprovedCover(marker, bareRoot);
        return marker;
    }

    private static void EditVisualBenchmark(bool apply)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit play mode before editing benchmark visuals.");

        Scene active = SceneManager.GetActiveScene();
        if (active.path != BenchmarkScenePath)
            throw new InvalidOperationException(
                "Open CombatValidationScene before toggling benchmark visuals. The preview never changes scenes for you.");
        if (apply && active.isDirty)
            throw new InvalidOperationException($"Active scene has unsaved changes: {active.path}");
        if (apply && active.GetRootGameObjects().Any(root => root.name == ForestRootName))
            throw new InvalidOperationException("The forest reference room replaces the old visual benchmark.");

        GameObject existing = active.GetRootGameObjects()
            .FirstOrDefault(root => root.name == BenchmarkRootName);
        if (apply && existing != null) return;
        if (!apply && existing != null) Undo.DestroyObjectImmediate(existing);
        if (apply) CreateVisualBenchmark(active);

        Debug.Log(apply
            ? "[CombatValidationSceneBuilder] Applied unsaved isolated tile-scale preview."
            : "[CombatValidationSceneBuilder] Removed isolated tile-scale preview.");
    }

    private static void CreateVisualBenchmark(Scene scene)
    {
        Sprite[] floorSprites = AssetDatabase.LoadAllAssetsAtPath(BenchmarkFloorTexture)
            .OfType<Sprite>()
            .ToArray();
        if (floorSprites.Length < 221)
            throw new InvalidOperationException($"Benchmark floor sprites are unavailable: {BenchmarkFloorTexture}");

        Sprite baseTile = RequireNamedSprite(floorSprites, "Tiles_213");
        Sprite alternateTile = RequireNamedSprite(floorSprites, "Tiles_214");
        Sprite borderTile = RequireNamedSprite(floorSprites, "Tiles_187");
        Sprite detailTile = RequireNamedSprite(floorSprites, "Tiles_202");

        GameObject root = new GameObject(BenchmarkRootName);
        SceneManager.MoveGameObjectToScene(root, scene);
        Undo.RegisterCreatedObjectUndo(root, "Apply combat visual benchmark preview");

        // Imported 16 px tiles are 1 world unit at 16 PPU. Scaling the tiled
        // renderers to 0.32 makes each visual motif 0.32 world units without
        // changing the arena's existing one-unit collision/grid convention.
        CreateTiledVisual("CoolMutedFloor", root.transform, new Vector3(0f, 0f, -0.01f),
                          new Vector2(59.375f, 34.375f), new Vector3(0.32f, 0.32f, 1f), baseTile,
                          new Color(0.42f, 0.52f, 0.58f, 0.82f), 1);
        CreateTiledVisual("FloorVariation", root.transform, new Vector3(0f, 0f, -0.01f),
                          new Vector2(29.6875f, 17.1875f), new Vector3(0.64f, 0.64f, 1f), alternateTile,
                          new Color(0.23f, 0.32f, 0.35f, 0.16f), 2);

        CreateTiledVisual("BorderTop", root.transform, new Vector3(0f, 5.5f, 0f),
                          new Vector2(59.375f, 1.5f), new Vector3(0.32f, 0.32f, 1f), borderTile,
                          new Color(0.18f, 0.25f, 0.27f, 0.94f), 3);
        CreateTiledVisual("BorderBottom", root.transform, new Vector3(0f, -5.5f, 0f),
                          new Vector2(59.375f, 1.5f), new Vector3(0.32f, 0.32f, 1f), borderTile,
                          new Color(0.18f, 0.25f, 0.27f, 0.94f), 3);
        CreateTiledVisual("BorderLeft", root.transform, new Vector3(-9.5f, 0f, 0f),
                          new Vector2(1.5f, 31.25f), new Vector3(0.32f, 0.32f, 1f), borderTile,
                          new Color(0.15f, 0.22f, 0.24f, 0.94f), 3);
        CreateTiledVisual("BorderRight", root.transform, new Vector3(9.5f, 0f, 0f),
                          new Vector2(1.5f, 31.25f), new Vector3(0.32f, 0.32f, 1f), borderTile,
                          new Color(0.15f, 0.22f, 0.24f, 0.94f), 3);

        Vector2[] edgeDetails =
        {
            new Vector2(-8f, 4.5f), new Vector2(-6f, 4.5f), new Vector2(6f, 4.5f), new Vector2(8f, 4.5f),
            new Vector2(-8f, -4.5f), new Vector2(-6f, -4.5f), new Vector2(6f, -4.5f), new Vector2(8f, -4.5f),
            new Vector2(-8.5f, 2.5f), new Vector2(-8.5f, -2.5f), new Vector2(8.5f, 2.5f), new Vector2(8.5f, -2.5f)
        };
        for (int i = 0; i < edgeDetails.Length; i++)
        {
            GameObject detail = new GameObject($"EdgeMotif_{i:00}");
            detail.transform.SetParent(root.transform, false);
            detail.transform.position = new Vector3(edgeDetails[i].x, edgeDetails[i].y, -0.02f);
            detail.transform.localScale = new Vector3(0.32f, 0.32f, 1f);
            SpriteRenderer renderer = detail.AddComponent<SpriteRenderer>();
            renderer.sprite = detailTile;
            renderer.color = new Color(0.30f, 0.45f, 0.39f, 0.55f);
            renderer.sortingOrder = 4;
        }
    }

    private static Sprite RequireNamedSprite(Sprite[] sprites, string name)
    {
        Sprite sprite = sprites.FirstOrDefault(candidate => candidate.name == name);
        if (sprite == null) throw new InvalidOperationException($"Missing benchmark sprite: {name}");
        return sprite;
    }

    private static void CreateTiledVisual(string name, Transform parent, Vector3 position, Vector2 size,
                                          Vector3 scale, Sprite sprite, Color color, int sortingOrder)
    {
        GameObject visual = new GameObject(name);
        visual.transform.SetParent(parent, false);
        visual.transform.position = position;
        visual.transform.localScale = scale;
        SpriteRenderer renderer = visual.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.drawMode = SpriteDrawMode.Tiled;
        renderer.size = size;
        renderer.color = color;
        renderer.sortingOrder = sortingOrder;
    }

    [MenuItem("Tools/Combat Validation/Rebuild Assets and Scenes")]
    public static void Rebuild()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit play mode before rebuilding validation assets.");
        Scene active = SceneManager.GetActiveScene();
        if (active.isDirty)
            throw new InvalidOperationException($"Active scene has unsaved changes: {active.path}");

        string previousScenePath = active.path;
        string buildSettingsBefore = string.Join("|", EditorBuildSettings.scenes.Select(s => $"{s.path}:{s.enabled}"));
        EnsureFolder("Assets/Prefabs", "Validation");

        CreatePlainVariant(PlayerSource, PlayerVariantPath);
        CreatePlainVariant(RumiaSource, RumiaVariantPath);
        CreateHudVariant();
        BuildScene(ValidationRuntimeContext.CombatSceneName, safeRoom: false);
        BuildScene(ValidationRuntimeContext.SafeSceneName, safeRoom: true);

        string buildSettingsAfter = string.Join("|", EditorBuildSettings.scenes.Select(s => $"{s.path}:{s.enabled}"));
        if (buildSettingsBefore != buildSettingsAfter)
            throw new InvalidOperationException("Validation builder changed release Build Settings.");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        if (!string.IsNullOrEmpty(previousScenePath)) EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
        Debug.Log("[CombatValidationSceneBuilder] Built prefab variants and two unlisted validation scenes.");
    }

    private static void EnsureFolder(string parent, string child)
    {
        string path = parent + "/" + child;
        if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, child);
    }

    private static void CreatePlainVariant(string sourcePath, string targetPath)
    {
        GameObject source = RequireAsset<GameObject>(sourcePath);
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
        instance.name = System.IO.Path.GetFileNameWithoutExtension(targetPath);
        bool success;
        PrefabUtility.SaveAsPrefabAsset(instance, targetPath, out success);
        UnityEngine.Object.DestroyImmediate(instance);
        if (!success) throw new InvalidOperationException($"Could not save prefab variant: {targetPath}");
    }

    private static void CreateHudVariant()
    {
        GameObject source = RequireAsset<GameObject>(HudSource);
        GameObject root = (GameObject)PrefabUtility.InstantiatePrefab(source);
        root.name = "CombatValidationHUD";

        Canvas canvas = root.GetComponent<Canvas>() ?? root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 80;
        CanvasScaler scaler = root.GetComponent<CanvasScaler>() ?? root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        if (root.GetComponent<GraphicRaycaster>() == null) root.AddComponent<GraphicRaycaster>();

        BossHPBar inheritedBossBar = root.GetComponentInChildren<BossHPBar>(true);
        if (inheritedBossBar != null)
        {
            inheritedBossBar.enabled = false;
            SerializedProperty inheritedRoot = new SerializedObject(inheritedBossBar).FindProperty("bossHPRoot");
            if (inheritedRoot?.objectReferenceValue is GameObject inheritedVisual) inheritedVisual.SetActive(false);
        }

        Transform validationRoot = root.transform.Find("ValidationLayout");
        if (validationRoot != null) UnityEngine.Object.DestroyImmediate(validationRoot.gameObject);
        GameObject layout = CreateRect("ValidationLayout", root.transform, Vector2.zero, Vector2.one,
                                       Vector2.zero, Vector2.zero);

        TMP_FontAsset font = RequireAsset<TMP_FontAsset>(FontPath);
        GameObject playerPanel = CreatePanel("PlayerPanel", layout.transform, new Vector2(0f, 1f),
                                             new Vector2(0f, 1f), new Vector2(32f, -32f), new Vector2(520f, 194f),
                                             new Vector2(0f, 1f));
        GameObject hearts = CreateRect("PixelHearts", playerPanel.transform, Vector2.up, Vector2.up,
                                       new Vector2(16f, -12f), new Vector2(480f, 88f), Vector2.up);
        GridLayoutGroup heartGrid = hearts.AddComponent<GridLayoutGroup>();
        heartGrid.cellSize = new Vector2(40f, 40f);
        heartGrid.spacing = new Vector2(4f, 4f);
        heartGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        heartGrid.constraintCount = 10;
        HPDisplay health = hearts.AddComponent<HPDisplay>();
        health.heartParent = hearts.transform;
        health.heartPrefab = RequireAsset<GameObject>("Assets/Prefabs/UI/Full_Heart.prefab");
        health.fullHeart = RequireSprite("0b8339c795fd0b94fa5f437fbdc87b2b", -8630923909508717717L);
        health.emptyHeart = RequireSprite("12dc56401a2c1d54c817cfa3bb8c4ba2", 3410598336720043677L);
        health.armorHeart = RequireSprite("bd9b4e423fed1f747a6f3aaeb8638c21", -2757887451555568444L);
        TextMeshProUGUI gold = CreateText("Gold", playerPanel.transform, font, 24f, TextAlignmentOptions.Left,
                                          new Vector2(16f, -148f), new Vector2(220f, 30f), new Vector2(0f, 1f));
        Image ability = CreateGauge("AbilityGauge", playerPanel.transform, new Vector2(16f, -112f),
                                    new Vector2(480f, 22f), new Color(0.15f, 0.92f, 1f, 1f), new Vector2(0f, 1f));

        GameObject combatPanel = CreatePanel("CombatPanel", layout.transform, Vector2.right, Vector2.right,
                                             new Vector2(-32f, 32f), new Vector2(380f, 166f), Vector2.right);
        TextMeshProUGUI bombs = CreateText("Bombs", combatPanel.transform, font, 26f, TextAlignmentOptions.Right,
                                           new Vector2(-16f, -12f), new Vector2(340f, 30f), Vector2.one);
        TextMeshProUGUI ammo = CreateText("Ammo", combatPanel.transform, font, 26f, TextAlignmentOptions.Right,
                                          new Vector2(-16f, -48f), new Vector2(340f, 30f), Vector2.one);
        TextMeshProUGUI reload = CreateText("Reload", combatPanel.transform, font, 24f, TextAlignmentOptions.Right,
                                            new Vector2(-16f, -84f), new Vector2(340f, 30f), Vector2.one);
        Image reloadProgress = CreateGauge("ReloadProgress", combatPanel.transform, new Vector2(16f, -94f),
                                            new Vector2(110f, 12f), new Color(0.15f, 0.92f, 1f, 1f), Vector2.up);
        TextMeshProUGUI roll = CreateText("Roll", combatPanel.transform, font, 24f, TextAlignmentOptions.Right,
                                          new Vector2(-16f, -120f), new Vector2(340f, 30f), Vector2.one);

        GameObject bossPanel = CreatePanel("BossPanel", layout.transform, new Vector2(0.5f, 1f),
                                           new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(640f, 76f),
                                           new Vector2(0.5f, 1f));
        TextMeshProUGUI bossName = CreateText("BossName", bossPanel.transform, font, 26f, TextAlignmentOptions.Center,
                                              new Vector2(0f, -8f), new Vector2(600f, 32f), new Vector2(0.5f, 1f));
        Image bossGauge = CreateGauge("BossGauge", bossPanel.transform, new Vector2(20f, 12f),
                                      new Vector2(600f, 20f), new Color(0.93f, 0.33f, 0.52f, 1f), new Vector2(0f, 0f));

        GameObject messagePanel = CreatePanel("MessagePanel", layout.transform, new Vector2(0.5f, 0f),
                                              new Vector2(0.5f, 0f), new Vector2(0f, 32f), new Vector2(980f, 58f),
                                              new Vector2(0.5f, 0f));
        TextMeshProUGUI message = CreateText("Message", messagePanel.transform, font, 23f, TextAlignmentOptions.Center,
                                             Vector2.zero, new Vector2(940f, 48f), new Vector2(0.5f, 0.5f));

        GameObject navigation = CreatePanel("Navigation", layout.transform, new Vector2(0.5f, 0f),
                                            new Vector2(0.5f, 0f), new Vector2(0f, 104f), new Vector2(620f, 64f),
                                            new Vector2(0.5f, 0f));
        Button restart = CreateButton("RestartButton", navigation.transform, font, "첫 전투 재시작",
                                      new Vector2(-150f, 0f));
        Button reloadButton = CreateButton("ReloadButton", navigation.transform, font, "현재 방 다시 불러오기",
                                           new Vector2(150f, 0f));

        GameObject debugPanel = CreatePanel("DebugPanel", layout.transform, Vector2.one, Vector2.one,
                                            new Vector2(-32f, -32f), new Vector2(360f, 180f), Vector2.one);
        TextMeshProUGUI debug = CreateText("DebugText", debugPanel.transform, font, 20f, TextAlignmentOptions.TopLeft,
                                           new Vector2(16f, -12f), new Vector2(328f, 156f), new Vector2(0f, 1f));

        DialogueSystem dialogue = root.GetComponent<DialogueSystem>() ?? root.AddComponent<DialogueSystem>();
        BuildDialogueUI(layout.transform, font, dialogue);
        GameDirector director = root.GetComponent<GameDirector>() ?? root.AddComponent<GameDirector>();
        BuildSpellUI(layout.transform, font, director);

        CombatValidationHUD hud = root.GetComponent<CombatValidationHUD>() ?? root.AddComponent<CombatValidationHUD>();
        SerializedObject hudSerialized = new SerializedObject(hud);
        SetReference(hudSerialized, "healthDisplay", health);
        SetReference(hudSerialized, "reloadGaugeFill", reloadProgress);
        SetReference(hudSerialized, "abilityGaugeFill", ability);
        SetReference(hudSerialized, "goldText", gold);
        SetReference(hudSerialized, "bombText", bombs);
        SetReference(hudSerialized, "ammoText", ammo);
        SetReference(hudSerialized, "reloadText", reload);
        SetReference(hudSerialized, "rollText", roll);
        SetReference(hudSerialized, "bossRoot", bossPanel);
        SetReference(hudSerialized, "bossNameText", bossName);
        SetReference(hudSerialized, "bossGaugeFill", bossGauge);
        SetReference(hudSerialized, "messagePanel", messagePanel);
        SetReference(hudSerialized, "messageText", message);
        SetReference(hudSerialized, "debugPanel", debugPanel);
        SetReference(hudSerialized, "debugText", debug);
        SetReference(hudSerialized, "navigationRoot", navigation);
        SetReference(hudSerialized, "restartButton", restart);
        SetReference(hudSerialized, "reloadButton", reloadButton);
        hudSerialized.ApplyModifiedPropertiesWithoutUndo();

        bool success;
        PrefabUtility.SaveAsPrefabAsset(root, HudVariantPath, out success);
        UnityEngine.Object.DestroyImmediate(root);
        if (!success) throw new InvalidOperationException("Could not save validation HUD prefab variant.");
    }

    private static void BuildDialogueUI(Transform parent, TMP_FontAsset font, DialogueSystem dialogue)
    {
        GameObject panel = CreatePanel("DialoguePanel", parent, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                                       new Vector2(0f, 12f), new Vector2(1500f, 330f), new Vector2(0.5f, 0f));
        Image left = CreateImage("CharacterLeft", panel.transform, Color.white, new Vector2(0f, 0f),
                                 new Vector2(300f, 310f), new Vector2(0f, 0f));
        left.preserveAspect = true;
        Image right = CreateImage("CharacterRight", panel.transform, Color.white, new Vector2(1200f, 0f),
                                  new Vector2(300f, 310f), new Vector2(0f, 0f));
        right.preserveAspect = true;
        TextMeshProUGUI name = CreateText("Name", panel.transform, font, 28f, TextAlignmentOptions.Left,
                                          new Vector2(330f, 286f), new Vector2(820f, 38f), new Vector2(0f, 0f));
        TextMeshProUGUI body = CreateText("Body", panel.transform, font, 27f, TextAlignmentOptions.TopLeft,
                                          new Vector2(330f, 52f), new Vector2(840f, 220f), new Vector2(0f, 0f));
        Button skip = CreateButton("SkipButton", panel.transform, font, "SKIP  대화 전체 건너뛰기", new Vector2(520f, 20f));
        RectTransform skipRect = (RectTransform)skip.transform;
        skipRect.anchorMin = skipRect.anchorMax = new Vector2(0.5f, 0f);
        skipRect.pivot = new Vector2(0.5f, 0f);

        SerializedObject serialized = new SerializedObject(dialogue);
        SetReference(serialized, "dialoguePanel", panel);
        SetReference(serialized, "characterLeft", left);
        SetReference(serialized, "characterRight", right);
        SetReference(serialized, "nameText", name);
        SetReference(serialized, "dialogueText", body);
        SetReference(serialized, "skipButton", skip);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        panel.SetActive(false);
    }

    private static void BuildSpellUI(Transform parent, TMP_FontAsset font, GameDirector director)
    {
        GameObject root = CreatePanel("SpellCardRoot", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                      Vector2.zero, new Vector2(1100f, 360f), new Vector2(0.5f, 0.5f));
        CanvasGroup group = root.AddComponent<CanvasGroup>();
        Image illustration = CreateImage("Illustration", root.transform, Color.white, new Vector2(40f, 30f),
                                         new Vector2(300f, 300f), Vector2.zero);
        illustration.preserveAspect = true;
        TextMeshProUGUI spellName = CreateText("SpellName", root.transform, font, 34f, TextAlignmentOptions.Center,
                                               new Vector2(370f, 80f), new Vector2(680f, 200f), Vector2.zero);
        TextMeshProUGUI instruction = CreateText("Instruction", root.transform, font, 21f, TextAlignmentOptions.Center,
                                                 new Vector2(370f, 34f), new Vector2(680f, 36f), Vector2.zero);
        instruction.text = "SPACE / Z / ESC  선언 건너뛰기";
        SpellCardDisplay display = root.AddComponent<SpellCardDisplay>();
        SerializedObject displaySerialized = new SerializedObject(display);
        SetReference(displaySerialized, "canvasGroup", group);
        SetReference(displaySerialized, "illustrationImage", illustration);
        SetReference(displaySerialized, "spellNameText", spellName);
        displaySerialized.ApplyModifiedPropertiesWithoutUndo();
        SerializedObject directorSerialized = new SerializedObject(director);
        SetReference(directorSerialized, "spellCardDisplay", display);
        directorSerialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void BuildScene(string sceneName, bool safeRoom)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name.ToString();
        CreateCamera();
        CreateGlobalLight();
        CreateArena();
        CreateEventSystem();

        GameObject hudPrefab = RequireAsset<GameObject>(HudVariantPath);
        GameObject hudObject = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab, scene);
        CombatValidationHUD hud = hudObject.GetComponent<CombatValidationHUD>();

        GameObject flowObject = new GameObject("CombatValidationFlow");
        SceneManager.MoveGameObjectToScene(flowObject, scene);
        Transform playerSpawn = CreateAnchor("PlayerSpawn", flowObject.transform, safeRoom ? Vector3.zero : new Vector3(0f, -3f, 0f));
        Transform bossSpawn = CreateAnchor("BossSpawn", flowObject.transform, new Vector3(0f, 3f, 0f));
        Transform portalSpawn = CreateAnchor("PortalSpawn", flowObject.transform, Vector3.zero);
        CombatValidationFlow flow = flowObject.AddComponent<CombatValidationFlow>();
        SerializedObject serialized = new SerializedObject(flow);
        serialized.FindProperty("safeRoom").boolValue = safeRoom;
        SetReference(serialized, "playerVariant", RequireAsset<GameObject>(PlayerVariantPath));
        SetReference(serialized, "rumiaVariant", RequireAsset<GameObject>(RumiaVariantPath));
        SetReference(serialized, "portalPrefab", RequireAsset<GameObject>(PortalSource));
        SetReference(serialized, "bossRegistry", RequireAsset<BossRegistry>(RegistryPath));
        SetReference(serialized, "hud", hud);
        SetReference(serialized, "playerSpawn", playerSpawn);
        SetReference(serialized, "bossSpawn", bossSpawn);
        SetReference(serialized, "portalSpawn", portalSpawn);
        serialized.ApplyModifiedPropertiesWithoutUndo();

        string path = $"Assets/Scenes/{sceneName}.unity";
        if (!EditorSceneManager.SaveScene(scene, path))
            throw new InvalidOperationException($"Could not save validation scene: {path}");
    }

    private static void CreateCamera()
    {
        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 6f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.025f, 0.035f, 0.065f, 1f);
        cameraObject.AddComponent<AudioListener>();
    }

    private static void CreateGlobalLight()
    {
        GameObject lightObject = new GameObject("Global Light 2D");
        lightObject.tag = "GlobalLight";
        Light2D light = lightObject.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Global;
        light.intensity = 1f;
    }

    private static void CreateArena()
    {
        Sprite sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        GameObject floor = new GameObject("ArenaBackground");
        SpriteRenderer floorRenderer = floor.AddComponent<SpriteRenderer>();
        floorRenderer.sprite = sprite;
        floorRenderer.color = new Color(0.075f, 0.09f, 0.14f, 1f);
        floor.transform.localScale = new Vector3(20f, 12f, 1f);
        CreateWall("WallTop", new Vector2(0f, 6f), new Vector2(20f, 1f), sprite);
        CreateWall("WallBottom", new Vector2(0f, -6f), new Vector2(20f, 1f), sprite);
        CreateWall("WallLeft", new Vector2(-10f, 0f), new Vector2(1f, 12f), sprite);
        CreateWall("WallRight", new Vector2(10f, 0f), new Vector2(1f, 12f), sprite);
    }

    private static void CreateWall(string name, Vector2 position, Vector2 size, Sprite sprite)
    {
        GameObject wall = new GameObject(name);
        wall.tag = "Wall";
        wall.transform.position = position;
        BoxCollider2D collider = wall.AddComponent<BoxCollider2D>();
        collider.size = size;
        SpriteRenderer renderer = wall.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = new Color(0.12f, 0.25f, 0.34f, 1f);
        wall.transform.localScale = new Vector3(size.x, size.y, 1f);
    }

    private static void CreateEventSystem()
    {
        GameObject eventSystem = new GameObject("EventSystem");
        eventSystem.AddComponent<EventSystem>();
        eventSystem.AddComponent<StandaloneInputModule>();
    }

    private static Transform CreateAnchor(string name, Transform parent, Vector3 position)
    {
        GameObject anchor = new GameObject(name);
        anchor.transform.SetParent(parent, false);
        anchor.transform.position = position;
        return anchor.transform;
    }

    private static GameObject CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
                                          Vector2 anchoredPosition, Vector2 size, Vector2 pivot)
    {
        GameObject panel = CreateRect(name, parent, anchorMin, anchorMax, anchoredPosition, size, pivot);
        Image image = panel.AddComponent<Image>();
        image.color = new Color(0.025f, 0.045f, 0.075f, 0.82f);
        return panel;
    }

    private static Image CreateGauge(string name, Transform parent, Vector2 anchoredPosition, Vector2 size,
                                     Color color, Vector2 pivot)
    {
        GameObject background = CreateRect(name + "Background", parent, pivot, pivot, anchoredPosition, size, pivot);
        Image bg = background.AddComponent<Image>();
        bg.color = new Color(0.02f, 0.03f, 0.05f, 0.9f);
        GameObject fillObject = CreateRect(name, background.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image fill = fillObject.AddComponent<Image>();
        fill.color = color;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = 0;
        fill.fillAmount = 1f;
        return fill;
    }

    private static TextMeshProUGUI CreateText(string name, Transform parent, TMP_FontAsset font, float size,
                                               TextAlignmentOptions alignment, Vector2 anchoredPosition,
                                               Vector2 dimensions, Vector2 pivot)
    {
        GameObject textObject = CreateRect(name, parent, pivot, pivot, anchoredPosition, dimensions, pivot);
        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.fontSize = size;
        text.color = new Color(0.92f, 0.97f, 1f, 1f);
        text.alignment = alignment;
        text.raycastTarget = false;
        text.text = name;
        return text;
    }

    private static Image CreateImage(string name, Transform parent, Color color, Vector2 anchoredPosition,
                                     Vector2 dimensions, Vector2 pivot)
    {
        GameObject imageObject = CreateRect(name, parent, pivot, pivot, anchoredPosition, dimensions, pivot);
        Image image = imageObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static Button CreateButton(string name, Transform parent, TMP_FontAsset font, string label, Vector2 position)
    {
        GameObject buttonObject = CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                             position, new Vector2(270f, 48f), new Vector2(0.5f, 0.5f));
        Image image = buttonObject.AddComponent<Image>();
        image.color = new Color(0.08f, 0.42f, 0.52f, 0.95f);
        Button button = buttonObject.AddComponent<Button>();
        TextMeshProUGUI text = CreateText("Label", buttonObject.transform, font, 21f, TextAlignmentOptions.Center,
                                          Vector2.zero, new Vector2(250f, 42f), new Vector2(0.5f, 0.5f));
        text.text = label;
        return button;
    }

    private static GameObject CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
                                         Vector2 anchoredPosition, Vector2 size, Vector2 pivot = default)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
        return go;
    }

    private static void SetReference(SerializedObject serialized, string propertyName, UnityEngine.Object value)
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null) throw new MissingFieldException(serialized.targetObject.GetType().Name, propertyName);
        property.objectReferenceValue = value;
    }

    private static T RequireAsset<T>(string path) where T : UnityEngine.Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null) throw new InvalidOperationException($"Required asset missing: {path}");
        return asset;
    }

    private static Sprite RequireSprite(string guid, long localId)
    {
        string path = AssetDatabase.GUIDToAssetPath(guid);
        foreach (Sprite sprite in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>())
            if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(sprite, out string _, out long id) && id == localId)
                return sprite;
        throw new InvalidOperationException($"Required pixel sprite missing: {guid}:{localId}");
    }
}
#endif
