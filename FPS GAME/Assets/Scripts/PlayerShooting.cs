using UnityEngine;

// COMMAND PATTERN - Receiver for ShootCommand, ShootReleaseCommand, AimCommand, ReloadCommand,
// DropCommand and PickUpCommand. It no longer listens to input itself.
public class PlayerShooting : MonoBehaviour
{
    public Gun gun;
    public Transform gunHolder;

    // Aiming only counts while we actually hold a gun
    public bool IsAiming => isHoldingAim && gun != null;

    private bool isHoldingShoot = false;
    private bool isHoldingAim = false;
    private bool shotQueued = false;   // semi-auto guns fire once per click

    void Update()
    {
        // Nothing fires while the game is paused or over
        if (gun == null || Time.timeScale == 0f) return;

        if (gun.automatic)
        {
            if (isHoldingShoot)
            {
                gun.Shoot(IsAiming);
            }
        }
        else if (shotQueued)
        {
            // A click is remembered until the gun is ready, so fast clicking never "eats" a shot
            if (gun.Shoot(IsAiming) || gun.IsReloading)
            {
                shotQueued = false;
            }
        }
    }

    public void StartShooting()
    {
        // Clicking a menu button while paused must not fire a shot afterwards
        if (Time.timeScale == 0f) return;

        isHoldingShoot = true;
        shotQueued = true;
    }

    public void StopShooting()
    {
        isHoldingShoot = false;
    }

    public void SetAiming(bool aiming)
    {
        isHoldingAim = aiming;
    }

    public void Reload()
    {
        if (gun != null)
        {
            gun.TryReload();
        }
    }

    // Drops the held gun and returns the dropped weapon object (null if we had no gun)
    public GameObject Drop()
    {
        if (gun == null) return null;

        GameObject droppedWeapon = gun.Drop();
        gun = null;
        return droppedWeapon;
    }

    // Puts a new copy of the weapon prefab in our hands
    public void EquipWeapon(GameObject weaponPrefab)
    {
        GameObject newWeapon = Instantiate(weaponPrefab, gunHolder);
        newWeapon.transform.localPosition = Vector3.zero;
        newWeapon.transform.localRotation = Quaternion.identity;

        gun = newWeapon.GetComponent<Gun>();
        shotQueued = false;
    }

    // Removes the held gun WITHOUT spawning a dropped copy (used by PickUpCommand.Undo)
    public void UnequipWeapon()
    {
        if (gun == null) return;

        gun.Unequip();
        gun = null;
    }
}
