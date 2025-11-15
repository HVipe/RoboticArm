using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

namespace ConveyorSystem
{
    /// <summary>
    /// Countdown manager responsible for Operation Time and global spawning timers.
    /// </summary>
    public class SpawnCountdownDisplay : MonoBehaviour
    {
        [Header("UI Components")]
        public TextMeshProUGUI countdownText; // Countdown label.
        public Slider countdownSlider;        // Optional progress bar.
        public Image countdownFill;           // Optional fill image for slider.
        
        [Header("Operation Time Settings")]
        [Tooltip("Fixing Time duration (seconds) during which manual input is allowed.")]
        public float fixingTime = 6.0f;
        [Tooltip("Rotation Time duration (seconds); buttons are disabled during this phase.")]
        public float rotationTime = 4.0f;
        [Tooltip("Total Operation Time (seconds) computed as fixingTime + rotationTime.")]
        public float operationTimeDuration = 10.0f;
        
        [Header("Global Countdown Settings")]
        [Tooltip("Total global countdown duration (seconds).")]
        public float globalCountdownDuration = 300.0f;
        
        [Header("Display Options")]
        public bool showCountdown = true;
        public bool showProgressBar = true;
        
        [Header("Countdown Format")]
        [Tooltip("Countdown text format during Fixing Time ({0} = remaining time).")]
        public string fixingTimeFormat = "Fixing Time: {0:F1}s";
        [Tooltip("Countdown text format during Rotation Time ({0} = remaining time).")]
        public string rotationTimeFormat = "Rotation Time: {0:F1}s";
        
        [Header("Color Settings")]
        public Color normalColor = Color.white;             // Default color.
        public Color warningColor = Color.yellow;           // Warning color (last second).
        public Color criticalColor = Color.red;             // Critical color (last 0.5s).
        public Color rotationTimeColor = new Color(1f, 0.6f, 0f); // Color used during Rotation Time.
        
        [Header("Debug")]
        public bool showDebugInfo = true;
        
        [Header("Component References")]
        [Tooltip("Conveyors controlled by this countdown (leave empty to auto-discover).")]
        public List<ConveyorBelt> conveyorBelts = new List<ConveyorBelt>();
        
        [Tooltip("(Deprecated) Legacy single conveyor reference kept for backward compatibility.")]
        [HideInInspector]
        public ConveyorBelt conveyorBelt;
        private Forearm forearm;
        private RoboticArmController roboticArmController;
        private float remainingTime;
        private float lastSpawnTime;
        private bool isSpawning = false;
        private bool isWaitingForForearmReturn = false;
        private bool isInFixingTimePhase = true;
        
        // Global countdown state
        private float globalRemainingTime;
        private float globalStartTime;
        private bool globalCountdownActive = false;
        
        // Cycle timing diagnostics
        private float lastCycleStartTime = 0f;
        private int cycleCount = 0;
        
        // Public accessors
        public float ModifiedTime => remainingTime;
        public bool IsSpawning => isSpawning;
        public bool IsWaitingForForearmReturn => isWaitingForForearmReturn;
        public bool IsInFixingTimePhase => isInFixingTimePhase;
        
        // Global countdown accessors
        public float GlobalRemainingTime => globalRemainingTime;
        public bool GlobalCountdownActive => globalCountdownActive;
        public float GlobalCountdownProgress => globalCountdownDuration > 0 ? (globalCountdownDuration - globalRemainingTime) / globalCountdownDuration : 0f;
        
        // Events
        public static event System.Action OnOperationTimeEnded;
        
