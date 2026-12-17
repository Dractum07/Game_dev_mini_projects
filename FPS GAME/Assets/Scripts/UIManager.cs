using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// OBSERVER PATTERN - Observer.
// Subscribes to PlayerHealth, WeaponAttachments, Gun, Enemy and Pickup events in OnEnable and
// unsubscribes in OnDisable. The subjects no longer know the UI exists.
public class UIManager : MonoBehaviour
{
    public static UIManager instance;

    // Display names in AttachmentType order
    static readonly string[] AttachmentNames = { "SCOPE", "SILENCER", "EXTENDED MAG", "RAPID FIRE", "DAMAGE BOOST" };

    [Header("Subjects to observe")]
    public PlayerHealth playerHealth;
    public PlayerShooting playerShooting;
    public WeaponAttachments weaponAttachments;

    [Header("Screens")]
    public GameObject hitUI;
    public GameObject deathUI;
    public GameObject pauseUI;
    public GameObject victoryUI;
    public TextMeshProUGUI deathStatsText;
    public TextMeshProUGUI victoryStatsText;

    [Header("Health")]
    public Image healthBar;
    public Image healthTrail;          // white bar that slides down after the real one (shows the damage taken)
    public TextMeshProUGUI healthText;
    public Gradient healthGradient;
    public Image lowHealthVignette;

    [Header("Weapon")]
    public TextMeshProUGUI weaponNameText;
    public TextMeshProUGUI weaponStatsText;
    public TextMeshProUGUI ammoText;
    public TextMeshProUGUI ammoHintText;
    public Image reloadBar;
    public Image[] attachmentChips;                 // AttachmentType order
    public TextMeshProUGUI[] attachmentChipLabels;  // AttachmentType order

    [Header("Objective")]
    public TextMeshProUGUI killText;
    public TextMeshProUGUI enemiesText;

    [Header("Prompts")]
    public GameObject interactPrompt;
    public TextMeshProUGUI interactText;
    public CanvasGroup toast;
    public TextMeshProUGUI toastText;

    [Header("Colors")]
    public Color accentColor = new Color(1f, 0.72f, 0.25f);
    public Color dangerColor = new Color(1f, 0.32f, 0.3f);
    public Color chipOffColor = new Color(1f, 1f, 1f, 0.08f);
    public Color chipOffTextColor = new Color(1f, 1f, 1f, 0.45f);
    public Color chipOnTextColor = new Color(0.08f, 0.08f, 0.1f);

    private int kills = 0;
    private int shotsFired = 0;
    private int shotsHit = 0;

    private float healthFraction = 1f;
    private float trailFraction = 1f;
    private float trailDelay;

    private int currentAmmo;
    private int magazineSize;
    private bool isReloading;

    private Coroutine reloadRoutine;
    private Coroutine toastRoutine;

    void Awake()
    {
        instance = this;

        // Time scale is not reset when a scene reloads, so make sure the game runs
        Time.timeScale = 1;
    }

    void OnEnable()
    {
        playerHealth.OnHealthChanged += SetHealthValue;
        playerHealth.OnPlayerDamaged += HandlePlayerDamaged;
        playerHealth.OnPlayerDied += EnableDeathUI;

        weaponAttachments.OnAttachmentsChanged += RefreshWeaponPanel;
        weaponAttachments.OnAttachmentAdded += HandleAttachmentAdded;

        Gun.OnAmmoChanged += UpdateAmmoText;
        Gun.OnGunRemoved += ClearAmmoText;
        Gun.OnShot += HandleShot;
        Gun.OnReloadStarted += HandleReloadStarted;

        Enemy.OnEnemyDied += HandleEnemyDied;
        Enemy.OnEnemyHit += HandleEnemyHit;

        Pickup.OnLookedAtChanged += HandleLookedAtChanged;
    }

    void OnDisable()
    {
        playerHealth.OnHealthChanged -= SetHealthValue;
        playerHealth.OnPlayerDamaged -= HandlePlayerDamaged;
        playerHealth.OnPlayerDied -= EnableDeathUI;

        weaponAttachments.OnAttachmentsChanged -= RefreshWeaponPanel;
        weaponAttachments.OnAttachmentAdded -= HandleAttachmentAdded;

        Gun.OnAmmoChanged -= UpdateAmmoText;
        Gun.OnGunRemoved -= ClearAmmoText;
        Gun.OnShot -= HandleShot;
        Gun.OnReloadStarted -= HandleReloadStarted;

        Enemy.OnEnemyDied -= HandleEnemyDied;
        Enemy.OnEnemyHit -= HandleEnemyHit;

        Pickup.OnLookedAtChanged -= HandleLookedAtChanged;
    }

