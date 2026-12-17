using UnityEngine;

// STATE PATTERN (optional part) - Context for the game state.
// Replaces the tutorial's "Time.timeScale = 0" on death with real Playing / Paused / GameOver states.
// OBSERVER PATTERN - also an observer of PlayerHealth.OnPlayerDied (switches to GameOver)
// and Enemy.OnEnemyDied (switches to Victory when the last enemy is down).
public class GameStateManager : MonoBehaviour
{
    public static GameStateManager instance;

    [Header("Subject to observe")]
    public PlayerHealth playerHealth;

    [Header("Victory")]
    public float victoryDelay = 1.2f;   // a moment to see the last enemy go down

    public string currentStateName;

    public IGameState CurrentState { get; private set; }

    void Awake()
    {
        instance = this;
    }

    void OnEnable()
    {
        playerHealth.OnPlayerDied += HandlePlayerDied;
        Enemy.OnEnemyDied += HandleEnemyDied;
    }

    void OnDisable()
    {
        playerHealth.OnPlayerDied -= HandlePlayerDied;
        Enemy.OnEnemyDied -= HandleEnemyDied;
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

    void HandleEnemyDied(Enemy enemy)
    {
        if (Enemy.AliveCount == 0)
        {
            Invoke(nameof(Win), victoryDelay);
        }
    }

    void Win()
    {
        // Dying during the delay means no victory
        if (CurrentState is PlayingState)
        {
            ChangeState(new VictoryState());
        }
    }
}