        private void Start()
        {
            // Compute Operation Time total.
            UpdateOperationTimeDuration();
            
            // Legacy support: ensure single conveyor reference is included.
            if (conveyorBelt != null && !conveyorBelts.Contains(conveyorBelt))
            {
                conveyorBelts.Add(conveyorBelt);
                if (showDebugInfo)
                {
                    Debug.Log($"SpawnCountdownDisplay: Added legacy conveyor reference [{conveyorBelt.gameObject.name}] to list.");
                }
            }
            
            // Discover conveyors automatically if list empty.
            if (conveyorBelts.Count == 0)
            {
                ConveyorBelt[] foundBelts = FindObjectsByType<ConveyorBelt>(FindObjectsSortMode.None);
                if (foundBelts.Length == 0)
                {
                    Debug.LogError("SpawnCountdownDisplay: No ConveyorBelt components found.");
                    return;
                }
                
                conveyorBelts.AddRange(foundBelts);
                
                if (showDebugInfo)
                {
                    Debug.LogWarning($"SpawnCountdownDisplay: Auto-discovered {foundBelts.Length} conveyors. Consider assigning manually.");
                    foreach (var belt in foundBelts)
                    {
                        Debug.Log($"  - {belt.gameObject.name}");
                    }
                }
            }
            else if (showDebugInfo)
            {
                Debug.Log($"SpawnCountdownDisplay: Using {conveyorBelts.Count} manually assigned conveyors:");
                foreach (var belt in conveyorBelts)
                {
                    if (belt != null)
                    {
                        Debug.Log($"  - {belt.gameObject.name}");
                    }
                }
            }
            
            
            // Locate forearm component.
            forearm = FindFirstObjectByType<Forearm>();
            if (forearm == null)
            {
                Debug.LogError("SpawnCountdownDisplay: Forearm component not found.");
                return;
            }
            
            // Locate robotic arm controller.
            roboticArmController = FindFirstObjectByType<RoboticArmController>();
            if (roboticArmController == null)
            {
                Debug.LogError("SpawnCountdownDisplay: RoboticArmController component not found.");
                return;
            }
            
            // Subscribe to forearm event.
            forearm.OnReturnedToInitialPosition += OnForearmReturnedToInitialPosition;
            
            // Initialize UI elements.
            InitializeUI();
            
            // Wait for the first arm operation before starting countdown.
            isSpawning = false;
            isWaitingForForearmReturn = true;
            
            // Start global countdown immediately.
            StartGlobalCountdown();
            
            if (showDebugInfo)
            {
                Debug.Log("SpawnCountdownDisplay: Countdown system initialized; global countdown started automatically.");
                Debug.Log($"SpawnCountdownDisplay: Fixing Time = {fixingTime}s, Rotation Time = {rotationTime}s, Total = {operationTimeDuration}s");
            }
        }
        
        private void Update()
        {
            if (!showCountdown || conveyorBelts.Count == 0) return;
            
            UpdateCountdown();
            UpdateUI();
        }
        
        private void OnDestroy()
        {
            // Unsubscribe from events.
            if (forearm != null)
            {
                forearm.OnReturnedToInitialPosition -= OnForearmReturnedToInitialPosition;
            }
        }
        
        /// <summary>
        /// Recalculate the total Operation Time from fixing/rotation segments.
        /// </summary>
        private void UpdateOperationTimeDuration()
        {
            operationTimeDuration = fixingTime + rotationTime;
            
            if (showDebugInfo)
            {
                Debug.Log($"SpawnCountdownDisplay: Operation Time updated to {operationTimeDuration}s ({fixingTime}s + {rotationTime}s).");
            }
        }
        
        /// <summary>
        /// Initialize UI components if they were not assigned.
        /// </summary>
        private void InitializeUI()
        {
            // Auto-find countdown text if missing.
            if (countdownText == null)
            {
                countdownText = GetComponentInChildren<TextMeshProUGUI>();
                if (countdownText == null)
                {
                    Debug.LogWarning("SpawnCountdownDisplay: TextMeshProUGUI component not found; fallback to OnGUI.");
                }
            }
            
            // Auto-find slider if missing.
            if (countdownSlider == null)
            {
                countdownSlider = GetComponentInChildren<Slider>();
            }
            
            // Initialize slider values.
            if (countdownSlider != null)
            {
                countdownSlider.value = 0f;
                countdownSlider.maxValue = 1f;
            }
        }
        
