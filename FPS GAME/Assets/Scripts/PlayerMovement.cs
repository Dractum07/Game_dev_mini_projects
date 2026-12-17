using System.Collections;
using UnityEngine;

// COMMAND PATTERN - Receiver for MoveCommand and JumpCommand.
// It no longer listens to input itself; InputHandler calls these methods through commands.
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 5f;
    public float jumpForce = 5f;

    public Transform groundCheck;
    public float groundDistance = 0.4f;
    public LayerMask groundMask;

    [Header("Audio")]
    public AudioClip footstepSFX;

    private Rigidbody rb;
    private Vector2 moveInput;
    private bool isGrounded;

    // WeaponMotion only bobs the gun while we walk on the ground
    public bool IsGrounded => isGrounded;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        StartCoroutine(PlayFootstep());
    }

    void Update()
    {
        CheckGround();
    }

    void FixedUpdate()
    {
        MovePlayer();
    }

    public void Jump()
    {
        if (isGrounded)
        {
            rb.AddForce(new Vector3(0, jumpForce, 0), ForceMode.Impulse);
        }
    }

    public void SetMoveInput(Vector2 input)
    {
        moveInput = input;
    }

    void MovePlayer()
    {
        Vector3 direction = transform.right * moveInput.x + transform.forward * moveInput.y;
        direction.Normalize();

        rb.linearVelocity = new Vector3(direction.x * moveSpeed, rb.linearVelocity.y, direction.z * moveSpeed);
    }

    void CheckGround()
    {
        isGrounded = Physics.CheckSphere(groundCheck.position, groundDistance, groundMask);
    }

    IEnumerator PlayFootstep()
    {
        while (true)
        {
            // Only play footsteps while moving on the ground
            if (rb.linearVelocity.magnitude > 0.1f && isGrounded)
            {
                AudioManager.instance.PlaySFX(footstepSFX);
            }

            yield return new WaitForSeconds(0.5f);
        }
    }
}
