using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace ConveyorSystem
{
    [System.Serializable]
    public class GripSetting
    {
        [Header("Tag Settings")]
        public string targetTag; // Target tag.
        
        [Header("Grab Settings")]
        public Transform clipPosition; // Gripper position.
        [Header("Rotation Settings")]
        public Vector3 rotationAngles = new Vector3(0f, 90f, 0f); // Rotation angles (X, Y, Z).
        public float rotationSpeed = 90f; // Rotation speed.
        public float grabDelay = 0.5f; // Delay before grabbing.
        public float dropDelay = 1f; // Delay before dropping.
        
        [Header("Drop Settings")]
        public bool useFreeFall = true; // Use free-fall movement.
        public Transform dropPosition; // Drop position (used only when useFreeFall is false).
        public bool useOriginalRotation = true; // Keep the original rotation.
        public Vector3 customDropRotation = Vector3.zero; // Custom drop rotation.
        
        [Header("Gripper Settings (Per Tag)")]
        [Tooltip("Use custom gripper angles for this tag (overrides the global settings).")]
        public bool useCustomGripperAngles = false; // Whether to use custom gripper angles.
        [Tooltip("Left gripper catch angles for this tag.")]
        public Vector3 leftGripCatchAngles = new Vector3(0f, 0f, 0f); // Left gripper catch angles.
        [Tooltip("Right gripper catch angles for this tag.")]
        public Vector3 rightGripCatchAngles = new Vector3(0f, 0f, 0f); // Right gripper catch angles.
        [Tooltip("Left gripper initial angles for this tag.")]
        public Vector3 leftGripInitialAngles = new Vector3(0f, 0f, 0f); // Left gripper initial angles.
        [Tooltip("Right gripper initial angles for this tag.")]
        public Vector3 rightGripInitialAngles = new Vector3(0f, 0f, 0f); // Right gripper initial angles.
        
    }

    public class RoboticArmController : MonoBehaviour
    {
        [Header("Grip Settings")]
        public List<GripSetting> armSettings = new List<GripSetting>();
        
        [Header("Default Settings")]
        public Transform defaultClipPosition; // Default gripper position.
        public float defaultRotationSpeed = 90f; // Default rotation speed.
        public float defaultGrabDelay = 0.5f;
        public float defaultDropDelay = 1f;
        public bool defaultUseFreeFall = true; // Default free-fall mode.
        public Transform defaultDropPosition; // Default drop position (when free-fall is disabled).
        public Forearm forearm; // Forearm controller.
        


        [Header("Visual Gripper System")]
        public Transform leftGrip; // Left gripper.
        public Transform rightGrip; // Right gripper.
        
        [Header("Gripper Angle Settings")]
        [Tooltip("Angles for the left gripper when catching.")]
        public Vector3 leftGripCatchAngles = new Vector3(0f, 0f, 0f); // Left gripper catch angles (X, Y, Z).
        [Tooltip("Angles for the right gripper when catching.")]
        public Vector3 rightGripCatchAngles = new Vector3(0f, 0f, 0f); // Right gripper catch angles (X, Y, Z).
        [Tooltip("Angles for the left gripper when initialising or releasing (used after the countdown).")]
        public Vector3 leftGripInitialAngles = new Vector3(0f, 0f, 0f); // Left gripper initial angles (X, Y, Z).
        [Tooltip("Angles for the right gripper when initialising or releasing (used after the countdown).")]
        public Vector3 rightGripInitialAngles = new Vector3(0f, 0f, 0f); // Right gripper initial angles (X, Y, Z).
        
        [Header("Gripper Control Settings")]
        [Tooltip("Gripper open/close speed (degrees per second).")]
        public float gripSpeed = 120f; // Gripper open/close speed.
        [Tooltip("Speed at which the object moves to the gripper center.")]
        public float objectMoveSpeed = 3f; // Object movement speed.
        [Tooltip("Enable the visual gripping system.")]
        public bool enableVisualGripping = true; // Whether to enable the visual grip system.
        
        [Header("Gripper Fixed Positions")]
        [Tooltip("Fixed pose for the left gripper when opened.")]
        public Vector3 leftGripFixedPosition = new Vector3(0f, 30f, 0f); // Left gripper fixed pose (X, Y, Z).
        [Tooltip("Fixed pose for the right gripper when opened.")]
        public Vector3 rightGripFixedPosition = new Vector3(0f, -30f, 0f); // Right gripper fixed pose (X, Y, Z).

        [Header("States")]
        
        [Header("Controller Pause System")]
        [Tooltip("Whether the controller is paused during Operation Time.")]
        public bool isControllerPaused = false;
        [Tooltip("Reference to the countdown display component.")]
        public SpawnCountdownDisplay countdownDisplay;
        
        [Header("Gripper Lock System")]
        [Tooltip("Whether the gripper is locked (locked after the countdown ends, unlocked when the forearm finishes rotating).")]
        public bool isGripperLocked = false; // Gripper lock state.
        [Tooltip("Reference to the SimpleRotationButton (used to detect recent executions).")]
        public SimpleRotationButton simpleRotationButton; // SimpleRotationButton reference.
        [Tooltip("Gripper angles to restore when unlocking.")]
        private Vector3 lockedLeftGripAngles; // Locked left gripper angles.
        [Tooltip("Gripper angles to restore when unlocking.")]
        private Vector3 lockedRightGripAngles; // Locked right gripper angles.
        
        [Header("Auto Detection")]
        [Tooltip("Enable automatic detection of nearby conveyor objects.")]
        public bool enableAutoDetection = true;
        [Tooltip("Detection range.")]
        public float detectionRange = 5f;
        [Tooltip("Detection interval in seconds.")]
        public float detectionInterval = 0.1f;
        [Tooltip("Tags to detect.")]
        public string[] targetTags = {"Untagged"};
        [Tooltip("Only detect objects that have reached the pickup point (recommended).")]
        public bool onlyDetectStoppedObjects = true;
        
        [Header("Conveyor Assignment")]
        [Tooltip("Assign a specific conveyor belt to this arm (leave empty to scan all conveyors).")]
        public ConveyorBelt assignedConveyor;
        
        [Header("Debug")]
        public bool showDebugInfo = true; // Whether to print debug information.

        private Quaternion originalRotation;
        private GameObject currentTarget;
        private GripSetting currentSetting;
        private Queue<GameObject> grabQueue = new Queue<GameObject>(); // Queue of objects awaiting pickup.
        private bool isProcessingQueue = false; // Whether the queue is currently being processed.
        
        // Automatic detection state.
        private Coroutine detectionCoroutine;
        private HashSet<GameObject> detectedObjects = new HashSet<GameObject>(); // Objects already detected.
        private static HashSet<GameObject> globallyGrabbedObjects = new HashSet<GameObject>(); // Objects currently reserved globally.
        
        // Conveyor caching.
        private ConveyorBelt[] cachedConveyors;
        private float lastConveyorCacheTime;
        
        /// <summary>
        /// Check whether the grab queue is currently being processed.
        /// </summary>
        /// <returns>True if the queue is being processed.</returns>
        public bool IsProcessingQueue()
        {
            return isProcessingQueue;
        }
        
        /// <summary>
        /// Check whether the controller is active (not paused and processing the queue).
        /// </summary>
        /// <returns>True if the controller is currently running.</returns>
        public bool IsControllerRunning()
        {
            return !isControllerPaused && isProcessingQueue;
        }
        
        /// <summary>
        /// Pause the controller (called during Operation Time).
        /// </summary>
        public void PauseController()
        {
            if (isControllerPaused)
            {
                if (showDebugInfo)
                {
                    Debug.Log("RoboticArmController: Controller is already paused.");
                }
                return;
            }
            
            isControllerPaused = true;
            if (showDebugInfo)
            {
                Debug.Log("RoboticArmController: Controller paused (during Operation Time).");
            }
        }
        
        /// <summary>
        /// Resume the controller (called when the countdown ends).
        /// </summary>
        public void ResumeController()
        {
            if (!isControllerPaused)
            {
                if (showDebugInfo)
                {
                    Debug.Log("RoboticArmController: Controller is not paused, no need to resume.");
                }
                return;
            }
            
            isControllerPaused = false;
            if (showDebugInfo)
            {
                Debug.Log("RoboticArmController: Controller resumed after countdown.");
            }
            
            // After resuming, process any remaining items in the queue.
            if (grabQueue.Count > 0 && !isProcessingQueue)
            {
                if (showDebugInfo)
                {
                    Debug.Log($"RoboticArmController: Resuming queue processing; {grabQueue.Count} items remain.");
                }
                StartCoroutine(ProcessGrabQueue());
            }
        }
        
        // Visual gripping system state.
        private Quaternion leftGripOriginalRotation;
        private Quaternion rightGripOriginalRotation;
        
        // Cache the gripper angles prior to grabbing.
        private Vector3 leftGripPreGrabAngles;
        private Vector3 rightGripPreGrabAngles;
        


        void Start()
        {
            originalRotation = transform.rotation;
            
            // Cache the original gripper rotations.
            if (leftGrip != null)
                leftGripOriginalRotation = leftGrip.localRotation;
            if (rightGrip != null)
                rightGripOriginalRotation = rightGrip.localRotation;
                
            // Initialise the grippers to their starting angles.
            if (enableVisualGripping)
            {
                SetGripsToInitialAngles();
                Debug.Log("Start: Grippers initialised to starting angles.");
            }

            // Auto-locate the forearm controller (search nearby hierarchy).
            if (forearm == null)
            {
                // Search child objects first.
                forearm = GetComponentInChildren<Forearm>(true);
                if (forearm == null)
                {
                    // Then search parent objects.
                    forearm = GetComponentInParent<Forearm>();
                }
                if (forearm != null)
                {
                    Debug.Log($"RoboticArmController: Found forearm controller automatically: {forearm.name}");
                }
                else
                {
                    Debug.LogWarning("RoboticArmController: Forearm controller not found; ensure it exists in the same assembly hierarchy.");
                }
            }
            
            // Auto-locate the SimpleRotationButton (search nearby hierarchy).
            if (simpleRotationButton == null)
            {
                // Search child objects first.
                simpleRotationButton = GetComponentInChildren<SimpleRotationButton>(true);
                if (simpleRotationButton == null)
                {
                    // Then search parent objects.
                    simpleRotationButton = GetComponentInParent<SimpleRotationButton>();
                }
                if (simpleRotationButton != null)
                {
                    Debug.Log($"RoboticArmController: Found SimpleRotationButton automatically: {simpleRotationButton.name}");
                }
                else
                {
                    Debug.LogWarning("RoboticArmController: SimpleRotationButton not found; gripper angle retention will be unavailable.");
                }
            }
            
            // Auto-locate the countdown display (search nearby hierarchy).
            if (countdownDisplay == null)
            {
                // Search child objects first.
                countdownDisplay = GetComponentInChildren<SpawnCountdownDisplay>(true);
                if (countdownDisplay == null)
                {
                    // Then search parent objects.
                    countdownDisplay = GetComponentInParent<SpawnCountdownDisplay>();
                }
                if (countdownDisplay != null)
                {
                    Debug.Log($"RoboticArmController: Found SpawnCountdownDisplay automatically: {countdownDisplay.name}");
                }
                else
                {
                    Debug.LogWarning("RoboticArmController: SpawnCountdownDisplay not found; controller pause functionality will be unavailable.");
                }
            }
            
            // Subscribe to the forearm reset event to clear the SimpleRotationButton flag.
            if (forearm != null)
            {
                forearm.OnReturnedToInitialPosition += OnForearmReturnedToInitialPosition;
            }
            
            // Start automatic detection if enabled.
            if (enableAutoDetection)
            {
                StartAutoDetection();
            }
        }
        




        // Remove invalid entries from the queue.
        private void CleanupInvalidQueueItems()
        {
            if (grabQueue.Count == 0) return;
            
            int originalCount = grabQueue.Count;
            var validItems = new Queue<GameObject>();
            
            while (grabQueue.Count > 0)
            {
                GameObject item = grabQueue.Dequeue();
                if (item != null)
                {
                    validItems.Enqueue(item);
                }
                else
                {
                    Debug.LogWarning("RoboticArmController: Removed an invalid queue entry.");
                }
            }
            
            grabQueue = validItems;
            
            if (grabQueue.Count != originalCount)
            {
                Debug.Log($"RoboticArmController: Queue cleaned; reduced from {originalCount} entries to {grabQueue.Count}.");
            }
        }

        public void StartGrabSequence(GameObject target)
        {
            if (target == null) return;
            
            // Bail out if the controller is currently paused.
            if (isControllerPaused)
            {
                if (showDebugInfo)
                {
                    Debug.Log($"RoboticArmController: Controller paused; enqueued {target.name} for later processing.");
                }
                // Still enqueue the target but defer processing.
                grabQueue.Enqueue(target);
                return;
            }
            
            // Remove any stale items before enqueueing.
            CleanupInvalidQueueItems();
            
            // Enqueue the new target.
            grabQueue.Enqueue(target);
            
            Debug.Log($"RoboticArmController: Enqueued {target.name}; queue length is now {grabQueue.Count}.");
            
            // Start processing if the queue was idle.
            if (!isProcessingQueue)
            {
                Debug.Log("RoboticArmController: Starting to process the grab queue.");
                StartCoroutine(ProcessGrabQueue());
            }
        }



        private GripSetting GetArmSettingForTag(string tag)
        {
            Debug.Log($"GetArmSettingForTag: Searching for tag '{tag}'.");
            
            if (string.IsNullOrEmpty(tag))
            {
                Debug.LogWarning("GetArmSettingForTag: Tag is null or empty; returning null.");
                return null;
            }
            
            if (armSettings.Count == 0)
            {
                Debug.LogWarning("GetArmSettingForTag: No grip settings configured; returning null.");
                return null;
            }
            
            foreach (var setting in armSettings)
            {
                Debug.Log($"GetArmSettingForTag: Checking setting (targetTag: '{setting.targetTag}', input tag: '{tag}').");
                
                if (setting.targetTag == tag)
                {
                    Debug.Log($"GetArmSettingForTag: Matched settings for tag '{tag}'.");
                    return setting;
                }
            }
            
            Debug.LogWarning($"GetArmSettingForTag: No grip settings configured for tag '{tag}'.");
            return null; // Return null to fall back to default settings.
        }


        


        private IEnumerator ProcessGrabQueue()
        {
            isProcessingQueue = true;
            Debug.Log($"RoboticArmController: Processing grab queue; {grabQueue.Count} items pending.");
            
            while (grabQueue.Count > 0)
            {
                // Stop processing when the controller is paused.
                if (isControllerPaused)
                {
                    if (showDebugInfo)
                    {
                    Debug.Log("RoboticArmController: Controller paused; stopping queue processing.");
                    }
                    isProcessingQueue = false;
                    yield break;
                }
                
                GameObject nextTarget = grabQueue.Dequeue();
                
                Debug.Log($"RoboticArmController: Handling next queue item: {nextTarget?.name ?? "null"}, remaining: {grabQueue.Count}.");
                
                // Validate that the target still exists.
                if (nextTarget == null)
                {
                    Debug.LogWarning("RoboticArmController: Skipping invalid target.");
                    continue;
                }
                
                // Run the grab sequence for this target.
                yield return StartCoroutine(ExecuteGrabSequence(nextTarget));
                
                // Confirm the object still exists (it might have been destroyed mid-sequence).
                if (nextTarget != null)
                {
                    Debug.Log($"RoboticArmController: Completed grab sequence for {nextTarget.name}.");
                }
                else
                {
                    Debug.LogWarning("RoboticArmController: Target destroyed during grab sequence.");
                }
            }
            
            Debug.Log("RoboticArmController: Queue processing finished.");
            isProcessingQueue = false;
        }

        private IEnumerator ExecuteGrabSequence(GameObject target)
        {
            // Ensure the target is still valid.
            if (target == null)
            {
                Debug.LogWarning("ExecuteGrabSequence: Target is null; skipping sequence.");
                yield break;
            }
            
            // Mark the object as reserved to prevent other arms from grabbing it.
            MarkObjectAsGrabbed(target);
            currentTarget = target;
            
            // Read the object's actual tag.
            string realTag = target.tag;
            
            // Error-rate logic lives in the forearm now, so we use the real tag directly.
            string processedTag = realTag;
            
            Debug.Log($"RoboticArmController: Using real tag '{realTag}' (error rate handled by Forearm).");
            
            // Look up the grip settings that match the real tag.
            currentSetting = GetArmSettingForTag(processedTag);
            
            // Double-check that the target still exists after tag handling.
            if (target == null)
            {
                Debug.LogWarning("ExecuteGrabSequence: Target destroyed during tag handling; skipping sequence.");
                yield break;
            }
            
            Debug.Log($"RoboticArmController: Starting grab sequence for {target.name}. Real tag '{realTag}', processed tag '{processedTag}'.");
            
            if (currentSetting == null)
            {
                Debug.LogWarning($"RoboticArmController: No arm settings found for tag '{processedTag}'; using defaults.");
                Debug.Log($"RoboticArmController: Available tag settings: {string.Join(", ", GetSupportedTags())}");
            }
            else
            {
                Debug.Log($"RoboticArmController: Using settings configured for tag '{processedTag}'.");
            }
            
            // Determine the active settings (fall back to defaults when null).
            Transform clipPos = currentSetting?.clipPosition ?? defaultClipPosition;
            Vector3 rotationAngles = currentSetting?.rotationAngles ?? new Vector3(0f, 90f, 0f); // Default to 90° on Y.
            float rotationSpeed = currentSetting?.rotationSpeed ?? defaultRotationSpeed;
            float grabDelay = currentSetting?.grabDelay ?? defaultGrabDelay;
            float dropDelay = currentSetting?.dropDelay ?? defaultDropDelay;
            bool useFreeFall = currentSetting?.useFreeFall ?? defaultUseFreeFall;
            Transform dropPos = currentSetting?.dropPosition ?? defaultDropPosition;

            Debug.Log($"RoboticArmController: Active settings — clipPos: {clipPos?.name ?? "null"}, rotationAngles: {rotationAngles}");
            Debug.Log($"RoboticArmController: Current rotation: {transform.rotation.eulerAngles}, original rotation: {originalRotation.eulerAngles}");

            // Validate required references.
            if (clipPos == null)
            {
                Debug.LogError("RoboticArmController: Missing clip position (Default Clip Position); cannot grab.");
                yield break;
            }

            // Require a drop position if free-fall is disabled.
            if (!useFreeFall && dropPos == null)
            {
                Debug.LogError("RoboticArmController: Missing drop position while free-fall is disabled.");
                yield break;
            }

            // 1. Rotate to the pre-grab pose.
            if (forearm != null)
            {
                Debug.Log("RoboticArmController: Rotating to pre-grab pose.");
                forearm.RotateToPreGrabPosition(currentTarget);
                
                // Wait for the forearm rotation to complete.
                while (forearm.IsRotating)
                {
                    yield return null;
                }
                Debug.Log("RoboticArmController: Pre-grab rotation complete.");
            }
            else
            {
                Debug.LogWarning("RoboticArmController: Forearm reference missing; skipping pre-grab rotation.");
            }

            // 2. Grab the object.
            if (currentTarget != null && clipPos != null)
            {
                // Double-check that the target still exists.
                if (currentTarget == null)
                {
                    Debug.LogWarning("ExecuteGrabSequence: Target destroyed before grab; skipping.");
                    yield break;
                }
                
                if (enableVisualGripping && leftGrip != null && rightGrip != null)
                {
                    // Use the visual gripping sequence.
                    yield return StartCoroutine(VisualGrabSequence(currentTarget, clipPos));
                }
                else
                {
                    // Preserve the object's original rotation.
                    Quaternion originalRotation = currentTarget.transform.rotation;
                    
                    // Teleport the object into the clip while preserving rotation.
                    currentTarget.transform.SetParent(clipPos);
                    currentTarget.transform.localPosition = Vector3.zero;
                    // Keep the original world rotation.
                    currentTarget.transform.localRotation = Quaternion.Inverse(clipPos.rotation) * originalRotation;
                    
                    // Ensure grippers move to the catch angles unless SimpleRotation already aligned them.
                    if (leftGrip != null && rightGrip != null)
                    {
                        SetGripsToCatchAngles();
                        Debug.Log("RoboticArmController: Traditional grab; grippers set to catch angles.");
                    }
                }
                
                // Lock the rigidbody.
                Rigidbody rb = currentTarget.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.isKinematic = true;
                }
                
                Debug.Log($"RoboticArmController: Grabbed {currentTarget.name} (real tag {realTag}) using settings for {processedTag}.");
            }
            else
            {
                Debug.LogError($"RoboticArmController: Failed to grab object (currentTarget: {currentTarget?.name ?? "null"}, clipPos: {clipPos?.name ?? "null"}).");
            }

            Debug.Log($"RoboticArmController: Waiting for grab delay ({grabDelay} seconds).");
            yield return new WaitForSeconds(grabDelay);

            // Ensure the grippers sit at the catch angles unless a recent SimpleRotation already aligned them.
            if (leftGrip != null && rightGrip != null)
            {
                SetGripsToCatchAngles();
                Debug.Log("RoboticArmController: Grippers confirmed at catch angles after delay.");
            }

            // 3. Run the forearm's post-grab rotation.
            if (forearm != null)
            {
                Debug.Log("RoboticArmController: Invoking forearm post-grab rotation.");
                yield return StartCoroutine(forearm.ExecutePostGrabRotationAndWait(target));
            }
            else
            {
                Debug.LogWarning("RoboticArmController: Forearm reference missing; using fallback delay.");
                yield return new WaitForSeconds(dropDelay);
                
                // Release the object.
                if (currentTarget != null)
                {
                    ReleaseObject(currentTarget);
                }
            }

            // 4. Restoring the arm pose is handled by the forearm.
            Debug.Log("RoboticArmController: Skipping manual return; forearm handles recovery.");
            // Leave the manual return logic disabled so the forearm retains full control.
            /*
            elapsedTime = 0f;
            float returnDuration = maxRotationAngle / rotationSpeed;
            Debug.Log($"RoboticArmController: Return rotation will take {returnDuration} seconds.");

            while (elapsedTime < returnDuration)
            {
                elapsedTime += Time.deltaTime;
                float t = elapsedTime / returnDuration;
                t = Mathf.Clamp01(t);

                transform.rotation = Quaternion.Slerp(targetRotation, originalRotation, t);
                yield return null;
            }

            transform.rotation = originalRotation;
            Debug.Log($"RoboticArmController: Return complete; current rotation: {transform.rotation.eulerAngles}");
            */

            // 5. Forearm rotation and release are complete; no extra action required.
            Debug.Log("RoboticArmController: Forearm rotation and release complete.");

            Debug.Log("RoboticArmController: Grab sequence finished; resetting state.");
            
            // Clear the reservation flag.
            if (currentTarget != null)
            {
                MarkObjectAsReleased(currentTarget);
            }
            
            currentTarget = null;
            currentSetting = null;
        }

        // Add a new grip setting using default parameters.
        public void AddArmSetting(string tag)
        {
            GripSetting newSetting = new GripSetting
            {
                targetTag = tag,
                clipPosition = defaultClipPosition,
                rotationAngles = new Vector3(0f, 90f, 0f), // Default to 90° about Y.
                rotationSpeed = defaultRotationSpeed,
                grabDelay = defaultGrabDelay,
                dropDelay = defaultDropDelay,
                useFreeFall = defaultUseFreeFall,
                dropPosition = defaultDropPosition,
                useOriginalRotation = true,
                customDropRotation = Vector3.zero
            };
            
            armSettings.Add(newSetting);
        }

        // Add a new grip setting with custom rotation.
        public void AddArmSettingWithRotation(string tag, Vector3 rotationAngle)
        {
            GripSetting newSetting = new GripSetting
            {
                targetTag = tag,
                clipPosition = defaultClipPosition,
                rotationAngles = rotationAngle, // Use the provided rotation angles.
                rotationSpeed = defaultRotationSpeed,
                grabDelay = defaultGrabDelay,
                dropDelay = defaultDropDelay,
                useFreeFall = defaultUseFreeFall,
                dropPosition = defaultDropPosition,
                useOriginalRotation = true,
                customDropRotation = Vector3.zero
            };
            
            armSettings.Add(newSetting);
            Debug.Log($"RoboticArmController: Added arm settings for tag '{tag}' with rotation {rotationAngle}.");
        }

        // Convenience helper to configure only the Y-axis rotation.
        public void AddArmSettingWithYRotation(string tag, float yAngle)
        {
            AddArmSettingWithRotation(tag, new Vector3(0f, yAngle, 0f));
        }

        // Convenience helper to configure only the X-axis rotation.
        public void AddArmSettingWithXRotation(string tag, float xAngle)
        {
            AddArmSettingWithRotation(tag, new Vector3(xAngle, 0f, 0f));
        }

        // Convenience helper to configure only the Z-axis rotation.
        public void AddArmSettingWithZRotation(string tag, float zAngle)
        {
            AddArmSettingWithRotation(tag, new Vector3(0f, 0f, zAngle));
        }

        // Batch add rotation values (Y-axis) for multiple tags.
        public void AddMultipleTagRotations(Dictionary<string, float> tagRotations)
        {
            foreach (var kvp in tagRotations)
            {
                AddArmSettingWithRotation(kvp.Key, new Vector3(0f, kvp.Value, 0f)); // Convert to Vector3.
            }
        }

        // Remove an arm setting by index.
        public void RemoveArmSetting(int index)
        {
            if (index >= 0 && index < armSettings.Count)
            {
                armSettings.RemoveAt(index);
            }
        }

        // Return the supported tags as an array.
        public string[] GetSupportedTags()
        {
            string[] tags = new string[armSettings.Count];
            for (int i = 0; i < armSettings.Count; i++)
            {
                tags[i] = armSettings[i].targetTag;
            }
            return tags;
        }

        // Determine whether a tag is supported.
        public bool SupportsTag(string tag)
        {
            return GetArmSettingForTag(tag) != null;
        }

        // Get the current queue length.
        public int GetQueueCount()
        {
            return grabQueue.Count;
        }



        // Get the target currently being processed.
        public GameObject GetCurrentTarget()
        {
            return currentTarget;
        }

        // Clear the queue (for emergency use).
        public void ClearQueue()
        {
            grabQueue.Clear();
            Debug.Log("RoboticArmController: Queue cleared.");
        }







        // Diagnostic helper to test tag lookup (reserved for future use).


        
        // Get the object currently grabbed by the arm.
        public GameObject GetCurrentGrabbedItem()
        {
            return currentTarget;
        }
        
        // Switch to the arm setting associated with a tag and execute.
        public void SwitchToTagBasedArmSetting(string targetTag)
        {
            if (currentTarget == null)
            {
                Debug.LogWarning("RoboticArmController: Attempted to switch arm setting, but nothing is currently held.");
                return;
            }
            
            // Locate the grip setting for the requested tag.
            GripSetting newSetting = null;
            foreach (var setting in armSettings)
            {
                if (setting.targetTag == targetTag)
                {
                    newSetting = setting;
                    break;
                }
            }
            
            if (newSetting == null)
            {
                Debug.LogWarning($"RoboticArmController: No arm setting found for tag '{targetTag}'; using defaults.");
                // Fall back to default settings.
                newSetting = new GripSetting
                {
                    targetTag = targetTag,
                    clipPosition = defaultClipPosition,
                    rotationAngles = new Vector3(0f, 90f, 0f),
                    rotationSpeed = defaultRotationSpeed,
                    grabDelay = defaultGrabDelay,
                    dropDelay = defaultDropDelay,
                    useFreeFall = defaultUseFreeFall,
                    dropPosition = defaultDropPosition,
                    useOriginalRotation = true
                };
            }
            
            // Stop any ongoing rotation immediately.
            StopAllCoroutines();
            
            // Update the active setting.
            currentSetting = newSetting;
            
            Debug.Log($"RoboticArmController: Switched to arm setting for tag '{targetTag}'.");
            
            // Start the new rotation sequence immediately.
            StartCoroutine(ExecuteRotationSequence());
        }
        
        // Coroutine that performs the rotation sequence.
        private IEnumerator ExecuteRotationSequence()
        {
            if (currentTarget == null || currentSetting == null)
            {
                Debug.LogWarning("RoboticArmController: Cannot execute rotation sequence; target or setting is null.");
                yield break;
            }
            
            
            // Before rotating, move the grippers to the catch angles (unless recently handled by SimpleRotation).
            if (enableVisualGripping)
            {
                SetGripsToCatchAngles();
                DebugGripAngles("Before rotation sequence");
            }
            
            // Compute the target rotation.
            Quaternion targetRotation = originalRotation * Quaternion.Euler(currentSetting.rotationAngles);
            
            Debug.Log($"RoboticArmController: Starting rotation sequence for tag '{currentSetting.targetTag}'.");
            Debug.Log($"RoboticArmController: Target rotation {currentSetting.rotationAngles}, speed {currentSetting.rotationSpeed}.");
            
            // Mark that the arm has started rotating (used by Operation Time triggers).
            if (forearm != null)
            {
                forearm.MarkRotationStarted();
                Debug.Log("RoboticArmController: Marked arm rotation start.");
            }
            
            // Perform the rotation.
            float elapsedTime = 0f;
            float maxRotationAngle = Mathf.Max(
                Mathf.Abs(currentSetting.rotationAngles.x),
                Mathf.Abs(currentSetting.rotationAngles.y),
                Mathf.Abs(currentSetting.rotationAngles.z)
            );
            float rotationDuration = maxRotationAngle / currentSetting.rotationSpeed;
            
            while (elapsedTime < rotationDuration)
            {
                elapsedTime += Time.deltaTime;
                float t = elapsedTime / rotationDuration;
                t = Mathf.Clamp01(t);

                transform.rotation = Quaternion.Slerp(originalRotation, targetRotation, t);
                
                // Maintain gripper angles during rotation.
                if (enableVisualGripping)
                {
                    MaintainGripsAtCatchAngles();
                }
                
                yield return null;
            }
            
            // Snap exactly to the target rotation.
            transform.rotation = targetRotation;
            
            // Wait for the configured drop delay.
            yield return new WaitForSeconds(currentSetting.dropDelay);
            
            // Drop the item.
            DropItem();
            
            // Return to the original rotation.
            elapsedTime = 0f;
            float returnDuration = maxRotationAngle / currentSetting.rotationSpeed;
            
            while (elapsedTime < returnDuration)
            {
                elapsedTime += Time.deltaTime;
                float t = elapsedTime / returnDuration;
                t = Mathf.Clamp01(t);

                transform.rotation = Quaternion.Slerp(targetRotation, originalRotation, t);
                
                // Maintain gripper angles while returning.
                if (enableVisualGripping)
                {
                    MaintainGripsAtCatchAngles();
                }
                
                yield return null;
            }
            
            // Snap precisely back to the original rotation.
            transform.rotation = originalRotation;
            
            currentTarget = null;
            currentSetting = null;
            
            // Notify listeners that the arm returned to its initial position (used by Operation Time triggers).
            if (forearm != null)
            {
                forearm.OnReturnedToInitialPosition?.Invoke();
                Debug.Log("RoboticArmController: Triggered OnReturnedToInitialPosition.");
            }
            
            Debug.Log("RoboticArmController: Rotation sequence complete.");
            
            // Continue with the next item in the queue.
            ProcessNextInQueue();
        }
        
        // Release the currently held item.
        private void DropItem()
        {
            if (currentTarget == null) return;
            
            // Detach the object from the arm.
            currentTarget.transform.SetParent(null);
            
            // Re-enable the rigidbody.
            Rigidbody rb = currentTarget.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.useGravity = true;
            }
            
            // Choose the release behaviour based on the setting.
            if (currentSetting.useFreeFall)
            {
                // Let the object fall naturally.
                Debug.Log($"RoboticArmController: Released {currentTarget.name} via free fall.");
            }
            else if (currentSetting.dropPosition != null)
            {
                // Place the object at the specified target.
                currentTarget.transform.position = currentSetting.dropPosition.position;
                
                // Apply the desired rotation.
                if (currentSetting.useOriginalRotation)
                {
                    currentTarget.transform.rotation = Quaternion.identity;
                }
                else
                {
                    currentTarget.transform.rotation = Quaternion.Euler(currentSetting.customDropRotation);
                }
                
                Debug.Log($"RoboticArmController: Placed {currentTarget.name} at drop target.");
            }
            
            // Grippers return to their initial angles via the forearm; do not reset here.
            
            // Notify the forearm that the object has been released.
            if (forearm != null)
            {
                forearm.ReleaseObject(currentTarget);
            }
        }
        
        // Handle the next queued item if any.
        private void ProcessNextInQueue()
        {
            if (grabQueue.Count > 0 && !isProcessingQueue)
            {
                GameObject nextItem = grabQueue.Dequeue();
                if (nextItem != null)
                {
                    Debug.Log($"RoboticArmController: Processing next queued item: {nextItem.name}");
                    StartGrabSequence(nextItem);
                }
                else
                {
                    Debug.LogWarning("RoboticArmController: Encountered null item in queue; skipping.");
                    // Recursively process the next item.
                    ProcessNextInQueue();
                }
            }
            else
            {
                isProcessingQueue = false;
                Debug.Log("RoboticArmController: Queue processing finished.");
            }
        }
        
        // ========== Visual Gripping System ==========
        
        // Visual grabbing sequence.
        private IEnumerator VisualGrabSequence(GameObject target, Transform clipPos)
        {
            Debug.Log("VisualGrab: sequence started.");
            
            // 1. Rotate grippers to the tag-specific pose.
            yield return StartCoroutine(RotateGripsForTag(target));
            Debug.Log("VisualGrab: step 1 complete (grippers rotated).");
            
            // 2. Close the grippers.
            yield return StartCoroutine(CloseGrips());
            Debug.Log("VisualGrab: step 2 complete (grippers closed).");
            
            // 3. Move the object smoothly to the grip center.
            yield return StartCoroutine(MoveObjectToGripCenter(target, clipPos));
            Debug.Log("VisualGrab: step 3 complete (object moved to center).");
            
            // 4. Parent the object to the clip position while preserving rotation.
            // Cache the original rotation first.
            Quaternion originalRotation = target.transform.rotation;
            target.transform.SetParent(clipPos);
            target.transform.localPosition = Vector3.zero;
            // Maintain the original world rotation.
            target.transform.localRotation = Quaternion.Inverse(clipPos.rotation) * originalRotation;
            Debug.Log("VisualGrab: step 4 complete (object parented).");
            
            // 5. Keep the grippers at the catch angles until the arm rotates.
            Debug.Log("VisualGrab: step 5 complete (grippers holding catch angle).");
            
            // Debug: verify the gripper angles.
            DebugGripAngles("After visual grab sequence");
            
            Debug.Log("VisualGrab: sequence finished.");
        }
        

        
        // Visual release sequence.
        private IEnumerator VisualReleaseSequence(GameObject target)
        {
            Debug.Log("VisualRelease: sequence started.");
            
            // 1. Open the grippers.
            yield return StartCoroutine(OpenGrips());
            
            // 2. Detach the object.
            target.transform.SetParent(null);
            
            // 3. Return grippers to the fixed open pose.
            yield return StartCoroutine(MoveGripsToFixedPosition());
            
            Debug.Log("VisualRelease: sequence finished.");
        }
        
        // Open the grippers (coroutine).
        private IEnumerator OpenGrips()
        {
            Debug.Log("VisualRelease: opening grippers to fixed position.");
            
            // Use the predefined fixed pose.
            yield return StartCoroutine(MoveGripsToFixedPosition());
        }
        
        // Rotate grippers to positions defined by the object's tag.
        private IEnumerator RotateGripsForTag(GameObject target)
        {
            if (target == null) yield break;
            
            // Look up the grip settings for this tag.
            GripSetting targetSetting = GetArmSettingForTag(target.tag);
            
            if (targetSetting != null && targetSetting.useCustomGripperAngles)
            {
                Debug.Log($"VisualGrab: rotating grippers based on tag '{target.tag}'.");
                
                // Retrieve the custom angles for this tag.
                Vector3 leftTagAngles = targetSetting.leftGripCatchAngles;
                Vector3 rightTagAngles = targetSetting.rightGripCatchAngles;
                
                // Estimate rotation duration from the largest angle.
                float maxLeftAngle = Mathf.Max(Mathf.Abs(leftTagAngles.x), Mathf.Abs(leftTagAngles.y), Mathf.Abs(leftTagAngles.z));
                float maxRightAngle = Mathf.Max(Mathf.Abs(rightTagAngles.x), Mathf.Abs(rightTagAngles.y), Mathf.Abs(rightTagAngles.z));
                float maxAngle = Mathf.Max(maxLeftAngle, maxRightAngle);
                float duration = maxAngle / gripSpeed;
                
                float elapsedTime = 0f;
                while (elapsedTime < duration)
                {
                    elapsedTime += Time.deltaTime;
                    float t = elapsedTime / duration;
                    t = Mathf.Clamp01(t);
                    
                    // Rotate the left gripper.
                    if (leftGrip != null)
                    {
                        Quaternion targetRot = leftGripOriginalRotation * Quaternion.Euler(leftTagAngles);
                        leftGrip.localRotation = Quaternion.Slerp(leftGrip.localRotation, targetRot, t);
                    }
                    
                    // Rotate the right gripper.
                    if (rightGrip != null)
                    {
                        Quaternion targetRot = rightGripOriginalRotation * Quaternion.Euler(rightTagAngles);
                        rightGrip.localRotation = Quaternion.Slerp(rightGrip.localRotation, targetRot, t);
                    }
                    
                    yield return null;
                }
                
                // Snap precisely to the target angles.
                if (leftGrip != null)
                    leftGrip.localRotation = leftGripOriginalRotation * Quaternion.Euler(leftTagAngles);
                if (rightGrip != null)
                    rightGrip.localRotation = rightGripOriginalRotation * Quaternion.Euler(rightTagAngles);
                
                Debug.Log($"VisualGrab: grippers aligned to tag '{target.tag}' angles.");
            }
            else
            {
                Debug.Log($"VisualGrab: tag '{target.tag}' has no custom angles; using fixed pose.");
                // Fall back to the fixed position.
                yield return StartCoroutine(MoveGripsToFixedPosition());
            }
        }
        
        // Move the grippers to their fixed (open) positions.
        private IEnumerator MoveGripsToFixedPosition()
        {
            // Estimate duration using the largest rotation.
            float maxLeftAngle = Mathf.Max(Mathf.Abs(leftGripFixedPosition.x), Mathf.Abs(leftGripFixedPosition.y), Mathf.Abs(leftGripFixedPosition.z));
            float maxRightAngle = Mathf.Max(Mathf.Abs(rightGripFixedPosition.x), Mathf.Abs(rightGripFixedPosition.y), Mathf.Abs(rightGripFixedPosition.z));
            float maxAngle = Mathf.Max(maxLeftAngle, maxRightAngle);
            float duration = maxAngle / gripSpeed;
            
            float elapsedTime = 0f;
            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;
                float t = elapsedTime / duration;
                t = Mathf.Clamp01(t);
                
                // Move the left gripper.
                if (leftGrip != null)
                {
                    Quaternion targetRot = leftGripOriginalRotation * Quaternion.Euler(leftGripFixedPosition);
                    leftGrip.localRotation = Quaternion.Slerp(leftGrip.localRotation, targetRot, t);
                }
                
                // Move the right gripper.
                if (rightGrip != null)
                {
                    Quaternion targetRot = rightGripOriginalRotation * Quaternion.Euler(rightGripFixedPosition);
                    rightGrip.localRotation = Quaternion.Slerp(rightGrip.localRotation, targetRot, t);
                }
                
                yield return null;
            }
            
            // Snap exactly to the fixed positions.
            if (leftGrip != null)
                leftGrip.localRotation = leftGripOriginalRotation * Quaternion.Euler(leftGripFixedPosition);
            if (rightGrip != null)
                rightGrip.localRotation = rightGripOriginalRotation * Quaternion.Euler(rightGripFixedPosition);
            
        }
        
        // Move the grippers back to their initial angles.
        private IEnumerator MoveGripsToInitialAngles()
        {
            Vector3 leftInitialAngles = GetLeftGripInitialAngles();
            Vector3 rightInitialAngles = GetRightGripInitialAngles();
            
            Debug.Log($"VisualRelease: returning grippers to initial angles (left {leftInitialAngles}, right {rightInitialAngles}).");
            
            // Estimate duration based on the largest rotation.
            float maxLeftAngle = Mathf.Max(Mathf.Abs(leftInitialAngles.x), Mathf.Abs(leftInitialAngles.y), Mathf.Abs(leftInitialAngles.z));
            float maxRightAngle = Mathf.Max(Mathf.Abs(rightInitialAngles.x), Mathf.Abs(rightInitialAngles.y), Mathf.Abs(rightInitialAngles.z));
            float maxAngle = Mathf.Max(maxLeftAngle, maxRightAngle);
            float duration = maxAngle / gripSpeed;
            
            float elapsedTime = 0f;
            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;
                float t = elapsedTime / duration;
                t = Mathf.Clamp01(t);
                
                // Rotate the left gripper back.
                if (leftGrip != null)
                {
                    Quaternion targetRot = leftGripOriginalRotation * Quaternion.Euler(leftInitialAngles);
                    leftGrip.localRotation = Quaternion.Slerp(leftGrip.localRotation, targetRot, t);
                }
                
                // Rotate the right gripper back.
                if (rightGrip != null)
                {
                    Quaternion targetRot = rightGripOriginalRotation * Quaternion.Euler(rightInitialAngles);
                    rightGrip.localRotation = Quaternion.Slerp(rightGrip.localRotation, targetRot, t);
                }
                
                yield return null;
            }
            
            // Snap exactly to the initial angles.
            if (leftGrip != null)
                leftGrip.localRotation = leftGripOriginalRotation * Quaternion.Euler(leftInitialAngles);
            if (rightGrip != null)
                rightGrip.localRotation = rightGripOriginalRotation * Quaternion.Euler(rightInitialAngles);
            
            Debug.Log("VisualRelease: grippers returned to initial angles.");
        }
        
        // Independently open the grippers.
        private IEnumerator OpenGripsIndependent()
        {
            // Retrieve the desired open angles.
            Vector3 leftOpenAngles = GetLeftGripCatchAngles();
            Vector3 rightOpenAngles = GetRightGripCatchAngles();
            
            // Estimate duration from the largest rotation component.
            float maxLeftAngle = Mathf.Max(Mathf.Abs(leftOpenAngles.x), Mathf.Abs(leftOpenAngles.y), Mathf.Abs(leftOpenAngles.z));
            float maxRightAngle = Mathf.Max(Mathf.Abs(rightOpenAngles.x), Mathf.Abs(rightOpenAngles.y), Mathf.Abs(rightOpenAngles.z));
            float maxAngle = Mathf.Max(maxLeftAngle, maxRightAngle);
            float duration = maxAngle / gripSpeed;
            
            float elapsedTime = 0f;
            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;
                float t = elapsedTime / duration;
                t = Mathf.Clamp01(t);
                
                // Open the left gripper.
                if (leftGrip != null)
                {
                    Quaternion targetRot = leftGripOriginalRotation * Quaternion.Euler(leftOpenAngles);
                    leftGrip.localRotation = Quaternion.Slerp(leftGrip.localRotation, targetRot, t);
                }
                
                // Open the right gripper.
                if (rightGrip != null)
                {
                    Quaternion targetRot = rightGripOriginalRotation * Quaternion.Euler(rightOpenAngles);
                    rightGrip.localRotation = Quaternion.Slerp(rightGrip.localRotation, targetRot, t);
                }
                
                yield return null;
            }
            
            // Snap to the exact target angles.
            if (leftGrip != null)
                leftGrip.localRotation = leftGripOriginalRotation * Quaternion.Euler(leftOpenAngles);
            if (rightGrip != null)
                rightGrip.localRotation = rightGripOriginalRotation * Quaternion.Euler(rightOpenAngles);
        }
        
        // Symmetric gripper opening (legacy compatibility).
        private IEnumerator OpenGripsSymmetric()
        {
            // Use the left gripper angles as the basis (legacy behaviour).
            Vector3 leftOpenAngles = GetLeftGripCatchAngles();
            
            // Estimate duration from the largest component.
            float maxOpenAngle = Mathf.Max(Mathf.Abs(leftOpenAngles.x), Mathf.Abs(leftOpenAngles.y), Mathf.Abs(leftOpenAngles.z));
            float duration = maxOpenAngle / gripSpeed;
            
            float elapsedTime = 0f;
            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;
                float t = elapsedTime / duration;
                t = Mathf.Clamp01(t);
                
                // Open the left gripper.
                if (leftGrip != null)
                {
                    Quaternion targetRot = leftGripOriginalRotation * Quaternion.Euler(leftOpenAngles);
                    leftGrip.localRotation = Quaternion.Slerp(leftGrip.localRotation, targetRot, t);
                }
                
                // Open the right gripper using mirrored angles.
                if (rightGrip != null)
                {
                    Quaternion targetRot = rightGripOriginalRotation * Quaternion.Euler(-leftOpenAngles);
                    rightGrip.localRotation = Quaternion.Slerp(rightGrip.localRotation, targetRot, t);
                }
                
                yield return null;
            }
            
            // Snap to the exact target angles.
            if (leftGrip != null)
                leftGrip.localRotation = leftGripOriginalRotation * Quaternion.Euler(leftOpenAngles);
            if (rightGrip != null)
                rightGrip.localRotation = rightGripOriginalRotation * Quaternion.Euler(-leftOpenAngles);
        }
        
        // Set the grippers to the fixed pose (non-coroutine, used during initialisation).
        private void SetGripsToFixedPosition()
        {
            if (leftGrip != null)
                leftGrip.localRotation = leftGripOriginalRotation * Quaternion.Euler(leftGripFixedPosition);
            if (rightGrip != null)
                rightGrip.localRotation = rightGripOriginalRotation * Quaternion.Euler(rightGripFixedPosition);
                
            Debug.Log($"RoboticArmController: Grippers moved to fixed pose (left {leftGripFixedPosition}, right {rightGripFixedPosition}).");
        }
        
        // Set the grippers to their initial angles (non-coroutine, used during initialisation).
        private void SetGripsToInitialAngles()
        {
            if (ConveyorSystem.SimpleRotationButton.IsSimpleRotationInProgress)
            {
                if (showDebugInfo)
                {
                    Debug.Log("RoboticArmController: Skipping SetGripsToInitialAngles while SimpleRotation is running.");
                }
                return;
            }
            Vector3 leftInitialAngles = GetLeftGripInitialAngles();
            Vector3 rightInitialAngles = GetRightGripInitialAngles();
            
            if (leftGrip != null)
                leftGrip.localRotation = leftGripOriginalRotation * Quaternion.Euler(leftInitialAngles);
            if (rightGrip != null)
                rightGrip.localRotation = rightGripOriginalRotation * Quaternion.Euler(rightInitialAngles);
            
        }
        
        // Align the grippers to the catch angles.
        private void SetGripsToCatchAngles()
        {
            // Abort if the grippers are locked.
            if (isGripperLocked)
            {
                if (showDebugInfo)
                {
                    Debug.Log("RoboticArmController: Grippers locked; waiting for forearm rotation to finish.");
                }
                return;
            }
            
            
            if (leftGrip != null)
            {
                // Cache the current angles before adjusting.
                leftGripPreGrabAngles = leftGrip.localEulerAngles;
                Vector3 leftAngles = GetLeftGripCatchAngles();
                Vector3 beforeAngles = leftGrip.localEulerAngles;
                leftGrip.localRotation = leftGripOriginalRotation * Quaternion.Euler(leftAngles);
                Vector3 afterAngles = leftGrip.localEulerAngles;
                Debug.Log($"RoboticArmController: Left gripper set to catch angles. Stored {leftGripPreGrabAngles}, {beforeAngles} -> {afterAngles}.");
            }
            if (rightGrip != null)
            {
                // Cache the current angles before adjusting.
                rightGripPreGrabAngles = rightGrip.localEulerAngles;
                Vector3 rightAngles = GetRightGripCatchAngles();
                Vector3 beforeAngles = rightGrip.localEulerAngles;
                rightGrip.localRotation = rightGripOriginalRotation * Quaternion.Euler(rightAngles);
                Vector3 afterAngles = rightGrip.localEulerAngles;
                Debug.Log($"RoboticArmController: Right gripper set to catch angles. Stored {rightGripPreGrabAngles}, {beforeAngles} -> {afterAngles}.");
            }
            
            Debug.Log("RoboticArmController: Grippers aligned to catch angles.");
        }
        
        // Maintain the grippers at the catch angles.
        private void MaintainGripsAtCatchAngles()
        {
            // Skip if the grippers are locked.
            if (isGripperLocked)
            {
                if (showDebugInfo)
                {
                    Debug.Log("RoboticArmController: Grippers locked; skipping catch-angle maintenance.");
                }
                return;
            }
            
            
            if (leftGrip != null)
            {
                Vector3 leftAngles = GetLeftGripCatchAngles();
                Quaternion expectedLeftRotation = leftGripOriginalRotation * Quaternion.Euler(leftAngles);
                Vector3 expectedLeftAngles = expectedLeftRotation.eulerAngles;
                Vector3 currentLeftAngles = leftGrip.localEulerAngles;
                
                // Only reset if the current angles deviate beyond tolerance.
                float leftAngleDiff = Vector3.Distance(currentLeftAngles, expectedLeftAngles);
                if (leftAngleDiff > 1f) // Allow 1 degree of tolerance.
                {
                    leftGrip.localRotation = expectedLeftRotation;
                    Debug.Log($"RoboticArmController: Left gripper reset from {currentLeftAngles} to {expectedLeftAngles}.");
                }
            }
            if (rightGrip != null)
            {
                Vector3 rightAngles = GetRightGripCatchAngles();
                Quaternion expectedRightRotation = rightGripOriginalRotation * Quaternion.Euler(rightAngles);
                Vector3 expectedRightAngles = expectedRightRotation.eulerAngles;
                Vector3 currentRightAngles = rightGrip.localEulerAngles;
                
                // Only reset if the current angles deviate beyond tolerance.
                float rightAngleDiff = Vector3.Distance(currentRightAngles, expectedRightAngles);
                if (rightAngleDiff > 1f) // Allow 1 degree of tolerance.
                {
                    rightGrip.localRotation = expectedRightRotation;
                    Debug.Log($"RoboticArmController: Right gripper reset from {currentRightAngles} to {expectedRightAngles}.");
                }
            }
        }
        
        // Debug helper to inspect current gripper angles.
        private void DebugGripAngles(string context)
        {
            if (leftGrip != null && rightGrip != null)
            {
                Vector3 leftCurrent = leftGrip.localEulerAngles;
                Vector3 rightCurrent = rightGrip.localEulerAngles;
                Vector3 leftExpected = GetLeftGripCatchAngles();
                Vector3 rightExpected = GetRightGripCatchAngles();
                
                Debug.Log($"[{context}] Gripper angles check:");
                Debug.Log($"  Left - current: {leftCurrent}, expected: {leftExpected}");
                Debug.Log($"  Right - current: {rightCurrent}, expected: {rightExpected}");
            }
        }
        
        // Close the grippers.
        private IEnumerator CloseGrips()
        {
            Debug.Log("VisualRelease: closing grippers.");
            
            // Use the independent control mode.
            yield return StartCoroutine(CloseGripsIndependent());
        }
        
        // Close the grippers independently.
        private IEnumerator CloseGripsIndependent()
        {
            // Keep the catch angles; no additional motion required.
            Debug.Log("VisualRelease: grippers already at catch angles, skipping close action.");
            yield break;
        }
        
        // Symmetric closing (legacy compatibility).
        private IEnumerator CloseGripsSymmetric()
        {
            // Same as the independent version.
            yield return CloseGripsIndependent();
        }
        
        // Move the object toward the gripper center.
        private IEnumerator MoveObjectToGripCenter(GameObject obj, Transform clipPos)
        {
            if (obj == null || clipPos == null) yield break;
            
            Vector3 startPos = obj.transform.position;
            Vector3 targetPos = clipPos.position;
            
            float distance = Vector3.Distance(startPos, targetPos);
            float duration = distance / objectMoveSpeed;
            
            Debug.Log($"VisualGrab: moving object to grip center (distance {distance}, duration {duration}).");
            
            float elapsedTime = 0f;
            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;
                float t = elapsedTime / duration;
                t = Mathf.Clamp01(t);
                
                // Use easing for smooth motion.
                float smoothT = Mathf.SmoothStep(0f, 1f, t);
                obj.transform.position = Vector3.Lerp(startPos, targetPos, smoothT);
                
                yield return null;
            }
            
            // Snap to the final position.
            obj.transform.position = targetPos;
        }
        

 
        
        // ========== Utility Methods ==========
        
        
        // ========== Angle Lookup Helpers ==========
        
        // Get left gripper catch angles.
        private Vector3 GetLeftGripCatchAngles()
        {
            if (currentSetting != null && currentSetting.useCustomGripperAngles)
            {
                return currentSetting.leftGripCatchAngles;
            }
            return leftGripCatchAngles; // Fall back to global defaults.
        }
        
        // Get right gripper catch angles.
        private Vector3 GetRightGripCatchAngles()
        {
            if (currentSetting != null && currentSetting.useCustomGripperAngles)
            {
                return currentSetting.rightGripCatchAngles;
            }
            return rightGripCatchAngles; // Fall back to global defaults.
        }
        
        // Get left gripper initial angles.
        private Vector3 GetLeftGripInitialAngles()
        {
            if (currentSetting != null && currentSetting.useCustomGripperAngles)
            {
                return currentSetting.leftGripInitialAngles;
            }
            return leftGripInitialAngles; // Fall back to global defaults.
        }
        
        // Get right gripper initial angles.
        private Vector3 GetRightGripInitialAngles()
        {
            if (currentSetting != null && currentSetting.useCustomGripperAngles)
            {
                return currentSetting.rightGripInitialAngles;
            }
            return rightGripInitialAngles; // Fall back to global defaults.
        }
        
        // ========== Independent Gripper Control ==========
        
        
        // Individually open the left gripper.
        private IEnumerator OpenLeftGrip()
        {
            if (leftGrip == null) yield break;
            
            Vector3 leftOpenAngles = GetLeftGripCatchAngles();
            float maxAngle = Mathf.Max(Mathf.Abs(leftOpenAngles.x), Mathf.Abs(leftOpenAngles.y), Mathf.Abs(leftOpenAngles.z));
            float duration = maxAngle / gripSpeed;
            
            float elapsedTime = 0f;
            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;
                float t = elapsedTime / duration;
                t = Mathf.Clamp01(t);
                
                Quaternion targetRot = leftGripOriginalRotation * Quaternion.Euler(leftOpenAngles);
                leftGrip.localRotation = Quaternion.Slerp(leftGrip.localRotation, targetRot, t);
                
                yield return null;
            }
            
            leftGrip.localRotation = leftGripOriginalRotation * Quaternion.Euler(leftOpenAngles);
        }
        
        // Individually close the left gripper.
        private IEnumerator CloseLeftGrip()
        {
            if (leftGrip == null) yield break;
            
            Vector3 leftCloseAngles = GetLeftGripCatchAngles();
            float maxAngle = Mathf.Max(Mathf.Abs(leftCloseAngles.x), Mathf.Abs(leftCloseAngles.y), Mathf.Abs(leftCloseAngles.z));
            float duration = maxAngle / gripSpeed;
            
            float elapsedTime = 0f;
            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;
                float t = elapsedTime / duration;
                t = Mathf.Clamp01(t);
                
                Quaternion targetRot = leftGripOriginalRotation * Quaternion.Euler(leftCloseAngles);
                leftGrip.localRotation = Quaternion.Slerp(leftGrip.localRotation, targetRot, t);
                
                yield return null;
            }
            
            leftGrip.localRotation = leftGripOriginalRotation * Quaternion.Euler(leftCloseAngles);
        }
        
        // Individually open the right gripper.
        private IEnumerator OpenRightGrip()
        {
            if (rightGrip == null) yield break;
            
            Vector3 rightOpenAngles = GetRightGripCatchAngles();
            float maxAngle = Mathf.Max(Mathf.Abs(rightOpenAngles.x), Mathf.Abs(rightOpenAngles.y), Mathf.Abs(rightOpenAngles.z));
            float duration = maxAngle / gripSpeed;
            
            float elapsedTime = 0f;
            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;
                float t = elapsedTime / duration;
                t = Mathf.Clamp01(t);
                
                Quaternion targetRot = rightGripOriginalRotation * Quaternion.Euler(rightOpenAngles);
                rightGrip.localRotation = Quaternion.Slerp(rightGrip.localRotation, targetRot, t);
                
                yield return null;
            }
            
            rightGrip.localRotation = rightGripOriginalRotation * Quaternion.Euler(rightOpenAngles);
        }
        
        // Individually close the right gripper.
        private IEnumerator CloseRightGrip()
        {
            if (rightGrip == null) yield break;
            
            Vector3 rightCloseAngles = GetRightGripCatchAngles();
            float maxAngle = Mathf.Max(Mathf.Abs(rightCloseAngles.x), Mathf.Abs(rightCloseAngles.y), Mathf.Abs(rightCloseAngles.z));
            float duration = maxAngle / gripSpeed;
            
            float elapsedTime = 0f;
            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;
                float t = elapsedTime / duration;
                t = Mathf.Clamp01(t);
                
                Quaternion targetRot = rightGripOriginalRotation * Quaternion.Euler(rightCloseAngles);
                rightGrip.localRotation = Quaternion.Slerp(rightGrip.localRotation, targetRot, t);
                
                yield return null;
            }
            
            rightGrip.localRotation = rightGripOriginalRotation * Quaternion.Euler(rightCloseAngles);
        }

        // Release the specified object.
        private void ReleaseObject(GameObject target)
        {
            if (target == null) return;

            Debug.Log($"RoboticArmController: Releasing object {target.name}.");
            
            // Choose the release behaviour.
            if (enableVisualGripping && leftGrip != null && rightGrip != null)
            {
                // Use the visual release sequence.
                StartCoroutine(VisualReleaseSequence(target));
            }
            else
            {
                // Direct physical release without animation.
                target.transform.SetParent(null);
            }
            
            // Determine which settings should govern the release.
            GripSetting setting = GetArmSettingForTag(target.tag);
            Transform dropPos = setting?.dropPosition ?? defaultDropPosition;
            bool useFreeFall = setting?.useFreeFall ?? defaultUseFreeFall;
            
            if (useFreeFall)
            {
                // Allow the object to fall naturally.
                Debug.Log($"RoboticArmController: Released {target.name} using free-fall.");
            }
            else
            {
                // Place the object at a fixed drop location.
                if (dropPos != null)
                {
                    target.transform.position = dropPos.position;
                    
                    // Apply the desired rotation.
                    if (setting != null && !setting.useOriginalRotation)
                    {
                        target.transform.rotation = Quaternion.Euler(setting.customDropRotation);
                    }
                    else
                    {
                        target.transform.rotation = Quaternion.identity;
                    }
                    
                    Debug.Log($"RoboticArmController: Placed {target.name} at drop point {dropPos.name}.");
                }
                else
                {
                    Debug.LogError("RoboticArmController: Drop position not set; object may not be placed correctly.");
                }
            }
            
            // Restore the rigidbody so physics can resume.
            Rigidbody rb = target.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
                // Reset velocities when using free-fall to avoid residual motion.
                if (useFreeFall)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
            }
            
            Debug.Log($"RoboticArmController: Finished releasing {target.name}.");
        }
        
        /// <summary>
        /// Release any objects held by the grippers when the countdown ends (invoked by SpawnCountdownDisplay).
        /// </summary>
        public void ReleaseObjectsOnCountdownEnd()
        {
            if (showDebugInfo)
            {
                Debug.Log("RoboticArmController: Countdown finished; releasing all gripped objects.");
            }
            
            // Find every clip position that might be holding objects.
            Transform[] clipPositions = FindClipPositions();
            
            foreach (Transform clipPos in clipPositions)
            {
                if (clipPos == null) continue;
                
                // Release each child object under this clip position.
                for (int i = clipPos.childCount - 1; i >= 0; i--)
                {
                    Transform child = clipPos.GetChild(i);
                    if (child != null)
                    {
                        ReleaseObjectOnCountdownEnd(child.gameObject, clipPos);
                    }
                }
            }
            
            if (showDebugInfo)
            {
                Debug.Log("RoboticArmController: Countdown release finished.");
            }
        }
        
        /// <summary>
        /// Find every clip position under the arm hierarchy.
        /// </summary>
        /// <returns>Array of clip transforms.</returns>
        private Transform[] FindClipPositions()
        {
            List<Transform> clipPositions = new List<Transform>();
            
            // Collect any transform whose name contains "clip" (case-insensitive).
            Transform[] allTransforms = GetComponentsInChildren<Transform>(true);
            foreach (Transform t in allTransforms)
            {
                if (t.name.ToLower().Contains("clip"))
                {
                    clipPositions.Add(t);
                }
            }
            
            return clipPositions.ToArray();
        }
        
        /// <summary>
        /// Release a single object from the specified clip when the countdown ends.
        /// </summary>
        /// <param name="obj">Object to release.</param>
        /// <param name="clipPos">Clip transform holding the object.</param>
        private void ReleaseObjectOnCountdownEnd(GameObject obj, Transform clipPos)
        {
            if (obj == null || clipPos == null) return;
            
            if (showDebugInfo)
            {
                Debug.Log($"RoboticArmController: Countdown release of '{obj.name}' from clip '{clipPos.name}'.");
            }
            
            // 1. Detach from the clip.
            obj.transform.SetParent(null);
            
            // 2. Re-enable physics and reset velocities.
            Rigidbody rb = obj.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.useGravity = true;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                
                if (showDebugInfo)
                {
                    Debug.Log($"RoboticArmController: Physics enabled for '{obj.name}', allowing free fall.");
                }
            }
            
            // 3. Adjust the grippers to their release angles.
            SetGripsToReleaseAngles(clipPos);
            
            // 4. Inform the conveyor system that the object is now released.
            MarkObjectAsReleased(obj);
            
            if (showDebugInfo)
            {
                Debug.Log($"RoboticArmController: '{obj.name}' released and falling.");
            }
        }
        
        /// <summary>
        /// Move grippers to release angles when the countdown ends.
        /// </summary>
        /// <param name="clipPos">Clip transform.</param>
        private void SetGripsToReleaseAngles(Transform clipPos)
        {
            if (ConveyorSystem.SimpleRotationButton.IsSimpleRotationInProgress)
            {
                if (showDebugInfo)
                {
                    Debug.Log("RoboticArmController: Skipping SetGripsToReleaseAngles while SimpleRotation runs.");
                }
                return;
            }
            if (clipPos == null) return;
            
            if (showDebugInfo)
            {
                Debug.Log("RoboticArmController: Countdown finished; locking grippers at initial angles.");
            }
            
            // Use arm-setting initial angles and lock the grippers.
            SetGripsToInitialAnglesAndLock(clipPos);
        }
        
        /// <summary>
        /// Set grippers to their initial angles and lock them (countdown workflow).
        /// </summary>
        /// <param name="clipPos">Clip transform.</param>
        private void SetGripsToInitialAnglesAndLock(Transform clipPos)
        {
            if (ConveyorSystem.SimpleRotationButton.IsSimpleRotationInProgress)
            {
                if (showDebugInfo)
                {
                    Debug.Log("RoboticArmController: Skipping SetGripsToInitialAnglesAndLock while SimpleRotation runs.");
                }
                return;
            }
            if (clipPos == null) return;
            
            // Locate the left and right grip transforms.
            Transform leftGrip = clipPos.Find("LeftGrip");
            Transform rightGrip = clipPos.Find("RightGrip");
            
            // Fetch initial angles from the arm settings.
            Vector3 leftInitialAngles = GetLeftGripInitialAnglesForClipPos(clipPos);
            Vector3 rightInitialAngles = GetRightGripInitialAnglesForClipPos(clipPos);
            
            if (leftGrip != null)
            {
                leftGrip.localEulerAngles = leftInitialAngles;
                lockedLeftGripAngles = leftInitialAngles;
                if (showDebugInfo)
                {
                    Debug.Log($"RoboticArmController: Locked left grip at {leftInitialAngles}.");
                }
            }
            
            if (rightGrip != null)
            {
                rightGrip.localEulerAngles = rightInitialAngles;
                lockedRightGripAngles = rightInitialAngles;
                if (showDebugInfo)
                {
                    Debug.Log($"RoboticArmController: Locked right grip at {rightInitialAngles}.");
                }
            }
            
            // Mark the grippers as locked.
            isGripperLocked = true;
            if (showDebugInfo)
            {
                Debug.Log("RoboticArmController: Grippers locked; waiting for forearm rotation to finish.");
            }
        }
        
        /// <summary>
        /// Set the grippers to their initial angles (general case).
        /// </summary>
        /// <param name="clipPos">Clip transform.</param>
        private void SetGripsToInitialAngles(Transform clipPos)
        {
            if (ConveyorSystem.SimpleRotationButton.IsSimpleRotationInProgress)
            {
                if (showDebugInfo)
                {
                    Debug.Log("RoboticArmController: Skipping SetGripsToInitialAngles(clipPos) during SimpleRotation.");
                }
                return;
            }
            if (clipPos == null) return;
            
            // Locate the left and right grip transforms.
            Transform leftGrip = clipPos.Find("LeftGrip");
            Transform rightGrip = clipPos.Find("RightGrip");
            
            // Use default initial angles.
            Vector3 leftInitialAngles = leftGripInitialAngles;
            Vector3 rightInitialAngles = rightGripInitialAngles;
            
            if (leftGrip != null)
            {
                leftGrip.localEulerAngles = leftInitialAngles;
                if (showDebugInfo)
                {
                    Debug.Log($"RoboticArmController: Left grip set to initial angles {leftInitialAngles}.");
                }
            }
            
            if (rightGrip != null)
            {
                rightGrip.localEulerAngles = rightInitialAngles;
                if (showDebugInfo)
                {
                    Debug.Log($"RoboticArmController: Right grip set to initial angles {rightInitialAngles}.");
                }
            }
        }
        
        /// <summary>
        /// Return the initial left grip angles for a clip, preferring arm-specific settings.
        /// </summary>
        /// <param name="clipPos">Clip transform.</param>
        /// <returns>Left grip initial angles.</returns>
        private Vector3 GetLeftGripInitialAnglesForClipPos(Transform clipPos)
        {
            // Look for a matching grip setting.
            foreach (GripSetting setting in armSettings)
            {
                if (setting.clipPosition == clipPos && setting.useCustomGripperAngles)
                {
                    if (showDebugInfo)
                    {
                        Debug.Log($"RoboticArmController: Using left grip initial angles {setting.leftGripInitialAngles} from arm settings.");
                    }
                    return setting.leftGripInitialAngles;
                }
            }
            
            // Fall back to global defaults.
            if (showDebugInfo)
            {
                Debug.Log($"RoboticArmController: Using default left grip initial angles {leftGripInitialAngles}.");
            }
            return leftGripInitialAngles;
        }
        
        /// <summary>
        /// Return the initial right grip angles for a clip, preferring arm-specific settings.
        /// </summary>
        /// <param name="clipPos">Clip transform.</param>
        /// <returns>Right grip initial angles.</returns>
        private Vector3 GetRightGripInitialAnglesForClipPos(Transform clipPos)
        {
            // Look for a matching grip setting.
            foreach (GripSetting setting in armSettings)
            {
                if (setting.clipPosition == clipPos && setting.useCustomGripperAngles)
                {
                    if (showDebugInfo)
                    {
                        Debug.Log($"RoboticArmController: Using right grip initial angles {setting.rightGripInitialAngles} from arm settings.");
                    }
                    return setting.rightGripInitialAngles;
                }
            }
            
            // Fall back to global defaults.
            if (showDebugInfo)
            {
                Debug.Log($"RoboticArmController: Using default right grip initial angles {rightGripInitialAngles}.");
            }
            return rightGripInitialAngles;
        }
        
        /// <summary>
        /// Unlock the grippers and restore them to their catch angles (called when the forearm finishes rotating).
        /// </summary>
        public void UnlockGripsAndSetToCatchAngles()
        {
            if (ConveyorSystem.SimpleRotationButton.IsSimpleRotationInProgress)
            {
                if (showDebugInfo)
                {
                    Debug.Log("RoboticArmController: Skipping UnlockGripsAndSetToCatchAngles during SimpleRotation.");
                }
                return;
            }
            if (!isGripperLocked)
            {
                if (showDebugInfo)
                {
                    Debug.Log("RoboticArmController: Grippers already unlocked.");
                }
                return;
            }
            
            if (showDebugInfo)
            {
                Debug.Log("RoboticArmController: Forearm completed rotation; unlocking grippers and restoring catch angles.");
            }
            
            // Unlock the grippers.
            isGripperLocked = false;
            
            // Return to catch angles.
            SetGripsToCatchAngles();
            
            if (showDebugInfo)
            {
                Debug.Log("RoboticArmController: Grippers unlocked and set to catch angles.");
            }
        }
        
        /// <summary>
        /// Callback invoked when the forearm returns to its initial position.
        /// </summary>
        private void OnForearmReturnedToInitialPosition()
        {
            if (showDebugInfo)
            {
                Debug.Log("RoboticArmController: Forearm returned to initial position.");
            }
        }
        
        /// <summary>
        /// Start the automatic detection loop.
        /// </summary>
        private void StartAutoDetection()
        {
            if (detectionCoroutine != null)
            {
                StopCoroutine(detectionCoroutine);
            }
            detectionCoroutine = StartCoroutine(AutoDetectionLoop());
            
            if (showDebugInfo)
            {
                Debug.Log($"RoboticArmController: Auto-detection started (range {detectionRange}, interval {detectionInterval}s).");
            }
        }
        
        /// <summary>
        /// Stop the automatic detection loop.
        /// </summary>
        private void StopAutoDetection()
        {
            if (detectionCoroutine != null)
            {
                StopCoroutine(detectionCoroutine);
                detectionCoroutine = null;
            }
        }
        
        /// <summary>
        /// Coroutine that repeatedly performs detection.
        /// </summary>
        private IEnumerator AutoDetectionLoop()
        {
            while (enableAutoDetection)
            {
                // Skip detection while the controller is paused.
                if (!isControllerPaused)
                {
                    DetectNearbyObjects();
                }
                
                yield return new WaitForSeconds(detectionInterval);
            }
        }
        
        /// <summary>
        /// Detect nearby conveyor objects.
        /// </summary>
        private void DetectNearbyObjects()
        {
            // Remove stale entries.
            detectedObjects.RemoveWhere(obj => obj == null);
            
            // Gather all colliders within range.
            Collider[] colliders = Physics.OverlapSphere(transform.position, detectionRange);
            
            if (showDebugInfo && colliders.Length > 0)
            {
                Debug.Log($"[{gameObject.name}] Detected {colliders.Length} colliders in range.");
            }
            
            int checkedCount = 0;
            
            foreach (Collider col in colliders)
            {
                if (col == null || col.gameObject == null) continue;
                
                GameObject obj = col.gameObject;
                
                // Ensure the object's tag is one we care about.
                if (!IsTargetTag(obj.tag))
                {
                    if (showDebugInfo)
                    {
                        Debug.Log($"[{gameObject.name}]   ✖ {obj.name}: tag '{obj.tag}' not in target list.");
                    }
                    continue;
                }
                
                checkedCount++;
                
                if (showDebugInfo)
                {
                    Debug.Log($"[{gameObject.name}]   ▶ Inspecting {obj.name} (tag {obj.tag}).");
                }
                
                // Skip if another arm already reserved it.
                if (globallyGrabbedObjects.Contains(obj))
                {
                    if (showDebugInfo)
                    {
                        Debug.Log($"[{gameObject.name}]     ✖ Already reserved by another arm.");
                    }
                    continue;
                }
                
                // Skip if already queued.
                if (grabQueue.Contains(obj))
                {
                    if (showDebugInfo)
                    {
                        Debug.Log($"[{gameObject.name}]     ✖ Already in grab queue.");
                    }
                    continue;
                }
                
                // Skip if currently being processed.
                if (currentTarget == obj)
                {
                    if (showDebugInfo)
                    {
                        Debug.Log($"[{gameObject.name}]     ✖ Currently being processed.");
                    }
                    continue;
                }
                
                // Require a non-kinematic rigidbody.
                Rigidbody rb = obj.GetComponent<Rigidbody>();
                if (rb == null)
                {
                    if (showDebugInfo)
                    {
                        Debug.Log($"[{gameObject.name}]     ✖ Missing rigidbody component.");
                    }
                    continue;
                }
                
                if (rb.isKinematic)
                {
                    if (showDebugInfo)
                    {
                        Debug.Log($"[{gameObject.name}]     ✖ Rigidbody is kinematic (object locked).");
                    }
                    continue;
                }
                
                // Optionally require the object to be stationary and near the pickup point.
                if (onlyDetectStoppedObjects)
                {
                    float velocityMag = rb.linearVelocity.magnitude;
                    
                    // Ensure the object has effectively stopped.
                    if (velocityMag > 0.1f)
                    {
                        if (showDebugInfo)
                        {
                            Debug.Log($"[{gameObject.name}]     ✖ Object still moving (speed {velocityMag:F2}).");
                        }
                        continue;
                    }
                    
                    if (showDebugInfo)
                    {
                        Debug.Log($"[{gameObject.name}]     ✔ Object stationary (speed {velocityMag:F2}).");
                    }
                    
                    // Require the object to be inside a pickup zone.
                    if (!IsObjectAtPickupPoint(obj))
                    {
                        if (showDebugInfo)
                        {
                            Debug.Log($"[{gameObject.name}]     ✖ Not within pickup radius.");
                        }
                        continue;
                    }
                    
                    if (showDebugInfo)
                    {
                        Debug.Log($"[{gameObject.name}]     ✔ Inside pickup radius.");
                    }
                }
                
                // Add this newly detected object to the queue.
                if (!detectedObjects.Contains(obj))
                {
                    detectedObjects.Add(obj);
                    
                    if (showDebugInfo)
                    {
                        Debug.Log($"[{gameObject.name}] ✔✔✔ Enqueued {obj.name} (distance {Vector3.Distance(transform.position, obj.transform.position):F2}).");
                    }
                    
                    // Queue the grab and exit; we handle one object per pass.
                    StartGrabSequence(obj);
                    break;
                }
            }
            
            if (showDebugInfo && checkedCount == 0 && colliders.Length > 0)
            {
                Debug.Log($"[{gameObject.name}] ⚠ {colliders.Length} colliders in range but none matched target tags.");
            }
        }
        
        /// <summary>
        /// Determine whether the supplied tag is configured as a target.
        /// </summary>
        private bool IsTargetTag(string tag)
        {
            if (targetTags == null || targetTags.Length == 0) return true;
            
            foreach (string targetTag in targetTags)
            {
                if (tag == targetTag) return true;
            }
            return false;
        }
        
        /// <summary>
        /// Check whether the object is inside any pickup radius.
        /// </summary>
        private bool IsObjectAtPickupPoint(GameObject obj)
        {
            // Prefer the assigned conveyor when specified.
            if (assignedConveyor != null)
            {
                Vector3 pickupPos = assignedConveyor.GetPickupPosition();
                float pickupRadius = assignedConveyor.GetPickupDetectionRadius();
                float distanceToPickup = Vector3.Distance(obj.transform.position, pickupPos);
                
                bool isAtPickup = distanceToPickup <= pickupRadius;
                
                if (showDebugInfo)
                {
                    Debug.Log($"[{gameObject.name}] Checking {obj.name} against assigned conveyor {assignedConveyor.name} pickup:");
                    Debug.Log($"  - Object position: {obj.transform.position}");
                    Debug.Log($"  - Pickup position: {pickupPos}");
                    Debug.Log($"  - Distance: {distanceToPickup:F2} / {pickupRadius:F2}");
                    Debug.Log($"  - Result: {(isAtPickup ? "within range" : "out of range")}");
                }
                
                return isAtPickup;
            }
            
            // Otherwise cache all conveyors and choose the closest valid one.
            if (cachedConveyors == null || Time.time - lastConveyorCacheTime > 1f)
            {
                cachedConveyors = FindObjectsOfType<ConveyorBelt>();
                lastConveyorCacheTime = Time.time;
                
                if (showDebugInfo)
                {
                    Debug.Log($"[{gameObject.name}] Cached {cachedConveyors.Length} conveyor belts.");
                }
            }
            
            // Improved: find the closest conveyor that contains the object in its pickup radius.
            ConveyorBelt targetConveyor = null;
            float shortestDistance = float.MaxValue;
            
            if (showDebugInfo)
            {
                Debug.Log($"[{gameObject.name}] Checking {cachedConveyors.Length} conveyors for {obj.name}.");
            }
            
            foreach (ConveyorBelt conveyor in cachedConveyors)
            {
                if (conveyor == null) continue;
                
                // Evaluate the distance to this conveyor's pickup radius.
                Vector3 pickupPos = conveyor.GetPickupPosition();
                float pickupRadius = conveyor.GetPickupDetectionRadius();
                float distanceToPickup = Vector3.Distance(obj.transform.position, pickupPos);
                
                if (showDebugInfo)
                {
                    Debug.Log($"  - Conveyor {conveyor.name}: distance {distanceToPickup:F2} / {pickupRadius:F2} {(distanceToPickup <= pickupRadius ? "within" : "outside")}.");
                }
                
                // Select the closest conveyor that covers the object.
                if (distanceToPickup <= pickupRadius && distanceToPickup < shortestDistance)
                {
                    shortestDistance = distanceToPickup;
                    targetConveyor = conveyor;
                }
            }
            
            // Return true if we identified an appropriate conveyor.
            if (targetConveyor != null)
            {
                if (showDebugInfo)
                {
                    Debug.Log($"[{gameObject.name}] ✔ {obj.name} is within pickup radius of {targetConveyor.name} (distance {shortestDistance:F2}).");
                }
                return true;
            }
            
            if (showDebugInfo)
            {
                Debug.Log($"[{gameObject.name}] ✖ {obj.name} is not within any conveyor pickup radius.");
            }
            
            return false;
        }
        
        /// <summary>
        /// Mark an object as currently grabbed.
        /// </summary>
        public static void MarkObjectAsGrabbed(GameObject obj)
        {
            if (obj != null)
            {
                globallyGrabbedObjects.Add(obj);
            }
        }
        
        /// <summary>
        /// Mark an object as released.
        /// </summary>
        public static void MarkObjectAsReleased(GameObject obj)
        {
            if (obj != null)
            {
                globallyGrabbedObjects.Remove(obj);
            }
        }
        
        /// <summary>
        /// Determine whether any arm currently grabs the supplied object.
        /// </summary>
        public static bool IsObjectBeingGrabbed(GameObject obj)
        {
            return obj != null && globallyGrabbedObjects.Contains(obj);
        }
        
        /// <summary>
        /// Draw gizmos for the detection radius.
        /// </summary>
        private void OnDrawGizmos()
        {
            if (enableAutoDetection)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(transform.position, detectionRange);
                
                // Draw lines to currently detected objects.
                Gizmos.color = Color.red;
                foreach (GameObject obj in detectedObjects)
                {
                    if (obj != null)
                    {
                        Gizmos.DrawLine(transform.position, obj.transform.position);
                    }
                }
            }
        }
        
        /// <summary>
        /// Clean up references.
        /// </summary>
        private void OnDestroy()
        {
            // Stop detection.
            StopAutoDetection();
            
            // Unsubscribe from events.
            if (forearm != null)
            {
                forearm.OnReturnedToInitialPosition -= OnForearmReturnedToInitialPosition;
            }
        }


    }
}
