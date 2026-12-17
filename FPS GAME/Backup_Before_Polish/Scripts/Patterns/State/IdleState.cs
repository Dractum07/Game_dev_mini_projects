using UnityEngine;

// STATE PATTERN - Concrete state: stand still, then start patrolling after idleTime seconds.
// Same logic as the tutorial's Idle() function (Ep6).
public class IdleState : IEnemyState
{
    public string Name => "Idle";

    public void Enter(Enemy enemy)
    {
        // Tutorial called ResetPath every frame; once on Enter does the same job
        enemy.Agent.ResetPath();
    }

    public void Execute(Enemy enemy)
    {
        enemy.idleTimeCounter -= Time.deltaTime;

        if (enemy.idleTimeCounter < 0)
        {
            enemy.idleTimeCounter = enemy.idleTime;
            enemy.ChangeState(enemy.PatrolState);
        }
    }

    public void Exit(Enemy enemy)
    {
    }
}
