using UnityEngine;

// COMMAND PATTERN - Receiver for PickUpCommand (and DropCommand.Undo).
// It still highlights itself when looked at, but no longer has its own PlayerInput:
// InputHandler reads Pickup.lookedAtPickup and creates a PickUpCommand.
// OBSERVER PATTERN - Subject: announces OnLookedAtChanged so the UI can show the "[E] Pick up" prompt.
public class Pickup : MonoBehaviour
{
    public static event System.Action<Pickup> OnLookedAtChanged;   // (the pickup we look at, or null)

    // The weapon pickup the player is currently looking at (null if none)
    public static Pickup lookedAtPickup;

    public Material highlightMaterial;
    public GameObject weaponPrefab;
    public float lookRange = 3f;

    private Material[] originalMaterials;
    private MeshRenderer[] meshRenderers;
    private bool isLookedAt = false;
    private Camera playerCam;
    private PlayerShooting player;

    void Start()
    {
        // Remember the original materials so we can switch back after highlighting
        meshRenderers = GetComponentsInChildren<MeshRenderer>();
        originalMaterials = new Material[meshRenderers.Length];

        for (int i = 0; i < meshRenderers.Length; i++)
        {
            originalMaterials[i] = meshRenderers[i].material;
        }

        player = FindFirstObjectByType<PlayerShooting>();
        playerCam = player.GetComponentInChildren<Camera>();
    }

    void Update()
    {
        Ray ray = new Ray(playerCam.transform.position, playerCam.transform.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, lookRange))
        {
            if (hit.collider.GetComponentInParent<Pickup>() == this)
            {
                if (!isLookedAt)
                {
                    SetLookedAt(true);
                }
                return;
            }
        }

        if (isLookedAt)
        {
            SetLookedAt(false);
        }
    }

    void OnDisable()
    {
        // A hidden pickup can't stay highlighted or be picked up
        if (isLookedAt)
        {
            SetLookedAt(false);
        }
    }

    void SetLookedAt(bool lookedAt)
    {
        isLookedAt = lookedAt;

        if (lookedAt)
        {
            lookedAtPickup = this;
            OnLookedAtChanged?.Invoke(this);

            foreach (MeshRenderer mr in meshRenderers)
            {
                mr.material = highlightMaterial;
            }
        }
        else
        {
            if (lookedAtPickup == this)
            {
                lookedAtPickup = null;
                OnLookedAtChanged?.Invoke(null);
            }

            for (int i = 0; i < meshRenderers.Length; i++)
            {
                meshRenderers[i].material = originalMaterials[i];
            }
        }
    }

    // Drops the player's current gun, gives them this weapon and hides this pickup.
    // Returns the weapon object that was dropped (null if the player had no gun).
    // The pickup is hidden instead of destroyed (tutorial: Destroy) so Undo can bring it back.
    public GameObject PickUp(PlayerShooting playerShooting)
    {
        GameObject previousWeaponDropped = playerShooting.Drop();
        playerShooting.EquipWeapon(weaponPrefab);

        gameObject.SetActive(false);
        return previousWeaponDropped;
    }
}
