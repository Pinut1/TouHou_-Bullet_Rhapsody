using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 홍마관 3면 메이링 에셋을 만든다 (있으면 값만 갱신).
///  - 임시 스프라이트(인게임·스탠딩): 진짜 그림이 오면 같은 경로의 PNG만 덮어쓰면 된다
///  - 무지개 탄 프리팹 7색 × 2종(타원·큰 구슬): bulletNew1 시트의 다른 색 칸을 쓴 기존 탄 프리팹 복사본
///  - Meiling_0 프리팹(치르노 프리팹 복사 → Boss_Meiling), Meiling_Data, BossRegistry 3면 항목·대사
/// 메뉴: Tools > Meiling > Build Assets / 배치: -executeMethod MeilingAssetBuilder.Build
/// </summary>
public static class MeilingAssetBuilder
{
    const string ArtDir      = "Assets/Image/Character/Meiling";
    const string SpritePath  = ArtDir + "/Meiling_Placeholder.png";
    const string StandPath   = ArtDir + "/Meiling_Standing_Placeholder.png";
    // AI 생성 일러스트 (NovelAI V5, 배경 제거) — 없으면 임시 그림으로 대체
    const string NormalPath  = ArtDir + "/Meiling_Normal.png";
    const string PanicPath   = ArtDir + "/Meiling_Panic.png";
    const string FlowerPath  = ArtDir + "/Meiling_Spell_Flower.png";
    const string TyphoonPath = ArtDir + "/Meiling_Spell_Typhoon.png";
    const string BulletDir   = "Assets/Prefabs/EnemyBullet/Meiling";
    const string SheetPath   = "Assets/Prefabs/bulletNew1.png";
    const string EllipseBase = "Assets/Prefabs/EnemyBullet/Enemy_BlueBullet_01.prefab";
    const string OrbBase     = "Assets/Prefabs/EnemyBullet/Enemy_Purple_Bullet_01.prefab";
    const string CirnoPrefab = "Assets/Prefabs/Bullet/Enemy/Cirno_0.prefab";
    const string BossPrefab  = "Assets/Prefabs/Enemy/Meiling_0.prefab";
    const string DataPath    = "Assets/Scriptble Object/Meiling_Data.asset";
    const string CirnoData   = "Assets/Scriptble Object/Cirno_Data.asset";
    const string Registry    = "Assets/Scriptble Object/BossRegistry.asset";
    const int    Stage       = 3;

    // 빨주노초하파보 — bulletNew1 시트의 칸 이름
    static readonly string[] ColorNames = { "Red", "Orange", "Yellow", "Green", "Cyan", "Blue", "Violet" };
    static readonly string[] EllipseCells = { "bulletNew1_4", "bulletNew1_24", "bulletNew1_21", "bulletNew1_17", "bulletNew1_14", "bulletNew1_12", "bulletNew1_8" };
    static readonly string[] OrbCells     = { "bulletNew1_3", "bulletNew1_34", "bulletNew1_30", "bulletNew1_27", "bulletNew1_20", "bulletNew1_13", "bulletNew1_7" };

    [MenuItem("Tools/Meiling/Build Assets")]
    public static void Build()
    {
        Directory.CreateDirectory(ArtDir);
        Directory.CreateDirectory(BulletDir);

        var sprite = PlaceholderSprite(SpritePath, 64, 96, 320f);
        var stand  = PlaceholderSprite(StandPath, 300, 450, 100f);
        var normal  = IllustrationSprite(NormalPath)  ?? stand;
        var panic   = IllustrationSprite(PanicPath)   ?? normal;
        var flower  = IllustrationSprite(FlowerPath);
        var typhoon = IllustrationSprite(TyphoonPath) ?? flower;

        var sheet = AssetDatabase.LoadAllAssetsAtPath(SheetPath).OfType<Sprite>().ToDictionary(s => s.name);
        var rainbow = Enumerable.Range(0, 7).Select(i => BulletVariant(EllipseBase, $"Meiling_Rainbow_{i}_{ColorNames[i]}", sheet[EllipseCells[i]])).ToArray();
        var orbs    = Enumerable.Range(0, 7).Select(i => BulletVariant(OrbBase, $"Meiling_Orb_{i}_{ColorNames[i]}", sheet[OrbCells[i]])).ToArray();

        var data = BuildData(sprite);
        var prefab = BuildPrefab(sprite, flower, typhoon, data, rainbow, orbs);
        RegisterStage(prefab, data, normal, panic);

        AssetDatabase.SaveAssets();
        Debug.Log($"[MeilingAssetBuilder] 메이링 에셋 생성 완료 (탄 {rainbow.Length + orbs.Length}종, 3면 등록)");
    }

