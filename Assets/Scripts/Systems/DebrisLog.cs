using System;
using UnityEngine;

namespace DamKeeper.Systems
{
    public enum DebrisState
    {
        Drifting,
        JammingWheel,
        Cleared
    }

    /// <summary>
    /// Physics-driven floating river debris hazard (Week 8 Physics + Week 11 FSM).
    /// Uses Rigidbody forces toward downstream branch waypoints and OnTriggerEnter against WheelSlots.
    /// Players tap the log to clear it for bonus coins before it jams a water wheel.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(Collider))]
    public class DebrisLog : MonoBehaviour
    {
        [Header("Physics Tuning")]
        [SerializeField] private float driftForce = 16f;
        [SerializeField] private float maxSpeed = 3.2f;
        [SerializeField] private float clearRewardCoins = 15.0f;
        [SerializeField] private float wheelImpactDamage = 22f;

        public DebrisState State { get; private set; } = DebrisState.Drifting;
        public float ClearRewardCoins => clearRewardCoins;

        private Rigidbody _rb;
        private Vector3[] _waypoints;
        private int _waypointIndex;
        private Action<DebrisLog, bool> _onDespawn;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            if (_rb != null)
            {
                _rb.useGravity = false;
                _rb.linearDamping = 2.2f;
                _rb.angularDamping = 2.0f;
                _rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            }
        }

        public void Launch(Vector3[] pathWaypoints, double rewardCoins, float impactDamage, Action<DebrisLog, bool> onDespawn)
        {
            _waypoints = pathWaypoints;
            _waypointIndex = 0;
            clearRewardCoins = (float)rewardCoins;
            wheelImpactDamage = impactDamage;
            _onDespawn = onDespawn;
            State = DebrisState.Drifting;

            if (_waypoints != null && _waypoints.Length > 0)
            {
                transform.position = _waypoints[0];
                _waypointIndex = 1;
            }

            if (_rb == null) _rb = GetComponent<Rigidbody>();
            if (_rb != null)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
            }
        }

        private void FixedUpdate()
        {
            if (State != DebrisState.Drifting || _rb == null || _waypoints == null || _waypointIndex >= _waypoints.Length)
            {
                return;
            }

            Vector3 target = _waypoints[_waypointIndex];
            Vector3 toTarget = target - transform.position;
            toTarget.y = 0f;

            if (toTarget.magnitude < 0.65f)
            {
                _waypointIndex++;
                if (_waypointIndex >= _waypoints.Length)
                {
                    // Reached village outlet harmlessly
                    State = DebrisState.Cleared;
                    _onDespawn?.Invoke(this, false);
                    return;
                }
                target = _waypoints[_waypointIndex];
                toTarget = target - transform.position;
                toTarget.y = 0f;
            }

            if (toTarget.sqrMagnitude > 0.001f)
            {
                Vector3 dir = toTarget.normalized;
                _rb.AddForce(dir * driftForce, ForceMode.Acceleration);
                if (_rb.linearVelocity.magnitude > maxSpeed)
                {
                    _rb.linearVelocity = _rb.linearVelocity.normalized * maxSpeed;
                }

                Quaternion desiredRot = Quaternion.LookRotation(dir, Vector3.up);
                _rb.MoveRotation(Quaternion.Slerp(_rb.rotation, desiredRot, Time.fixedDeltaTime * 5f));
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (State != DebrisState.Drifting) return;

            WheelSlot slot = other.GetComponentInParent<WheelSlot>();
            if (slot != null && slot.IsBuilt && !slot.IsBroken)
            {
                State = DebrisState.JammingWheel;
                slot.ApplyDebrisImpact(wheelImpactDamage);
                _onDespawn?.Invoke(this, false);
            }
        }

        public void ClearByPlayerTap()
        {
            if (State != DebrisState.Drifting) return;
            State = DebrisState.Cleared;
            _onDespawn?.Invoke(this, true);
        }
    }
}
