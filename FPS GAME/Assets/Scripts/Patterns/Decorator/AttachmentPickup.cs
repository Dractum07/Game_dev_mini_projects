using UnityEngine;

// An attachment item lying in the level. Walking into it gives the player that attachment.
// The visual spins and bobs, and the label above it always faces the camera.
public class AttachmentPickup : MonoBehaviour
{
    public AttachmentType attachmentType;

    [Header("Look")]
    public Transform visual;
    public Transform label;
    public float spinSpeed = 90f;
    public float bobHeight = 0.08f;
    public float bobSpeed = 2.5f;

    private Vector3 visualStartPosition;
    private float bobOffset;

    void Start()
    {
        if (visual != null)
        {
            visualStartPosition = visual.localPosition;
        }

        // So a row of pickups doesn't bob in sync
        bobOffset = Random.Range(0f, Mathf.PI * 2f);
    }

    void Update()
    {
        if (visual != null)
        {
            visual.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
            visual.localPosition = visualStartPosition + Vector3.up * Mathf.Sin(Time.time * bobSpeed + bobOffset) * bobHeight;
        }

        if (label != null && Camera.main != null)
        {
            label.rotation = Camera.main.transform.rotation;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        WeaponAttachments attachments = other.GetComponentInParent<WeaponAttachments>();

        if (attachments != null)
        {
            attachments.AddAttachment(attachmentType);
            Destroy(gameObject);
        }
    }
}