        /// <summary>
        /// Handler for when the forearm returns to its initial position.
        /// </summary>
        private void OnForearmReturnedToInitialPosition()
        {
            // Measure time since Operation Time ended.
            float timeSinceOperationEnd = Time.time - lastCycleStartTime;
            Debug.Log($"[Cycle Measurement] Forearm returned {timeSinceOperationEnd:F3}s after Operation Time end.");
            
            if (showDebugInfo)
            {
                Debug.Log("SpawnCountdownDisplay: Forearm back at initial pose; unlocking grippers and starting next countdown.");
            }
            
            // Unlock grippers and restore catch angles.
            if (roboticArmController != null)
            {
                roboticArmController.UnlockGripsAndSetToCatchAngles();
            }
            
            // Only begin a new countdown if forearm completed rotation and is released.
            bool didRotate = forearm != null && forearm.hasCompletedRotationCycle;
            bool isReleased = forearm != null && forearm.IsInReleasedState();
            if (isWaitingForForearmReturn && didRotate && isReleased)
            {
                // Consume the completion flag to avoid duplicate triggers.
                forearm.ClearRotationCycleFlag();
                StartCountdown();
            }
            else
            {
                if (showDebugInfo)
                {
                    Debug.Log($"SpawnCountdownDisplay: Countdown start skipped (isWaiting={isWaitingForForearmReturn}, didRotate={didRotate}, isReleased={isReleased}).");
                }
            }
        }
        
        /// <summary>
        /// Called by conveyor belts when an item is spawned.
        /// </summary>
        public void OnObjectSpawned()
        {
            if (showDebugInfo)
            {
                Debug.Log("SpawnCountdownDisplay: Item spawned; waiting for forearm to return.");
            }
            
            // Pause countdown until forearm returns.
            isSpawning = false;
            isWaitingForForearmReturn = true;
            remainingTime = 0f;
        }
        
        /// <summary>
        /// Begin the Operation Time countdown.
        /// </summary>
        public void StartCountdown()
        {
            // Ensure Operation Time uses latest values.
            UpdateOperationTimeDuration();
            
            isSpawning = true;
            isWaitingForForearmReturn = false;
            isInFixingTimePhase = true;
            lastSpawnTime = Time.time;
            remainingTime = operationTimeDuration;
            
            // Allow SimpleRotationButton to be used again this Operation Time.
            SimpleRotationButton.ResetOperationTimeUsage();
            
            // Pause the robotic arm controller to enable manual input.
            if (roboticArmController != null)
            {
                roboticArmController.PauseController();
            }
            
            if (showDebugInfo)
            {
                Debug.Log($"SpawnCountdownDisplay: Operation Time started, duration {remainingTime}s (Fixing {fixingTime}s + Rotation {rotationTime}s).");
                Debug.Log("SpawnCountdownDisplay: Controller paused; Fixing Time in progress and SimpleRotationButton enabled.");
            }
        }
        
        /// <summary>
        /// Stop the Operation Time countdown.
        /// </summary>
        public void StopCountdown()
        {
            isSpawning = false;
            remainingTime = 0f;
            
            if (showDebugInfo)
            {
                Debug.Log("SpawnCountdownDisplay: Operation Time countdown stopped.");
            }
        }
        
        /// <summary>
        /// Start the global countdown timer.
        /// </summary>
        public void StartGlobalCountdown()
        {
            globalCountdownActive = true;
            globalStartTime = Time.time;
            globalRemainingTime = globalCountdownDuration;
            
            if (showDebugInfo)
            {
                Debug.Log($"SpawnCountdownDisplay: Global countdown started ({globalCountdownDuration}s).");
            }
        }
        
        /// <summary>
        /// Stop the global countdown timer.
        /// </summary>
        public void StopGlobalCountdown()
        {
            globalCountdownActive = false;
            globalRemainingTime = 0f;
            
            if (showDebugInfo)
            {
                Debug.Log("SpawnCountdownDisplay: Global countdown stopped.");
            }
        }
        
        /// <summary>
        /// Manually start the global countdown (context menu/testing).
        /// </summary>
        [ContextMenu("Start Global Countdown")]
        public void ManualStartGlobalCountdown()
        {
            StartGlobalCountdown();
        }
        
