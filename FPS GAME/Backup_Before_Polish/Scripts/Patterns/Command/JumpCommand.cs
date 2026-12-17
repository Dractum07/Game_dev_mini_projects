// COMMAND PATTERN - Concrete command. Receiver: PlayerMovement.
public class JumpCommand : ICommand
{
    private readonly PlayerMovement playerMovement;

    public JumpCommand(PlayerMovement playerMovement)
    {
        this.playerMovement = playerMovement;
    }

    public string Name => "Jump";

    public void Execute()
    {
        playerMovement.Jump();
    }
}
