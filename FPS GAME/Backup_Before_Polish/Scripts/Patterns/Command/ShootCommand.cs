// COMMAND PATTERN - Concrete command. Receiver: PlayerShooting.
// Starts holding the trigger; PlayerShooting keeps firing until ShootReleaseCommand runs.
public class ShootCommand : ICommand
{
    private readonly PlayerShooting playerShooting;

    public ShootCommand(PlayerShooting playerShooting)
    {
        this.playerShooting = playerShooting;
    }

    public string Name => "Shoot";

    public void Execute()
    {
        playerShooting.StartShooting();
    }
}
