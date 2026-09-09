using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// DebugScene 전용 — 보스/캐릭터 스폰 컨트롤러.
/// OnGUI 방식으로 Canvas 없이 즉시 동작.
///
/// [씬 구성]
/// 1. 빈 오브젝트에 이 컴포넌트 부착
/// 2. CharacterRegistry / BossRegistry Inspector에 연결
/// 3. PlayerSpawnPoint / BossSpawnPoint Transform 연결
/// </summary>
public class DebugBossSpawner : MonoBehaviour
{
    [Header("레지스트리")]
    [SerializeField] private CharacterRegistry characterRegistry;
    [SerializeField] private BossRegistry      bossRegistry;

    [Header("스폰 포인트")]
    [SerializeField] private Transform playerSpawnPoint;
    [SerializeField] private Transform bossSpawnPoint;

    // 선택 인덱스
    private int _charIndex = 0;
    private int _bossIndex = 0;

    // 현재 스폰된 오브젝트
    private GameObject _spawnedPlayer;
    private GameObject _spawnedBoss;

    // GUI 스타일 (첫 OnGUI 호출 시 초기화)
    private GUIStyle _boxStyle;
    private GUIStyle _btnStyle;
    private GUIStyle _labelStyle;
    private bool     _stylesInit = false;

    // ── 부트스트랩 ─────────────────────────────────────────
    void Awake()
    {
        if (GameData.Instance == null)
        {
            var go = new GameObject("GameData_Debug");
            go.AddComponent<GameData>();
            Debug.Log("[DebugBossSpawner] GameData 임시 생성");
        }
    }

    void Start()
    {
        // 씬 시작 시 첫 번째 캐릭터(레이센) 자동 스폰
        SpawnPlayer();
    }

