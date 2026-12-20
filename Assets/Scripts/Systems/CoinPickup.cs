using UnityEngine;

namespace DamKeeper.Systems
{
    /// <summary>
    /// Collectible river-bank coin pickup from the Stage 1 map. Bobs gently and awards coins when tapped.
    /// </summary>
    public class CoinPickup : MonoBehaviour
    {
        [SerializeField] private float spinSpeed = 110f;
        [SerializeField] private float bobAmplitude = 0.14f;
        [SerializeField] private float bobFrequency = 2.6f;

        private Vector3 _basePosition;
        private double _coinValue;
        private System.Action<CoinPickup, double> _onCollected;

        public void Initialize(Vector3 position, double value, System.Action<CoinPickup, double> onCollected)
        {
            _basePosition = position;
            transform.position = position;
            _coinValue = value;
            _onCollected = onCollected;
        }

        private void Update()
        {
            transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
            float yOffset = Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
            transform.position = _basePosition + Vector3.up * yOffset;
        }

        public void Collect()
        {
            _onCollected?.Invoke(this, _coinValue);
        }
    }
}
