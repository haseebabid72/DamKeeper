using System.Collections.Generic;
using UnityEngine;
using DamKeeper.Core;
using DamKeeper.Data;

namespace DamKeeper.Systems
{
    /// <summary>
    /// Object-pooled spawner for Physics DebrisLog river hazards in Stages 6-10.
    /// </summary>
    public class DebrisSpawner : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private Material logMaterial;
        [SerializeField] private GameObject logModelPrefab;
        [SerializeField] private int poolPrewarmCount = 5;

        [Header("Hazard Tuning")]
        [SerializeField] private double clearRewardCoins = 15.0;
        [SerializeField] private float wheelImpactDamage = 22f;

        private ObjectPool<DebrisLog> _logPool;
        private readonly List<DebrisLog> _activeLogs = new List<DebrisLog>();
        private float _spawnTimer;

        // Pre-configured river branch paths from upstream source down through wheel slots to village
        private static readonly Vector3[] LeftBranchPath =
        {
            new Vector3(0f, 0.45f, 8.6f),
            new Vector3(0f, 0.45f, 4.6f),
            new Vector3(-3.2f, 0.45f, 1.0f),
            new Vector3(-3.2f, 0.45f, -1.0f),
            new Vector3(0f, 0.45f, -7.8f)
        };

        private static readonly Vector3[] RightBranchPath =
        {
            new Vector3(0f, 0.45f, 8.6f),
            new Vector3(0f, 0.45f, 4.6f),
            new Vector3(2.4f, 0.45f, 1.0f),
            new Vector3(2.4f, 0.45f, -1.1f),
            new Vector3(0f, 0.45f, -7.8f)
        };

        public int PoolTotalCreated => _logPool != null ? _logPool.TotalCreated : 0;
        public int ActiveLogCount => _activeLogs.Count;

        public void Configure(GameManager manager, Material mat, GameObject modelPrefab = null)
        {
            gameManager = manager;
            logMaterial = mat;
            logModelPrefab = modelPrefab;
            if (Application.isPlaying) EnsurePool();
        }

        private void Awake()
        {
            EnsurePool();
        }

        private void EnsurePool()
        {
            if (_logPool != null) return;
            _logPool = new ObjectPool<DebrisLog>(CreatePooledLog, transform, poolPrewarmCount);
        }

        private DebrisLog CreatePooledLog()
        {
            GameObject logObj = new GameObject("PooledDebrisLog");
            BoxCollider col = logObj.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(0.75f, 0.65f, 1.75f);

            if (logModelPrefab != null)
            {
                GameObject visual = Instantiate(logModelPrefab, logObj.transform);
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
                visual.transform.localScale = Vector3.one * 2.2f;
            }
            else
            {
                GameObject fallback = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                fallback.transform.SetParent(logObj.transform, false);
                fallback.transform.localScale = new Vector3(0.45f, 0.72f, 0.45f);
                fallback.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Destroy(fallback.GetComponent<Collider>());
                if (logMaterial != null) fallback.GetComponent<Renderer>().sharedMaterial = logMaterial;
            }

            logObj.AddComponent<Rigidbody>();
            return logObj.AddComponent<DebrisLog>();
        }

        public void ResetSpawner()
        {
            EnsurePool();
            for (int i = _activeLogs.Count - 1; i >= 0; i--)
            {
                if (_activeLogs[i] != null) _logPool.Release(_activeLogs[i]);
            }
            _activeLogs.Clear();
            _spawnTimer = 4.5f;
        }

        public DebrisLog SpawnLogNow(bool useLeftBranch = true)
        {
            EnsurePool();
            DebrisLog log = _logPool.Get();
            Vector3[] path = useLeftBranch ? LeftBranchPath : RightBranchPath;
            log.Launch(path, clearRewardCoins, wheelImpactDamage, HandleLogDespawn);
            _activeLogs.Add(log);
            return log;
        }

        private void Update()
        {
            if (gameManager == null || gameManager.CurrentState != GameState.Playing) return;
            StageConfigSO stage = gameManager.CurrentStage;
            if (stage == null || !stage.hasDebrisLogs) return;
            if (_activeLogs.Count >= stage.maxActiveDebrisLogs) return;

            _spawnTimer -= Time.deltaTime;
            if (_spawnTimer <= 0f)
            {
                _spawnTimer = stage.debrisSpawnInterval;
                SpawnLogNow(Random.value >= 0.5f);
            }
        }

        private void HandleLogDespawn(DebrisLog log, bool clearedByPlayer)
        {
            if (log == null) return;
            _activeLogs.Remove(log);

            if (clearedByPlayer && gameManager != null)
            {
                gameManager.AddCoins(log.ClearRewardCoins);
                FeedbackManager.Instance?.PlayCoinFeedback(log.transform.position, $"+{NumberFormatter.Format(log.ClearRewardCoins)} LOG!");
            }

            _logPool?.Release(log);
        }
    }
}