        /// <summary>
        /// Manually stop the global countdown (context menu/testing).
        /// </summary>
        [ContextMenu("Stop Global Countdown")]
        public void ManualStopGlobalCountdown()
        {
            StopGlobalCountdown();
        }
        
        /// <summary>
        /// Reset the Operation Time countdown.
        /// </summary>
        public void ResetCountdown()
        {
            lastSpawnTime = Time.time;
            remainingTime = operationTimeDuration;
            
            if (showDebugInfo)
            {
                Debug.Log($"SpawnCountdownDisplay: Countdown reset with duration {remainingTime}s.");
            }
        }
        
        /// <summary>
        /// Update both Operation Time and global countdown timers.
        /// </summary>
        private void UpdateCountdown()
        {
            if (globalCountdownActive)
            {
                float globalElapsedTime = Time.time - globalStartTime;
                globalRemainingTime = Mathf.Max(0f, globalCountdownDuration - globalElapsedTime);

                if (globalRemainingTime <= 0f)
                {
                    globalCountdownActive = false;
                    globalRemainingTime = 0f;

                    foreach (var belt in conveyorBelts)
                    {
                        if (belt != null)
                        {
                            belt.DeactivateConveyor();
                        }
                    }

                    if (showDebugInfo)
                    {
                        Debug.Log($"SpawnCountdownDisplay: Global countdown finished; deactivated {conveyorBelts.Count} conveyors.");
                        Debug.Log("SpawnCountdownDisplay: Global countdown finished.");
                    }
                }
            }

            if (!isSpawning)
            {
                return;
            }

            if (isWaitingForForearmReturn)
            {
                remainingTime = 0f;
                isInFixingTimePhase = true;
                return;
            }

            float elapsedTime = Time.time - lastSpawnTime;

            if (elapsedTime < fixingTime)
            {
                remainingTime = Mathf.Max(0f, fixingTime - elapsedTime);

                if (!isInFixingTimePhase)
                {
                    isInFixingTimePhase = true;
                    if (showDebugInfo)
                    {
                        Debug.Log("SpawnCountdownDisplay: Entered Fixing Time phase; buttons enabled.");
                    }
                }
            }
            else if (elapsedTime < operationTimeDuration)
            {
                remainingTime = Mathf.Max(0f, operationTimeDuration - elapsedTime);

                if (isInFixingTimePhase)
                {
                    isInFixingTimePhase = false;
                    if (showDebugInfo)
                    {
                        Debug.Log("SpawnCountdownDisplay: Entered Rotation Time phase; buttons disabled.");
                    }
                }
            }
            else
            {
                remainingTime = 0f;
            }

            if (remainingTime <= 0f)
            {
                OnSpawnTimeReached();
            }
        }
        
        /// <summary>
        /// Handle logic when Operation Time completes.
        /// </summary>
        private void OnSpawnTimeReached()
        {
            if (cycleCount > 0)
            {
                float actualCycleTime = Time.time - lastCycleStartTime;
                Debug.Log($"[Cycle Measurement] Cycle {cycleCount} duration: {actualCycleTime:F3}s");
            }
            lastCycleStartTime = Time.time;
            cycleCount++;

            isSpawning = false;

            OnOperationTimeEnded?.Invoke();

            if (roboticArmController != null)
            {
                roboticArmController.ReleaseObjectsOnCountdownEnd();
            }
            else
            {
                if (showDebugInfo)
                {
                    Debug.LogWarning("SpawnCountdownDisplay: RoboticArmController not found; using direct release fallback.");
                }
                ReleaseChildObjects();
            }

            if (roboticArmController != null)
            {
                roboticArmController.ResumeController();
            }

            isWaitingForForearmReturn = true;

            if (showDebugInfo)
            {
                Debug.Log("SpawnCountdownDisplay: Operation Time finished; controller resumed, awaiting forearm return.");
            }

            if (globalCountdownActive)
            {
                float spawnTime = Time.time;
                int spawnedCount = 0;

                foreach (var belt in conveyorBelts)
                {
                    if (belt != null && belt.spawnOnlyOnCountdownEnd)
                    {
                        belt.TriggerSpawn();
                        spawnedCount++;
                    }
                }

                if (spawnedCount > 0)
                {
                    Debug.Log($"[Cycle Measurement] {spawnedCount} conveyors spawned items {spawnTime - lastCycleStartTime:F3}s after Operation Time.");

                    if (showDebugInfo)
                    {
                        Debug.Log($"SpawnCountdownDisplay: Triggered {spawnedCount} conveyor spawns at Operation Time end.");
                    }
                }
            }
            else if (showDebugInfo)
            {
                Debug.Log("SpawnCountdownDisplay: Global countdown finished; skipping spawn trigger.");
            }
        }
        
