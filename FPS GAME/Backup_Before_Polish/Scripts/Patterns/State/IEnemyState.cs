// STATE PATTERN - State interface for the enemy AI.
// Each state is its own class with three steps:
//   Enter   - runs once when the enemy switches INTO this state
//   Execute - runs every frame while the enemy is in this state
//   Exit    - runs once when the enemy switches OUT of this state
public interface IEnemyState
{
    string Name { get; }
    void Enter(Enemy enemy);
    void Execute(Enemy enemy);
    void Exit(Enemy enemy);
}
