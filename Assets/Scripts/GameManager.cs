using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : Subject
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private int playerHealth = 100;
    public bool hasKey = false;
    public bool isGameOver = false;
    public bool isLevelComplete = false;

    public int CurrentHealth => playerHealth;
    public bool HasKey => hasKey;
    public bool IsGameOver => isGameOver;
    public bool IsLevelComplete => isLevelComplete;
    public bool IsBurstMode { get; private set; }
    public int WeaponDamage { get; private set; } = 25;
    public bool IsDllActive { get; private set; }
    public int EnemiesDefeated { get; private set; }
    public string LastEventMessage { get; private set; } = "";

    private HUDController _hudController;
    private AchievementObserver _achievementObserver;
    private DateTime _sessionStartTime;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        _hudController = GetComponent<HUDController>();
        if (_hudController == null) _hudController = gameObject.AddComponent<HUDController>();

        _achievementObserver = GetComponent<AchievementObserver>();
        if (_achievementObserver == null) _achievementObserver = gameObject.AddComponent<AchievementObserver>();
    }

    private void OnEnable()
    {
        if (_hudController) Attach(_hudController);
        if (_achievementObserver) Attach(_achievementObserver);
    }

    private void OnDisable()
    {
        if (_hudController) Detach(_hudController);
        if (_achievementObserver) Detach(_achievementObserver);
    }

    private void Start()
    {
        Time.timeScale = 1f;
        _sessionStartTime = DateTime.Now;
        LastEventMessage = "Session started";
        NotifyObservers();
    }

    private void OnApplicationQuit()
    {
        TimeSpan duration = DateTime.Now.Subtract(_sessionStartTime);
        Debug.Log("Game session lasted: " + duration);
    }

    public void TakeDamage(int dmg)
    {
        if (isGameOver || isLevelComplete) return;

        playerHealth = Mathf.Max(0, playerHealth - dmg);
        LastEventMessage = $"Player took {dmg} dmg (HP: {playerHealth})";

        if (playerHealth <= 0)
        {
            isGameOver = true;
            Time.timeScale = 0f;
            LastEventMessage = "GAME OVER triggered";
        }

        NotifyObservers();
    }

    public void CollectKey()
    {
        if (hasKey) return;

        hasKey = true;
        LastEventMessage = "Key collected -> Door unlocked";
        NotifyObservers();
    }

    public void CompleteLevel()
    {
        if (isGameOver || isLevelComplete) return;

        isLevelComplete = true;
        Time.timeScale = 0f;
        LastEventMessage = "LEVEL COMPLETE!";
        NotifyObservers();
    }

    public void NotifyWeaponModeChanged(bool isBurst, int damage, bool isDllActive)
    {
        IsBurstMode = isBurst;
        WeaponDamage = damage;
        IsDllActive = isDllActive;
        LastEventMessage = $"Mode: {(isBurst ? "Burst" : "Single")} | Dmg: {damage} ({(isDllActive ? "DLL" : "C#")})";
        NotifyObservers();
    }

    public void NotifyEnemyDefeated()
    {
        EnemiesDefeated++;
        LastEventMessage = $"Enemy defeated (Total: {EnemiesDefeated})";
        NotifyObservers();
    }

    public void LogEvent(string message)
    {
        LastEventMessage = message;
        NotifyObservers();
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}