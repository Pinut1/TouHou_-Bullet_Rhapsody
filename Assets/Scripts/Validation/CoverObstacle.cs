using UnityEngine;

/// <summary>
/// Marks non-destructible room cover. The solid collider remains unchanged while
/// only the artwork fades when the player passes behind it.
/// </summary>
public sealed class CoverObstacle : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float fadeHalfWidth = 1f;
    [SerializeField, Min(0.1f)] private float fadeBehindDepth = 1.35f;
    [SerializeField, Range(0.1f, 1f)] private float fadedAlpha = 0.38f;

    public bool IsFaded { get; private set; }

    private SpriteRenderer[] _renderers;
    private Color[] _baseColors;
    private Transform _player;

    public void ConfigureFade(float halfWidth, float behindDepth, float alpha)
    {
        fadeHalfWidth = Mathf.Max(0.1f, halfWidth);
        fadeBehindDepth = Mathf.Max(0.1f, behindDepth);
        fadedAlpha = Mathf.Clamp(alpha, 0.1f, 1f);
    }

    private void Awake()
    {
        CacheVisuals();
    }

    private void OnEnable()
    {
        if (_renderers == null || _renderers.Length == 0) CacheVisuals();
        SetFaded(false);
    }

    private void Update()
    {
        if (_player == null)
        {
            GameObject playerObject = GameObject.FindWithTag("Player");
            _player = playerObject != null ? playerObject.transform : null;
        }

        bool shouldFade = false;
        if (_player != null)
        {
            Vector2 delta = _player.position - transform.position;
            shouldFade = Mathf.Abs(delta.x) <= fadeHalfWidth &&
                         delta.y >= 0f && delta.y <= fadeBehindDepth;
        }
        SetFaded(shouldFade);
    }

    private void OnDisable()
    {
        SetFaded(false);
        _player = null;
    }

    private void CacheVisuals()
    {
        _renderers = GetComponentsInChildren<SpriteRenderer>(true);
        _baseColors = new Color[_renderers.Length];
        for (int i = 0; i < _renderers.Length; i++) _baseColors[i] = _renderers[i].color;
    }

    private void SetFaded(bool faded)
    {
        if (_renderers == null || _baseColors == null) return;
        if (IsFaded == faded && _renderers.Length == _baseColors.Length) return;
        IsFaded = faded;
        for (int i = 0; i < _renderers.Length && i < _baseColors.Length; i++)
        {
            Color color = _baseColors[i];
            color.a *= faded ? fadedAlpha : 1f;
            _renderers[i].color = color;
        }
    }
}
