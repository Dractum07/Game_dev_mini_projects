using UnityEngine;

// Moves the GunHolder so the weapon feels alive: aim down sights (right mouse), sway when looking around,
// bob when walking, kick on every shot, dip out of view while reloading and raise when a gun is equipped.
// OBSERVER PATTERN - Observer: listens to Gun.OnShot and Gun.OnReloadStarted, so the gun itself
// no longer needs its own recoil and reload coroutines.
public class WeaponMotion : MonoBehaviour
{
    [Header("References")]
    public PlayerShooting playerShooting;
    public PlayerMovement playerMovement;
    public PlayerLook playerLook;
    public WeaponAttachments weaponAttachments;
    public Camera cam;

    [Header("Hip Pose (used when no gun is held)")]
    public Vector3 hipPosition = new Vector3(0.28f, -0.24f, 0.32f);
    public Vector3 hipRotation = new Vector3(0f, 90f, 0f);

    [Header("Aim Down Sights")]
    public float aimSpeed = 7f;           // 1 / seconds to fully aim in
    public float aimFOV = 55f;
    public float scopeFOV = 35f;          // used when the Scope attachment is on

    [Header("Sway")]
    public float swayAmount = 0.0006f;    // metres per pixel of mouse movement
    public float swayRotation = 0.06f;    // degrees per pixel of mouse movement
    public float maxSway = 0.04f;
    public float maxSwayRotation = 4f;
    public float swaySmooth = 10f;

    [Header("Walk Bob")]
    public float bobFrequency = 10f;
    public float bobAmount = 0.012f;

    [Header("Recoil")]
    public float recoilSnappiness = 22f;
    public float recoilReturnSpeed = 9f;

    [Header("Reload / Equip")]
    public Vector3 reloadPositionOffset = new Vector3(0.02f, -0.12f, -0.04f);
    public Vector3 reloadRotationOffset = new Vector3(18f, -10f, -35f);
    public float equipTime = 0.35f;

    private float hipFOV;
    private float aimAmount;
    private Vector3 swayPos;
    private Vector3 swayRot;
    private float bobTimer;
    private float bobWeight;
    private Vector3 recoilTargetPos, recoilPos;
    private Vector3 recoilTargetRot, recoilRot;
    private float reloadTimer, reloadDuration;
    private float equipTimer;
    private Rigidbody playerBody;
    private Gun lastGun;

    void OnEnable()
    {
        Gun.OnShot += HandleShot;
        Gun.OnReloadStarted += HandleReloadStarted;
    }

    void OnDisable()
    {
        Gun.OnShot -= HandleShot;
        Gun.OnReloadStarted -= HandleReloadStarted;
    }

