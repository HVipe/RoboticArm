using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace ConveyorSystem
{
    [System.Serializable]
    public class ForearmRotationSetting
    {
        public string targetTag; // Tag of the target object
        public Vector3 preGrabAngles; // Rotation before grabbing
        public Vector3 initialAngles; // Initial pose angles
        public Vector3 releaseAngles; // Release pose angles
        
        [Header("Calculated Values")]
        [Tooltip("Auto-calculated rotation speed in degrees per second")]
        public float calculatedRotationSpeed = 90f; // Auto-calculated rotation speed
        [Tooltip("Rotation duration before grabbing in seconds")]
        public float preGrabRotationTime = 0f;
        [Tooltip("Rotation duration while releasing in seconds")]
        public float releaseRotationTime = 0f;
        [Tooltip("Rotation duration returning to initial pose in seconds")]
        public float initialRotationTime = 0f;
        [Tooltip("Total angle delta in degrees")]
        public float totalAngleChange = 0f;
        
        // Compute rotation speed using a fixed total duration
        public void CalculateRotationSpeed(float fixedTotalRotationTime)
        {
            // Measure angle deltas for each segment
            float preGrabAngleDiff = Vector3.Distance(initialAngles, preGrabAngles);
            float releaseAngleDiff = Vector3.Distance(preGrabAngles, releaseAngles);
            float initialAngleDiff = Vector3.Distance(releaseAngles, initialAngles);
            
            // Aggregate total angle delta
            totalAngleChange = preGrabAngleDiff + releaseAngleDiff + initialAngleDiff;
            
            // Compute speed using the fixed duration
            if (fixedTotalRotationTime > 0f)
            {
                calculatedRotationSpeed = totalAngleChange / fixedTotalRotationTime;
            }
            else
            {
                calculatedRotationSpeed = 90f; // Default fallback
            }
            
            // Allocate segment times proportionally
            if (totalAngleChange > 0f)
            {
                preGrabRotationTime = (preGrabAngleDiff / totalAngleChange) * fixedTotalRotationTime;
                releaseRotationTime = (releaseAngleDiff / totalAngleChange) * fixedTotalRotationTime;
                initialRotationTime = (initialAngleDiff / totalAngleChange) * fixedTotalRotationTime;
            }
            else
            {
                preGrabRotationTime = 0f;
                releaseRotationTime = 0f;
                initialRotationTime = 0f;
            }
        }
    }

    public class Forearm : MonoBehaviour
    {
        [Header("Global Rotation Time")]
        [Tooltip("Total rotation duration (seconds) applied to every tag; speeds adjust automatically")]
        public float fixedTotalRotationTime = 2.0f; // Global fixed rotation duration
        
        [Header("Rotation Settings")]
        public List<ForearmRotationSetting> rotationSettings = new List<ForearmRotationSetting>();
        public float defaultRotationSpeed = 90f; // Default rotation speed
        
        [Header("Rotation Time Display")]
        [Tooltip("Show rotation time information in the Inspector")]
        public bool showRotationTimes = true;
        
        [Header("UI Display")]
        [Tooltip("Optional UI Text element to show rotation time")]
        public TMPro.TextMeshProUGUI rotationTimeText;

        [Header("References")]
        public RoboticArmController roboticArmController; // Reference to the robotic arm controller

        [Header("Throw Settings")]
        [Tooltip("Enable a throw/launch effect when releasing items")]
        public bool enableThrowEffect = false; // Enable throw effect
        [Tooltip("Throw intensity (affects velocity magnitude)")]
        public float throwForce = 5f; // Throw force
        [Tooltip("Throw direction relative to the forearm's forward axis")]
        public Vector3 throwDirection = Vector3.forward; // Throw direction
        [Tooltip("Add a random offset to the throw direction")]
        public bool addRandomOffset = true; // Use random offset
        [Tooltip("Maximum random offset angle in degrees")]
        public float randomOffsetAngle = 30f; // Random offset angle


        [Header("Debug")]
        public bool showDebugInfo = true; // Show debug logs
        
        [Header("Global Tag Misidentification Rate")]
        [Range(0f, 1f)]
        public float globalTagMisidentificationRate = 0.05f; // Global tag misidentification rate (0-1, 0.05 = 5%)
        [Tooltip("Use deterministic (pseudo-random) misidentification rate")]
        public bool useDeterministicErrorRate = true; // Use deterministic error rate
        [Tooltip("Window size for deterministic error tracking (prefer multiples of 10)")]
        [Range(10, 100)]
        public int errorRateWindowSize = 10; // Error rate window size

        // Events
        public System.Action<GameObject> OnObjectReleased; // Fired when an object is released
        public System.Action OnReturnedToInitialPosition; // Fired when the forearm returns to its initial pose
        
        // Private fields
        private Vector3 originalRotation; // Original rotation angles
        private GameObject currentTarget; // Current target object
        private bool isRotating = false; // Forearm rotation state
        private Coroutine currentRotationCoroutine; // Active rotation coroutine
        
        // Forearm state enumeration
        public enum ForearmState
        {
            Idle,           // Idle
            PreGrabbing,    // Rotating pre-grab
            Grabbing,       // Actively grabbing
            PostGrabbing,   // Post-grab rotation
            Returning,      // Returning to initial pose
            Released        // Released and awaiting next object
        }
        
        private ForearmState currentState = ForearmState.Idle; // Current state
        
        /// <summary>
        /// Expose the current forearm state.
        /// </summary>
        public ForearmState CurrentState => currentState;
        
        /// <summary>
        /// Returns true if the forearm has released an object and is waiting for the next one.
        /// </summary>
        public bool IsInReleasedState()
        {
            return currentState == ForearmState.Released;
        }
        
        /// <summary>
        /// Disable tag misidentification (invoked by UI button).
        /// </summary>
        public void DisableErrorRateByButton()
        {
            errorRateDisabledByButton = true;
            if (showDebugInfo)
            {
                Debug.Log("Forearm: Tag misidentification disabled via button");
            }
        }
        
        /// <summary>
        /// Re-enable tag misidentification after it was disabled (typically once an object is handled).
        /// </summary>
        public void ReEnableErrorRate()
        {
            if (errorRateDisabledByButton)
            {
                errorRateDisabledByButton = false;
                if (showDebugInfo)
                {
                    Debug.Log("Forearm: Tag misidentification re-enabled");
                }
            }
            else
            {
                if (showDebugInfo)
                {
                    Debug.Log("Forearm: Tag misidentification was already enabled");
                }
            }
        }
        
        /// <summary>
        /// Check whether tag misidentification is currently permitted.
        /// </summary>
        public bool IsErrorRateEnabled()
        {
            return !errorRateDisabledByButton;
        }
        
        // Deterministic error-rate tracking
        private Queue<bool> errorHistory = new Queue<bool>(); // History of recent error decisions
        private int totalAttempts = 0; // Total number of tag evaluations
        
        // Flag toggled when the button disables misidentification
        private bool errorRateDisabledByButton = false; // Whether misidentification is currently disabled by user action
        
        // Public accessors
        public bool IsRotating => isRotating; // Read-only rotation flag
        public float FixedTotalRotationTime => fixedTotalRotationTime; // Read-only fixed rotation duration
        
        // Tracks whether a full rotation cycle completed since last reset
        public bool hasCompletedRotationCycle = false;

        // Mark the start of a meaningful rotation
        public void MarkRotationStarted()
        {
            hasCompletedRotationCycle = true;
        }

        // External systems can clear the rotation flag after consuming the state
        public void ClearRotationCycleFlag()
        {
            hasCompletedRotationCycle = false;
        }

        private void Start()
        {
            // Cache the original rotation
            originalRotation = transform.localEulerAngles;
            
            // Resolve the robotic arm controller reference if missing
            if (roboticArmController == null)
            {
                // Look in parents first
                roboticArmController = GetComponentInParent<RoboticArmController>();
                if (roboticArmController == null)
                {
                    // Then look in children
                    roboticArmController = GetComponentInChildren<RoboticArmController>(true);
                }
                if (roboticArmController == null)
                {
                    Debug.LogError("Forearm: RoboticArmController not found. Ensure it exists within the same rig hierarchy.");
                }
                else
                {
                    Debug.Log($"Forearm: RoboticArmController resolved: {roboticArmController.name}");
                }
            }
            
            // Pre-calculate rotation speeds using the fixed total duration
            CalculateAllRotationSpeeds();

            if (showDebugInfo)
            {
                Debug.Log($"Forearm: Initialization complete. Original rotation: {originalRotation}");
            }
        }
        
        /// <summary>
        /// Recalculate rotation speeds for every setting using the global duration.
        /// </summary>
        public void CalculateAllRotationSpeeds()
        {
            foreach (var setting in rotationSettings)
            {
                setting.CalculateRotationSpeed(fixedTotalRotationTime);
            }
            
            // Refresh optional UI readout
            UpdateRotationTimeUI();
            
            if (showDebugInfo && Application.isPlaying)
            {
                Debug.Log($"Forearm: Rotation speeds recalculated. Global duration: {fixedTotalRotationTime:F2}s");
            }
        }
        
        /// <summary>
        /// Update the rotation time UI text if assigned.
        /// </summary>
        private void UpdateRotationTimeUI()
        {
            if (rotationTimeText != null)
            {
                rotationTimeText.text = $"Rotation Time: {fixedTotalRotationTime:F1}s";
            }
        }
        
        /// <summary>
        /// Inspector utility: recalculate all rotation speeds.
        /// </summary>
        [ContextMenu("Recalculate Rotation Speeds")]
        public void RecalculateRotationSpeeds()
        {
            CalculateAllRotationSpeeds();
            Debug.Log("Forearm: Rotation speeds recalculated via inspector");
        }
        
        /// <summary>
        /// Inspector utility: print rotation speed and timing info for debugging.
        /// </summary>
        [ContextMenu("Show Rotation Speed Info")]
        public void DisplayRotationInfo()
        {
            Debug.Log("=== Forearm Rotation Speed & Timing ===");
            Debug.Log($"Global fixed rotation time: {fixedTotalRotationTime:F2}s (applied to all tags)");
            Debug.Log($"Default rotation speed: {defaultRotationSpeed}°/s");
            
            if (rotationSettings.Count == 0)
            {
                Debug.Log("No rotation settings configured.");
                return;
            }
            
            for (int i = 0; i < rotationSettings.Count; i++)
            {
                var setting = rotationSettings[i];
                Debug.Log($"--- Setting {i + 1}: {setting.targetTag} ---");
                Debug.Log($"Total angle delta: {setting.totalAngleChange:F1}°");
                Debug.Log($"Calculated speed: {setting.calculatedRotationSpeed:F1}°/s");
                Debug.Log($"Pre-grab duration: {setting.preGrabRotationTime:F2}s");
                Debug.Log($"Release duration: {setting.releaseRotationTime:F2}s");
                Debug.Log($"Return duration: {setting.initialRotationTime:F2}s");
            }
            Debug.Log("=== End of Forearm Rotation Info ===");
        }
        

        /// <summary>
        /// Rotate to the pre-grab pose for the given target object.
        /// </summary>
        public void RotateToPreGrabPosition(GameObject target)
        {
            if (isRotating)
            {
                if (showDebugInfo)
                {
                    Debug.Log("Forearm: Rotation in progress; interrupting to start new pre-grab rotation.");
                }
                
                StopAllCoroutines();
                isRotating = false;
            }

            currentTarget = target;
            currentState = ForearmState.PreGrabbing;
            
            ForearmRotationSetting setting = GetRotationSettingForTag(target.tag);
            
            if (setting != null)
            {
                if (showDebugInfo)
                {
                    Debug.Log($"Forearm: Rotating to pre-grab angles {setting.preGrabAngles}");
                    Debug.Log($"Forearm: Using calculated speed {setting.calculatedRotationSpeed:F1}°/s");
                }
                
                StartCoroutine(RotateForearm(setting.preGrabAngles, setting.calculatedRotationSpeed));
            }
            else
            {
                if (showDebugInfo)
                {
                    Debug.LogWarning($"Forearm: No rotation setting for tag '{target.tag}'. Using default angles.");
                }
                
                Vector3 defaultPreGrabAngles = new Vector3(0f, 45f, 0f);
                StartCoroutine(RotateForearm(defaultPreGrabAngles, defaultRotationSpeed));
            }
        }

        /// <summary>
        /// Execute the post-grab rotation sequence for a target.
        /// </summary>
        public void ExecutePostGrabRotation(GameObject target)
        {
            if (isRotating)
            {
                if (showDebugInfo)
                {
                    Debug.Log("Forearm: Rotation in progress; interrupting to start post-grab sequence.");
                }
                
                StopAllCoroutines();
                isRotating = false;
            }

            currentTarget = target;
            isRotating = true;
            currentState = ForearmState.PostGrabbing;
            
            ForearmRotationSetting setting = GetRotationSettingForTag(target.tag);
            
            if (setting != null)
            {
                if (showDebugInfo)
                {
                    Debug.Log($"Forearm: Starting post-grab sequence for {target.name}");
                }
                
                StartCoroutine(RotateForearmPostGrab(setting));
            }
            else
            {
                if (showDebugInfo)
                {
                    Debug.LogWarning($"Forearm: No rotation setting for tag '{target.tag}'. Using default sequence.");
                }
                
                StartCoroutine(RotateForearmPostGrabDefault());
            }
        }

        /// <summary>
        /// Rotate to the angles supplied for the true tag (ignores misidentification logic).
        /// </summary>
        public void RotateToRealTagAngles(GameObject target, Vector3 targetAngles, float rotationSpeed = -1f)
        {
            if (isRotating)
            {
                if (showDebugInfo)
                {
                    Debug.Log("Forearm: Rotation in progress; interrupting to rotate to real tag angles.");
                }
                
                StopAllCoroutines();
                isRotating = false;
            }

            currentTarget = target;
            isRotating = true;
            currentState = ForearmState.PostGrabbing;
            
            if (showDebugInfo)
            {
                Debug.Log($"Forearm: Rotating to angles {targetAngles} using real tag '{target.tag}' (ignores error rate).");
            }
            
            float actualRotationSpeed = rotationSpeed > 0f ? rotationSpeed : defaultRotationSpeed;
            StartCoroutine(RotateForearm(targetAngles, actualRotationSpeed));
        }

        /// <summary>
        /// Rotate to the release angles for the specified tag (without releasing the object).
        /// </summary>
        public void RotateToReleaseAngles(GameObject target)
        {
            if (isRotating)
            {
                if (showDebugInfo)
                {
                    Debug.Log("Forearm: Rotation in progress; interrupting to rotate to release angles.");
                }
                
                StopAllCoroutines();
                isRotating = false;
            }

            currentTarget = target;
            isRotating = true;
            currentState = ForearmState.PostGrabbing;
            
            ForearmRotationSetting setting = GetRotationSettingForTag(target.tag);
            
            if (setting != null)
            {
                if (showDebugInfo)
                {
                    Debug.Log($"Forearm: Rotating to release angles {setting.releaseAngles}");
                }
                
                StartCoroutine(RotateForearm(setting.releaseAngles, setting.calculatedRotationSpeed));
            }
            else
            {
                if (showDebugInfo)
                {
                    Debug.LogWarning($"Forearm: No rotation setting for tag '{target.tag}'. Using default release angles.");
                }
                
                Vector3 defaultReleaseAngles = new Vector3(0f, -45f, 0f);
                StartCoroutine(RotateForearm(defaultReleaseAngles, defaultRotationSpeed));
            }
        }

        /// <summary>
        /// Execute the post-grab sequence and yield until completed (used by RoboticArmController).
        /// </summary>
        public IEnumerator ExecutePostGrabRotationAndWait(GameObject target)
        {
            if (isRotating)
            {
                if (showDebugInfo)
                {
                    Debug.LogWarning("Forearm: Rotation already in progress; cannot start post-grab sequence.");
                }
                yield break;
            }

            currentTarget = target;
            isRotating = true;
            ForearmRotationSetting setting = GetRotationSettingForTag(target.tag);
            
            if (setting != null)
            {
                if (showDebugInfo)
                {
                    Debug.Log($"Forearm: Starting post-grab sequence (wait) for {target.name}");
                }
                
                yield return StartCoroutine(RotateForearmPostGrab(setting));
            }
            else
            {
                if (showDebugInfo)
                {
                    Debug.LogWarning($"Forearm: No rotation setting for tag '{target.tag}'. Using default sequence.");
                }
                
                yield return StartCoroutine(RotateForearmPostGrabDefault());
            }

            if (showDebugInfo)
            {
                Debug.Log("Forearm: Post-grab sequence finished.");
            }
        }

        /// <summary>
        /// Rotate the forearm to the target angles while maintaining grip pose.
        /// </summary>
        private IEnumerator RotateForearm(Vector3 targetAngles, float speed)
        {
            isRotating = true;
            if (currentState == ForearmState.Released)
            {
                currentState = ForearmState.Returning;
                if (showDebugInfo)
                {
                    Debug.Log($"Forearm: State changed from {ForearmState.Released} to {currentState}");
                }
            }
            
            Vector3 startAngles = transform.localEulerAngles;
            
            Vector3 optimizedTargetAngles = GetOptimizedRotationAngles(startAngles, targetAngles);
            
            Quaternion startRotation = Quaternion.Euler(startAngles);
            Quaternion targetRotation = Quaternion.Euler(optimizedTargetAngles);
            
            float angleDifference = Quaternion.Angle(startRotation, targetRotation);

            const float effectiveRotationThreshold = 1.0f; // Degrees
            if (angleDifference > effectiveRotationThreshold)
            {
                MarkRotationStarted();
            }
            float duration = angleDifference / speed;
            float elapsed = 0f;

            if (showDebugInfo)
            {
                Debug.Log($"Forearm: Rotating from {startAngles} to {optimizedTargetAngles}. Estimated time: {duration:F2}s");
                Debug.Log($"Forearm: Quaternion interpolation angle delta: {angleDifference:F1}°");
            }

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                t = Mathf.Clamp01(t);
                
                Quaternion newRotation = Quaternion.Slerp(startRotation, targetRotation, t);
                transform.localRotation = newRotation;
                
                MaintainGripsAtCatchAngles();
                
                yield return null;
            }

            transform.localRotation = targetRotation;
            isRotating = false;

            if (showDebugInfo)
            {
                Debug.Log($"Forearm: Rotation finished. Current angles: {transform.localEulerAngles}");
            }
            
            // Intentionally do not trigger OnReturnedToInitialPosition here;
            // it should only fire after the full post-grab sequence completes.
            // OnReturnedToInitialPosition?.Invoke();
        }
        
        /// <summary>
        /// Rotate the forearm without maintaining grip pose.
        /// </summary>
        private IEnumerator RotateForearmWithoutMaintainingGrips(Vector3 targetAngles, float speed)
        {
            isRotating = true;
            Vector3 startAngles = transform.localEulerAngles;
            
            Vector3 optimizedTargetAngles = GetOptimizedRotationAngles(startAngles, targetAngles);
            
            Quaternion startRotation = Quaternion.Euler(startAngles);
            Quaternion targetRotation = Quaternion.Euler(optimizedTargetAngles);
            
            float angleDifference = Quaternion.Angle(startRotation, targetRotation);

            const float effectiveRotationThreshold2 = 1.0f; // Degrees
            if (angleDifference > effectiveRotationThreshold2)
            {
                MarkRotationStarted();
            }
            float duration = angleDifference / speed;
            float elapsed = 0f;

            if (showDebugInfo)
            {
                Debug.Log($"Forearm: Rotating (free grips) from {startAngles} to {optimizedTargetAngles}. Estimated time: {duration:F2}s");
                Debug.Log($"Forearm: Quaternion interpolation angle delta: {angleDifference:F1}°");
            }

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                t = Mathf.Clamp01(t);
                
                Quaternion newRotation = Quaternion.Slerp(startRotation, targetRotation, t);
                transform.localRotation = newRotation;
                
                // Allow grips to move freely
                
                yield return null;
            }

            transform.localRotation = targetRotation;
            isRotating = false;

            if (showDebugInfo)
            {
                Debug.Log($"Forearm: Rotation finished (free grips). Current angles: {transform.localEulerAngles}");
            }
        }

        /// <summary>
        /// Post-grab rotation sequence that releases and returns to initial pose.
        /// </summary>
        private IEnumerator RotateForearmPostGrab(ForearmRotationSetting setting)
        {
            if (showDebugInfo)
            {
                Debug.Log("Forearm: Starting post-grab rotation sequence");
            }

            // Rotate directly to the release angles
            yield return StartCoroutine(RotateForearm(setting.releaseAngles, setting.calculatedRotationSpeed));
            
            // Release the object
            if (currentTarget != null)
            {
                ReleaseObject(currentTarget);
            }
            
            if (showDebugInfo)
            {
                Debug.Log("Forearm: Grips returning to initial angles immediately after release");
            }
            ReturnGripsToInitialAngles();
            
            // Allow time for grips to return
            yield return new WaitForSeconds(1f);
            
            // Return the forearm to its initial pose without locking the grips
            yield return StartCoroutine(RotateForearmWithoutMaintainingGrips(setting.initialAngles, setting.calculatedRotationSpeed));

            isRotating = false;
            currentState = ForearmState.Released;

            OnReturnedToInitialPosition?.Invoke();

            if (showDebugInfo)
            {
                Debug.Log($"Forearm: Post-grab sequence complete. State set to {currentState}");
            }
        }

        /// <summary>
        /// Fallback post-grab sequence when no tag-specific setting exists.
        /// </summary>
        private IEnumerator RotateForearmPostGrabDefault()
        {
            if (showDebugInfo)
            {
                Debug.Log("Forearm: Starting default post-grab rotation sequence");
            }

            Vector3 currentAngles = transform.localEulerAngles;
            yield return new WaitForSeconds(0.5f);
            
            Vector3 releaseAngles = new Vector3(0f, -45f, 0f);
            yield return StartCoroutine(RotateForearm(releaseAngles, defaultRotationSpeed));
            
            if (currentTarget != null)
            {
                ReleaseObject(currentTarget);
            }
            
            if (showDebugInfo)
            {
                Debug.Log("Forearm: Grips returning to initial angles (default sequence)");
            }
            ReturnGripsToInitialAngles();
            
            yield return new WaitForSeconds(1f);
            
            // Return to original rotation without maintaining grips
            yield return StartCoroutine(RotateForearmWithoutMaintainingGrips(originalRotation, defaultRotationSpeed));

            isRotating = false;
            currentState = ForearmState.Released;

            OnReturnedToInitialPosition?.Invoke();

            if (showDebugInfo)
            {
                Debug.Log($"Forearm: Default post-grab sequence complete. State set to {currentState}");
            }
        }

        /// <summary>
        /// Release the specified object from the forearm.
        /// </summary>
        public void ReleaseObject(GameObject target)
        {
            if (target == null) return;

            if (showDebugInfo)
            {
                Debug.Log($"Forearm: Releasing object {target.name}");
            }

            if (target.transform.parent != null)
            {
                if (showDebugInfo)
                {
                    Debug.Log($"Forearm: {target.name} parent before release: {target.transform.parent.name}");
                }
                target.transform.SetParent(null);
                if (showDebugInfo)
                {
                    Debug.Log($"Forearm: {target.name} unparented");
                }
            }
            else
            {
                if (showDebugInfo)
                {
                    Debug.Log($"Forearm: {target.name} has no parent; nothing to detach");
                }
            }

            Rigidbody rb = target.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                
                if (enableThrowEffect)
                {
                    Vector3 worldThrowDirection = transform.TransformDirection(throwDirection.normalized);
                    
                    if (addRandomOffset)
                    {
                        Vector3 randomOffset = Random.insideUnitSphere * Mathf.Sin(randomOffsetAngle * Mathf.Deg2Rad);
                        worldThrowDirection = (worldThrowDirection + randomOffset).normalized;
                    }
                    
                    rb.AddForce(worldThrowDirection * throwForce, ForceMode.VelocityChange);
                    
                    if (showDebugInfo)
                    {
                        Debug.Log($"Forearm: Applied throw to {target.name}. Force: {throwForce}, Direction: {worldThrowDirection}");
                    }
                }
            }

            if (roboticArmController != null)
            {
                RoboticArmController.MarkObjectAsReleased(target);
            }

            OnObjectReleased?.Invoke(target);

            if (roboticArmController != null)
            {
                var method = roboticArmController.GetType().GetMethod("OnObjectReleasedByForearm");
                if (method != null)
                {
                    method.Invoke(roboticArmController, new object[] { target });
                }
            }

            currentTarget = null;
            currentState = ForearmState.Released;
            if (showDebugInfo)
            {
                Debug.Log($"Forearm: Release completed. State set to {currentState}");
            }
        }

        /// <summary>
        /// Determine whether a tag misidentification should occur.
        /// </summary>
        private bool ShouldTriggerError()
        {
            if (errorRateDisabledByButton)
            {
                if (showDebugInfo)
                {
                    Debug.Log("Forearm: Misidentification disabled by button; skipping error.");
                }
                return false;
            }
            
            if (globalTagMisidentificationRate <= 0f)
            {
                if (showDebugInfo)
                {
                    Debug.Log("Forearm deterministic error: 0% rate; never triggering errors.");
                }
                return false;
            }
            
            if (!useDeterministicErrorRate)
            {
                bool result = Random.value < globalTagMisidentificationRate;
                if (showDebugInfo)
                {
                    Debug.Log($"Forearm random error: Target rate {globalTagMisidentificationRate:P1}, result: {result}");
                }
                return result;
            }
            
            totalAttempts++;
            
            if (globalTagMisidentificationRate >= 1.0f)
            {
                if (showDebugInfo)
                {
                    Debug.Log("Forearm deterministic error: 100% rate; always triggering errors.");
                }
                return true;
            }
            
            float currentErrorRate = 0f;
            if (errorHistory.Count > 0)
            {
                int errorCount = 0;
                foreach (bool isError in errorHistory)
                {
                    if (isError) errorCount++;
                }
                currentErrorRate = (float)errorCount / errorHistory.Count;
            }
            
            bool shouldError = currentErrorRate < globalTagMisidentificationRate;
            
            errorHistory.Enqueue(shouldError);
            
            if (errorHistory.Count > errorRateWindowSize)
            {
                errorHistory.Dequeue();
            }
            
            if (showDebugInfo)
            {
                Debug.Log($"Forearm deterministic error: current {currentErrorRate:P1}, target {globalTagMisidentificationRate:P1}, result {shouldError}, window {errorHistory.Count}/{errorRateWindowSize}");
            }
            
            return shouldError;
        }
        
        /// <summary>
        /// Choose a random tag different from the original (for misidentification).
        /// </summary>
        private string GetRandomDifferentTag(string originalTag)
        {
            if (rotationSettings.Count == 0) return originalTag;
            
            List<string> availableTags = new List<string>();
            foreach (var setting in rotationSettings)
            {
                if (setting.targetTag != originalTag && !string.IsNullOrEmpty(setting.targetTag))
                {
                    availableTags.Add(setting.targetTag);
                }
            }
            
            if (availableTags.Count == 0) return originalTag;
            
            int randomIndex = UnityEngine.Random.Range(0, availableTags.Count);
            return availableTags[randomIndex];
        }
        
        /// <summary>
        /// Retrieve the rotation settings for a given tag, applying misidentification logic.
        /// </summary>
        private ForearmRotationSetting GetRotationSettingForTag(string tag)
        {
            string realTag = tag;
            
            string processedTag = realTag;
            bool tagMisidentified = false;
            
            if (showDebugInfo)
            {
                Debug.Log($"Forearm: GetRotationSettingForTag start - input tag '{realTag}'");
                Debug.Log($"Forearm: Error rate check - rate {globalTagMisidentificationRate}, deterministic {useDeterministicErrorRate}, window {errorRateWindowSize}");
                Debug.Log($"Forearm: rotationSettings count: {rotationSettings.Count}");
                for (int i = 0; i < rotationSettings.Count; i++)
                {
                    Debug.Log($"Forearm: setting {i}: targetTag='{rotationSettings[i].targetTag}', preGrabAngles={rotationSettings[i].preGrabAngles}, releaseAngles={rotationSettings[i].releaseAngles}");
                }
            }
            
            if (globalTagMisidentificationRate > 0f && ShouldTriggerError())
            {
                tagMisidentified = true;
                processedTag = GetRandomDifferentTag(realTag);
                
                Debug.LogWarning($"Forearm: Tag misidentification! Real tag '{realTag}' misread as '{processedTag}' (rate {globalTagMisidentificationRate:P0}).");
            }
            else
            {
                if (showDebugInfo)
                {
                    Debug.Log($"Forearm: Tag recognized correctly: '{realTag}'");
                }
            }
            
            foreach (var setting in rotationSettings)
            {
                if (setting.targetTag == processedTag)
                {
                    if (showDebugInfo)
                    {
                        Debug.Log($"Forearm: Found rotation setting for tag '{processedTag}' (real tag '{realTag}')");
                        Debug.Log($"Forearm: Setting details - preGrabAngles {setting.preGrabAngles}, releaseAngles {setting.releaseAngles}, initialAngles {setting.initialAngles}");
                    }
                    return setting;
                }
            }
            
            if (showDebugInfo)
            {
                Debug.LogWarning($"Forearm: No rotation setting found for tag '{processedTag}'. Using default.");
                Debug.LogWarning($"Forearm: Available tags: {string.Join(", ", rotationSettings.Select(s => s.targetTag))}");
            }
            return null;
        }
        
        /// <summary>
        /// Keep the grips at their catch angles during rotation.
        /// </summary>
        private void MaintainGripsAtCatchAngles()
        {
            if (roboticArmController != null)
            {
                var method = typeof(RoboticArmController).GetMethod("MaintainGripsAtCatchAngles", 
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (method != null)
                {
                    method.Invoke(roboticArmController, null);
                }
            }
        }
        
        /// <summary>
        /// Return the grips to their initial angles when the arm resets.
        /// </summary>
        private void ReturnGripsToInitialAngles()
        {
            if (ConveyorSystem.SimpleRotationButton.IsSimpleRotationInProgress)
            {
                if (showDebugInfo)
                {
                    Debug.Log("Forearm: SimpleRotation in progress; skipping ReturnGripsToInitialAngles.");
                }
                return;
            }
            if (roboticArmController != null)
            {
                if (showDebugInfo)
                {
                    Debug.Log("Forearm: Requesting grips to return to initial angles");
                }
                
                var method = typeof(RoboticArmController).GetMethod("MoveGripsToInitialAngles", 
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (method != null)
                {
                    var coroutine = method.Invoke(roboticArmController, null);
                    if (coroutine != null)
                    {
                        roboticArmController.StartCoroutine((IEnumerator)coroutine);
                        if (showDebugInfo)
                        {
                            Debug.Log("Forearm: Started coroutine to return grips to initial angles");
                        }
                    }
                    else
                    {
                        Debug.LogError("Forearm: MoveGripsToInitialAngles returned null");
                    }
                }
                else
                {
                    Debug.LogError("Forearm: MoveGripsToInitialAngles method not found");
                }
            }
            else
            {
                Debug.LogError("Forearm: roboticArmController reference is null");
            }
        }

        /// <summary>
        /// Stop any active rotation coroutine.
        /// </summary>
        public void StopAllRotations()
        {
            if (currentRotationCoroutine != null)
            {
                StopCoroutine(currentRotationCoroutine);
                currentRotationCoroutine = null;
            }
            
            isRotating = false;
            
            if (showDebugInfo)
            {
                Debug.Log("Forearm: All rotations stopped");
            }
        }

        /// <summary>
        /// Rotate back to the original pose.
        /// </summary>
        public void ReturnToOriginalPosition()
        {
            if (isRotating)
            {
                if (showDebugInfo)
                {
                    Debug.LogWarning("Forearm: Cannot return to original position while rotating");
                }
                return;
            }

            if (showDebugInfo)
            {
                Debug.Log($"Forearm: Returning to original rotation {originalRotation}");
            }

            StartCoroutine(RotateForearm(originalRotation, defaultRotationSpeed));
        }

        /// <summary>
        /// Inspector utility: test a default rotation.
        /// </summary>
        [ContextMenu("Test Default Rotation")]
        public void TestDefaultRotation()
        {
            if (isRotating)
            {
                Debug.LogWarning("Forearm: Cannot test rotation while already rotating");
                return;
            }

            Vector3 testAngles = new Vector3(0f, 90f, 0f);
            StartCoroutine(RotateForearm(testAngles, defaultRotationSpeed));
        }

        /// <summary>
        /// Inspector utility: test angle optimization without rotating.
        /// </summary>
        [ContextMenu("Test Angle Optimization")]
        public void TestAngleOptimization()
        {
            Vector3 currentAngles = transform.localEulerAngles;
            
            Vector3 testTarget = new Vector3(0f, currentAngles.y, currentAngles.z);
            Vector3 optimized = GetOptimizedRotationAngles(currentAngles, testTarget);
            
            Debug.Log("=== Angle Optimization Test ===");
            Debug.Log($"Current angles: {currentAngles}");
            Debug.Log($"Target angles: {testTarget}");
            Debug.Log($"Optimized angles: {optimized}");
            Debug.Log($"X-axis rotation: {currentAngles.x}° → {optimized.x}°");
            
            float xRotation = optimized.x - currentAngles.x;
            if (xRotation > 180) xRotation -= 360;
            if (xRotation < -180) xRotation += 360;
            
            Debug.Log($"Resulting rotation: {xRotation}°");
            Debug.Log("=== Angle Optimization Test Complete ===");
        }

        /// <summary>
        /// Inspector utility: print the current forearm status.
        /// </summary>
        [ContextMenu("Show Forearm Status")]
        public void DisplayForearmStatus()
        {
            Debug.Log("=== Forearm Status ===");
            Debug.Log($"Current angles: {transform.localEulerAngles}");
            Debug.Log($"Original angles: {originalRotation}");
            Debug.Log($"Is rotating: {isRotating}");
            Debug.Log($"Current target: {currentTarget?.name ?? "None"}");
            Debug.Log($"Rotation settings count: {rotationSettings.Count}");
            
            foreach (var setting in rotationSettings)
            {
                Debug.Log($"Tag: {setting.targetTag}, pre-grab: {setting.preGrabAngles}, release: {setting.releaseAngles}");
            }
            
            Debug.Log("=== End Forearm Status ===");
        }

        /// <summary>
        /// Validate rotation settings when edited in the Inspector.
        /// </summary>
        private void OnValidate()
        {
            for (int i = 0; i < rotationSettings.Count; i++)
            {
                if (string.IsNullOrEmpty(rotationSettings[i].targetTag))
                {
                    Debug.LogWarning($"Forearm: Rotation setting {i} has an empty targetTag!");
                }
            }
            
            if (rotationSettings != null)
            {
                CalculateAllRotationSpeeds();
            }
        }

        /// <summary>
        /// Optimize target angles to avoid unnecessary full rotations.
        /// </summary>
        private Vector3 GetOptimizedRotationAngles(Vector3 startAngles, Vector3 targetAngles)
        {
            Vector3 optimized = targetAngles;
            
            if (showDebugInfo)
            {
                Debug.Log($"Forearm: Optimizing angles - start {startAngles}, target {targetAngles}");
            }
            
            for (int i = 0; i < 3; i++)
            {
                float startAngle = startAngles[i];
                float targetAngle = targetAngles[i];
                
                startAngle = NormalizeAngle(startAngle);
                targetAngle = NormalizeAngle(targetAngle);
                
                float clockwise = (targetAngle - startAngle + 360) % 360;
                float counterclockwise = (startAngle - targetAngle + 360) % 360;
                
                if (clockwise <= counterclockwise)
                {
                    optimized[i] = startAngle + clockwise;
                    if (showDebugInfo)
                    {
                        Debug.Log($"Forearm: Axis {i}: clockwise {clockwise}° (from {startAngle}° to {optimized[i]}°)");
                    }
                }
                else
                {
                    optimized[i] = startAngle - counterclockwise;
                    if (showDebugInfo)
                    {
                        Debug.Log($"Forearm: Axis {i}: counterclockwise {counterclockwise}° (from {startAngle}° to {optimized[i]}°)");
                    }
                }
            }
            
            if (showDebugInfo)
            {
                Debug.Log($"Forearm: Optimized target angles {optimized}");
            }
            
            return optimized;
        }

        /// <summary>
        /// Normalize an angle to the -180 to 180 degree range.
        /// </summary>
        private float NormalizeAngle(float angle)
        {
            angle = angle % 360;
            if (angle > 180)
                angle -= 360;
            else if (angle < -180)
                angle += 360;
            return angle;
        }
        
        // ========== Error-rate statistics helpers ==========
        
        /// <summary>
        /// Build a string describing current misidentification statistics.
        /// </summary>
        public string GetErrorRateStats()
        {
            if (errorHistory.Count == 0)
            {
                return "No error-rate data collected yet";
            }
            
            int errorCount = 0;
            foreach (bool isError in errorHistory)
            {
                if (isError) errorCount++;
            }
            float currentErrorRate = (float)errorCount / errorHistory.Count;
            float targetErrorRate = globalTagMisidentificationRate;
            
            return $"Target error rate: {targetErrorRate:P1} | Current error rate: {currentErrorRate:P1} | Errors: {errorCount}/{errorHistory.Count} | Total attempts: {totalAttempts}";
        }
        
        /// <summary>
        /// Clear accumulated misidentification statistics.
        /// </summary>
        public void ResetErrorRateStats()
        {
            errorHistory.Clear();
            totalAttempts = 0;
            Debug.Log("Forearm: Error rate statistics reset");
        }
        
        /// <summary>
        /// Return the number of errors within the current window.
        /// </summary>
        public int GetCurrentErrorCount()
        {
            int errorCount = 0;
            foreach (bool isError in errorHistory)
            {
                if (isError) errorCount++;
            }
            return errorCount;
        }
        
        /// <summary>
        /// Return the current window size used for error tracking.
        /// </summary>
        public int GetCurrentWindowSize()
        {
            return errorHistory.Count;
        }
        
        /// <summary>
        /// Return the total number of tag evaluations performed.
        /// </summary>
        public int GetTotalAttempts()
        {
            return totalAttempts;
        }
        
        /// <summary>
        /// Test the misidentification system (public helper).
        /// </summary>
        public bool TestErrorRateSystem()
        {
            if (showDebugInfo)
            {
                Debug.Log($"Forearm: Testing error-rate system - rate {globalTagMisidentificationRate}, deterministic {useDeterministicErrorRate}");
            }
            
            bool result = ShouldTriggerError();
            
            if (showDebugInfo)
            {
                string stats = GetErrorRateStats();
                Debug.Log($"Forearm: Error-rate test result {result}. Stats: {stats}");
            }
            
            return result;
        }
    }
}
