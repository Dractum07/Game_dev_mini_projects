// COMMAND PATTERN - Concrete command. Receiver: PlayerShooting.
public class ShootReleaseCommand : ICommand
{
    private readonly PlayerShooting playerShooting;

    public ShootReleaseCommand(PlayerShooting playerShooting)
    {
        this.playerShooting = playerShooting;
    }

    public string Name => "Shoot Release";

    public void Execute()
    {
        playerShooting.StopShooting();
    }
}
