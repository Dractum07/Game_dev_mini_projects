using UnityEngine;
using UnityEngine.InputSystem;

// OBSERVER PATTERN - Observer (camera shake and recoil).
// Shakes the camera when PlayerHealth announces OnPlayerDamaged,
// instead of PlayerHealth calling PlayerLook.instance.AddShake() directly,
// and kicks the view up when any Gun announces OnShot.
public class PlayerLook : MonoBehaviour
{
    // Degrees turned per 100 pixels of mouse movement
    public float mouseSensitivity = 12f;
    public float aimSensitivityMultiplier = 0.6f;
    public Transform cam;

    [Header("Recoil")]
    public float recoilRecoverySpeed = 6f;

    // WeaponMotion reads this to sway the gun
    public Vector2 LookInput => lookInput;

    private float xRotation = 0f;
    private Vector2 lookInput;
    private Vector2 recoilOffset;   // x = yaw, y = pitch (degrees), settles back to zero

    private float shakeDuration = 0f;
    private float shakeMagnitude = 0.1f;
    private float shakeFadeSpeed = 1.5f;
    private Vector3 initialCamPos;

    private PlayerHealth playerHealth;
    private PlayerShooting playerShooting;

    void OnEnable()
    {
        playerHealth = GetComponent<PlayerHealth>();
        playerShooting = GetComponent<PlayerShooting>();

        playerHealth.OnPlayerDamaged += HandlePlayerDamaged;
        Gun.OnShot += HandleShot;
    }

    void OnDisable()
    {
        playerHealth.OnPlayerDamaged -= HandlePlayerDamaged;
        Gun.OnShot -= HandleShot;
    }

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        initialCamPos = cam.localPosition;
    }

    void Update()
    {
        HandleMouseLook();
        HandleShake();
    }

    // Called by PlayerInput (Send Messages) when the "Look" action changes
    public void OnLook(InputValue value)
    {
        lookInput = value.Get<Vector2>();
    }

    void HandleMouseLook()
    {
        // Paused or game over: don't turn
        if (Time.timeScale == 0f) return;

        // Mouse delta is already "per frame", so it is not multiplied by Time.deltaTime
        // (that made the turn speed change with the frame rate)
        float sensitivity = mouseSensitivity * 0.01f;
        if (playerShooting != null && playerShooting.IsAiming)
        {
            sensitivity *= aimSensitivityMultiplier;
        }

        float mouseX = lookInput.x * sensitivity;
        float mouseY = lookInput.y * sensitivity;

        // Vertical look (camera only), clamped so we can't look past straight up/down
        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);

        // Recoil sits on top of where we aim and settles back by itself
        recoilOffset = Vector2.Lerp(recoilOffset, Vector2.zero, recoilRecoverySpeed * Time.deltaTime);
        float pitch = Mathf.Clamp(xRotation - recoilOffset.y, -90f, 90f);
        cam.localRotation = Quaternion.Euler(pitch, recoilOffset.x, 0f);

        // Horizontal look (whole player body)
        transform.Rotate(Vector3.up * mouseX);
    }

    void HandleShot(Gun gun)
    {
        float kick = gun.cameraKick * (playerShooting.IsAiming ? 0.6f : 1f);
        recoilOffset += new Vector2(Random.Range(-0.35f, 0.35f) * kick, kick);
    }

    void HandlePlayerDamaged(int damage)
    {
        AddShake(0.1f, 0.25f);
    }

    void HandleShake()
    {
        if (shakeDuration > 0)
        {
            cam.localPosition = initialCamPos + Random.insideUnitSphere * shakeMagnitude;
            shakeDuration -= Time.deltaTime * shakeFadeSpeed;
        }
        else
        {
            cam.localPosition = initialCamPos;
        }
    }

    public void AddShake(float duration, float magnitude)
    {
        shakeDuration = duration;
        shakeMagnitude = magnitude;
    }
}
