using UnityEngine;

// STATE PATTERN (optional part) - Concrete game state: normal gameplay.
public class PlayingState : IGameState
{
    public string Name => "Playing";

    public void Enter(GameStateManager manager)
    {
        Time.timeScale = 1;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void Exit(GameStateManager manager)
    {
    }

    public void HandlePause(GameStateManager manager)
    {
        manager.ChangeState(new PausedState());
    }
}
