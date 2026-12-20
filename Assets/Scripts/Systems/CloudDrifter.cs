using UnityEngine;

namespace DamKeeper.Systems
{
    /// <summary>
    /// Gently drifts low-poly clouds across the valley sky and wraps them seamlessly.
    /// </summary>
    public class CloudDrifter : MonoBehaviour
    {
        [SerializeField] private float driftSpeed = 0.65f;
        [SerializeField] private float wrapHalfWidth = 14f;

        public void Configure(float speed, float halfWidth)
        {
            driftSpeed = speed;
            wrapHalfWidth = halfWidth;
        }

        private void Update()
        {
            Vector3 pos = transform.localPosition;
            pos.x += driftSpeed * Time.deltaTime;
            if (pos.x > wrapHalfWidth) pos.x = -wrapHalfWidth;
            transform.localPosition = pos;
        }
    }
}
