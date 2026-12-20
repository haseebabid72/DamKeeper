using System.Collections;
using System.Collections.Generic;
using Cinemachine;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DamKeeper.Core;

namespace DamKeeper.Systems
{
    /// <summary>
    /// Handles multi-sensory game feel with pooled TMP popups, burst particles, screen flash,
    /// Cinemachine impulse shake (with transform fallback), and AudioManager SFX.
    /// </summary>
    public class FeedbackManager : MonoBehaviour
    {
        public static FeedbackManager Instance { get; private set; }

        [Header("References")]
        [SerializeField] private Camera targetCamera;
        [SerializeField] private CinemachineImpulseSource impulseSource;
        [SerializeField] private RectTransform floatingTextContainer;
        [SerializeField] private ParticleSystem burstParticles;
        [SerializeField] private Image screenFlashOverlay;

        [Header("Camera Shake Tuning")]
        [SerializeField] private float buildShakeIntensity = 0.08f;
        [SerializeField] private float breakShakeIntensity = 0.25f;
        [SerializeField] private float shakeDuration = 0.22f;

        [Header("Floating Text Pool Tuning")]
        [SerializeField] private int popupPoolPrewarm = 16;
        [SerializeField] private float floatRisePixels = 85f;
        [SerializeField] private float floatDuration = 0.85f;
        [SerializeField] private float floatingFontSize = 30f;

        private Vector3 _cameraOriginalPos;
        private Coroutine _shakeCoroutine;
        private Coroutine _flashCoroutine;

        private ObjectPool<FloatingTextItem> _popupPool;
        private readonly List<FloatingTextItem> _activePopups = new List<FloatingTextItem>();

