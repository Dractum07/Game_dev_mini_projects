using UnityEngine;

// COMMAND PATTERN - Receiver for ShootCommand, ShootReleaseCommand, ReloadCommand,
// DropCommand and PickUpCommand. It no longer listens to input itself.
public class PlayerShooting : MonoBehaviour
{
    public Gun gun;
    public Transform gunHolder;

    private bool isHoldingShoot = false;

    void Update()
    {
        if (isHoldingShoot && gun != null)
        {
            gun.Shoot();
        }
    }

    public void StartShooting()
    {
        isHoldingShoot = true;
    }

    public void StopShooting()
    {
        isHoldingShoot = false;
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
    }

    // Removes the held gun WITHOUT spawning a dropped copy (used by PickUpCommand.Undo)
    public void UnequipWeapon()
    {
        if (gun == null) return;

        gun.Unequip();
        gun = null;
    }
}
