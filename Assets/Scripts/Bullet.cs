using System.Collections;
using UnityEngine;
using UnityEngine.Pool;

public class Bullet : MonoBehaviour
{
    public IObjectPool<Bullet> Pool { get; set; }

    public float direction = 1f;
    public float speed = 12f;
    public int damage = 25;

    [SerializeField] private float timeToSelfDestruct = 2.0f;
    private bool _usePool = true;
    private bool _isReleased = false;

    public void Initialize(Vector2 startPos, float dir, int dmg, bool pooled, float lifetime = 2.0f)
    {
        transform.position = startPos;
        direction = dir;
        damage = dmg;
        _usePool = pooled;
        timeToSelfDestruct = lifetime;
        _isReleased = false;

        StopAllCoroutines();
        StartCoroutine(SelfDestruct());
    }

    private void Update()
    {
        transform.Translate(Vector2.right * direction * speed * Time.deltaTime);
    }

    private IEnumerator SelfDestruct()
    {
        yield return new WaitForSeconds(timeToSelfDestruct);
        ReturnToPool();
    }

    public void ReturnToPool()
    {
        if (_isReleased) return;
        _isReleased = true;

        if (_usePool && Pool != null)
        {
            Pool.Release(this);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        ResetBullet();
    }

    private void ResetBullet()
    {
        direction = 1f;
        damage = 25;
    }
}