using UnityEngine;

public class AchievementObserver : Observer
{
    private GameManager _gameManager;
    private bool _unlockedFirstBlood = false;
    private bool _unlockedKeyMaster = false;
    private bool _unlockedLevelClear = false;
    private string _latestAchievement = "None yet";

    public override void Notify(Subject subject)
    {
        if (!_gameManager)
            _gameManager = subject.GetComponent<GameManager>();

        if (!_gameManager) return;

        if (!_unlockedFirstBlood && _gameManager.EnemiesDefeated >= 1)
        {
            _unlockedFirstBlood = true;
            _latestAchievement = "First Blood (Defeated an Enemy)";
            Debug.Log("Achievement Unlocked: " + _latestAchievement);
        }

        if (!_unlockedKeyMaster && _gameManager.HasKey)
        {
            _unlockedKeyMaster = true;
            _latestAchievement = "Key Master (Collected the Gold Key)";
            Debug.Log("Achievement Unlocked: " + _latestAchievement);
        }

        if (!_unlockedLevelClear && _gameManager.IsLevelComplete)
        {
            _unlockedLevelClear = true;
            _latestAchievement = "Stage Clear (Escaped the Level)";
            Debug.Log("Achievement Unlocked: " + _latestAchievement);
        }
    }

    private void OnGUI()
    {
        GUI.Box(new Rect(Screen.width - 340, Screen.height - 65, 330, 55), "Observer #2: Achievements");
        GUI.Label(new Rect(Screen.width - 330, Screen.height - 40, 310, 20), "Latest: " + _latestAchievement);
    }
}