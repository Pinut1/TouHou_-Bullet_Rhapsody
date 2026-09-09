using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

public class CombatValidationHUD : MonoBehaviour
{
    [Header("Player HUD")]
    [SerializeField] private HPDisplay healthDisplay;
    [SerializeField] private Image reloadGaugeFill;
    [SerializeField] private Image abilityGaugeFill;
    [SerializeField] private TextMeshProUGUI goldText;
    [SerializeField] private TextMeshProUGUI bombText;
    [SerializeField] private TextMeshProUGUI ammoText;
    [SerializeField] private TextMeshProUGUI reloadText;
    [SerializeField] private TextMeshProUGUI rollText;

    [Header("Boss HUD")]
    [SerializeField] private GameObject bossRoot;
    [SerializeField] private TextMeshProUGUI bossNameText;
    [SerializeField] private Image bossGaugeFill;

    [Header("Messages")]
    [SerializeField] private GameObject messagePanel;
    [SerializeField] private TextMeshProUGUI messageText;
    [SerializeField] private GameObject debugPanel;
    [SerializeField] private TextMeshProUGUI debugText;
    [SerializeField] private GameObject navigationRoot;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button reloadButton;

    private PlayerRuntimeBootstrap _player;
    private PlayerStats _stats;
    private PlayerInventory _inventory;
    private PlayerCombatKit _kit;
    private WeaponController _weapon;
    private PlayerController _controller;
    private Boss _boss;

    private void Awake()
    {
        if (debugPanel != null) debugPanel.SetActive(false);
        if (messagePanel != null) messagePanel.SetActive(false);
        if (navigationRoot != null) navigationRoot.SetActive(false);
    }

    public void BindPlayer(PlayerRuntimeBootstrap player)
    {
        _player = player;
        if (_player == null) return;
        _stats = _player.GetComponent<PlayerStats>();
        if (healthDisplay != null)
        {
            healthDisplay.playerStats = _stats;
            healthDisplay.UpdateHearts();
        }
        _inventory = _player.GetComponent<PlayerInventory>();
        _kit = _player.CombatKit;
        _weapon = _player.GetComponentInChildren<WeaponController>(true);
        _controller = _player.GetComponent<PlayerController>();
        RefreshPlayer();
    }

    public void BindBoss(Boss boss, string bossName)
    {
        _boss = boss;
        if (bossNameText != null) bossNameText.text = bossName;
        if (bossRoot != null) bossRoot.SetActive(boss != null);
        RefreshBoss();
    }

    public void HideBoss()
    {
        if (bossRoot != null) bossRoot.SetActive(false);
    }

    public void ShowPrompt(string message)
    {
        if (messagePanel != null) messagePanel.SetActive(true);
        if (messageText != null) messageText.text = message;
    }

    public void ShowBlockingMessage(string message) => ShowPrompt(message);

    public void ClearWorkshopMessages()
    {
        if (messagePanel != null) messagePanel.SetActive(false);
        if (navigationRoot != null) navigationRoot.SetActive(false);
    }

    public void ShowGameOver(string message) => ShowPrompt(message);

    public void ConfigureNavigation(UnityAction restart, UnityAction reload, bool showReload)
    {
        if (navigationRoot != null) navigationRoot.SetActive(true);
        if (restartButton != null)
        {
            restartButton.onClick.RemoveAllListeners();
            if (restart != null) restartButton.onClick.AddListener(restart);
        }
        if (reloadButton != null)
        {
            reloadButton.gameObject.SetActive(showReload);
            reloadButton.onClick.RemoveAllListeners();
            if (reload != null) reloadButton.onClick.AddListener(reload);
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F1) && debugPanel != null)
            debugPanel.SetActive(!debugPanel.activeSelf);
        RefreshPlayer();
        RefreshBoss();
        RefreshDebug();
    }

    private void RefreshPlayer()
    {
        if (_player == null) return;
        if (abilityGaugeFill != null && _kit != null)
            abilityGaugeFill.fillAmount = _kit.MaxGauge > 0f ? _kit.CurrentGauge / _kit.MaxGauge : 0f;
        if (goldText != null && _inventory != null) goldText.text = $"GOLD  {_inventory.Gold}";
        if (bombText != null && _inventory != null) bombText.text = $"BOMB  {_inventory.Bombs}/{_inventory.BombCapacity}";
        if (ammoText != null && _weapon != null)
        {
            int maxAmmo = _kit != null ? _kit.MaxAmmo : 0;
            ammoText.text = $"AMMO  {_weapon.currentAmmo}/{maxAmmo}";
        }
        if (reloadText != null && _weapon != null)
            reloadText.text = _weapon.isReloading ? $"RELOAD  {Mathf.RoundToInt(_weapon.reloadProgress * 100f)}%" : "RELOAD  READY";
        if (reloadGaugeFill != null && _weapon != null)
            reloadGaugeFill.fillAmount = _weapon.isReloading ? Mathf.Clamp01(_weapon.reloadProgress) : 0f;
        if (rollText != null && _controller != null)
            rollText.text = _controller.RollCooldownRemaining <= 0f
                ? "ROLL  READY"
                : $"ROLL  {_controller.RollCooldownRemaining:0.0}s";
    }

    private void RefreshBoss()
    {
        if (_boss == null || _boss.IsDead)
        {
            if (_boss != null) HideBoss();
            return;
        }
        if (bossGaugeFill == null) return;
        bossGaugeFill.fillAmount = _boss.IsSpellActive
            ? (_boss.CurrentSpellMaxHP > 0 ? (float)_boss.CurrentSpellHP / _boss.CurrentSpellMaxHP : 0f)
            : (_boss.maxHP > 0 ? (float)_boss.CurrentHP / _boss.maxHP : 0f);
    }

    private void RefreshDebug()
    {
        if (debugPanel == null || !debugPanel.activeSelf || debugText == null) return;
        CombatValidationFlow flow = FindFirstObjectByType<CombatValidationFlow>();
        debugText.text = flow == null
            ? "VALIDATION FLOW MISSING"
            : $"STATE  {flow.State}\nREWARD  {ValidationRuntimeContext.BossRewardCount}\nPORTAL  {flow.PortalSpawnCount}\nTRANSITION  {flow.TransitionCount}";
    }
}
