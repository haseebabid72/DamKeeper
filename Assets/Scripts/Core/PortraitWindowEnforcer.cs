using UnityEngine;
using UnityEngine.UI;

namespace DamKeeper.Core
{
    /// <summary>
    /// Ensures Dam Keeper always displays at a crisp 9:16 mobile-portrait aspect ratio on Windows/Desktop:
    /// launches in a clean portrait window sized to ~86% of monitor height, and cleanly pillarboxes
    /// if the user ever toggles fullscreen or resizes to a wider aspect ratio.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class PortraitWindowEnforcer : MonoBehaviour
    {
        private const float TargetAspect = 9f / 16f;
        private Camera _cam;
        private CanvasScaler _hudScaler;
        private int _lastW;
        private int _lastH;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _hudScaler = FindFirstObjectByType<CanvasScaler>();

#if UNITY_STANDALONE && !UNITY_EDITOR
            int maxH = Mathf.Max(720, Mathf.RoundToInt(Display.main.systemHeight * 0.86f));
            int targetH = Mathf.Clamp(maxH, 720, 1280);
            int targetW = Mathf.RoundToInt(targetH * TargetAspect);
            Screen.SetResolution(targetW, targetH, FullScreenMode.Windowed);
#endif
            ApplyAspectFit();
        }

        private void Update()
        {
            if (Screen.width != _lastW || Screen.height != _lastH)
            {
                ApplyAspectFit();
            }
        }

        private void ApplyAspectFit()
        {
            _lastW = Screen.width;
            _lastH = Screen.height;
            if (_cam == null || _lastW <= 0 || _lastH <= 0) return;

            float windowAspect = (float)_lastW / _lastH;

            if (windowAspect > TargetAspect + 0.02f)
            {
                // Wider than 9:16 (e.g., user pressed Alt+Enter fullscreen): clean 9:16 pillarbox
                float scaleWidth = TargetAspect / windowAspect;
                float offsetX = (1f - scaleWidth) * 0.5f;
                _cam.rect = new Rect(offsetX, 0f, scaleWidth, 1f);
                if (_hudScaler != null) _hudScaler.matchWidthOrHeight = 1f;
            }
            else
            {
                _cam.rect = new Rect(0f, 0f, 1f, 1f);
                if (_hudScaler != null) _hudScaler.matchWidthOrHeight = 0.5f;
            }
        }
    }
}
