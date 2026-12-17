// STATE PATTERN - Concrete state: stand still and shoot at the player.
// Same logic as the tutorial's Attacking() function (Ep6) with the shooting from Ep7.
public class AttackState : IEnemyState
{
    public string Name => "Attack";

    public void Enter(Enemy enemy)
    {
        // Tutorial did both of these every frame while attacking; once on Enter does the same job
        enemy.idleTimeCounter = enemy.idleTime;
        enemy.Agent.ResetPath();
    }

    public void Execute(Enemy enemy)
    {
        enemy.Shoot();

        if (enemy.DistanceToPlayer() > enemy.attackDistance || !enemy.CanSeePlayer)
        {
            if (enemy.health < enemy.minimumChasingHealth)
            {
                enemy.ChangeState(enemy.PatrolState);
            }
            else
            {
                enemy.ChangeState(enemy.ChaseState);
            }
        }
    }

    public void Exit(Enemy enemy)
    {
    }
}
