// COMMAND PATTERN - Concrete command. Receiver: PlayerShooting.
public class ReloadCommand : ICommand
{
    private readonly PlayerShooting playerShooting;

    public ReloadCommand(PlayerShooting playerShooting)
    {
        this.playerShooting = playerShooting;
    }

    public string Name => "Reload";

    public void Execute()
    {
        playerShooting.Reload();
    }
}
