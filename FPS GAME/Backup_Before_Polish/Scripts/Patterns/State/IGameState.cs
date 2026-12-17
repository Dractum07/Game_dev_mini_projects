// STATE PATTERN (optional part) - State interface for the whole game.
// HandlePause is the "request" whose behaviour depends on the current state:
// Playing -> pauses, Paused -> resumes, GameOver -> ignores it.
public interface IGameState
{
    string Name { get; }
    void Enter(GameStateManager manager);
    void Exit(GameStateManager manager);
    void HandlePause(GameStateManager manager);
}
