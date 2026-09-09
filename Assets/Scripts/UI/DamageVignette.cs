using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class DamageVignette : MonoBehaviour
{
    public Image vignetteImage;
    public float flashDuration = 0.3f, maxAlpha = 0.4f;
    private PlayerStats _stats;
    private void OnEnable()
    {
        PlayerRuntimeBootstrap.PlayerReady += Bind;
        PlayerRuntimeBootstrap existing = FindFirstObjectByType<PlayerRuntimeBootstrap>();
        if (existing != null && existing.IsInitialized) Bind(existing);
        SetAlpha(0f);
    }
    private void OnDisable()
    {
        PlayerRuntimeBootstrap.PlayerReady -= Bind;
        if (_stats != null) _stats.DamageQueued -= TriggerFlash;
    }
    private void Bind(PlayerRuntimeBootstrap player)
    {
        if (_stats != null) _stats.DamageQueued -= TriggerFlash;
        _stats = player.GetComponent<PlayerStats>();
        if (_stats != null) _stats.DamageQueued += TriggerFlash;
    }
    private void TriggerFlash() { StopAllCoroutines(); StartCoroutine(Flash()); }
    private IEnumerator Flash()
    {
        float half = Mathf.Max(0.01f, flashDuration * 0.5f);
        for (float t = 0f; t < half; t += Time.unscaledDeltaTime) { SetAlpha(Mathf.Lerp(0f, maxAlpha, t / half)); yield return null; }
        for (float t = 0f; t < half; t += Time.unscaledDeltaTime) { SetAlpha(Mathf.Lerp(maxAlpha, 0f, t / half)); yield return null; }
        SetAlpha(0f);
    }
    private void SetAlpha(float value)
    {
        if (vignetteImage == null) vignetteImage = GetComponent<Image>();
        if (vignetteImage == null) return;
        Color color = vignetteImage.color; color.a = value; vignetteImage.color = color;
    }
}
