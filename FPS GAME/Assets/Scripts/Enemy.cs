using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

// STATE PATTERN - Context.
// The enemy no longer has an enum + switch. It owns one object per state and an EnemyStateMachine
// that runs the current state. The states read and change the enemy's data through this class.
// OBSERVER PATTERN - Subject: announces OnEnemyDied and OnEnemyHit (static, because enemies are many and get destroyed).
public class Enemy : MonoBehaviour
{
    public static event System.Action<Enemy> OnEnemyDied;
    public static event System.Action<Enemy> OnEnemyHit;   // hit by one of the player's bullets

    // How many enemies are still alive (GameStateManager wins the game when it reaches 0)
    public static int AliveCount { get; private set; }

    public int health = 100;
    public Material hitMat;
    public GameObject deathEffect;

    [Header("AI Settings")]
    public int currentPointIndex = 0;
    public Vector3 currentTarget;
    public float positionThreshold = 2f;
    public float idleTime = 5f;
    public float attackDistance = 5f;
    public float maxVisionDistance = 20f;
    public float minimumChasingHealth = 30f;
    public Transform[] patrolPoints;

    [Header("Shooting")]
    public GameObject bulletPrefab;
    public Transform bulletSpawnPoint;
    public float bloom = 0.75f;
    public float fireRate = 0.5f;
    public GameObject weaponFlash;
    public AudioClip shootingSFX;

    [Header("State (debug)")]
    public string currentStateName;
    public TMP_Text stateLabel;   // optional text above the enemy's head

    [Header("Overhead")]
    public Transform overhead;          // label + health bar, turned to face the camera
    public Transform healthBarFill;     // scaled on X from 1 (full) to 0 (dead)

    // One object for each state
    public IdleState IdleState { get; private set; }
    public PatrolState PatrolState { get; private set; }
    public ChaseState ChaseState { get; private set; }
    public AttackState AttackState { get; private set; }

    public IEnemyState CurrentState => stateMachine.CurrentState;

    // Data the states need
    public NavMeshAgent Agent { get; private set; }
    public Transform PlayerTransform { get; private set; }
    public bool CanSeePlayer { get; private set; }
    public Vector3 LastKnownPlayerPosition { get; private set; }
    [HideInInspector] public float idleTimeCounter;

    private EnemyStateMachine stateMachine;
    private Rigidbody rb;
    private Renderer rend;
    private Material originalMaterial;
    private float lastShotTime = 0f;
    private int maxHealth;

    void Awake()
    {
        IdleState = new IdleState();
        PatrolState = new PatrolState();
        ChaseState = new ChaseState();
        AttackState = new AttackState();

        stateMachine = new EnemyStateMachine(this);
        maxHealth = health;
    }

    void OnEnable()
    {
        AliveCount++;
    }

    void OnDisable()
    {
        // Die() disables this script before announcing OnEnemyDied, so the count is already correct then
        AliveCount--;
    }

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rend = GetComponent<Renderer>();
        originalMaterial = rend.material;
        Agent = GetComponent<NavMeshAgent>();

        PlayerTransform = GameObject.FindWithTag("Player").GetComponent<Transform>();

        // All children of the "PatrolPoint" parent are patrol points (but not the parent itself)
        GameObject patrolPointParent = GameObject.FindWithTag("PatrolPoint");
        patrolPoints = patrolPointParent.GetComponentsInChildren<Transform>()
            .Where(t => t != patrolPointParent.transform)
            .ToArray();

