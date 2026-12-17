// STATE PATTERN - State machine.
// Holds the current state, runs it every frame, and handles Exit/Enter when the state changes.
public class EnemyStateMachine
{
    private readonly Enemy enemy;

    public IEnemyState CurrentState { get; private set; }

    public EnemyStateMachine(Enemy enemy)
    {
        this.enemy = enemy;
    }

    public void ChangeState(IEnemyState newState)
    {
        if (CurrentState != null)
        {
            CurrentState.Exit(enemy);
        }

        CurrentState = newState;
        CurrentState.Enter(enemy);
    }

    public void Update()
    {
        if (CurrentState != null)
        {
            CurrentState.Execute(enemy);
        }
    }
}
