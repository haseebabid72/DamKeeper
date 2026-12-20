using UnityEngine;

namespace DamKeeper.Systems
{
    /// <summary>
    /// Animates a river segment's scrolling flow texture, width, color intensity, and particles based on water flow rate.
    /// </summary>
    public class RiverBranchVisual : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Renderer waterRenderer;
        [SerializeField] private ParticleSystem flowParticles;

        [Header("Flow Visual Tuning")]
        [SerializeField] private float baseScrollSpeed = 0.45f;
        [SerializeField] private float scrollSpeedPerFlow = 0.28f;
        [SerializeField] private float minWidthScale = 0.12f;
        [SerializeField] private float maxWidthScale = 1.18f;
        [SerializeField] private float referenceMaxFlow = 5.0f;
        [SerializeField] private bool isJunctionPool = false;
        [SerializeField] private Color dryColor = new Color(0.75f, 0.84f, 0.86f, 1f);
        [SerializeField] private Color normalColor = new Color(0.96f, 0.99f, 1.0f, 1f);
        [SerializeField] private Color surgeColor = new Color(1.04f, 1.10f, 1.16f, 1f);

        private Material _runtimeMaterial;
        private Vector3 _initialScale;
        private Vector3 _initialLocalPos;
        private Vector2 _uvOffset;
        private float _currentFlow;
        private float _targetFlow;
        private bool _initialized;
        private bool _usesCustomWaterShader;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int FlowSpeedId = Shader.PropertyToID("_FlowSpeed");
        private static readonly int FlowIntensityId = Shader.PropertyToID("_FlowIntensity");
        private static readonly int WaterOpacityId = Shader.PropertyToID("_WaterOpacity");

        private void Awake()
        {
            InitializeIfNeeded();
        }

        public void Configure(Renderer targetRenderer, ParticleSystem particles = null, bool junctionPool = false)
        {
            waterRenderer = targetRenderer;
            flowParticles = particles;
            isJunctionPool = junctionPool;
            _initialized = false;
            InitializeIfNeeded();
        }

        private void InitializeIfNeeded()
        {
            if (_initialized) return;
            _initialScale = transform.localScale;
            _initialLocalPos = transform.localPosition;

            if (waterRenderer != null)
            {
                // Clone material at runtime so each branch animates independently without mutating shared assets.
                _runtimeMaterial = Application.isPlaying ? waterRenderer.material : waterRenderer.sharedMaterial;
                _usesCustomWaterShader = _runtimeMaterial != null && _runtimeMaterial.HasProperty(FlowSpeedId);
            }

            _initialized = true;
        }

        /// <summary>
        /// Sets the current water flow rate (units/sec) passing through this river segment.
        /// </summary>
        public void SetFlow(float flowUnitsPerSecond)
        {
            InitializeIfNeeded();
            _targetFlow = Mathf.Max(0f, flowUnitsPerSecond);

            // Apply immediately in EditMode or on first frame so previews & tests reflect exact flow
            if (!Application.isPlaying)
            {
                _currentFlow = _targetFlow;
                ApplyFlowVisuals(_currentFlow);
            }
        }

        private void ApplyFlowVisuals(float flow)
        {
            float normalized = Mathf.Clamp01(flow / Mathf.Max(0.1f, referenceMaxFlow));
            float fillT = Mathf.Clamp01(flow / 0.45f); // 0 -> completely drained dry, 1 -> full channel
            float widthFactor = Mathf.Lerp(minWidthScale, maxWidthScale, normalized);

            if (isJunctionPool)
            {
                float poolScale = Mathf.Lerp(0.18f, 1.05f, Mathf.Sqrt(normalized));
                transform.localScale = new Vector3(_initialScale.x * poolScale, _initialScale.y, _initialScale.z * poolScale);
            }
            else
            {
                transform.localScale = new Vector3(_initialScale.x * widthFactor, _initialScale.y, _initialScale.z);
            }

            // Sink water level smoothly into the pebble riverbed as flow approaches 0
            float yDrop = Mathf.Lerp(-0.11f, 0.015f * normalized, fillT);
            transform.localPosition = new Vector3(_initialLocalPos.x, _initialLocalPos.y + yDrop, _initialLocalPos.z);

            if (waterRenderer != null)
            {
                waterRenderer.enabled = flow > 0.015f;
            }

            if (_runtimeMaterial != null)
            {
                Color targetColor = flow <= 0.05f
                    ? dryColor
                    : Color.Lerp(normalColor, surgeColor, Mathf.Clamp01((flow - 2.0f) / 4.0f));

                if (_runtimeMaterial.HasProperty(BaseColorId))
                    _runtimeMaterial.SetColor(BaseColorId, targetColor);
                else if (_runtimeMaterial.HasProperty(ColorId))
                    _runtimeMaterial.SetColor(ColorId, targetColor);

                if (_usesCustomWaterShader)
                {
                    float speed = flow > 0.05f ? 0.35f + flow * 0.24f : 0.06f;
                    float streak = flow > 0.05f ? Mathf.Lerp(0.25f, 1.35f, normalized) : 0.05f;
                    _runtimeMaterial.SetFloat(FlowSpeedId, speed);
                    _runtimeMaterial.SetFloat(FlowIntensityId, streak);
                    if (_runtimeMaterial.HasProperty(WaterOpacityId))
                    {
                        _runtimeMaterial.SetFloat(WaterOpacityId, Mathf.SmoothStep(0f, 1f, fillT));
                    }
                }
            }

            if (flowParticles != null)
            {
                var emission = flowParticles.emission;
                emission.rateOverTime = flow > 0.05f ? 4f + flow * 5f : 0f;
            }
        }

        private void Update()
        {
            if (!_initialized) return;

            if (Application.isPlaying)
            {
                _currentFlow = Mathf.Lerp(_currentFlow, _targetFlow, Mathf.Clamp01(Time.deltaTime * 8f));
                ApplyFlowVisuals(_currentFlow);
            }

            if (_runtimeMaterial == null || _usesCustomWaterShader) return;

            float scrollSpeed = _currentFlow > 0.05f
                ? baseScrollSpeed + _currentFlow * scrollSpeedPerFlow
                : 0.04f;

            _uvOffset.y -= scrollSpeed * Time.deltaTime;
            _runtimeMaterial.mainTextureOffset = _uvOffset;
        }
    }
}
