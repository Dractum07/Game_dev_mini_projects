// COMMAND PATTERN - Concrete command. Receiver: GameStateManager.
// What actually happens (pause, resume or nothing) is decided by the current game state.
public class PauseCommand : ICommand
{
    private readonly GameStateManager gameStateManager;

    public PauseCommand(GameStateManager gameStateManager)
    {
        this.gameStateManager = gameStateManager;
    }

    public string Name => "Pause / Resume";

    public void Execute()
    {
        gameStateManager.TogglePause();
    }
}
