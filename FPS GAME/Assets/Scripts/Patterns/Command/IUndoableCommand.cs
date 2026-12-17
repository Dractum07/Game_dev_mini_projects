// COMMAND PATTERN - A command that can also reverse what it did.
// Only commands where Undo makes sense (drop, pick up, attachments) implement this.
public interface IUndoableCommand : ICommand
{
    void Undo();
}