        private void UpdateUI()
        {
            if (countdownText != null)
            {
                if (isWaitingForForearmReturn)
                {
                    countdownText.text = "Waiting for forearm to return…";
                    countdownText.color = warningColor;
                }
                else if (isInFixingTimePhase)
                {
                    countdownText.text = string.Format(fixingTimeFormat, remainingTime);

                    if (remainingTime <= 0.5f)
                    {
                        countdownText.color = criticalColor;
                    }
                    else if (remainingTime <= 1f)
                    {
                        countdownText.color = warningColor;
                    }
                    else
                    {
                        countdownText.color = normalColor;
                    }
                }
                else
                {
                    countdownText.text = string.Format(rotationTimeFormat, remainingTime);
                    countdownText.color = rotationTimeColor;
                }
            }

            if (showProgressBar && countdownSlider != null)
            {
                if (isWaitingForForearmReturn)
                {
                    countdownSlider.value = 1f;
                }
                else
                {
                    float progress = operationTimeDuration > 0f ? 1f - (remainingTime / operationTimeDuration) : 0f;
                    countdownSlider.value = progress;
                }

                if (countdownFill != null)
                {
                    if (isWaitingForForearmReturn)
                    {
                        countdownFill.color = warningColor;
                    }
                    else if (remainingTime <= 0.5f)
                    {
                        countdownFill.color = criticalColor;
                    }
                    else if (remainingTime <= 1f)
                    {
                        countdownFill.color = warningColor;
                    }
                    else
                    {
                        countdownFill.color = normalColor;
                    }
                }
            }
        }

        
        public void SetModifiedTime(float newTime)
        {
            remainingTime = Mathf.Max(0f, newTime);

            if (showDebugInfo)
            {
                Debug.Log($"SpawnCountdownDisplay: Remaining time set to {remainingTime}s.");
            }
        }

        public float GetModifiedTime()
        {
            return remainingTime;
        }

        public float GetCountdownProgress()
        {
            if (operationTimeDuration <= 0f) return 0f;
            return 1f - (remainingTime / operationTimeDuration);
        }

        public float GetRemainingTimePercentage()
        {
            if (operationTimeDuration <= 0f) return 0f;
            return remainingTime / operationTimeDuration;
        }
        
        /// <summary>
        /// Release any objects held under known clip/grip transforms.
        /// </summary>
        private void ReleaseChildObjects()
        {
            if (showDebugInfo)
            {
                Debug.Log("SpawnCountdownDisplay: Starting child release.");
            }
            
            // Gather every clip/grip transform that might hold items.
            Transform[] clipPositions = FindClipPositions();
            
            foreach (Transform clipPos in clipPositions)
            {
                if (clipPos == null) continue;
                
                // Release every child object under this clip position.
                for (int i = clipPos.childCount - 1; i >= 0; i--)
                {
                    Transform child = clipPos.GetChild(i);
                    if (child != null)
                    {
                        ReleaseChildObject(child.gameObject, clipPos);
                    }
                }
            }
            
            if (showDebugInfo)
            {
                Debug.Log("SpawnCountdownDisplay: Child release complete.");
            }
        }
        
