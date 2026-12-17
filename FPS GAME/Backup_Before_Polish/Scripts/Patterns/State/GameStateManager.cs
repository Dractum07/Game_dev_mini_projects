using UnityEngine;

// STATE PATTERN (optional part) - Context for the game state.
// Replaces the tutorial's "Time.timeScale = 0" on death with real Playing / Paused / GameOver states.
// OBSERVER PATTERN - also an observer of PlayerHealth.OnPlayerDied (switches to GameOver).
public class GameStateManager : MonoBehaviour
{
    public static GameStateManager instance;

    [Header("Subject to observe")]
    public PlayerHealth playerHealth;

    public string currentStateName;

    public IGameState CurrentState { get; private set; }

    void Awake()
    {
        instance = this;
    }

    void OnEnable()
    {
        playerHealth.OnPlayerDied += HandlePlayerDied;
    }

    void OnDisable()
    {
        playerHealth.OnPlayerDied -= HandlePlayerDied;
    }

    void Start()
    {
        ChangeState(new PlayingState());
    }

    public void ChangeState(IGameState newState)
    {
        if (CurrentState != null)
        {
            CurrentState.Exit(this);
        }

        CurrentState = newState;
        currentStateName = newState.Name;
        CurrentState.Enter(this);
    }

    // Called by PauseCommand (P key). What happens depends on the current state.
    public void TogglePause()
    {
        CurrentState.HandlePause(this);
    }

    void HandlePlayerDied()
    {
        ChangeState(new GameOverState());
    }
}
