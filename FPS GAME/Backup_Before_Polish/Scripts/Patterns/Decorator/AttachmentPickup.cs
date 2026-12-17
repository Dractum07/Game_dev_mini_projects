using UnityEngine;

// An attachment item lying in the level. Walking into it gives the player that attachment.
public class AttachmentPickup : MonoBehaviour
{
    public AttachmentType attachmentType;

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