        /// <summary>
        /// Locate every transform that can act as a clip/grip anchor.
        /// </summary>
        /// <returns>Distinct clip position transforms.</returns>
        private Transform[] FindClipPositions()
        {
            List<Transform> clipPositions = new List<Transform>();
            HashSet<Transform> uniquePositions = new HashSet<Transform>();
            
            // Any object with clip/grip/grab in the name is treated as a candidate.
            GameObject[] allObjects = FindObjectsOfType<GameObject>();
            foreach (GameObject obj in allObjects)
            {
                if (obj.name.ToLower().Contains("clip") ||
                    obj.name.ToLower().Contains("grip") ||
                    obj.name.ToLower().Contains("grab"))
                {
                    if (uniquePositions.Add(obj.transform))
                    {
                        clipPositions.Add(obj.transform);
                    }
                }
            }
            
            // Include clip positions defined on SimpleRotationButton instances.
            SimpleRotationButton[] rotationButtons = FindObjectsOfType<SimpleRotationButton>();
            foreach (SimpleRotationButton button in rotationButtons)
            {
                if (button.clipPosition != null && uniquePositions.Add(button.clipPosition))
                {
                    clipPositions.Add(button.clipPosition);
                }
            }
            
            // Include clip positions configured on robotic arm controllers.
            RoboticArmController[] armControllers = FindObjectsOfType<RoboticArmController>();
            foreach (RoboticArmController controller in armControllers)
            {
                if (controller.defaultClipPosition != null && uniquePositions.Add(controller.defaultClipPosition))
                {
                    clipPositions.Add(controller.defaultClipPosition);
                }
                
                // Scan additional arm settings for clip assignments.
                foreach (var setting in controller.armSettings)
                {
                    if (setting.clipPosition != null && uniquePositions.Add(setting.clipPosition))
                    {
                        clipPositions.Add(setting.clipPosition);
                    }
                }
            }

            foreach (var extraClip in GetClipPositionsFromForearm())
            {
                if (extraClip != null && uniquePositions.Add(extraClip))
                {
                    clipPositions.Add(extraClip);
                }
            }
            
            if (showDebugInfo)
            {
                Debug.Log($"SpawnCountdownDisplay: Found {clipPositions.Count} clip positions.");
                foreach (Transform pos in clipPositions)
                {
                    Debug.Log($"  - {pos.name} (child count: {pos.childCount})");
                }
            }
            
            return clipPositions.ToArray();
        }
        
        /// <summary>
        /// Collect additional clip positions that are part of the forearm hierarchy.
        /// </summary>
        /// <returns>Enumerable of clip position transforms discovered under the forearm.</returns>
        private IEnumerable<Transform> GetClipPositionsFromForearm()
        {
            // Lazily resolve the forearm in case this method is invoked before Start() runs.
            if (forearm == null)
            {
                forearm = FindFirstObjectByType<Forearm>();
                if (forearm == null)
                {
                    if (showDebugInfo)
                    {
                        Debug.LogWarning("SpawnCountdownDisplay: Forearm component not available when searching for clip positions.");
                    }
                    yield break;
                }
            }

            foreach (Transform child in forearm.GetComponentsInChildren<Transform>(true))
            {
                if (child == null || child == forearm.transform)
                {
                    continue;
                }

                string lowerName = child.name.ToLowerInvariant();
                if (lowerName.Contains("clip") ||
                    lowerName.Contains("grip") ||
                    lowerName.Contains("grab"))
                {
                    yield return child;
                }
            }
        }
        
        /// <summary>
        /// Release a specific object from a clip position.
        /// </summary>
        /// <param name="obj">Object being released.</param>
        /// <param name="clipPos">Clip position transform.</param>
        private void ReleaseChildObject(GameObject obj, Transform clipPos)
        {
            if (obj == null) return;
            
            if (showDebugInfo)
            {
                Debug.Log($"SpawnCountdownDisplay: Releasing '{obj.name}' from '{clipPos.name}'.");
            }
            
            // Detach from parent.
            obj.transform.SetParent(null);
            
            // Enable physics for free fall.
            Rigidbody rb = obj.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.useGravity = true;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                
                if (showDebugInfo)
                {
                    Debug.Log($"SpawnCountdownDisplay: Physics re-enabled for '{obj.name}', allowing free fall.");
                }
            }
            
            // Adjust grips to release angles.
            SetGripsToReleaseAngles(clipPos);
            
            // Notify conveyors that the item has been released.
            foreach (var belt in conveyorBelts)
            {
                if (belt != null)
                {
                    belt.MarkObjectAsReleased(obj);
                }
            }
            
