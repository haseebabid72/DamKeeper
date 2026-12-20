using TMPro;
using UnityEngine;

namespace DamKeeper.Systems
{
    /// <summary>
    /// Pooled floating number popup component rendered with TextMeshProUGUI.
    /// </summary>
    public class FloatingTextItem : MonoBehaviour
    {
        [SerializeField] private RectTransform rectTransform;
        [SerializeField] private TextMeshProUGUI label;

        public RectTransform Rect => rectTransform;
        public TextMeshProUGUI Label => label;
        public Vector3 WorldOrigin { get; private set; }
        public float Elapsed { get; set; }

        public void Configure(RectTransform rect, TextMeshProUGUI tmp)
        {
            rectTransform = rect;
            label = tmp;
        }

        public void Activate(Vector3 worldPos, Vector3 screenPos, string message, Color color)
        {
            WorldOrigin = worldPos;
            Elapsed = 0f;
            if (rectTransform != null) rectTransform.position = screenPos;
            if (label != null)
            {
                label.text = message;
                label.color = color;
            }
        }
    }
}