    void Start()
    {
        hipFOV = cam.fieldOfView;
        playerBody = playerMovement.GetComponent<Rigidbody>();
        transform.localPosition = hipPosition;
        transform.localRotation = Quaternion.Euler(hipRotation);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        Gun gun = playerShooting.gun;

        // A new gun was picked up: play the raise animation
        if (!ReferenceEquals(gun, lastGun))
        {
            lastGun = gun;
            equipTimer = gun != null ? equipTime : 0f;
            reloadTimer = 0f;
        }

        bool reloading = reloadTimer > 0f;

        // ---------- Aim down sights ----------
        float aimTarget = playerShooting.IsAiming && !reloading ? 1f : 0f;
        aimAmount = Mathf.MoveTowards(aimAmount, aimTarget, aimSpeed * dt);
        float aim = Mathf.SmoothStep(0f, 1f, aimAmount);

        // Each gun has its own poses (a pistol is held further out than a rifle)
        Vector3 gunHipPosition = gun != null ? gun.hipPosition : hipPosition;
        Vector3 aimPosition = gun != null ? gun.aimPosition : hipPosition;
        Vector3 basePosition = Vector3.Lerp(gunHipPosition, aimPosition, aim);

        float zoomFOV = weaponAttachments != null && weaponAttachments.hasScope ? scopeFOV : aimFOV;
        cam.fieldOfView = Mathf.Lerp(hipFOV, zoomFOV, aim);

        // Aiming steadies the gun
        float steadiness = Mathf.Lerp(1f, 0.15f, aim);

        // ---------- Sway (gun lags behind the mouse) ----------
        Vector2 look = playerLook.LookInput;
        Vector3 targetSwayPos = new Vector3(
            Mathf.Clamp(-look.x * swayAmount, -maxSway, maxSway),
            Mathf.Clamp(-look.y * swayAmount, -maxSway, maxSway),
            0f);
        Vector3 targetSwayRot = new Vector3(
            Mathf.Clamp(look.y * swayRotation, -maxSwayRotation, maxSwayRotation),
            Mathf.Clamp(-look.x * swayRotation, -maxSwayRotation, maxSwayRotation),
            Mathf.Clamp(look.x * swayRotation, -maxSwayRotation, maxSwayRotation));
        swayPos = Vector3.Lerp(swayPos, targetSwayPos, swaySmooth * dt);
        swayRot = Vector3.Lerp(swayRot, targetSwayRot, swaySmooth * dt);

        // ---------- Walk bob (figure-eight) ----------
        Vector3 flatVelocity = playerBody.linearVelocity;
        flatVelocity.y = 0f;
        float targetBobWeight = playerMovement.IsGrounded ? Mathf.Clamp01(flatVelocity.magnitude / playerMovement.moveSpeed) : 0f;
        bobWeight = Mathf.Lerp(bobWeight, targetBobWeight, 8f * dt);
        bobTimer += dt * bobFrequency * bobWeight;
        Vector3 bob = new Vector3(Mathf.Sin(bobTimer) * bobAmount, Mathf.Sin(bobTimer * 2f) * bobAmount * 0.6f, 0f) * bobWeight;

        // ---------- Recoil (target snaps away, then springs back) ----------
        recoilTargetPos = Vector3.Lerp(recoilTargetPos, Vector3.zero, recoilReturnSpeed * dt);
        recoilTargetRot = Vector3.Lerp(recoilTargetRot, Vector3.zero, recoilReturnSpeed * dt);
        recoilPos = Vector3.Lerp(recoilPos, recoilTargetPos, recoilSnappiness * dt);
        recoilRot = Vector3.Lerp(recoilRot, recoilTargetRot, recoilSnappiness * dt);

        // ---------- Reload (dip down and tilt, hold, come back) ----------
        float reloadWeight = 0f;
        if (reloading)
        {
            reloadTimer -= dt;
            float progress = 1f - Mathf.Clamp01(reloadTimer / reloadDuration);
            reloadWeight = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min(progress, 1f - progress) * 4f));
        }

        // ---------- Equip (raise from below) ----------
        float equipWeight = 0f;
        if (equipTimer > 0f)
        {
            equipTimer -= dt;
            equipWeight = Mathf.SmoothStep(0f, 1f, equipTimer / equipTime);
        }

        transform.localPosition = basePosition
            + (swayPos + bob) * steadiness
            + recoilPos
            + reloadPositionOffset * reloadWeight
            + new Vector3(0f, -0.25f, -0.05f) * equipWeight;

        Vector3 offsetRotation = swayRot * steadiness
            + recoilRot
            + reloadRotationOffset * reloadWeight
            + new Vector3(35f, 0f, -10f) * equipWeight;

        // Offsets are applied in camera space, on top of the holder's base rotation
        transform.localRotation = Quaternion.Euler(offsetRotation) * Quaternion.Euler(hipRotation);
    }

    void HandleShot(Gun gun)
    {
        float scale = playerShooting.IsAiming ? 0.5f : 1f;

        // Kick back towards the camera and flip the barrel up, with a little random side wobble
        recoilTargetPos += new Vector3(0f, 0.004f, -gun.recoilDistance) * scale;
        recoilTargetRot += new Vector3(
            -gun.recoilAngle,
            Random.Range(-0.3f, 0.3f) * gun.recoilAngle,
            Random.Range(-0.6f, 0.6f) * gun.recoilAngle) * scale;
    }

    void HandleReloadStarted(float duration)
    {
        reloadDuration = Mathf.Max(0.01f, duration);
        reloadTimer = reloadDuration;
    }
}
