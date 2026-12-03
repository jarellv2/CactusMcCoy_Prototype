using UnityEngine;

public class EnemyChaseState : MonoBehaviour, IEnemyState
{
    private EnemyPatrol _enemyController;

    public void Handle(EnemyPatrol enemyController)
    {
        if (!_enemyController)
            _enemyController = enemyController;

        _enemyController.SetTint(Color.red);
    }

    private void Update()
    {
        if (_enemyController != null && _enemyController.IsCurrentState(this))
        {
            if (_enemyController.playerTransform == null) return;

            float diffX = _enemyController.playerTransform.position.x - _enemyController.transform.position.x;
            if (Mathf.Abs(diffX) > 0.1f)
            {
                float dir = Mathf.Sign(diffX);
                float minX = _enemyController.startPos.x - _enemyController.patrolDistance;
                float maxX = _enemyController.startPos.x + _enemyController.patrolDistance;
                float nextX = Mathf.Clamp(_enemyController.transform.position.x + dir * _enemyController.chaseSpeed * Time.deltaTime, minX, maxX);

                _enemyController.transform.position = new Vector2(nextX, _enemyController.transform.position.y);
            }

            if (!_enemyController.CanDetectPlayer(_enemyController.loseRange))
            {
                _enemyController.StartPatrol();
            }
        }
    }
}