        // Idle is the starting state, like the tutorial's "state = State.Idle"
        ChangeState(IdleState);
    }

    void Update()
    {
        LookForPlayer();

        // Replaces the tutorial's switch (state) { ... }
        stateMachine.Update();

        // Stop the rigidbody from fighting the NavMeshAgent
        rb.linearVelocity = Vector3.zero;

        LookAtPlayer();
        SetLastKnownPlayerPosition();

        if (overhead != null)
        {
            // Keep the label and health bar facing the camera
            overhead.rotation = Camera.main.transform.rotation;
        }
    }

    public void ChangeState(IEnemyState newState)
    {
        stateMachine.ChangeState(newState);

        currentStateName = newState.Name;
        if (stateLabel != null)
        {
            stateLabel.text = newState.Name.ToUpper();
            stateLabel.color = StateColor(newState);
        }
    }

    // Calm states are grey/white, hostile ones orange/red, so you can read the AI at a glance
    Color StateColor(IEnemyState state)
    {
        if (state == AttackState) return new Color(1f, 0.3f, 0.25f);
        if (state == ChaseState) return new Color(1f, 0.65f, 0.2f);
        if (state == PatrolState) return new Color(0.85f, 0.9f, 1f);
        return new Color(0.65f, 0.65f, 0.7f);
    }

    void UpdateHealthBar()
    {
        if (healthBarFill == null) return;

        Vector3 scale = healthBarFill.localScale;
        scale.x = Mathf.Clamp01((float)health / maxHealth);
        healthBarFill.localScale = scale;
    }

    public float DistanceToPlayer()
    {
        return Vector3.Distance(transform.position, PlayerTransform.position);
    }

    private void LookForPlayer()
    {
        Vector3 directionToPlayer = PlayerTransform.position - transform.position;

        CanSeePlayer = false;
        if (Physics.Raycast(transform.position, directionToPlayer, out RaycastHit hit, maxVisionDistance))
        {
            CanSeePlayer = hit.transform == PlayerTransform;
        }

        // Rule from the tutorial that applies in every state: seeing the player means chase,
        // unless we are already attacking (or already chasing)
        if (CanSeePlayer && CurrentState != AttackState && CurrentState != ChaseState)
        {
            ChangeState(ChaseState);
        }
    }

    private void LookAtPlayer()
    {
        if (CanSeePlayer)
        {
            // Keep our own y so the enemy doesn't tilt up or down
            transform.LookAt(new Vector3(PlayerTransform.position.x, transform.position.y, PlayerTransform.position.z));
        }
    }

    private void SetLastKnownPlayerPosition()
    {
        if (CanSeePlayer)
        {
            LastKnownPlayerPosition = PlayerTransform.position;
        }
    }

    // Called by AttackState every frame
    public void Shoot()
    {
        if (Time.time > lastShotTime + fireRate)
        {
            Vector3 directionToPlayer = PlayerTransform.position - transform.position;
            directionToPlayer.Normalize();

            Quaternion bulletRotation = Quaternion.LookRotation(directionToPlayer);

            // Random inaccuracy, up to (bloom * 10) degrees in each direction
            float maxInaccuracy = 10f;
            float currentInaccuracy = bloom * maxInaccuracy;
            float randomYaw = Random.Range(-currentInaccuracy, currentInaccuracy);
            float randomPitch = Random.Range(-currentInaccuracy, currentInaccuracy);

            // +90 on Y because the bullet flies along its -right axis
            bulletRotation *= Quaternion.Euler(randomPitch, randomYaw + 90f, 0f);

            Instantiate(bulletPrefab, bulletSpawnPoint.position, bulletRotation);
            Instantiate(weaponFlash, bulletSpawnPoint.position, bulletSpawnPoint.rotation);
            AudioManager.instance.PlaySFX(shootingSFX, 0.5f);

            lastShotTime = Time.time;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        // OnCollisionEnter still runs on a disabled script, so stop here once we're dead
        if (!this.enabled) return;

        if (collision.gameObject.CompareTag("Damage"))
        {
            // Damage now comes from the bullet (set by the gun's decorated stats); 10 if it has none
            Bullet bullet = collision.gameObject.GetComponent<Bullet>();
            health -= bullet != null ? bullet.damage : 10;
            UpdateHealthBar();

            if (bullet != null && bullet.fromPlayer)
            {
                OnEnemyHit?.Invoke(this);
            }

            if (health <= 0)
            {
                Die();
            }
            else
            {
                StartCoroutine(Blink());
            }
        }
    }

    void Die()
    {
        // Disabling first means a second bullet in the same frame can't make us die (and notify) twice
        this.enabled = false;
        OnEnemyDied?.Invoke(this);

        if (deathEffect != null)
        {
            Instantiate(deathEffect, transform.position, Quaternion.identity);
        }

        Destroy(gameObject);
    }

    IEnumerator Blink()
    {
        rend.material = hitMat;
        yield return new WaitForSeconds(0.1f);
        rend.material = originalMaterial;
    }
}
