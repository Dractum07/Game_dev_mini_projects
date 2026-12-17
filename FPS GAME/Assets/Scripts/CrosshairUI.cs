using UnityEngine;
using UnityEngine.UI;

// A four-line crosshair whose gap shows the gun's real spread (so the Scope attachment visibly tightens it),
// widens while firing or moving, and fades out while aiming down the sights.
// OBSERVER PATTERN - Observer: kicks on Gun.OnShot, shows a hit marker on Enemy.OnEnemyHit
// and a red kill marker on Enemy.OnEnemyDied.
public class CrosshairUI : MonoBehaviour
{
    [Header("References")]
    public PlayerShooting playerShooting;
    public Rigidbody playerBody;

    [Header("Crosshair")]
    public CanvasGroup crosshairGroup;
    public RectTransform top, bottom, left, right;
    public float lineLength = 12f;
    public float baseGap = 5f;
    public float gapPerBloom = 40f;     // pixels of gap per unit of bloom
    public float moveGap = 10f;
    public float shotKick = 7f;

    [Header("Hit Marker")]
    public CanvasGroup hitMarker;
    public Image[] hitMarkerLines;
    public Color hitColor = Color.white;
    public Color killColor = new Color(1f, 0.3f, 0.25f);

    private float kick;
    private float gap;
    private float hitTimer;
    private float hitDuration = 0.25f;

    void OnEnable()
    {
        Gun.OnShot += HandleShot;
        Enemy.OnEnemyHit += HandleEnemyHit;
        Enemy.OnEnemyDied += HandleEnemyDied;
    }

    void OnDisable()
    {
        Gun.OnShot -= HandleShot;
        Enemy.OnEnemyHit -= HandleEnemyHit;
        Enemy.OnEnemyDied -= HandleEnemyDied;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        Gun gun = playerShooting.gun;

        // ---------- Spread ----------
        float bloom = gun != null ? gun.Stats.Bloom : 0.3f;

        Vector3 flatVelocity = playerBody.linearVelocity;
        flatVelocity.y = 0f;
        float moving = Mathf.Clamp01(flatVelocity.magnitude / 5f);

        kick = Mathf.Lerp(kick, 0f, 10f * dt);
        float targetGap = baseGap + bloom * gapPerBloom + moving * moveGap + kick;
        gap = Mathf.Lerp(gap, targetGap, 18f * dt);

        float offset = gap + lineLength * 0.5f;
        top.anchoredPosition = new Vector2(0f, offset);
        bottom.anchoredPosition = new Vector2(0f, -offset);
        left.anchoredPosition = new Vector2(-offset, 0f);
        right.anchoredPosition = new Vector2(offset, 0f);

        // Aiming down the sights hides the crosshair
        float targetAlpha = playerShooting.IsAiming ? 0f : 1f;
        crosshairGroup.alpha = Mathf.MoveTowards(crosshairGroup.alpha, targetAlpha, 8f * dt);

        // ---------- Hit marker ----------
        if (hitTimer > 0f)
        {
            hitTimer -= dt;
            float t = Mathf.Clamp01(hitTimer / hitDuration);
            hitMarker.alpha = t;
            hitMarker.transform.localScale = Vector3.one * Mathf.Lerp(1f, 1.35f, t);
        }
        else
        {
            hitMarker.alpha = 0f;
        }
    }

    void HandleShot(Gun gun)
    {
        kick += shotKick;
    }

    void HandleEnemyHit(Enemy enemy)
    {
        ShowHitMarker(hitColor, 0.25f);
    }

    void HandleEnemyDied(Enemy enemy)
    {
        ShowHitMarker(killColor, 0.45f);
    }

    void ShowHitMarker(Color color, float duration)
    {
        foreach (Image line in hitMarkerLines)
        {
            line.color = color;
        }

        hitDuration = duration;
        hitTimer = duration;
    }
}
