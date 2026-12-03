using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.Profiling;
using Debug = UnityEngine.Debug;

public abstract class ProjectileSpawner : MonoBehaviour
{
    public abstract Bullet CreateBullet(Vector2 pos, float dir, int damage, float lifetime = 2.0f);
}

public class ProjectileFactory : ProjectileSpawner
{
    public static ProjectileFactory Instance { get; private set; }

    [Header("Factory & Unity ObjectPool Settings")]
    public GameObject bulletPrefab;
    public int stackDefaultCapacity = 500;
    public int maxPoolSize = 500;
    public bool useObjectPooling = true;

    [Header("Profiling Stress Test")]
    public int stressTestCount = 500;

    private ObjectPool<Bullet> _pool;
    private Transform _poolContainer;

    public IObjectPool<Bullet> Pool
    {
        get
        {
            if (_pool == null)
            {
                _pool = new ObjectPool<Bullet>(
                    CreatedPooledItem,
                    OnTakeFromPool,
                    OnReturnedToPool,
                    OnDestroyPoolObject,
                    true,
                    stackDefaultCapacity,
                    maxPoolSize);
            }
            return _pool;
        }
    }

    public int PoolInactiveCount => _pool != null ? _pool.CountInactive : 0;
    public int PoolActiveCount => _pool != null ? _pool.CountActive : 0;
    public double LastBenchmarkMs { get; private set; }
    public long LastBenchmarkAllocBytes { get; private set; }
    public string LastBenchmarkMode { get; private set; } = "None";

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        _poolContainer = new GameObject("BulletPool_Container").transform;
        PrewarmPool(stackDefaultCapacity);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.P))
        {
            useObjectPooling = !useObjectPooling;
            string mode = useObjectPooling ? "OBJECT POOL (Optimized)" : "INSTANTIATE/DESTROY (Unoptimized)";
            GameManager.Instance?.LogEvent("Spawn Mode -> " + mode);
        }

        if (Input.GetKeyDown(KeyCode.T))
        {
            RunStressTest();
        }
    }

    private void PrewarmPool(int count)
    {
        if (bulletPrefab == null) return;

        List<Bullet> temp = new List<Bullet>(count);
        for (int i = 0; i < count; i++)
        {
            temp.Add(Pool.Get());
        }
        for (int i = 0; i < temp.Count; i++)
        {
            Pool.Release(temp[i]);
        }
    }

    private Bullet CreatedPooledItem()
    {
        GameObject obj = Instantiate(bulletPrefab, _poolContainer);
        Bullet bullet = obj.GetComponent<Bullet>();
        if (bullet == null) bullet = obj.AddComponent<Bullet>();
        bullet.Pool = Pool;
        return bullet;
    }

    private void OnTakeFromPool(Bullet bullet)
    {
        bullet.gameObject.SetActive(true);
    }

    private void OnReturnedToPool(Bullet bullet)
    {
        bullet.gameObject.SetActive(false);
    }

    private void OnDestroyPoolObject(Bullet bullet)
    {
        Destroy(bullet.gameObject);
    }

    public void SpawnShot(Vector2 pos, float dir, bool burstMode, int damage)
    {
        if (!burstMode)
        {
            CreateBullet(pos, dir, damage);
        }
        else
        {
            StartCoroutine(BurstRoutine(pos, dir, damage));
        }
    }

    private IEnumerator BurstRoutine(Vector2 pos, float dir, int damage)
    {
        for (int i = 0; i < 3; i++)
        {
            CreateBullet(pos, dir, damage);
            yield return new WaitForSeconds(0.1f);
        }
    }

    public override Bullet CreateBullet(Vector2 pos, float dir, int damage, float lifetime = 2.0f)
    {
        if (bulletPrefab == null) return null;

        if (useObjectPooling)
        {
            Profiler.BeginSample("ObjectPool_GetBullet");
            Bullet bullet = Pool.Get();
            bullet.Initialize(pos, dir, damage, true, lifetime);
            Profiler.EndSample();
            return bullet;
        }
        else
        {
            Profiler.BeginSample("Unoptimized_InstantiateBullet");
            GameObject obj = Instantiate(bulletPrefab, pos, Quaternion.identity);
            Bullet bullet = obj.GetComponent<Bullet>();
            if (bullet == null) bullet = obj.AddComponent<Bullet>();
            bullet.Initialize(pos, dir, damage, false, lifetime);
            Profiler.EndSample();
            return bullet;
        }
    }

    public void RunStressTest()
    {
        string sampleName = useObjectPooling ? "StressTest_ObjectPool_500" : "StressTest_Unoptimized_500";
        long memBefore = GC.GetTotalMemory(false);
        Stopwatch sw = Stopwatch.StartNew();

        Profiler.BeginSample(sampleName);
        Vector2 origin = Vector2.zero;
        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player != null) origin = player.transform.position;

        for (int i = 0; i < stressTestCount; i++)
        {
            Vector2 offset = new Vector2(0f, (i % 20 - 10) * 0.15f);
            CreateBullet(origin + offset, (i % 2 == 0) ? 1f : -1f, MyPlugin.Damage, 0.35f);
        }
        Profiler.EndSample();

        sw.Stop();
        long memAfter = GC.GetTotalMemory(false);

        LastBenchmarkMs = sw.Elapsed.TotalMilliseconds;
        LastBenchmarkAllocBytes = Math.Max(0, memAfter - memBefore);
        LastBenchmarkMode = useObjectPooling ? "Pooled" : "Unpooled";

        string msg = $"Stress ({LastBenchmarkMode}, {stressTestCount}): {LastBenchmarkMs:F2} ms | +{LastBenchmarkAllocBytes / 1024f:F1} KB";
        Debug.Log(msg);
        GameManager.Instance?.LogEvent(msg);
    }
}