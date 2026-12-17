using UnityEngine;

// STATE PATTERN (optional part) - Concrete game state: the player died.
// Freezes time and frees the cursor. The death screen itself is shown by UIManager,
// which observes PlayerHealth.OnPlayerDied (Observer pattern).
public class GameOverState : IGameState
{
    public string Name => "GameOver";

    public void Enter(GameStateManager manager)
    {
        Time.timeScale = 0;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Exit(GameStateManager manager)
    {
    }

    public void HandlePause(GameStateManager manager)
    {
        // You can't pause after dying - the only way out is the Restart Game button
    }
}
