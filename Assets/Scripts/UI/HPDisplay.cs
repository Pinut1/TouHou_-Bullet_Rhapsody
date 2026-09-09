using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HPDisplay : MonoBehaviour
{
    public PlayerStats playerStats;
    public Sprite fullHeart, emptyHeart, armorHeart;
    public GameObject heartPrefab;
    public Transform heartParent;
    private readonly List<Image> _hearts = new();

    private void OnEnable()
    {
        PlayerRuntimeBootstrap.PlayerReady += OnPlayerReady;
        PlayerRuntimeBootstrap.PlayerUnavailable += OnPlayerUnavailable;
        PlayerRuntimeBootstrap existing = FindFirstObjectByType<PlayerRuntimeBootstrap>();
        if (existing != null && existing.IsInitialized) Bind(existing.GetComponent<PlayerStats>());
    }
    private void OnDisable()
    {
        PlayerRuntimeBootstrap.PlayerReady -= OnPlayerReady;
        PlayerRuntimeBootstrap.PlayerUnavailable -= OnPlayerUnavailable;
        Bind(null);
    }
    private void OnPlayerReady(PlayerRuntimeBootstrap player) => Bind(player.GetComponent<PlayerStats>());
    private void OnPlayerUnavailable(PlayerRuntimeBootstrap player) { if (playerStats == player.GetComponent<PlayerStats>()) Bind(null); }
    private void Bind(PlayerStats stats)
    {
        if (playerStats != null) { playerStats.HealthChanged -= OnHealthChanged; playerStats.ArmorChanged -= OnArmorChanged; }
        playerStats = stats;
        if (stats == null) return;
        stats.HealthChanged += OnHealthChanged;
        stats.ArmorChanged += OnArmorChanged;
        Refresh(stats.currentHP, stats.maxHP, stats.currentArmor);
    }
    private void OnHealthChanged(int hp, int max) => Refresh(hp, max, playerStats != null ? playerStats.currentArmor : 0);
    private void OnArmorChanged(int armor, int max) => Refresh(playerStats != null ? playerStats.currentHP : 0, playerStats != null ? playerStats.maxHP : 0, armor);
    public void UpdateHearts() { if (playerStats != null) Refresh(playerStats.currentHP, playerStats.maxHP, playerStats.currentArmor); }
    private void Refresh(int hp, int maxHP, int armor)
    {
        if (heartParent == null || heartPrefab == null) return;
        int required = Mathf.Max(0, maxHP + armor);
        while (_hearts.Count < required)
        {
            GameObject heart = Instantiate(heartPrefab, heartParent);
            Image image = heart.GetComponent<Image>();
            if (image == null) image = heart.AddComponent<Image>();
            _hearts.Add(image);
        }
        while (_hearts.Count > required)
        {
            int last = _hearts.Count - 1;
            Destroy(_hearts[last].gameObject);
            _hearts.RemoveAt(last);
        }
        for (int i = 0; i < maxHP; i++) _hearts[i].sprite = i < hp ? fullHeart : emptyHeart;
        for (int i = 0; i < armor; i++) _hearts[maxHP + i].sprite = armorHeart;
    }
}
