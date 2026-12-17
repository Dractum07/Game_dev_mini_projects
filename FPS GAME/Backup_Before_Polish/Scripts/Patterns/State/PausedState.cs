using UnityEngine;

// STATE PATTERN (optional part) - Concrete game state: game frozen with the pause screen showing.
public class PausedState : IGameState
{
    public string Name => "Paused";

    public void Enter(GameStateManager manager)
    {
        Time.timeScale = 0;
        UIManager.instance.SetPauseUI(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Exit(GameStateManager manager)
    {
        UIManager.instance.SetPauseUI(false);
    }

    public void HandlePause(GameStateManager manager)
    {
        // Pressing pause again resumes the game
        manager.ChangeState(new PlayingState());
    }
}
