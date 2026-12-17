using UnityEngine;

public enum AttachmentType
{
    Scope,
    Silencer,
    ExtendedMag,
    RapidFire,
    DamageBoost
}

// DECORATOR PATTERN - Client that builds the decorator chain.
// It starts from the held gun's BaseStats and wraps one decorator around it for every attachment
// that is turned on, then gives the finished chain to the gun. Attachments belong to the player,
// so they carry over when you pick up a different gun.
// OBSERVER PATTERN - Subject: announces when the attachments (or the held gun) change, so the UI can redraw.
public class WeaponAttachments : MonoBehaviour
{
    public event System.Action OnAttachmentsChanged;
    public event System.Action<AttachmentType> OnAttachmentAdded;

    [Header("Active Attachments")]
    public bool hasScope;
    public bool hasSilencer;
    public bool hasExtendedMag;
    public bool hasRapidFire;
    public bool hasDamageBoost;

    private PlayerShooting playerShooting;
    private Gun lastGun;

    void Start()
    {
        playerShooting = GetComponent<PlayerShooting>();
        OnAttachmentsChanged?.Invoke();
    }

    void Update()
    {
        // The held gun changed (picked up or dropped), so wrap the new gun's stats.
        // ReferenceEquals is used because a destroyed gun would otherwise compare equal to null.
        if (!ReferenceEquals(playerShooting.gun, lastGun))
        {
            lastGun = playerShooting.gun;
            ApplyAttachments();
        }
    }

    public void ApplyAttachments()
    {
        Gun gun = playerShooting.gun;

        if (gun != null)
        {
            IWeaponStats stats = gun.BaseStats;

            if (hasScope) stats = new ScopeDecorator(stats);
            if (hasSilencer) stats = new SilencerDecorator(stats);
            if (hasExtendedMag) stats = new ExtendedMagDecorator(stats);
            if (hasRapidFire) stats = new RapidFireDecorator(stats);
            if (hasDamageBoost) stats = new DamageBoostDecorator(stats);

            gun.SetStats(stats);
        }

        OnAttachmentsChanged?.Invoke();
    }

    public bool IsActive(AttachmentType type)
    {
        switch (type)
        {
            case AttachmentType.Scope: return hasScope;
            case AttachmentType.Silencer: return hasSilencer;
            case AttachmentType.ExtendedMag: return hasExtendedMag;
            case AttachmentType.RapidFire: return hasRapidFire;
            case AttachmentType.DamageBoost: return hasDamageBoost;
        }

        return false;
    }

    // Called by AttachmentPickup when the player walks over an attachment item
    public void AddAttachment(AttachmentType type)
    {
        switch (type)
        {
            case AttachmentType.Scope:
                hasScope = true;
                break;
            case AttachmentType.Silencer:
                hasSilencer = true;
                break;
            case AttachmentType.ExtendedMag:
                hasExtendedMag = true;
                break;
            case AttachmentType.RapidFire:
                hasRapidFire = true;
                break;
            case AttachmentType.DamageBoost:
                hasDamageBoost = true;
                break;
        }

        ApplyAttachments();
        OnAttachmentAdded?.Invoke(type);
    }

    // Called by ToggleAttachmentCommand (keys 1 - 5, and Undo)
    public void ToggleAttachment(AttachmentType type)
    {
        switch (type)
        {
            case AttachmentType.Scope:
                hasScope = !hasScope;
                break;
            case AttachmentType.Silencer:
                hasSilencer = !hasSilencer;
                break;
            case AttachmentType.ExtendedMag:
                hasExtendedMag = !hasExtendedMag;
                break;
            case AttachmentType.RapidFire:
                hasRapidFire = !hasRapidFire;
                break;
            case AttachmentType.DamageBoost:
                hasDamageBoost = !hasDamageBoost;
                break;
        }

        ApplyAttachments();
    }
}
