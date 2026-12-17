using UnityEngine;

// STATE PATTERN (optional part) - Concrete game state: every enemy is down.
// Freezes time, frees the cursor and shows the victory screen (like PausedState shows the pause screen).
public class VictoryState : IGameState
{
    public string Name => "Victory";

    public void Enter(GameStateManager manager)
    {
        Time.timeScale = 0;
        UIManager.instance.SetVictoryUI(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Exit(GameStateManager manager)
    {
    }

    public void HandlePause(GameStateManager manager)
    {
        // The round is over - the only way out is Play Again
    }
}
