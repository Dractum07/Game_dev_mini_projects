using System.Collections;
using UnityEngine;

// OBSERVER PATTERN - Subject.
// The gun no longer writes to the UI, calls the AudioManager or animates itself. It announces ammo changes,
// shots, reloads and being removed from the player's hands through static events
// (static because guns are created and destroyed every time you pick up or drop one).
// WeaponMotion (recoil / reload animation), PlayerLook (camera kick), CrosshairUI and UIManager observe them.
public class Gun : MonoBehaviour
{
    public static event System.Action<int, int> OnAmmoChanged;        // (current ammo, magazine size)
    public static event System.Action OnGunRemoved;
    public static event System.Action<AudioClip, float> OnGunFired;   // (sound, volume)
    public static event System.Action<Gun> OnShot;                    // (the gun that fired)
    public static event System.Action<float> OnReloadStarted;         // (reload time)

    [Header("Gun Settings")]
    public float reloadTime = 1f;
    public float fireRate = 0.15f;
    public int maxSize = 20;
    public bool automatic = true;       // false = one shot per click (pistol)
    public GameObject bullet;
    public float bulletSpeed = 80f;
    public Transform bulletSpawnPoint;
    public GameObject weaponFlash;
    public GameObject droppedWeapon;

    [Header("Base Stats (wrapped by attachments)")]
    public int damage = 10;
    public float bloom = 0.3f;
    public float noise = 0.25f;

    [Header("Recoil")]
    public float recoilDistance = 0.05f;   // how far the gun kicks back (metres)
    public float recoilAngle = 4f;         // how far the barrel flips up (degrees)
    public float cameraKick = 1f;          // how far the view climbs per shot (degrees)

    [Header("Hold Poses (GunHolder position in camera space)")]
    public Vector3 hipPosition = new Vector3(0.2f, -0.25f, 0.35f);
    // Lines the top of the gun up with the crosshair
    public Vector3 aimPosition = new Vector3(0f, -0.15f, 0.25f);
    public float aimBloomMultiplier = 0.35f;

    [Header("Audio")]
    public AudioClip shootingSFX;

    // Decorator pattern: the gun only knows the IWeaponStats interface.
    // BaseStats = this gun with no attachments, Stats = the (possibly decorated) stats actually used.
    public IWeaponStats BaseStats { get; private set; }
    public IWeaponStats Stats { get; private set; }

    public int CurrentAmmo => currentAmmo;
    public bool IsReloading => isReloading;

    private int currentAmmo;
    private bool isReloading = false;
    private float nextTimeToFire = 0f;

    private Camera aimCamera;
    private Collider ownerCollider;

    void Awake()
    {
        string weaponName = gameObject.name.Replace("(Clone)", "");
        BaseStats = new BaseWeaponStats(weaponName, damage, fireRate, maxSize, reloadTime, bloom, noise);
        Stats = BaseStats;
    }

    void Start()
    {
        currentAmmo = Stats.MagazineSize;

        // The gun sits under GunHolder > Main Camera > Player
        aimCamera = GetComponentInParent<Camera>();
        ownerCollider = GetComponentInParent<Collider>();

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
        }

        NotifyAmmoChanged();
    }

    // Returns true if a bullet was actually fired
    public bool Shoot(bool aiming)
    {
        if (isReloading) return false;
        if (Time.time < nextTimeToFire) return false;

        if (currentAmmo <= 0)
        {
            StartCoroutine(Reload());
            return false;
        }

        nextTimeToFire = Time.time + Stats.FireRate;
        currentAmmo--;
        NotifyAmmoChanged();

        // Bullets fly from the barrel to whatever is under the crosshair, so they land where you aim
        // (this replaces the old hand-tuned aimAdjustment rotation)
        Vector3 direction = AimPoint() - bulletSpawnPoint.position;

        // Random spread, same formula as the enemy's bloom (Ep7): up to (bloom * 10) degrees.
        // Aiming down the sights tightens it.
        float maxInaccuracy = 10f;
        float currentInaccuracy = Stats.Bloom * maxInaccuracy * (aiming ? aimBloomMultiplier : 1f);
        float randomYaw = Random.Range(-currentInaccuracy, currentInaccuracy);
        float randomPitch = Random.Range(-currentInaccuracy, currentInaccuracy);
        direction = Quaternion.AngleAxis(randomYaw, aimCamera.transform.up)
                  * Quaternion.AngleAxis(randomPitch, aimCamera.transform.right)
                  * direction;

        // +90 on Y because the bullet flies along its -right axis (same as the enemy)
        Quaternion bulletRotation = Quaternion.LookRotation(direction) * Quaternion.Euler(0f, 90f, 0f);

        GameObject newBullet = Instantiate(bullet, bulletSpawnPoint.position, bulletRotation);
        Bullet bulletScript = newBullet.GetComponent<Bullet>();
        bulletScript.damage = Stats.Damage;
        bulletScript.speed = bulletSpeed;
        bulletScript.fromPlayer = true;

        // Our own bullets must never hit us
        if (ownerCollider != null)
        {
            Physics.IgnoreCollision(newBullet.GetComponent<Collider>(), ownerCollider);
        }

        Instantiate(weaponFlash, bulletSpawnPoint.position, bulletSpawnPoint.rotation);
        OnGunFired?.Invoke(shootingSFX, Stats.Noise);
        OnShot?.Invoke(this);
        return true;
    }

    // The point in the world under the crosshair (or far away if we're aiming at the sky)
    Vector3 AimPoint()
    {
        Ray ray = new Ray(aimCamera.transform.position, aimCamera.transform.forward);

        // Hits closer than the barrel would send the bullet backwards, so those aim far ahead instead
        if (Physics.Raycast(ray, out RaycastHit hit, 200f, ~0, QueryTriggerInteraction.Ignore) && hit.distance > 1f)
        {
            return hit.point;
        }

        return ray.GetPoint(100f);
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

        // WeaponMotion plays the reload animation and UIManager fills the reload bar
        OnReloadStarted?.Invoke(Stats.ReloadTime);
        yield return new WaitForSeconds(Stats.ReloadTime);

        currentAmmo = Stats.MagazineSize;
        NotifyAmmoChanged();
        isReloading = false;
    }
}
