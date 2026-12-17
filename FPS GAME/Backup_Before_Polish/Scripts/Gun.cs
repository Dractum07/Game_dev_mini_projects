using System.Collections;
using UnityEngine;

// OBSERVER PATTERN - Subject.
// The gun no longer writes to the UI or calls the AudioManager. It announces ammo changes,
// shots and being removed from the player's hands through static events
// (static because guns are created and destroyed every time you pick up or drop one).
public class Gun : MonoBehaviour
{
    public static event System.Action<int, int> OnAmmoChanged;        // (current ammo, magazine size)
    public static event System.Action OnGunRemoved;
    public static event System.Action<AudioClip, float> OnGunFired;   // (sound, volume)

    [Header("Gun Settings")]
    public float reloadTime = 1f;
    public float fireRate = 0.15f;
    public int maxSize = 20;
    public GameObject bullet;
    public Transform bulletSpawnPoint;
    public GameObject weaponFlash;
    public GameObject droppedWeapon;

    [Header("Base Stats (wrapped by attachments)")]
    public int damage = 10;
    public float bloom = 0.3f;
    public float noise = 0.25f;

    [Header("Recoil")]
    public float recoilDistance = 0.1f;
    public float recoilSpeed = 15f;

    [Header("Audio")]
    public AudioClip shootingSFX;

    [Header("Aim")]
    // Extra rotation so bullets land on the crosshair (Ep11). Tune per gun.
    public Vector3 aimAdjustment = new Vector3(-6f, -3f, 0f);

    // Decorator pattern: the gun only knows the IWeaponStats interface.
    // BaseStats = this gun with no attachments, Stats = the (possibly decorated) stats actually used.
    public IWeaponStats BaseStats { get; private set; }
    public IWeaponStats Stats { get; private set; }

    private int currentAmmo;
    private bool isReloading = false;
    private float nextTimeToFire = 0f;

    private Quaternion initialRotation;
    private Vector3 initialPosition;
    private Vector3 reloadRotationOffset = new Vector3(66f, 50f, 50f);

    void Awake()
    {
        string weaponName = gameObject.name.Replace("(Clone)", "");
        BaseStats = new BaseWeaponStats(weaponName, damage, fireRate, maxSize, reloadTime, bloom, noise);
        Stats = BaseStats;
    }

    void Start()
    {
        currentAmmo = Stats.MagazineSize;
        initialRotation = transform.localRotation;
        initialPosition = transform.localPosition;

        NotifyAmmoChanged();
    }

    void NotifyAmmoChanged()
    {
        OnAmmoChanged?.Invoke(currentAmmo, Stats.MagazineSize);
    }

    // Called by WeaponAttachments with a new decorator chain
    public void SetStats(IWeaponStats newStats)
    {
        bool wasFull = currentAmmo == Stats.MagazineSize;
        Stats = newStats;

        // A full magazine stays full when the size changes,
        // and removing an extended mag can't leave more bullets than fit
        if (wasFull || currentAmmo > Stats.MagazineSize)
        {
            currentAmmo = Stats.MagazineSize;
            NotifyAmmoChanged();
        }
    }

    public void Shoot()
    {
        if (isReloading) return;
        if (Time.time < nextTimeToFire) return;

        if (currentAmmo <= 0)
        {
            StartCoroutine(Reload());
            return;
        }

        nextTimeToFire = Time.time + Stats.FireRate;
        currentAmmo--;
        NotifyAmmoChanged();

        // Random spread, same formula as the enemy's bloom (Ep7): up to (bloom * 10) degrees
        float maxInaccuracy = 10f;
        float currentInaccuracy = Stats.Bloom * maxInaccuracy;
        float randomYaw = Random.Range(-currentInaccuracy, currentInaccuracy);
        float randomPitch = Random.Range(-currentInaccuracy, currentInaccuracy);

        // The bullet flies along its -X axis, so Y turns it left/right and Z turns it up/down
        Quaternion spread = Quaternion.Euler(0f, randomYaw, randomPitch);
        Quaternion adjustedRotation = bulletSpawnPoint.rotation * Quaternion.Euler(aimAdjustment) * spread;

        GameObject newBullet = Instantiate(bullet, bulletSpawnPoint.position, adjustedRotation);
        newBullet.GetComponent<Bullet>().damage = Stats.Damage;

        Instantiate(weaponFlash, bulletSpawnPoint.position, bulletSpawnPoint.rotation);
        OnGunFired?.Invoke(shootingSFX, Stats.Noise);

        StopCoroutine(nameof(Recoil));
        StartCoroutine(nameof(Recoil));
    }

    public void TryReload()
    {
        if (isReloading) return;
        if (currentAmmo >= Stats.MagazineSize) return;

        StartCoroutine(Reload());
    }

    // Spawns the "dropped" version of this weapon where we are, removes the one in our hands,
    // and returns the dropped object (DropCommand keeps it so Undo can pick it back up)
    public GameObject Drop()
    {
        GameObject dropped = Instantiate(droppedWeapon, transform.position, transform.rotation);
        OnGunRemoved?.Invoke();
        Destroy(gameObject);
        return dropped;
    }

    // Removes the gun from our hands without dropping a copy (used by PickUpCommand.Undo)
    public void Unequip()
    {
        OnGunRemoved?.Invoke();
        Destroy(gameObject);
    }

    IEnumerator Reload()
    {
        isReloading = true;

        Quaternion targetRotation = Quaternion.Euler(initialRotation.eulerAngles + reloadRotationOffset);
        float halfReload = Stats.ReloadTime / 2f;
        float t = 0f;

        // First half: rotate the gun away
        while (t < halfReload)
        {
            t += Time.deltaTime;
            transform.localRotation = Quaternion.Slerp(initialRotation, targetRotation, t / halfReload);
            yield return null;
        }

        t = 0f;

        // Second half: rotate the gun back
        while (t < halfReload)
        {
            t += Time.deltaTime;
            transform.localRotation = Quaternion.Slerp(targetRotation, initialRotation, t / halfReload);
            yield return null;
        }

        currentAmmo = Stats.MagazineSize;
        NotifyAmmoChanged();
        isReloading = false;
    }

    private IEnumerator Recoil()
    {
        Vector3 recoilTarget = initialPosition + new Vector3(recoilDistance, 0f, 0f);
        float t = 0f;

        // Kick back
        while (t < 1f)
        {
            t += Time.deltaTime * recoilSpeed;
            transform.localPosition = Vector3.Lerp(initialPosition, recoilTarget, t);
            yield return null;
        }

        t = 0f;

        // Return forward
        while (t < 1f)
        {
            t += Time.deltaTime * recoilSpeed;
            transform.localPosition = Vector3.Lerp(recoilTarget, initialPosition, t);
            yield return null;
        }

        transform.localPosition = initialPosition;
    }
}