    // ── OnGUI ──────────────────────────────────────────────
    void OnGUI()
    {
        InitStyles();

        float panelW = 260f;
        float panelH = 340f;
        float x      = 10f;
        float y      = 10f;

        GUI.Box(new Rect(x, y, panelW, panelH), "", _boxStyle);

        float cy = y + 10f;

        GUI.Label(new Rect(x + 10, cy, panelW - 20, 24), "[ Debug Boss Spawner ]", _labelStyle);
        cy += 30f;

        // ── 캐릭터 선택 ──────────────────────────────────
        GUI.Label(new Rect(x + 10, cy, panelW - 20, 20), "캐릭터", _labelStyle);
        cy += 22f;

        DrawSelector(x, cy, panelW, CharacterCount, ref _charIndex, GetCharName);
        cy += 30f;

        if (GUI.Button(new Rect(x + 10, cy, 110, 28), "스폰", _btnStyle))
            SpawnPlayer();

        if (GUI.Button(new Rect(x + 130, cy, 110, 28), "삭제", _btnStyle))
            DeletePlayer();
        cy += 38f;

        // ── 보스 선택 ─────────────────────────────────────
        GUI.Label(new Rect(x + 10, cy, panelW - 20, 20), "보스", _labelStyle);
        cy += 22f;

        DrawSelector(x, cy, panelW, BossCount, ref _bossIndex, GetBossName);
        cy += 30f;

        if (GUI.Button(new Rect(x + 10, cy, 110, 28), "스폰", _btnStyle))
            SpawnBoss();

        if (GUI.Button(new Rect(x + 130, cy, 110, 28), "삭제", _btnStyle))
            DeleteBoss();
        cy += 38f;

        // ── 씬 재로드 ──────────────────────────────────────
        GUI.Label(new Rect(x + 10, cy, panelW - 20, 1), "", _labelStyle); // 구분선
        cy += 10f;

        if (GUI.Button(new Rect(x + 10, cy, 230, 30), "씬 재로드 (전체 리셋)", _btnStyle))
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // ── 셀렉터 공통 위젯 ───────────────────────────────────
    private void DrawSelector(float x, float y, float w, int count,
                              ref int index, System.Func<int, string> getName)
    {
        if (count == 0)
        {
            GUI.Label(new Rect(x + 10, y, w - 20, 26), "등록 없음", _labelStyle);
            return;
        }

        if (GUI.Button(new Rect(x + 10, y, 26, 26), "<", _btnStyle))
            index = (index - 1 + count) % count;

        GUI.Label(new Rect(x + 42, y, w - 90, 26), getName(index), _labelStyle);

        if (GUI.Button(new Rect(x + w - 44, y, 26, 26), ">", _btnStyle))
            index = (index + 1) % count;
    }

    // ── 스폰 / 삭제 ────────────────────────────────────────
    void SpawnPlayer()
    {
        DeletePlayer();

        if (GameData.Instance != null)
        {
            GameData.Instance.hasRunPlayerData = false;
            GameData.Instance.hasReisenCombatSnapshot = false;
        }

        GameObject prefab = GetCharPrefab(_charIndex);
        if (prefab == null) { Debug.LogWarning("[Debug] 캐릭터 프리팹 없음"); return; }

        Vector3 pos = playerSpawnPoint != null ? playerSpawnPoint.position : Vector3.zero;
        _spawnedPlayer = Instantiate(prefab, pos, Quaternion.identity);

        // GameData 캐릭터 타입 동기화
        if (GameData.Instance != null && characterRegistry != null
            && _charIndex < characterRegistry.entries.Length)
            GameData.Instance.selectedCharacter = characterRegistry.entries[_charIndex].characterType;

        PlayerRuntimeBootstrap.EnsureAndInitialize(_spawnedPlayer,
            GameData.Instance != null ? GameData.Instance.currentStage : 1);

        Debug.Log($"[Debug] 플레이어 스폰: {GetCharName(_charIndex)}");
    }

    void DeletePlayer()
    {
        if (_spawnedPlayer != null) Destroy(_spawnedPlayer);
        _spawnedPlayer = null;
    }

    void SpawnBoss()
    {
        DeleteBoss();

        GameObject prefab = GetBossPrefab(_bossIndex);
        if (prefab == null) { Debug.LogWarning("[Debug] 보스 프리팹 없음"); return; }

        Vector3 pos = bossSpawnPoint != null ? bossSpawnPoint.position : new Vector3(0, 2, 0);
        _spawnedBoss = Instantiate(prefab, pos, Quaternion.identity);
        Debug.Log($"[Debug] 보스 스폰: {GetBossName(_bossIndex)}");
    }

    void DeleteBoss()
    {
        if (_spawnedBoss != null) Destroy(_spawnedBoss);
        _spawnedBoss = null;
    }

    // ── 데이터 조회 헬퍼 ───────────────────────────────────
    private int CharacterCount
        => characterRegistry != null ? characterRegistry.entries.Length : 0;

    private int BossCount
        => bossRegistry != null ? bossRegistry.storyBosses.Count : 0;

    private string GetCharName(int i)
    {
        if (characterRegistry == null || i >= characterRegistry.entries.Length) return "?";
        var e = characterRegistry.entries[i];
        return string.IsNullOrEmpty(e.displayName) ? e.characterType.ToString() : e.displayName;
    }

    private string GetBossName(int i)
    {
        if (bossRegistry == null || i >= bossRegistry.storyBosses.Count) return "?";
        var prefab = bossRegistry.storyBosses[i].bossPrefab;
        return prefab != null ? prefab.name : $"Boss[{i}]";
    }

    private GameObject GetCharPrefab(int i)
    {
        if (characterRegistry == null || i >= characterRegistry.entries.Length) return null;
        return characterRegistry.entries[i].playerPrefab;
    }

    private GameObject GetBossPrefab(int i)
    {
        if (bossRegistry == null || i >= bossRegistry.storyBosses.Count) return null;
        return bossRegistry.storyBosses[i].bossPrefab;
    }

    // ── GUI 스타일 초기화 ───────────────────────────────────
    private void InitStyles()
    {
        if (_stylesInit) return;
        _stylesInit = true;

        _boxStyle = new GUIStyle(GUI.skin.box)
        {
            normal = { background = MakeTex(1, 1, new Color(0, 0, 0, 0.75f)) }
        };

        _btnStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold
        };

        _labelStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize  = 13,
            fontStyle = FontStyle.Bold,
            normal    = { textColor = Color.white }
        };
    }

    private static Texture2D MakeTex(int w, int h, Color col)
    {
        var tex = new Texture2D(w, h);
        tex.SetPixel(0, 0, col);
        tex.Apply();
        return tex;
    }
}
