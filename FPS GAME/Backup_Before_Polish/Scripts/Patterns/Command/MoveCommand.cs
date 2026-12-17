using UnityEngine;

// COMMAND PATTERN - Concrete command. Receiver: PlayerMovement.
// Not undoable: movement is continuous physics, there is nothing sensible to "take back".
public class MoveCommand : ICommand
{
    private readonly PlayerMovement playerMovement;
    private readonly Vector2 direction;

    public MoveCommand(PlayerMovement playerMovement, Vector2 direction)
    {
        this.playerMovement = playerMovement;
        this.direction = direction;
    }

    public string Name => direction == Vector2.zero ? "Stop Moving" : $"Move ({direction.x:0}, {direction.y:0})";

    public void Execute()
    {
        playerMovement.SetMoveInput(direction);
    }
}
