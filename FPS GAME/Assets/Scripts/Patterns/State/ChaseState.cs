using UnityEngine;

// STATE PATTERN - Concrete state: run to where the player was last seen.
// Same logic as the tutorial's Chasing() function (Ep6).
public class ChaseState : IEnemyState
{
    public string Name => "Chase";

    public void Enter(Enemy enemy)
    {
        // Tutorial reset this every frame while chasing; nothing else changes it here, so once is the same
        enemy.idleTimeCounter = enemy.idleTime;
    }

    public void Execute(Enemy enemy)
    {
        enemy.Agent.SetDestination(enemy.LastKnownPlayerPosition);

        if (enemy.health < enemy.minimumChasingHealth)
        {
            enemy.ChangeState(enemy.PatrolState);
        }
        else if (enemy.DistanceToPlayer() <= enemy.attackDistance && enemy.CanSeePlayer)
        {
            enemy.ChangeState(enemy.AttackState);
        }
        else if (enemy.DistanceToPlayer() > enemy.maxVisionDistance)
        {
            enemy.ChangeState(enemy.PatrolState);
        }
        else if (Vector3.Distance(enemy.transform.position, enemy.LastKnownPlayerPosition) < enemy.positionThreshold
                 && !enemy.CanSeePlayer)
        {
            enemy.ChangeState(enemy.PatrolState);
        }
    }

    public void Exit(Enemy enemy)
    {
    }
}
