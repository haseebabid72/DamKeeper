using System;
using UnityEngine;

namespace DamKeeper.Systems
{
    /// <summary>
    /// Controls a river splitter gate that divides incoming water flow between a Left and Right branch.
    /// </summary>
    public class DamGate : MonoBehaviour
    {
        [Header("Gate Configuration")]
        [SerializeField] private string gateName = "Main Gate";
        [SerializeField, Range(0f, 1f)] private float leftSplitRatio = 0.5f;

        [Header("Visuals")]
        [SerializeField] private Transform dividerPaddle;
        [SerializeField] private float maxPaddleAngle = 35f;
        [SerializeField] private float paddleTurnSpeed = 10f;
        [SerializeField] private RiverBranchVisual leftBranchVisual;
        [SerializeField] private RiverBranchVisual rightBranchVisual;

        public string GateName => gateName;
        public float LeftSplitRatio => leftSplitRatio;
        public float RightSplitRatio => 1f - leftSplitRatio;
        public float InputFlow { get; private set; }
        public float LeftOutFlow { get; private set; }
        public float RightOutFlow { get; private set; }

        public event Action<DamGate> OnSplitChanged;

        public void Configure(string displayName, Transform paddle, RiverBranchVisual leftVisual, RiverBranchVisual rightVisual)
        {
            gateName = displayName;
            dividerPaddle = paddle;
            leftBranchVisual = leftVisual;
            rightBranchVisual = rightVisual;
        }

        /// <summary>
        /// Sets the fraction of water routed to the left branch (0 = 100% Right, 1 = 100% Left).
        /// </summary>
        public void SetSplit(float newLeftRatio, bool notify = true)
        {
            float clamped = Mathf.Clamp01(newLeftRatio);
            if (Mathf.Approximately(clamped, leftSplitRatio)) return;

            leftSplitRatio = clamped;
            RecalculateOutputs();

            if (notify)
            {
                OnSplitChanged?.Invoke(this);
            }
        }

        /// <summary>
        /// Updates incoming water flow from upstream and propagates flow to downstream visuals.
        /// </summary>
        public void EvaluateFlow(float incomingFlow)
        {
            InputFlow = Mathf.Max(0f, incomingFlow);
            RecalculateOutputs();
        }

        private void RecalculateOutputs()
        {
            LeftOutFlow = InputFlow * leftSplitRatio;
            RightOutFlow = InputFlow * (1f - leftSplitRatio);

            if (leftBranchVisual != null)
            {
                leftBranchVisual.SetFlow(LeftOutFlow);
            }

            if (rightBranchVisual != null)
            {
                rightBranchVisual.SetFlow(RightOutFlow);
            }
        }

        private void Update()
        {
            if (dividerPaddle == null) return;

            // Angle paddle toward the side receiving less water so the wider opening visually matches higher flow.
            float targetYaw = Mathf.Lerp(-maxPaddleAngle, maxPaddleAngle, leftSplitRatio);
            Quaternion targetRot = Quaternion.Euler(0f, targetYaw, 0f);
            dividerPaddle.localRotation = Quaternion.Slerp(dividerPaddle.localRotation, targetRot, Time.deltaTime * paddleTurnSpeed);
        }
    }
}
