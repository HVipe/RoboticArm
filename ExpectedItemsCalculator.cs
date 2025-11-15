using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ConveyorSystem
{
    /// <summary>
    /// Estimate the number of items that should be produced during the countdown:
    /// ExpectedItems = GlobalCountdownDuration / (ConveyorMovement + ForearmRotation + OperationTime).
    /// </summary>
    public class ExpectedItemsCalculator : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Reference to the SpawnCountdownDisplay component.")]
        public SpawnCountdownDisplay spawnCountdownDisplay;
        [Tooltip("Optional single conveyor reference (legacy).")]
        public ConveyorBelt conveyorBelt;
        [Tooltip("Conveyors to include in the calculation (auto-populated if left empty).")]
        public List<ConveyorBelt> conveyorBelts = new List<ConveyorBelt>();
        [Tooltip("Reference to the Forearm component.")]
        public Forearm forearm;

        [Header("Calculated Values")]
        [Tooltip("Total expected number of items (computed).")]
        public float expectedItems = 0f;
        
        [Header("Breakdown")]
        [Tooltip("Global countdown duration (seconds).")]
        public float globalCountdownDuration = 0f;
        [Tooltip("Average conveyor movement time (seconds).")]
        public float conveyorMovementTime = 0f;
        [Tooltip("Forearm rotation time (seconds).")]
        public float forearmRotationTime = 0f;
        [Tooltip("Operation time (seconds) = fixingTime + rotationTime.")]
        public float operationTimeDuration = 0f;
        [Tooltip("Fixing Time (seconds) – manual interaction window.")]
        public float fixingTime = 0f;
        [Tooltip("Rotation Time (seconds) – buttons disabled.")]
        public float rotationTime = 0f;
        [Tooltip("Additional system delay (seconds) covering return waits, event latency, coroutine scheduling, etc.")]
        public float additionalSystemDelay = 2.3f; // Example: 5.277s total - 1s conveyor - 2s forearm - 0s operation ≈ 2.277s.
        [Tooltip("Average total cycle time (seconds).")]
        public float totalCycleTime = 0f;

        [Header("Debug Settings")]
        [Tooltip("Enable verbose debug output.")]
        public bool showDebugInfo = true;

        private void Start()
        {
            // Auto-populate references if they were not assigned.
            FindReferences();
            
            // Compute expected item count.
            CalculateExpectedItems();
        }

        /// <summary>
        /// Automatically locate referenced components if they are missing.
        /// </summary>
        private void FindReferences()
        {
            if (conveyorBelts == null)
            {
                conveyorBelts = new List<ConveyorBelt>();
            }

            if (spawnCountdownDisplay == null)
            {
                spawnCountdownDisplay = FindObjectOfType<SpawnCountdownDisplay>();
                if (spawnCountdownDisplay == null)
                {
                    Debug.LogError("ExpectedItemsCalculator: SpawnCountdownDisplay not found in scene.");
                }
            }

            // Legacy compatibility: ensure the single conveyor reference is included.
            if (conveyorBelt != null && !conveyorBelts.Contains(conveyorBelt))
            {
                conveyorBelts.Add(conveyorBelt);
            }

            conveyorBelts.RemoveAll(belt => belt == null);

            if (conveyorBelts.Count == 0)
            {
                var foundBelts = FindObjectsOfType<ConveyorBelt>();
                if (foundBelts.Length == 0)
                {
                    Debug.LogError("ExpectedItemsCalculator: No ConveyorBelt components found.");
                }
                else
                {
                    conveyorBelts.AddRange(foundBelts);
                }
            }

            if (forearm == null)
            {
                forearm = FindObjectOfType<Forearm>();
                if (forearm == null)
                {
                    Debug.LogError("ExpectedItemsCalculator: Forearm component not found.");
                }
            }
        }

        /// <summary>
        /// Calculate the expected number of items.
        /// </summary>
        public void CalculateExpectedItems()
        {
            // Validate required references.
            if (!ValidateReferences())
            {
                expectedItems = 0f;
                return;
            }

            // Fetch timing inputs from linked components.
            globalCountdownDuration = spawnCountdownDisplay != null ? spawnCountdownDisplay.globalCountdownDuration : 0f;
            forearmRotationTime = forearm != null ? forearm.FixedTotalRotationTime : 0f;
            operationTimeDuration = spawnCountdownDisplay != null ? spawnCountdownDisplay.operationTimeDuration : 0f;
            
            // Record the Fixing/Rotation breakdown of the operation time.
            fixingTime = spawnCountdownDisplay != null ? spawnCountdownDisplay.fixingTime : 0f;
            rotationTime = spawnCountdownDisplay != null ? spawnCountdownDisplay.rotationTime : 0f;

            // Aggregate totals for each conveyor belt.
            float expectedItemsSum = 0f;
            float cycleTimeSum = 0f;
            float movementTimeSum = 0f;
            int validBeltCount = 0;
            foreach (var belt in conveyorBelts)
            {
                if (belt == null) continue;

                float beltMovementTime = belt.CalculatedMovementTime;
                float beltCycleTime = beltMovementTime + forearmRotationTime + operationTimeDuration + additionalSystemDelay;

                if (beltCycleTime > 0f)
                {
                    expectedItemsSum += 1f + (globalCountdownDuration / beltCycleTime);
                }
                else
                {
                    expectedItemsSum += 1f; // Always count the first item.
                    Debug.LogWarning($"ExpectedItemsCalculator: Cycle time for conveyor {belt.name} is zero; counting only the first item.");
                }

                cycleTimeSum += beltCycleTime;
                movementTimeSum += beltMovementTime;
                validBeltCount++;
            }

            expectedItems = expectedItemsSum;
            totalCycleTime = validBeltCount > 0 ? cycleTimeSum / validBeltCount : 0f;
            conveyorMovementTime = validBeltCount > 0 ? movementTimeSum / validBeltCount : 0f;

            if (showDebugInfo)
            {
                Debug.Log($"ExpectedItemsCalculator: expectedItems={expectedItems:F2} across {validBeltCount} conveyors.");
            }
        }

        /// <summary>
        /// Ensure all references required for calculation are present.
        /// </summary>
        private bool ValidateReferences()
        {
            if (spawnCountdownDisplay == null)
            {
                Debug.LogError("ExpectedItemsCalculator: SpawnCountdownDisplay reference is null.");
                return false;
            }

            if (conveyorBelts == null || conveyorBelts.Count == 0)
            {
                Debug.LogError("ExpectedItemsCalculator: Conveyor belt list is empty.");
                return false;
            }

            if (forearm == null)
            {
                Debug.LogError("ExpectedItemsCalculator: Forearm reference is null.");
                return false;
            }

            return true;
        }

        /// <summary>
        /// Recalculate automatically when values change in the inspector (play mode only).
        /// </summary>
        private void OnValidate()
        {
            // Only recalculate during play mode to avoid editor-time spam.
            if (Application.isPlaying)
            {
                CalculateExpectedItems();
            }
        }

        /// <summary>
        /// Manually trigger recalculation (context menu action).
        /// </summary>
        [ContextMenu("Recalculate Expected Items")]
        public void RecalculateExpectedItems()
        {
            FindReferences();
            CalculateExpectedItems();
            Debug.Log("ExpectedItemsCalculator: Manual recalculation complete.");
        }

        /// <summary>
        /// Display a detailed breakdown of the calculation (context menu).
        /// </summary>
        [ContextMenu("Show Detailed Calculation")]
        public void DisplayDetailedInfo()
        {
            CalculateExpectedItems();

            Debug.Log("=== ExpectedItemsCalculator Detailed Report ===");
            Debug.Log("");
            Debug.Log("--- Input Parameters ---");
            Debug.Log($"Global countdown duration: {globalCountdownDuration:F2} s");
            Debug.Log($"Average conveyor movement: {conveyorMovementTime:F2} s");
            Debug.Log($"Forearm rotation time: {forearmRotationTime:F2} s");
            Debug.Log($"Operation time: {operationTimeDuration:F2} s");
            Debug.Log($"  ├─ Fixing Time (interactive): {fixingTime:F2} s");
            Debug.Log($"  └─ Rotation Time (locked): {rotationTime:F2} s");
            Debug.Log($"System delay: {additionalSystemDelay:F2} s");
            Debug.Log("");
            Debug.Log("--- Calculation Steps ---");
            Debug.Log("CycleTime = Movement + Rotation + Operation + SystemDelay");
            Debug.Log($"CycleTime = {conveyorMovementTime:F2} + {forearmRotationTime:F2} + {operationTimeDuration:F2} + {additionalSystemDelay:F2}");
            Debug.Log($"CycleTime = {conveyorMovementTime:F2} + {forearmRotationTime:F2} + ({fixingTime:F2} + {rotationTime:F2}) + {additionalSystemDelay:F2}");
            Debug.Log($"CycleTime = {totalCycleTime:F2} s");
            Debug.Log("");
            Debug.Log("ExpectedItems = 1 (first item) + GlobalCountdown / CycleTime");
            Debug.Log($"ExpectedItems = 1 + ({globalCountdownDuration:F2} / {totalCycleTime:F2})");
            Debug.Log($"ExpectedItems = 1 + {(globalCountdownDuration / totalCycleTime):F2}");
            Debug.Log($"ExpectedItems = {expectedItems:F2}");
            Debug.Log("");
            Debug.Log("=== End of Report ===");
        }

        /// <summary>
        /// Get the most recent expected item count.
        /// </summary>
        public float GetExpectedItems()
        {
            return expectedItems;
        }

        /// <summary>
        /// Get the average total cycle time.
        /// </summary>
        public float GetTotalCycleTime()
        {
            return totalCycleTime;
        }
    }
}

