// COMMAND PATTERN - Concrete command. Receiver: PlayerShooting.
// Created with true when the aim button (right mouse) is pressed and false when it is released.
public class AimCommand : ICommand
{
    private readonly PlayerShooting playerShooting;
    private readonly bool aiming;

    public AimCommand(PlayerShooting playerShooting, bool aiming)
    {
        this.playerShooting = playerShooting;
        this.aiming = aiming;
    }

    public string Name => aiming ? "Aim" : "Stop Aiming";

    public void Execute()
    {
        playerShooting.SetAiming(aiming);
    }
}
