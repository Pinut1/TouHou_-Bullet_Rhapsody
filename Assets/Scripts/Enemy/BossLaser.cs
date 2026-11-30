using UnityEngine;
using System.Collections;

/// <summary>
/// 보스 전용 레이저 — 경고 점멸 → 활성(데미지) → 소멸
///
/// ── 흐름 ─────────────────────────────────────────
///   var laser = BossLaser.Create(pivotTransform, damage: 1);
///   laser.SetAngle(angle);
///   yield return StartCoroutine(laser.PlayWarning(warnDuration));
///   laser.Activate();
///   // 매 프레임 laser.SetAngle(newAngle) 로 회전
///   laser.Deactivate();
///   Destroy(laser.gameObject);
///
/// ── 구현 ─────────────────────────────────────────
/// - LineRenderer 런타임 생성 (프리팹 불필요)
/// - RayCast로 Wall 레이어에 충돌 시 길이 자동 축소
/// - Active 상태에서 레이 경로에 Player 태그 오브젝트 감지 시
///   IDamageable.TakeDamage 호출 (damageInterval 간격 연속 히트)
/// </summary>
public class BossLaser : MonoBehaviour
{
    [Header("길이")]
    public float  maxLength     = 30f;
    public string wallLayerName = "Wall";

    [Header("시각")]
    public Color warningColor = new Color(1f, 0.15f, 0.15f, 0.85f);
    public Color activeColor  = new Color(0.7f, 0.95f, 1f, 1f);
    public float warningWidth = 0.08f;
    public float activeWidth  = 0.45f;
    public float blinkHz      = 7f;

    [Header("데미지")]
    public int   damage         = 1;
    public float damageInterval = 0.25f;
    public float hitForgiveness = 0.35f; // 레이 히트 시 시각 폭보다 약간 좁은 판정

    // Runtime
    private LineRenderer line;
    private Transform    pivot;
    private float        currentAngle;
    private bool         isActive;
    private float        damageCooldown;
    private int          wallMask;

    // 데미지 틱마다 CircleCastAll이 배열을 새로 할당하면 GC 스파이크 → 프레임 드랍.
    // 공유 버퍼 + ContactFilter2D 논알록 캐스트로 대체 (동시 히트 16개면 충분)
    private static readonly RaycastHit2D[] _hitBuffer = new RaycastHit2D[16];
    private ContactFilter2D _hitFilter;

    // ─────────────────────────────────────────────
    //  Factory
    // ─────────────────────────────────────────────
    public static BossLaser Create(Transform pivotTransform, int damage = 1)
    {
        var go = new GameObject("BossLaser");
        go.transform.position = pivotTransform.position;

        var laser = go.AddComponent<BossLaser>();
        laser.pivot  = pivotTransform;
        laser.damage = damage;
        return laser;
    }

    // ─────────────────────────────────────────────
    //  Init
    // ─────────────────────────────────────────────
    private Material _mat;

    void Awake()
    {
        wallMask = LayerMask.GetMask(wallLayerName);

        // 기존 CircleCastAll(필터 없음)과 동일한 대상 범위 유지
        _hitFilter = new ContactFilter2D { useTriggers = Physics2D.queriesHitTriggers };
        _hitFilter.SetLayerMask(Physics2D.DefaultRaycastLayers);

        line               = gameObject.AddComponent<LineRenderer>();

        // 빌드에서 셰이더가 스트리핑되면 Shader.Find가 null 반환 → 크래시 방지
        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            _mat          = new Material(shader);
            line.material = _mat;
        }
        else
        {
            Debug.LogError("[BossLaser] 'Sprites/Default' 셰이더 없음 — " +
                           "Always Included Shaders에 등록 필요. 기본 머티리얼로 표시됩니다.");
        }

        line.positionCount = 2;
        line.useWorldSpace = true;
        line.sortingOrder  = 10;
        ApplyWarningStyle();
    }

    void OnDestroy()
    {
        // 런타임 생성 머티리얼은 자동 해제되지 않음 — 누수 방지
        if (_mat != null) Destroy(_mat);
    }

    private void ApplyWarningStyle()
    {
        line.startWidth = warningWidth;
        line.endWidth   = warningWidth;
        line.startColor = warningColor;
        line.endColor   = warningColor;
    }

    private void ApplyActiveStyle()
    {
        line.startWidth = activeWidth;
        line.endWidth   = activeWidth;
        line.startColor = activeColor;
        line.endColor   = activeColor;
    }

    // ─────────────────────────────────────────────
    //  Public API
    // ─────────────────────────────────────────────
    public void SetAngle(float deg)
    {
        currentAngle = deg;
        UpdateLineEnds();
    }

    public IEnumerator PlayWarning(float duration)
    {
        isActive = false;
        ApplyWarningStyle();

        float elapsed = 0f;
        while (elapsed < duration)
        {
            // 사인파 알파 점멸 — 0.2 ~ 1.0
            float a    = 0.2f + 0.8f * Mathf.Abs(Mathf.Sin(elapsed * Mathf.PI * blinkHz));
            var   c    = warningColor; c.a = warningColor.a * a;
            line.startColor = c;
            line.endColor   = c;
            UpdateLineEnds();

            elapsed += Time.deltaTime;
            yield return null;
        }
    }

    public void Activate()
    {
        isActive       = true;
        damageCooldown = 0f;
        ApplyActiveStyle();
        UpdateLineEnds();
    }

    public void Deactivate()
    {
        isActive     = false;
        line.enabled = false;
    }

    // ─────────────────────────────────────────────
    //  Update — 라인 동기화 + 데미지 판정
    // ─────────────────────────────────────────────
    void Update()
    {
        if (pivot == null)
        {
            Destroy(gameObject);
            return;
        }

        UpdateLineEnds();

        if (!isActive) return;

        damageCooldown -= Time.deltaTime;
        if (damageCooldown > 0f) return;

        Vector2 origin = pivot.position;
        Vector2 dir    = AngleToDir(currentAngle);
        float   length = GetRayLength(origin, dir);

        // 플레이어 충돌 판정 — CircleCast로 시각 폭의 40% 판정 폭 적용
        int hitCount = Physics2D.CircleCast(
            origin, activeWidth * hitForgiveness, dir, _hitFilter, _hitBuffer, length);

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit2D h = _hitBuffer[i];
            if (h.collider == null) continue;
            if (!h.collider.CompareTag("Player")) continue;
            if (h.collider.TryGetComponent<IDamageable>(out var dmg))
            {
                dmg.TakeDamage(damage);
                damageCooldown = damageInterval;
                break;
            }
        }
    }

    // ─────────────────────────────────────────────
    //  Helpers
    // ─────────────────────────────────────────────
    private void UpdateLineEnds()
    {
        if (pivot == null || line == null) return;

        Vector2 origin = pivot.position;
        Vector2 dir    = AngleToDir(currentAngle);
        float   length = GetRayLength(origin, dir);

        line.SetPosition(0, origin);
        line.SetPosition(1, origin + dir * length);
    }

    private float GetRayLength(Vector2 origin, Vector2 dir)
    {
        RaycastHit2D wallHit = Physics2D.Raycast(origin, dir, maxLength, wallMask);
        return wallHit.collider != null ? wallHit.distance : maxLength;
    }

    private static Vector2 AngleToDir(float deg)
        => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));
}