            if (showDebugInfo)
            {
                Debug.Log($"SpawnCountdownDisplay: '{obj.name}' released and falling.");
            }
        }
        
        /// <summary>
        /// Move grips to their release angles for a given clip position.
        /// </summary>
        /// <param name="clipPos">Clip position transform.</param>
        private void SetGripsToReleaseAngles(Transform clipPos)
        {
            if (ConveyorSystem.SimpleRotationButton.IsSimpleRotationInProgress)
            {
                if (showDebugInfo)
                {
                    Debug.Log("SpawnCountdownDisplay: SimpleRotation in progress; skipping SetGripsToReleaseAngles.");
                }
                return;
            }
            if (clipPos == null) return;
            
            if (showDebugInfo)
            {
                Debug.Log($"SpawnCountdownDisplay: Applying release angles to '{clipPos.name}'.");
            }
            
            // Look for a SimpleRotationButton associated with this clip.
            SimpleRotationButton[] rotationButtons = FindObjectsByType<SimpleRotationButton>(FindObjectsSortMode.None);
            foreach (SimpleRotationButton button in rotationButtons)
            {
                if (button.clipPosition == clipPos)
                {
                    if (button.GetUseCustomReleaseAngles())
                    {
                        if (showDebugInfo)
                        {
                            Debug.Log("SpawnCountdownDisplay: Found SimpleRotationButton with custom release angles.");
                        }
                        
                        // Use custom configuration from the button.
                        button.SetGripsToReleaseAngles();
                        return;
                    }
                }
            }
            
            if (showDebugInfo)
            {
                Debug.Log("SpawnCountdownDisplay: No custom release angles; falling back to default initial angles.");
            }
            
            // Fall back to default (typically initial) angles.
            SetGripsToInitialAngles(clipPos);
        }
        
        
        /// <summary>
        /// Restore grip transforms for a clip position to their initial angles.
        /// </summary>
        /// <param name="clipPos">Clip position transform.</param>
        private void SetGripsToInitialAngles(Transform clipPos)
        {
            if (ConveyorSystem.SimpleRotationButton.IsSimpleRotationInProgress)
            {
                if (showDebugInfo)
                {
                    Debug.Log("SpawnCountdownDisplay: SimpleRotation in progress; skipping SetGripsToInitialAngles.");
                }
                return;
            }
            if (clipPos == null) return;
            
            // Locate grip transforms for this clip.
            Transform[] gripTransforms = FindGripTransformsForClipPos(clipPos);
            
            foreach (Transform gripTransform in gripTransforms)
            {
                if (gripTransform != null)
                {
                    gripTransform.localEulerAngles = Vector3.zero;
                    
                    if (showDebugInfo)
                    {
                        Debug.Log($"SpawnCountdownDisplay: Grip '{gripTransform.name}' reset to initial angle.");
                    }
                }
            }
        }
        
