using UnityEngine;

public interface IEnemyState
{
    void Handle(EnemyPatrol enemyController);
}

public class EnemyStateContext
{
    public IEnemyState CurrentState { get; set; }
    private readonly EnemyPatrol _enemyController;

    public EnemyStateContext(EnemyPatrol enemyController)
    {
        _enemyController = enemyController;
    }

    public void Transition()
    {
        CurrentState.Handle(_enemyController);
    }

    public void Transition(IEnemyState state)
    {
        CurrentState = state;
        CurrentState.Handle(_enemyController);
    }
}

public class EnemyPatrol : MonoBehaviour
{
    [Header("Stats & State Ranges")]
    public float speed = 2f;
    public float chaseSpeed = 3.5f;
    public float patrolDistance = 3f;
    public float chaseRange = 3.5f;
    public float loseRange = 5f;
    public float maxVerticalDetect = 1.2f;
    public int health = 50;
    public float damageCooldown = 1f;

    [HideInInspector] public Vector2 startPos;
    [HideInInspector] public Transform playerTransform;
    [HideInInspector] public Color originalColor = Color.white;

    private IEnemyState _patrolState, _chaseState, _deadState;
    private EnemyStateContext _enemyStateContext;
    private SpriteRenderer _spriteRenderer;
    private float _lastDamageTime = -10f;

    private void Start()
    {
        startPos = transform.position;
        _spriteRenderer = GetComponent<SpriteRenderer>();
        if (_spriteRenderer != null) originalColor = _spriteRenderer.color;

        PlayerController player = FindAnyObjectByType<PlayerController>();
        if (player != null) playerTransform = player.transform;

        _enemyStateContext = new EnemyStateContext(this);
        _patrolState = gameObject.AddComponent<EnemyPatrolState>();
        _chaseState = gameObject.AddComponent<EnemyChaseState>();
        _deadState = gameObject.AddComponent<EnemyDeadState>();

        StartPatrol();
    }

    public void StartPatrol()
    {
        if (IsCurrentState(_patrolState)) return;
        _enemyStateContext.Transition(_patrolState);
        GameManager.Instance?.LogEvent($"{gameObject.name} State -> Patrol");
    }

    public void StartChase()
    {
        if (IsCurrentState(_chaseState)) return;
        _enemyStateContext.Transition(_chaseState);
        GameManager.Instance?.LogEvent($"{gameObject.name} State -> Chase");
    }

    public void TriggerDeath()
    {
        if (IsCurrentState(_deadState)) return;
        _enemyStateContext.Transition(_deadState);
    }

    public bool IsCurrentState(IEnemyState state)
    {
        return _enemyStateContext != null && _enemyStateContext.CurrentState == state;
    }

    public bool CanDetectPlayer(float range)
    {
        if (playerTransform == null) return false;
        float dx = Mathf.Abs(playerTransform.position.x - transform.position.x);
        float dy = Mathf.Abs(playerTransform.position.y - transform.position.y);
        return dx <= range && dy <= maxVerticalDetect;
    }

    public void SetTint(Color c)
    {
        if (_spriteRenderer != null) _spriteRenderer.color = c;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (IsCurrentState(_deadState)) return;

        Bullet b = other.GetComponent<Bullet>();
        if (b != null)
        {
            health -= b.damage;
            b.ReturnToPool();
            if (health <= 0)
            {
                TriggerDeath();
            }
            return;
        }

        if (other.gameObject.name == "Player" && Time.time - _lastDamageTime >= damageCooldown)
        {
            _lastDamageTime = Time.time;
            GameManager.Instance?.TakeDamage(20);
        }
    }
}