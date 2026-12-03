using UnityEngine;

public class EnemyPatrolState : MonoBehaviour, IEnemyState
{
    private EnemyPatrol _enemyController;
    private float _patrolTimer = 0f;

    public void Handle(EnemyPatrol enemyController)
    {
        if (!_enemyController)
            _enemyController = enemyController;

        _enemyController.SetTint(_enemyController.originalColor);
    }

    private void Update()
    {
        if (_enemyController != null && _enemyController.IsCurrentState(this))
        {
            _patrolTimer += Time.deltaTime;
            float offset = Mathf.PingPong(_patrolTimer * _enemyController.speed, _enemyController.patrolDistance);
            _enemyController.transform.position = new Vector2(_enemyController.startPos.x + offset, _enemyController.transform.position.y);

            if (_enemyController.CanDetectPlayer(_enemyController.chaseRange))
            {
                _enemyController.StartChase();
            }
        }
    }
}