        /// <summary>
        /// Find grip transforms associated with a clip position.
        /// </summary>
        /// <param name="clipPos">Clip position transform.</param>
        /// <returns>Grip transforms.</returns>
        private Transform[] FindGripTransformsForClipPos(Transform clipPos)
        {
            List<Transform> gripTransforms = new List<Transform>();
            
            // SimpleRotationButton may expose dedicated grip references.
            SimpleRotationButton[] rotationButtons = FindObjectsByType<SimpleRotationButton>(FindObjectsSortMode.None);
            foreach (SimpleRotationButton button in rotationButtons)
            {
                if (button.clipPosition == clipPos)
                {
                    if (button.leftGripTransform != null)
                    {
                        gripTransforms.Add(button.leftGripTransform);
                    }
                    if (button.rightGripTransform != null)
                    {
                        gripTransforms.Add(button.rightGripTransform);
                    }
                    break;
                }
            }
            
            return gripTransforms.ToArray();
        }
        
        
        /// <summary>
        /// Fallback OnGUI countdown rendering when TMP components are absent.
        /// </summary>
        private void OnGUI()
        {
            if (!showCountdown || countdownText != null) return;
            
            // Create display area.
            GUILayout.BeginArea(new Rect(10, Screen.height - 100, 300, 80));
            
            // Configure label style.
            GUIStyle style = new GUIStyle(GUI.skin.label);
            style.fontSize = 18;
            style.fontStyle = FontStyle.Bold;
            
            // Determine text and colour.
            string displayText;
            if (isInFixingTimePhase)
            {
                displayText = string.Format(fixingTimeFormat, remainingTime);
                
                if (remainingTime <= 0.5f)
                {
                    style.normal.textColor = criticalColor;
                }
                else if (remainingTime <= 1f)
                {
                    style.normal.textColor = warningColor;
                }
                else
                {
                    style.normal.textColor = normalColor;
                }
            }
            else
            {
                displayText = string.Format(rotationTimeFormat, remainingTime);
                
                style.normal.textColor = rotationTimeColor;
            }
            
            // Draw countdown text.
            GUILayout.Label(displayText, style);
            
            // Optional progress output.
            if (showProgressBar)
            {
                float progress = GetCountdownProgress();
                GUILayout.Label($"Progress: {progress * 100:F1}%");
                
                // Simple progress bar.
                Rect progressRect = GUILayoutUtility.GetRect(200, 20);
                GUI.Box(progressRect, "");
                
                Rect fillRect = new Rect(progressRect.x, progressRect.y, progressRect.width * progress, progressRect.height);
                Color fillColor = remainingTime <= 0.5f ? criticalColor : 
                                 remainingTime <= 1f ? warningColor : normalColor;
                GUI.color = fillColor;
                GUI.Box(fillRect, "");
                GUI.color = Color.white;
            }
            
            GUILayout.EndArea();
        }
        
        /// <summary>
        /// Print detailed diagnostic information to the Console.
        /// </summary>
        [ContextMenu("Show Debug Info")]
        public void DisplayDebugInfo()
        {
            Debug.Log("=== Spawn Countdown Debug Info ===");
            Debug.Log($"Show countdown: {showCountdown}");
            Debug.Log($"Show progress bar: {showProgressBar}");
            Debug.Log($"Conveyors configured: {conveyorBelts.Count}");
            foreach (var belt in conveyorBelts)
            {
                if (belt != null)
                {
                    Debug.Log($"  - Conveyor: {belt.gameObject.name}, spawn interval: {belt.spawnInterval}s");
                }
            }
            Debug.Log($"Operation Time total: {operationTimeDuration}s");
            Debug.Log($"Operation Time remaining: {remainingTime}s");
            Debug.Log($"Global countdown total: {globalCountdownDuration}s");
            Debug.Log($"Global countdown remaining: {globalRemainingTime}s");
            Debug.Log($"Global countdown active: {globalCountdownActive}");
            Debug.Log($"Is spawning: {isSpawning}");
            Debug.Log($"Countdown progress: {GetCountdownProgress() * 100:F1}%");
            Debug.Log($"Remaining percentage: {GetRemainingTimePercentage() * 100:F1}%");
            Debug.Log($"Text component assigned: {(countdownText != null ? "Yes" : "No")}");
            Debug.Log($"Slider component assigned: {(countdownSlider != null ? "Yes" : "No")}");
            Debug.Log("=== Debug Info End ===");
        }
        
        /// <summary>
        /// Manually trigger spawn on all conveyors (testing helper).
        /// </summary>
        [ContextMenu("Manual Trigger Spawn")]
        public void ManualTriggerSpawn()
        {
            int triggeredCount = 0;
            foreach (var belt in conveyorBelts)
            {
                if (belt != null)
                {
                    // Invoke conveyor spawn routine directly.
                    belt.TriggerSpawn();
                    triggeredCount++;
                }
            }
            
            if (showDebugInfo)
            {
                Debug.Log($"Manually triggered {triggeredCount} conveyor spawns.");
            }
            
            // Fallback note in case no conveyors were found.
            if (triggeredCount == 0 && showDebugInfo)
            {
                Debug.Log("SpawnCountdownDisplay: No conveyors found to trigger.");
            }
        }
    }
}
