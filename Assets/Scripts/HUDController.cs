using System.Collections.Generic;
using UnityEngine;

public class HUDController : Observer
{
    private GameManager _gameManager;

    private int _currentHealth = 100;
    private int _weaponDamage = 25;
    private bool _isBurstMode = false;
    private bool _isDllActive = false;
    private bool _hasKey = false;
    private int _enemiesDefeated = 0;
    private bool _isGameOver = false;
    private bool _isLevelComplete = false;

    private bool _isDirty = true;
    private string _cachedHealthLabel = "";
    private string _cachedWeaponLabel = "";
    private string _cachedModeLabel = "";
    private string _cachedKeyLabel = "";

    private readonly Queue<string> _eventLog = new Queue<string>();
    private string _lastLoggedMessage = "";
    private const int MaxLogLines = 5;

    public override void Notify(Subject subject)
    {
        if (!_gameManager)
            _gameManager = subject.GetComponent<GameManager>();

        if (_gameManager)
        {
            _currentHealth = _gameManager.CurrentHealth;
            _weaponDamage = _gameManager.WeaponDamage;
            _isBurstMode = _gameManager.IsBurstMode;
            _isDllActive = _gameManager.IsDllActive;
            _hasKey = _gameManager.HasKey;
            _enemiesDefeated = _gameManager.EnemiesDefeated;
            _isGameOver = _gameManager.IsGameOver;
            _isLevelComplete = _gameManager.IsLevelComplete;

            if (!string.IsNullOrEmpty(_gameManager.LastEventMessage) &&
                _gameManager.LastEventMessage != _lastLoggedMessage)
            {
                _lastLoggedMessage = _gameManager.LastEventMessage;
                _eventLog.Enqueue($"[{Time.time:F1}s] {_lastLoggedMessage}");
                while (_eventLog.Count > MaxLogLines) _eventLog.Dequeue();
            }

            SetDirty();
        }
    }

    private void SetDirty()
    {
        _isDirty = true;
    }

    private void Update()
    {
        if (_isDirty)
        {
            _cachedHealthLabel = "Health: " + _currentHealth;
            _cachedWeaponLabel = $"Weapon Damage: {_weaponDamage} [{(_isDllActive ? "C++ DLL" : "C# Fallback")}]";
            _cachedModeLabel = "Fire Mode (Q): " + (_isBurstMode ? "Burst (3x)" : "Single");
            _cachedKeyLabel = $"Key Collected: {(_hasKey ? "YES" : "NO")} | Kills: {_enemiesDefeated}";
            _isDirty = false;
        }
    }

    private void OnGUI()
    {
        GUI.Box(new Rect(10, 10, 300, 155), "Cactus Prototype HUD (Observer)");
        GUI.Label(new Rect(20, 35, 280, 20), _cachedHealthLabel);
        GUI.Label(new Rect(20, 55, 280, 20), _cachedWeaponLabel);
        GUI.Label(new Rect(20, 75, 280, 20), _cachedModeLabel);
        GUI.Label(new Rect(20, 95, 280, 20), _cachedKeyLabel);
        GUI.Label(new Rect(20, 115, 280, 20), "Controls: WASD/Space | J/Click Shoot | Z Undo");

        if (_currentHealth <= 40 && !_isGameOver)
        {
            GUI.Label(new Rect(20, 135, 280, 20), "WARNING: Low Health!");
        }

        if (ProjectileFactory.Instance != null)
        {
            var pf = ProjectileFactory.Instance;
            float rightX = Screen.width - 340;
            GUI.Box(new Rect(rightX, 10, 330, 130), "ObjectPool & Profiler Control");
            GUI.Label(new Rect(rightX + 10, 35, 310, 20), $"Mode [P]: {(pf.useObjectPooling ? "OBJECT POOL (UnityEngine.Pool)" : "UNOPTIMIZED (Instantiate)")}");
            GUI.Label(new Rect(rightX + 10, 55, 310, 20), $"Pool Inactive: {pf.PoolInactiveCount} | Active: {pf.PoolActiveCount}");
            GUI.Label(new Rect(rightX + 10, 75, 310, 20), $"Last [T] Stress ({pf.LastBenchmarkMode}): {pf.LastBenchmarkMs:F2} ms");
            GUI.Label(new Rect(rightX + 10, 95, 310, 20), $"GC Delta: +{pf.LastBenchmarkAllocBytes / 1024f:F1} KB");
            GUI.Label(new Rect(rightX + 10, 115, 310, 20), "[P] Toggle Pool | [T] Spawn 500 Bullets");
        }

        GUI.Box(new Rect(10, Screen.height - 135, 430, 125), "Observer Notification Log");
        int y = Screen.height - 110;
        foreach (string line in _eventLog)
        {
            GUI.Label(new Rect(20, y, 410, 20), line);
            y += 20;
        }

        if (_isGameOver)
        {
            GUI.Box(new Rect(Screen.width / 2 - 110, Screen.height / 2 - 45, 220, 90), "GAME OVER - YOU DIED");
            if (GUI.Button(new Rect(Screen.width / 2 - 60, Screen.height / 2, 120, 30), "Restart Level"))
            {
                GameManager.Instance.RestartLevel();
            }
        }
        else if (_isLevelComplete)
        {
            GUI.Box(new Rect(Screen.width / 2 - 110, Screen.height / 2 - 45, 220, 90), "LEVEL COMPLETE!");
            if (GUI.Button(new Rect(Screen.width / 2 - 60, Screen.height / 2, 120, 30), "Play Again"))
            {
                GameManager.Instance.RestartLevel();
            }
        }
    }
}