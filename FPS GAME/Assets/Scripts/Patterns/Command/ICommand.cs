// COMMAND PATTERN - Command interface.
// Every player action is wrapped in an object that knows how to Execute itself.
public interface ICommand
{
    string Name { get; }
    void Execute();
}
