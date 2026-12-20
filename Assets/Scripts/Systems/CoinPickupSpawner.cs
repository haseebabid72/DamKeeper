using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using DamKeeper.Core;
using DamKeeper.Data;

namespace DamKeeper.Systems
{
    /// <summary>
    /// Pooled spawner for river coin pickups along bank anchors. Handles New Input System raycasts for 3D coins & slots.
    /// </summary>
    public class CoinPickupSpawner : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private EconomyConfigSO economyConfig;
        [SerializeField] private Camera mainCamera;
        [SerializeField] private Transform[] spawnPoints = new Transform[0];
        [SerializeField] private Material coinMaterial;
        [SerializeField] private int poolPrewarmCount = 5;

        private ObjectPool<CoinPickup> _coinPool;
        private readonly List<CoinPickup> _activePickups = new List<CoinPickup>();
        private float _spawnTimer;

        public int PoolTotalCreated => _coinPool != null ? _coinPool.TotalCreated : 0;
        public int PoolAvailable => _coinPool != null ? _coinPool.AvailableCount : 0;
        public int ActivePickupCount => _activePickups.Count;

        public void Configure(GameManager manager, EconomyConfigSO economy, Camera cam, Transform[] points, Material mat)
        {
            gameManager = manager;
            economyConfig = economy;
            mainCamera = cam;
            spawnPoints = points;
            coinMaterial = mat;
            if (Application.isPlaying) EnsurePool();
        }

        private void Awake()
        {
            EnsurePool();
        }

        private void EnsurePool()
        {
            if (_coinPool != null) return;
            _coinPool = new ObjectPool<CoinPickup>(CreatePooledCoin, transform, poolPrewarmCount);
        }

        private CoinPickup CreatePooledCoin()
        {
            GameObject coinObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            coinObj.name = "PooledRiverCoin";
            coinObj.transform.localScale = new Vector3(0.75f, 0.12f, 0.75f);
            coinObj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            if (coinMaterial != null)
            {
                coinObj.GetComponent<Renderer>().sharedMaterial = coinMaterial;
            }

            CapsuleCollider col = coinObj.GetComponent<CapsuleCollider>();
            if (col != null) col.radius = 0.85f;

            return coinObj.AddComponent<CoinPickup>();
        }

        public void ResetSpawner()
        {
            EnsurePool();
            for (int i = _activePickups.Count - 1; i >= 0; i--)
            {
                if (_activePickups[i] != null) _coinPool.Release(_activePickups[i]);
            }
            _activePickups.Clear();
            _spawnTimer = 1.5f;
        }

        /// <summary>
        /// Spawns a coin immediately from the object pool (useful for runtime & automated pool testing).
        /// </summary>
        public CoinPickup SpawnCoinNow()
        {
            EnsurePool();
            if (economyConfig == null || spawnPoints == null || spawnPoints.Length == 0) return null;

            List<Transform> free = new List<Transform>();
            foreach (Transform pt in spawnPoints)
            {
                if (pt == null) continue;
                bool occupied = false;
                foreach (CoinPickup active in _activePickups)
                {
                    if (active != null && Vector3.Distance(active.transform.position, pt.position) < 0.6f)
                    {
                        occupied = true;
                        break;
                    }
                }
                if (!occupied) free.Add(pt);
            }

            if (free.Count == 0) return null;

            Transform chosen = free[Random.Range(0, free.Count)];
            CoinPickup pickup = _coinPool.Get();
            pickup.Initialize(chosen.position, economyConfig.coinPickupValue, HandlePickupCollected);
            _activePickups.Add(pickup);
            return pickup;
        }

        private void Update()
        {
            if (gameManager == null || gameManager.CurrentState != GameState.Playing) return;

            HandleWorldTapInput();
            TickSpawnTimer();
        }

        private void TickSpawnTimer()
        {
            if (economyConfig == null || spawnPoints == null || spawnPoints.Length == 0) return;
            if (_activePickups.Count >= economyConfig.maxActiveCoinPickups) return;

            _spawnTimer -= Time.deltaTime;
            if (_spawnTimer <= 0f)
            {
                _spawnTimer = economyConfig.coinPickupSpawnInterval;
                SpawnCoinNow();
            }
        }

        private void HandlePickupCollected(CoinPickup pickup, double value)
        {
            if (pickup == null) return;
            _activePickups.Remove(pickup);

            if (gameManager != null)
            {
                gameManager.AddCoins(value);
                FeedbackManager.Instance?.PlayCoinFeedback(pickup.transform.position, $"+{NumberFormatter.Format(value)}");
            }

            _coinPool?.Release(pickup);
        }

        private void HandleWorldTapInput()
        {
            var pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame) return;

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera == null) return;

            Vector2 screenPos = pointer.position.ReadValue();
            Ray ray = mainCamera.ScreenPointToRay(screenPos);
            if (!Physics.Raycast(ray, out RaycastHit hit, 120f)) return;

            CoinPickup coin = hit.collider.GetComponentInParent<CoinPickup>();
            if (coin != null)
            {
                coin.Collect();
                return;
            }

            DebrisLog debris = hit.collider.GetComponentInParent<DebrisLog>();
            if (debris != null)
            {
                debris.ClearByPlayerTap();
                return;
            }

            WheelSlot slot = hit.collider.GetComponentInParent<WheelSlot>();
            if (slot != null && gameManager != null)
            {
                if (!slot.IsBuilt) slot.TryBuy(gameManager);
                else if (slot.DamagePercent > 5f) slot.TryRepair(gameManager);
                else slot.TryUpgrade(gameManager);
            }
        }
    }
}
