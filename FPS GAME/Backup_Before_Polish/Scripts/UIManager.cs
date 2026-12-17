using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// OBSERVER PATTERN - Observer.
// Subscribes to PlayerHealth, Gun and Enemy events in OnEnable and unsubscribes in OnDisable.
// The subjects no longer know the UI exists.
public class UIManager : MonoBehaviour
{
    public static UIManager instance;

    [Header("Subject to observe")]
    public PlayerHealth playerHealth;

    [Header("UI")]
    public GameObject hitUI;
    public GameObject deathUI;
    public GameObject pauseUI;
    public TextMeshProUGUI ammoText;
    public TextMeshProUGUI killText;
    public Image healthBar;
    public Gradient healthGradient;

    private int kills = 0;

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

        Gun.OnAmmoChanged += UpdateAmmoText;
        Gun.OnGunRemoved += ClearAmmoText;

        Enemy.OnEnemyDied += HandleEnemyDied;
    }

    void OnDisable()
    {
        playerHealth.OnHealthChanged -= SetHealthValue;
        playerHealth.OnPlayerDamaged -= HandlePlayerDamaged;
        playerHealth.OnPlayerDied -= EnableDeathUI;

        Gun.OnAmmoChanged -= UpdateAmmoText;
        Gun.OnGunRemoved -= ClearAmmoText;

        Enemy.OnEnemyDied -= HandleEnemyDied;
    }

    void Start()
    {
        killText.text = "Kills: 0";
    }

    // ---------- Event handlers ----------

    void HandlePlayerDamaged(int damage)
    {
        InstantiateHitUI();
    }

    void UpdateAmmoText(int currentAmmo, int magazineSize)
    {
        ammoText.text = currentAmmo.ToString();
    }

    void ClearAmmoText()
    {
        ammoText.text = "";
    }

    void HandleEnemyDied(Enemy enemy)
    {
        kills++;
        killText.text = "Kills: " + kills;
    }

    // ---------- UI actions ----------

    public void InstantiateHitUI()
    {
        // Spawn the red flash inside the canvas (this object)
        Instantiate(hitUI, transform);
    }

    public void EnableDeathUI()
    {
        deathUI.SetActive(true);
    }

    // Called by PausedState on Enter (true) and Exit (false)
    public void SetPauseUI(bool active)
    {
        pauseUI.SetActive(active);
    }

    // Hooked up to the Restart Game button's OnClick in the Inspector
    public void RestartGame()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void SetHealthValue(int health, int maxHealth)
    {
        // The bar needs a value from 1 (full) to 0 (empty)
        float floatHealth = (float)health / maxHealth;

        healthBar.color = healthGradient.Evaluate(floatHealth);
        healthBar.fillAmount = floatHealth;
    }
}
