using UnityEngine;

// COMMAND PATTERN - Undoable concrete command. Receivers: Pickup and PlayerShooting.
// Execute: pick up the weapon we are looking at (dropping the one in our hands, like the tutorial).
// Undo:    remove the picked-up gun from our hands, put the pickup back where it was lying,
//          and take back the weapon we were holding before.
public class PickUpCommand : IUndoableCommand
{
    private readonly PlayerShooting playerShooting;
    private readonly Pickup pickup;
    private readonly string weaponName;
    private GameObject previousWeaponDropped;

    public PickUpCommand(PlayerShooting playerShooting, Pickup pickup)
    {
        this.playerShooting = playerShooting;
        this.pickup = pickup;
        weaponName = pickup.weaponPrefab.name;
    }

    public string Name => "Pick Up " + weaponName;

    public void Execute()
    {
        previousWeaponDropped = pickup.PickUp(playerShooting);
    }

    public void Undo()
    {
        if (pickup == null) return;

        // The pickup was only hidden, so it reappears exactly where it was
        playerShooting.UnequipWeapon();
        pickup.gameObject.SetActive(true);

        if (previousWeaponDropped != null)
        {
            previousWeaponDropped.GetComponent<Pickup>().PickUp(playerShooting);
        }
    }
}
