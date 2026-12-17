using UnityEngine;

// COMMAND PATTERN - Undoable concrete command. Receivers: PlayerShooting (drop) and Pickup (undo).
// It remembers the dropped weapon object, so Undo can pick that same object back up.
public class DropCommand : IUndoableCommand
{
    private readonly PlayerShooting playerShooting;
    private GameObject droppedWeapon;
    private string weaponName;

    public DropCommand(PlayerShooting playerShooting)
    {
        this.playerShooting = playerShooting;
    }

    public string Name => "Drop " + weaponName;

    public void Execute()
    {
        weaponName = playerShooting.gun.name.Replace("(Clone)", "");
        droppedWeapon = playerShooting.Drop();
    }

    public void Undo()
    {
        if (droppedWeapon == null) return;

        droppedWeapon.GetComponent<Pickup>().PickUp(playerShooting);
    }
}
