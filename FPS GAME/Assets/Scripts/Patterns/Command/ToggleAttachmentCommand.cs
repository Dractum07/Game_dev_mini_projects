// COMMAND PATTERN - Undoable concrete command. Receiver: WeaponAttachments.
// Toggling is its own opposite, so Undo just toggles again.
public class ToggleAttachmentCommand : IUndoableCommand
{
    private readonly WeaponAttachments weaponAttachments;
    private readonly AttachmentType attachmentType;

    public ToggleAttachmentCommand(WeaponAttachments weaponAttachments, AttachmentType attachmentType)
    {
        this.weaponAttachments = weaponAttachments;
        this.attachmentType = attachmentType;
    }

    public string Name => "Toggle " + attachmentType;

    public void Execute()
    {
        weaponAttachments.ToggleAttachment(attachmentType);
    }

    public void Undo()
    {
        weaponAttachments.ToggleAttachment(attachmentType);
    }
}
