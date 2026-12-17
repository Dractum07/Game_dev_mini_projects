using UnityEngine;

// STATE PATTERN - Concrete state: walk between the patrol points.
// Same logic as the tutorial's Patrolling() function (Ep6), including the 10% chance to idle.
public class PatrolState : IEnemyState
{
    public string Name => "Patrol";

    public void Enter(Enemy enemy)
    {
    }

    public void Execute(Enemy enemy)
    {
        if (Vector3.Distance(enemy.currentTarget, enemy.transform.position) < enemy.positionThreshold)
        {
            // 10% chance to stop and idle when a patrol point is reached
            float chance = Random.Range(0f, 100f);
            if (chance < 10)
            {
                enemy.ChangeState(enemy.IdleState);
                return;
            }

            enemy.currentPointIndex++;
            enemy.currentTarget = enemy.patrolPoints[enemy.currentPointIndex % enemy.patrolPoints.Length].position;
        }
        else
        {
            enemy.Agent.SetDestination(enemy.currentTarget);
        }
    }

    public void Exit(Enemy enemy)
    {
    }
}