        public int PopupPoolTotalCreated => _popupPool != null ? _popupPool.TotalCreated : 0;
        public int PopupPoolActive => _activePopups.Count;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera != null) _cameraOriginalPos = targetCamera.transform.localPosition;
            EnsurePopupPool();
        }

        public void Configure(Camera cam, RectTransform popupContainer, ParticleSystem burst, Image flashOverlay = null, CinemachineImpulseSource impulse = null)
        {
            targetCamera = cam;
            if (targetCamera != null) _cameraOriginalPos = targetCamera.transform.localPosition;
            floatingTextContainer = popupContainer;
            burstParticles = burst;
            screenFlashOverlay = flashOverlay;
            impulseSource = impulse;
            if (Application.isPlaying) EnsurePopupPool();
        }

        private void EnsurePopupPool()
        {
            if (_popupPool != null || floatingTextContainer == null) return;
            _popupPool = new ObjectPool<FloatingTextItem>(CreatePopupItem, floatingTextContainer, popupPoolPrewarm);
        }

        private FloatingTextItem CreatePopupItem()
        {
            GameObject go = new GameObject("PooledFloatingPopup", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(floatingTextContainer, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(280f, 64f);

            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            if (tmp.font == null && TMP_Settings.defaultFontAsset != null)
            {
                tmp.font = TMP_Settings.defaultFontAsset;
            }
            tmp.fontSize = floatingFontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            if (tmp.fontSharedMaterial != null)
            {
                tmp.outlineWidth = 0.22f;
                tmp.outlineColor = new Color32(15, 22, 32, 230);
            }

            FloatingTextItem item = go.AddComponent<FloatingTextItem>();
            item.Configure(rect, tmp);
            return item;
        }

        private void Update()
        {
            for (int i = _activePopups.Count - 1; i >= 0; i--)
            {
                FloatingTextItem item = _activePopups[i];
                if (item == null)
                {
                    _activePopups.RemoveAt(i);
                    continue;
                }

                item.Elapsed += Time.deltaTime;
                float t = item.Elapsed / floatDuration;

                if (t >= 1f)
                {
                    _activePopups.RemoveAt(i);
                    _popupPool?.Release(item);
                    continue;
                }

                Vector3 screenPos = targetCamera != null
                    ? targetCamera.WorldToScreenPoint(item.WorldOrigin)
                    : new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f);

                if (item.Rect != null)
                {
                    item.Rect.position = screenPos + Vector3.up * (t * floatRisePixels);
                }

                if (item.Label != null)
                {
                    Color c = item.Label.color;
                    c.a = Mathf.Lerp(1f, 0f, t * t);
                    item.Label.color = c;
                }
            }
        }

        public void ReleaseAllPopups()
        {
            for (int i = _activePopups.Count - 1; i >= 0; i--)
            {
                _popupPool?.Release(_activePopups[i]);
            }
            _activePopups.Clear();
        }

        public void PlayCoinFeedback(Vector3 worldPos, string text)
        {
            AudioManager.Instance?.PlayCoin();
            EmitBurst(worldPos, new Color(1f, 0.85f, 0.2f), 10);
            SpawnFloatingText(worldPos + Vector3.up * 0.8f, text, new Color(1f, 0.9f, 0.25f));
        }

        public void PlayBuildFeedback(Vector3 worldPos, string text)
        {
            AudioManager.Instance?.PlayBuild();
            EmitBurst(worldPos, new Color(0.56f, 0.83f, 0.88f), 16);
            SpawnFloatingText(worldPos + Vector3.up * 1.2f, text, Color.white);
            TriggerCameraShake(buildShakeIntensity, shakeDuration * 0.75f);
        }

        public void PlayUpgradeFeedback(Vector3 worldPos, string text)
        {
            AudioManager.Instance?.PlayUpgrade();
            EmitBurst(worldPos, new Color(0.36f, 0.85f, 0.45f), 18);
            SpawnFloatingText(worldPos + Vector3.up * 1.2f, text, new Color(0.55f, 1f, 0.6f));
            TriggerCameraShake(buildShakeIntensity * 0.85f, shakeDuration * 0.6f);
        }

        public void PlayGateSlideFeedback()
        {
            AudioManager.Instance?.PlayGateTick();
        }

        public void PlayDamageBreakFeedback(Vector3 worldPos, string text)
        {
            AudioManager.Instance?.PlayAlarm();
            EmitBurst(worldPos, new Color(0.95f, 0.25f, 0.2f), 26);
            SpawnFloatingText(worldPos + Vector3.up * 1.4f, text, new Color(1f, 0.35f, 0.35f));
            TriggerCameraShake(breakShakeIntensity, shakeDuration * 1.5f);
            TriggerScreenFlash(new Color(0.95f, 0.15f, 0.12f, 0.32f), 0.35f);
        }

        public void PlayWinFeedback()
        {
            AudioManager.Instance?.PlayWin();
            TriggerScreenFlash(new Color(0.35f, 0.95f, 0.48f, 0.25f), 0.4f);
        }

        public void PlayFailFeedback()
        {
            AudioManager.Instance?.PlayFail();
            TriggerCameraShake(breakShakeIntensity, shakeDuration * 1.4f);
            TriggerScreenFlash(new Color(0.95f, 0.15f, 0.12f, 0.35f), 0.4f);
        }

        public void SpawnFloatingText(Vector3 worldPos, string message, Color color)
        {
            if (floatingTextContainer == null) return;
            EnsurePopupPool();
            if (_popupPool == null) return;

            Vector3 screenPos = targetCamera != null
                ? targetCamera.WorldToScreenPoint(worldPos)
                : new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f);

            FloatingTextItem item = _popupPool.Get();
            item.Activate(worldPos, screenPos, message, color);
            _activePopups.Add(item);
        }

        public void TriggerCameraShake(float intensity, float duration)
        {
            if (impulseSource != null)
            {
                impulseSource.GenerateImpulse(intensity * 2.4f);
            }
            if (targetCamera == null || !gameObject.activeInHierarchy) return;
            if (_shakeCoroutine != null) StopCoroutine(_shakeCoroutine);
            _shakeCoroutine = StartCoroutine(ShakeRoutine(intensity, duration));
        }

        public void TriggerScreenFlash(Color color, float duration)
        {
            if (screenFlashOverlay == null || !gameObject.activeInHierarchy) return;
            if (_flashCoroutine != null) StopCoroutine(_flashCoroutine);
            _flashCoroutine = StartCoroutine(FlashRoutine(color, duration));
        }

        private IEnumerator ShakeRoutine(float intensity, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float damper = 1f - Mathf.Clamp01(elapsed / duration);
                Vector3 offset = Random.insideUnitSphere * (intensity * damper);
                offset.z = 0f;
                targetCamera.transform.localPosition = _cameraOriginalPos + offset;
                yield return null;
            }
            targetCamera.transform.localPosition = _cameraOriginalPos;
            _shakeCoroutine = null;
        }

        private IEnumerator FlashRoutine(Color flashColor, float duration)
        {
            float elapsed = 0f;
            screenFlashOverlay.enabled = true;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float a = Mathf.Lerp(flashColor.a, 0f, Mathf.Clamp01(elapsed / duration));
                screenFlashOverlay.color = new Color(flashColor.r, flashColor.g, flashColor.b, a);
                yield return null;
            }
            screenFlashOverlay.color = new Color(flashColor.r, flashColor.g, flashColor.b, 0f);
            screenFlashOverlay.enabled = false;
            _flashCoroutine = null;
        }

        private void EmitBurst(Vector3 worldPos, Color color, int count)
        {
            if (burstParticles == null) return;
            burstParticles.transform.position = worldPos + Vector3.up * 0.6f;
            var main = burstParticles.main;
            main.startColor = color;
            burstParticles.Emit(count);
        }
    }
}
