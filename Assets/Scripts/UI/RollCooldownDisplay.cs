using TMPro;
using UnityEngine;

public class RollCooldownDisplay : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI label;
    private PlayerController _controller;
    private CanvasGroup _visibility;
    private void Awake()
    {
        if (label == null) label = GetComponent<TextMeshProUGUI>();
        _visibility = GetComponent<CanvasGroup>();
        if (_visibility == null) _visibility = gameObject.AddComponent<CanvasGroup>();
    }
    private void OnEnable()
    {
        PlayerRuntimeBootstrap.PlayerReady += Bind;
        PlayerRuntimeBootstrap.PlayerUnavailable += Unbind;
        PlayerRuntimeBootstrap existing = FindFirstObjectByType<PlayerRuntimeBootstrap>();
        if (existing != null && existing.IsInitialized) Bind(existing);
    }
    private void OnDisable()
    {
        PlayerRuntimeBootstrap.PlayerReady -= Bind;
        PlayerRuntimeBootstrap.PlayerUnavailable -= Unbind;
        if (_controller != null) _controller.RollCooldownChanged -= Refresh;
    }
    private void Bind(PlayerRuntimeBootstrap player)
    {
        if (_controller != null) _controller.RollCooldownChanged -= Refresh;
        _controller = player.GetComponent<PlayerController>();
        if (_controller != null) { _controller.RollCooldownChanged += Refresh; Refresh(_controller.RollCooldownRemaining, _controller.rollCooldown); }
        SetVisible(player.IsReisen);
    }
    private void Unbind(PlayerRuntimeBootstrap player)
    {
        if (_controller == null || _controller.gameObject != player.gameObject) return;
        _controller.RollCooldownChanged -= Refresh;
        _controller = null;
        SetVisible(false);
    }
    private void SetVisible(bool visible)
    {
        if (_visibility == null) _visibility = GetComponent<CanvasGroup>();
        if (_visibility == null) _visibility = gameObject.AddComponent<CanvasGroup>();
        _visibility.alpha = visible ? 1f : 0f;
        _visibility.interactable = visible;
        _visibility.blocksRaycasts = visible;
    }
    private void Refresh(float remaining, float duration)
    {
        if (label != null) label.text = remaining > 0f ? $"ROLL {remaining:0.0}s" : "ROLL READY";
    }
}