    void Start()
    {
        killText.text = "KILLS  <b>0</b>";
        UpdateEnemiesText();

        interactPrompt.SetActive(false);
        reloadBar.transform.parent.gameObject.SetActive(false);
        toast.alpha = 0f;

        ShowToast("FIND A WEAPON  ·  PRESS <color=#FFB840>E</color> TO PICK IT UP", 4f);
    }

    void Update()
    {
        // The white damage trail waits a moment, then slides down to the real health
        if (trailDelay > 0f)
        {
            trailDelay -= Time.deltaTime;
        }
        else
        {
            trailFraction = Mathf.MoveTowards(trailFraction, healthFraction, Time.deltaTime * 0.6f);
        }
        healthTrail.fillAmount = Mathf.Max(trailFraction, healthFraction);

        // Low health: red edges that pulse
        float danger = Mathf.Clamp01((0.35f - healthFraction) / 0.35f);
        float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 5f);
        Color vignetteColor = lowHealthVignette.color;
        vignetteColor.a = danger * pulse * 0.85f;
        lowHealthVignette.color = vignetteColor;
    }

    // ---------- Event handlers ----------

    void HandlePlayerDamaged(int damage)
    {
        InstantiateHitUI();
    }

    void HandleShot(Gun gun)
    {
        shotsFired++;
    }

    void HandleEnemyHit(Enemy enemy)
    {
        shotsHit++;
    }

    void UpdateAmmoText(int currentAmmo, int magazineSize)
    {
        this.currentAmmo = currentAmmo;
        this.magazineSize = magazineSize;
        RefreshAmmo();
    }

    void ClearAmmoText()
    {
        StopReloadBar();
        ammoText.text = "";
        ammoHintText.text = "";
    }

    void HandleReloadStarted(float duration)
    {
        StopReloadBar();
        reloadRoutine = StartCoroutine(ReloadBar(duration));
    }

    void HandleEnemyDied(Enemy enemy)
    {
        kills++;
        killText.text = $"KILLS  <b>{kills}</b>";
        UpdateEnemiesText();

        if (Enemy.AliveCount > 0)
        {
            ShowToast("ENEMY DOWN", 1.2f);
        }
    }

    void HandleAttachmentAdded(AttachmentType type)
    {
        ShowToast($"<color=#FFB840>{AttachmentNames[(int)type]}</color> ACQUIRED  ·  KEY {(int)type + 1} TOGGLES IT", 2.2f);
    }

    void HandleLookedAtChanged(Pickup pickup)
    {
        interactPrompt.SetActive(pickup != null);

        if (pickup != null)
        {
            string verb = playerShooting.gun != null ? "SWAP TO" : "PICK UP";
            interactText.text = $"<color=#FFB840>[E]</color>  {verb}  <b>{pickup.weaponPrefab.name.ToUpper()}</b>";
        }
    }

    // ---------- Weapon panel ----------

    void RefreshWeaponPanel()
    {
        Gun gun = playerShooting.gun;

        if (gun == null)
        {
            weaponNameText.text = "UNARMED";
            weaponStatsText.text = "Look at a weapon and press E to pick it up";
            ammoText.text = "";
            ammoHintText.text = "";
        }
        else
        {
            // The decorator chain ("AR + Scope + Silencer") is shown after the gun's own name
            IWeaponStats s = gun.Stats;
            string baseName = gun.BaseStats.Description;
            string extras = s.Description.Length > baseName.Length ? s.Description.Substring(baseName.Length) : "";
            weaponNameText.text = $"{baseName.ToUpper()}<size=55%><color=#FFFFFF99>{extras}</color></size>";

            weaponStatsText.text =
                $"DMG <b>{s.Damage}</b>    RPM <b>{60f / s.FireRate:0}</b>    RELOAD <b>{s.ReloadTime:0.0}s</b>    " +
                $"SPREAD <b>{s.Bloom:0.00}</b>    NOISE <b>{s.Noise:0.00}</b>";
        }

        for (int i = 0; i < attachmentChips.Length; i++)
        {
            bool active = weaponAttachments.IsActive((AttachmentType)i);
            attachmentChips[i].color = active ? accentColor : chipOffColor;
            attachmentChipLabels[i].color = active ? chipOnTextColor : chipOffTextColor;
        }

        RefreshAmmo();
    }

    void RefreshAmmo()
    {
        if (playerShooting.gun == null) return;

        float fraction = magazineSize > 0 ? (float)currentAmmo / magazineSize : 0f;
        Color ammoColor = currentAmmo == 0 ? dangerColor : fraction <= 0.25f ? accentColor : Color.white;

        ammoText.text = $"<color=#{ColorUtility.ToHtmlStringRGB(ammoColor)}>{currentAmmo}</color><size=45%><color=#FFFFFF80> / {magazineSize}</color></size>";

        if (isReloading)
        {
            ammoHintText.text = "RELOADING";
            ammoHintText.color = Color.white;
        }
        else if (fraction <= 0.25f)
        {
            ammoHintText.text = "[R] RELOAD";
            ammoHintText.color = ammoColor;
        }
        else
        {
            ammoHintText.text = "";
        }
    }

    IEnumerator ReloadBar(float duration)
    {
        isReloading = true;
        reloadBar.transform.parent.gameObject.SetActive(true);
        RefreshAmmo();

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            reloadBar.fillAmount = t / duration;
            yield return null;
        }

        StopReloadBar();
        RefreshAmmo();
    }

    void StopReloadBar()
    {
        if (reloadRoutine != null)
        {
            StopCoroutine(reloadRoutine);
            reloadRoutine = null;
        }

        isReloading = false;
        reloadBar.transform.parent.gameObject.SetActive(false);
    }

    // ---------- Objective and toasts ----------

    void UpdateEnemiesText()
    {
        enemiesText.text = $"HOSTILES  <b>{Enemy.AliveCount}</b>";
    }

    public void ShowToast(string message, float holdTime = 1.6f)
    {
        if (toastRoutine != null)
        {
            StopCoroutine(toastRoutine);
        }

        toastRoutine = StartCoroutine(ToastRoutine(message, holdTime));
    }

    IEnumerator ToastRoutine(string message, float holdTime)
    {
        toastText.text = message;

        while (toast.alpha < 1f)
        {
            toast.alpha += Time.deltaTime / 0.15f;
            yield return null;
        }

        yield return new WaitForSeconds(holdTime);

        while (toast.alpha > 0f)
        {
            toast.alpha -= Time.deltaTime / 0.4f;
            yield return null;
        }

        toastRoutine = null;
    }

    string StatsLine()
    {
        int accuracy = shotsFired > 0 ? Mathf.RoundToInt(100f * shotsHit / shotsFired) : 0;
        int seconds = Mathf.FloorToInt(Time.timeSinceLevelLoad);

        return $"KILLS  <b>{kills}</b>        ACCURACY  <b>{accuracy}%</b>        TIME  <b>{seconds / 60:00}:{seconds % 60:00}</b>";
    }

    // ---------- UI actions ----------

    public void InstantiateHitUI()
    {
        // Spawn the red flash inside the canvas (this object)
        Instantiate(hitUI, transform);
    }

    public void EnableDeathUI()
    {
        deathStatsText.text = StatsLine();
        deathUI.SetActive(true);
    }

    // Called by PausedState on Enter (true) and Exit (false)
    public void SetPauseUI(bool active)
    {
        pauseUI.SetActive(active);
    }

    // Called by VictoryState on Enter
    public void SetVictoryUI(bool active)
    {
        victoryStatsText.text = StatsLine();
        victoryUI.SetActive(active);
    }

    // Hooked up to the Restart / Play Again buttons' OnClick in the Inspector
    public void RestartGame()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // Hooked up to the Quit buttons' OnClick in the Inspector
    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void SetHealthValue(int health, int maxHealth)
    {
        // The bar needs a value from 1 (full) to 0 (empty)
        float floatHealth = Mathf.Clamp01((float)health / maxHealth);

        if (floatHealth < healthFraction)
        {
            trailDelay = 0.4f;
        }
        healthFraction = floatHealth;

        healthBar.color = healthGradient.Evaluate(floatHealth);
        healthBar.fillAmount = floatHealth;
        healthText.text = Mathf.Max(health, 0).ToString();
    }
}
