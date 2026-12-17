using UnityEngine;
using UnityEngine.InputSystem;

// OBSERVER PATTERN - Observer (camera shake).
// Shakes the camera when PlayerHealth announces OnPlayerDamaged,
// instead of PlayerHealth calling PlayerLook.instance.AddShake() directly.
public class PlayerLook : MonoBehaviour
{
    public float mouseSensitivity = 50f;
    public Transform cam;

    private float xRotation = 0f;
    private Vector2 lookInput;

    private float shakeDuration = 0f;
    private float shakeMagnitude = 0.1f;
    private float shakeFadeSpeed = 1.5f;
    private Vector3 initialCamPos;

    private PlayerHealth playerHealth;

    void OnEnable()
    {
        playerHealth = GetComponent<PlayerHealth>();
        playerHealth.OnPlayerDamaged += HandlePlayerDamaged;
    }

    void OnDisable()
    {
        playerHealth.OnPlayerDamaged -= HandlePlayerDamaged;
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
        float mouseX = lookInput.x * mouseSensitivity * Time.deltaTime;
        float mouseY = lookInput.y * mouseSensitivity * Time.deltaTime;

        // Vertical look (camera only), clamped so we can't look past straight up/down
        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);
        cam.localRotation = Quaternion.Euler(xRotation, 0f, 0f);

        // Horizontal look (whole player body)
        transform.Rotate(Vector3.up * mouseX);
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