    // ── 임시 그림: 빨간 머리 · 초록 옷 · 모자의 별 ─────────
    static Sprite PlaceholderSprite(string path, int w, int h, float ppu)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var clear = new Color(0, 0, 0, 0);
        var hair  = new Color(0.85f, 0.18f, 0.2f);
        var dress = new Color(0.2f, 0.62f, 0.38f);
        var skin  = new Color(1f, 0.87f, 0.77f);
        var star  = new Color(1f, 0.85f, 0.25f);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w - 0.5f, v = (y + 0.5f) / h;   // u: -0.5~0.5, v: 0(아래)~1(위)
                Color c = clear;
                if (v < 0.6f && Mathf.Abs(u) < 0.18f + (0.6f - v) * 0.45f) c = dress;          // 치마처럼 아래로 퍼지는 몸
                if (Ellipse(u, v, 0f, 0.7f, 0.26f, 0.17f)) c = hair;                            // 머리카락
                if (Ellipse(u, v, 0f, 0.68f, 0.16f, 0.11f)) c = skin;                           // 얼굴
                if (Ellipse(u, v, 0f, 0.86f, 0.22f, 0.07f)) c = dress;                          // 모자
                if (Ellipse(u, v, 0f, 0.87f, 0.05f, 0.035f)) c = star;                          // 모자의 별
                if (v < 0.55f && Mathf.Abs(u) < 0.03f) c = Color.Lerp(dress, Color.white, 0.5f); // 옷 가운데 선
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);

        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = ppu;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static bool Ellipse(float u, float v, float cu, float cv, float ru, float rv)
        => (u - cu) * (u - cu) / (ru * ru) + (v - cv) * (v - cv) / (rv * rv) <= 1f;

    // ── 탄: 기존 프리팹을 복사해 시트의 다른 색 칸으로 교체 ─
    static GameObject BulletVariant(string basePath, string name, Sprite cell)
    {
        string path = $"{BulletDir}/{name}.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) AssetDatabase.CopyAsset(basePath, path);
        var root = PrefabUtility.LoadPrefabContents(path);
        root.name = name;
        root.GetComponent<SpriteRenderer>().sprite = cell;
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    static BossData BuildData(Sprite sprite)
    {
        var data = AssetDatabase.LoadAssetAtPath<BossData>(DataPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<BossData>();
            AssetDatabase.CreateAsset(data, DataPath);
        }
        data.bossName = "홍 메이링";
        data.bossSprite = sprite;
        data.scoreValue = 80;
        // 메이링 BGM이 들어오기 전까지 치르노 BGM을 임시로 쓴다
        if (data.bossBGM == null) data.bossBGM = AssetDatabase.LoadAssetAtPath<BossData>(CirnoData)?.bossBGM;
        EditorUtility.SetDirty(data);
        return data;
    }

    // ── 보스 프리팹: 치르노 프리팹(충돌·물리·BGM 구성)을 복사해 컴포넌트만 바꾼다 ─
    // 1024x1024 일러스트를 스프라이트로 가져온다 (기존 치르노·루미아 일러스트와 같은 설정)
    static Sprite IllustrationSprite(string path)
    {
        if (!File.Exists(path)) return null;
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static GameObject BuildPrefab(Sprite sprite, Sprite flower, Sprite typhoon, BossData data, GameObject[] rainbow, GameObject[] orbs)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefab) == null) AssetDatabase.CopyAsset(CirnoPrefab, BossPrefab);
        var root = PrefabUtility.LoadPrefabContents(BossPrefab);
        root.name = "Meiling_0";

        GameObject warning = null;
        if (root.TryGetComponent(out Boss_Cirno cirno))
        {
            warning = (GameObject)new SerializedObject(cirno).FindProperty("warningCirclePrefab").objectReferenceValue;
            Object.DestroyImmediate(cirno, true);
        }
        // 치르노 애니메이터가 스프라이트를 덮어쓰지 않도록 제거
        if (root.TryGetComponent(out Animator animator)) Object.DestroyImmediate(animator, true);
        root.GetComponent<SpriteRenderer>().sprite = sprite;

        // 치르노 모양으로 찍힌 다각형 충돌체 대신 임시 그림에 맞는 캡슐
        if (root.TryGetComponent(out PolygonCollider2D poly))
        {
            bool trigger = poly.isTrigger;
            Object.DestroyImmediate(poly, true);
            var capsule = root.AddComponent<CapsuleCollider2D>();
            capsule.isTrigger = trigger;
            capsule.size = new Vector2(0.16f, 0.28f);
        }

        var boss = root.GetComponent<Boss_Meiling>() ?? root.AddComponent<Boss_Meiling>();
        var so = new SerializedObject(boss);
        so.FindProperty("maxHP").intValue = 1200;
        so.FindProperty("moveSpeed").floatValue = 2.4f;
        so.FindProperty("bossData").objectReferenceValue = data;
        var cards = so.FindProperty("spellCards");
        cards.arraySize = 2;
        // 일러스트가 없으면 null → 컷신은 오른쪽 아래 "Loading ..."만 띄움
        SetCard(cards.GetArrayElementAtIndex(0), "화부「방화현란」", 1200, flower);
        SetCard(cards.GetArrayElementAtIndex(1), "채부「극채태풍」", 1400, typhoon);
        SetArray(so.FindProperty("rainbowBullets"), rainbow);
        SetArray(so.FindProperty("orbBullets"), orbs);
        if (warning != null) so.FindProperty("warningCirclePrefab").objectReferenceValue = warning;
        so.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(root, BossPrefab);
        PrefabUtility.UnloadPrefabContents(root);
        return AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefab);
    }

    static void SetCard(SerializedProperty card, string name, int hp, Sprite illustration)
    {
        card.FindPropertyRelative("spellCardName").stringValue = name;
        card.FindPropertyRelative("spellCardHP").intValue = hp;
        card.FindPropertyRelative("displayTime").floatValue = 2f;
        card.FindPropertyRelative("spellCardIllustration").objectReferenceValue = illustration;
    }

    static void SetArray(SerializedProperty array, GameObject[] values)
    {
        array.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    // ── BossRegistry 3면: 대요정 임시 항목을 메이링으로 바꾸고 기본 대사를 넣는다 ─
    static void RegisterStage(GameObject prefab, BossData data, Sprite normal, Sprite panic)
    {
        var registry = AssetDatabase.LoadAssetAtPath<BossRegistry>(Registry);
        var entry = registry.storyBosses.FirstOrDefault(e => e.stage == Stage);
        if (entry == null)
        {
            entry = new BossRegistry.BossEntry { stage = Stage };
            registry.storyBosses.Add(entry);
        }
        entry.bossPrefab = prefab;
        entry.bossData = data;

        // 레이센 스탠딩은 앞 면 대사에서 가져온다
        Sprite reisen = registry.storyBosses
            .SelectMany(e => (e.dialogueByCharacter ?? new BossRegistry.CharacterDialogueSet[0]).SelectMany(set => set.lines ?? new DialogueLine[0]).Concat(e.defaultDialogue ?? new DialogueLine[0]))
            .FirstOrDefault(l => l.speakerName == "레이센" && l.characterSprite != null)?.characterSprite;

        DialogueLine M(string text, Sprite face = null) => new DialogueLine { speakerName = "메이링", characterSprite = face ?? normal, position = CharacterPosition.Right, text = text };
        DialogueLine R(string text) => new DialogueLine { speakerName = "레이센", characterSprite = reisen, position = CharacterPosition.Left, text = text };

        entry.dialogueByCharacter = new BossRegistry.CharacterDialogueSet[0];
        entry.defaultDialogue = new[]
        {
            M("멈추세요! 여기서부터는 홍마관입니다. 아가씨 허락 없이는 아무도 못 지나가요."),
            R("길 좀 물어보려던 건데... 문지기가 깨어 있었네?"),
            M("저, 저는 항상 깨어 있거든요! 존 거 아니에요!", panic),
            R("(볼에 베개 자국이 있는데...)"),
            M("어쨌든! 홍 메이링, 이 문을 지키겠습니다!"),
        };
        entry.defeatDialogueByCharacter = new BossRegistry.CharacterDialogueSet[0];
        entry.defaultDefeatDialogue = new[]
        {
            M("으으... 사쿠야 씨한테 또 혼나겠네...", panic),
            R("문은 내가 알아서 열고 갈게."),
        };
        EditorUtility.SetDirty(registry);
    }
}
