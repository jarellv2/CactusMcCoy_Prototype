using UnityEngine;

public class EnemyDeadState : MonoBehaviour, IEnemyState
{
    private EnemyPatrol _enemyController;

    public void Handle(EnemyPatrol enemyController)
    {
        if (!_enemyController)
            _enemyController = enemyController;

        GameManager.Instance?.NotifyEnemyDefeated();
        _enemyController.gameObject.SetActive(false);
    }
}