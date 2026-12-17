using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// COMMAND PATTERN - Invoker.
// This is now the ONLY script that receives the PlayerInput messages (except Look).
// It turns each input into a command object, executes it, keeps a history,
// and keeps a stack of undoable commands for the Undo key (Z).
public class InputHandler : MonoBehaviour
{
    [Header("Debug History")]
    public TextMeshProUGUI historyText;
    public int maxHistoryLines = 10;

    private PlayerMovement playerMovement;
    private PlayerShooting playerShooting;
    private WeaponAttachments weaponAttachments;

    private readonly List<string> history = new List<string>();
    private readonly Stack<IUndoableCommand> undoStack = new Stack<IUndoableCommand>();

    void Awake()
    {
        playerMovement = GetComponent<PlayerMovement>();
        playerShooting = GetComponent<PlayerShooting>();
        weaponAttachments = GetComponent<WeaponAttachments>();
    }

    void Start()
    {
        UpdateHistoryText();
    }

    void ExecuteCommand(ICommand command)
    {
        command.Execute();

        if (command is IUndoableCommand undoableCommand)
        {
            undoStack.Push(undoableCommand);
        }

        AddToHistory(command.Name);
    }

    // ---------- Input messages from PlayerInput (Send Messages) ----------

    void OnMovement(InputValue value)
    {
        ExecuteCommand(new MoveCommand(playerMovement, value.Get<Vector2>()));
    }

    void OnJump()
    {
        ExecuteCommand(new JumpCommand(playerMovement));
    }

    void OnShoot()
    {
        ExecuteCommand(new ShootCommand(playerShooting));
    }

    void OnShootRelease()
    {
        ExecuteCommand(new ShootReleaseCommand(playerShooting));
    }

    void OnAim()
    {
        ExecuteCommand(new AimCommand(playerShooting, true));
    }

    void OnAimRelease()
    {
        ExecuteCommand(new AimCommand(playerShooting, false));
    }

    void OnReload()
    {
        ExecuteCommand(new ReloadCommand(playerShooting));
    }

    void OnDrop()
    {
        // Nothing to drop, so don't create a command (and don't fill the undo stack)
        if (playerShooting.gun == null) return;

        ExecuteCommand(new DropCommand(playerShooting));
    }

    void OnPickUp()
    {
        // Only pick up if we are looking at a weapon (it is highlighted)
        if (Pickup.lookedAtPickup == null) return;

        ExecuteCommand(new PickUpCommand(playerShooting, Pickup.lookedAtPickup));
    }

    void OnToggleScope()
    {
        ExecuteCommand(new ToggleAttachmentCommand(weaponAttachments, AttachmentType.Scope));
    }

    void OnToggleSilencer()
    {
        ExecuteCommand(new ToggleAttachmentCommand(weaponAttachments, AttachmentType.Silencer));
    }

    void OnToggleExtendedMag()
    {
        ExecuteCommand(new ToggleAttachmentCommand(weaponAttachments, AttachmentType.ExtendedMag));
    }

    void OnToggleRapidFire()
    {
        ExecuteCommand(new ToggleAttachmentCommand(weaponAttachments, AttachmentType.RapidFire));
    }

    void OnToggleDamageBoost()
    {
        ExecuteCommand(new ToggleAttachmentCommand(weaponAttachments, AttachmentType.DamageBoost));
    }

    void OnPause()
    {
        if (GameStateManager.instance == null) return;

        ExecuteCommand(new PauseCommand(GameStateManager.instance));
    }

    void OnUndo()
    {
        if (undoStack.Count == 0)
        {
            AddToHistory("Undo (nothing to undo)");
            return;
        }

        IUndoableCommand command = undoStack.Pop();
        command.Undo();
        AddToHistory("UNDO " + command.Name);
    }

    // ---------- Command history (debug list on screen) ----------

    void AddToHistory(string entry)
    {
        history.Insert(0, entry);

        if (history.Count > maxHistoryLines)
        {
            history.RemoveAt(history.Count - 1);
        }

        UpdateHistoryText();
    }

    void UpdateHistoryText()
    {
        if (historyText == null) return;

        // Newest command on top at full brightness, older ones fade out
        var text = new StringBuilder();
        text.Append($"<color=#FFB840><b>COMMANDS</b></color>  <color=#FFFFFF80>Z undo · {undoStack.Count} undoable</color>");

        for (int i = 0; i < history.Count; i++)
        {
            float t = i / (float)Mathf.Max(1, maxHistoryLines - 1);
            int alpha = Mathf.RoundToInt(Mathf.Lerp(230f, 60f, t));
            text.Append($"\n<alpha=#{alpha:X2}>{history[i]}");
        }

        historyText.text = text.ToString();
    }
}
