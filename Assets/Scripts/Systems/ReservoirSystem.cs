using UnityEngine;

namespace DamKeeper.Systems
{
    public enum ReservoirMode
    {
        Hold,
        Store,
        Release
    }

    /// <summary>
    /// Stores surplus river water before droughts and releases it back upstream during droughts.
    /// Active in Stages 3-5.
    /// </summary>
    public class ReservoirSystem : MonoBehaviour
    {
        [Header("Visual References")]
        [SerializeField] private GameObject reservoirRoot;
        [SerializeField] private Transform waterLevelFillMesh;
        [SerializeField] private float maxFillScaleY = 1.6f;

        public bool IsEnabled { get; private set; }
        public float MaxCapacity { get; private set; } = 40f;
        public float StoredWater { get; private set; }
        public float ChargeRate { get; private set; } = 2.5f;
        public float ReleaseRate { get; private set; } = 3.5f;
        public ReservoirMode Mode { get; private set; } = ReservoirMode.Hold;
        public bool WasEverEmptyAfterFill { get; private set; }

        public float NormalizedFill => MaxCapacity > 0.01f ? Mathf.Clamp01(StoredWater / MaxCapacity) : 0f;

        private bool _hasBeenPartiallyFilled;

        public void ConfigureVisuals(GameObject root, Transform fillMesh)
        {
            reservoirRoot = root;
            waterLevelFillMesh = fillMesh;
        }

        public void Initialize(bool enabled, float capacity, float chargeRate, float releaseRate)
        {
            IsEnabled = enabled;
            MaxCapacity = Mathf.Max(1f, capacity);
            ChargeRate = Mathf.Max(0.1f, chargeRate);
            ReleaseRate = Mathf.Max(0.1f, releaseRate);
            // Start 50% full so the player immediately understands storage and isn't penalized at t=0.
            StoredWater = enabled ? MaxCapacity * 0.5f : 0f;
            Mode = ReservoirMode.Hold;
            _hasBeenPartiallyFilled = StoredWater > 0.5f;
            WasEverEmptyAfterFill = false;

            if (reservoirRoot != null) reservoirRoot.SetActive(enabled);
            UpdateWaterMesh();
        }

        public void SetMode(ReservoirMode newMode)
        {
            if (Mode == newMode) return;
            Mode = newMode;
            AudioManager.Instance?.PlayReservoir();
        }

        /// <summary>
        /// Modulates incoming source flow by diverting water to storage or releasing stored water.
        /// Returns the resulting downstream flow entering Gate 1.
        /// </summary>
        public float ProcessFlow(float rawSourceFlow, float deltaTime)
        {
            if (!IsEnabled) return rawSourceFlow;

            float outputFlow = rawSourceFlow;

            if (Mode == ReservoirMode.Store && StoredWater < MaxCapacity && rawSourceFlow > 0.5f)
            {
                float maxDivert = Mathf.Min(ChargeRate, rawSourceFlow * 0.45f);
                float spaceLeft = (MaxCapacity - StoredWater) / Mathf.Max(0.0001f, deltaTime);
                float actualDivert = Mathf.Min(maxDivert, spaceLeft);
                StoredWater = Mathf.Min(MaxCapacity, StoredWater + actualDivert * deltaTime);
                outputFlow = Mathf.Max(0f, rawSourceFlow - actualDivert);
                _hasBeenPartiallyFilled = true;
            }
            else if (Mode == ReservoirMode.Release && StoredWater > 0.01f)
            {
                float maxAvailablePerSec = StoredWater / Mathf.Max(0.0001f, deltaTime);
                float actualRelease = Mathf.Min(ReleaseRate, maxAvailablePerSec);
                StoredWater = Mathf.Max(0f, StoredWater - actualRelease * deltaTime);
                outputFlow = rawSourceFlow + actualRelease;

                if (StoredWater <= 0.05f)
                {
                    if (_hasBeenPartiallyFilled) WasEverEmptyAfterFill = true;
                    Mode = ReservoirMode.Hold;
                }
            }

            if (StoredWater <= 0.05f && _hasBeenPartiallyFilled)
            {
                WasEverEmptyAfterFill = true;
            }

            UpdateWaterMesh();
            return outputFlow;
        }

        private void UpdateWaterMesh()
        {
            if (waterLevelFillMesh == null) return;
            float fillRatio = Mathf.Max(0.05f, NormalizedFill);
            Vector3 scale = waterLevelFillMesh.localScale;
            scale.y = fillRatio * maxFillScaleY;
            waterLevelFillMesh.localScale = scale;

            Vector3 pos = waterLevelFillMesh.localPosition;
            pos.y = (scale.y * 0.5f) + 0.08f;
            waterLevelFillMesh.localPosition = pos;
        }
    }
}
