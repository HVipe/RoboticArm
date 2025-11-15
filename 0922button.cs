using UnityEngine;

namespace ConveyorSystem
{
    public class Button0922 : MonoBehaviour
    {
        
        [Header("Basic Settings")]
        public KeyCode interactKey = KeyCode.E;
        public bool showDebugInfo = true;
        
        [Header("Interaction Range")]
        [Tooltip("The script only triggers when a player with the specified tag enters the trigger and presses the key. Add a trigger collider to define the detection area.")]
        public bool requirePlayerInRange = true;
        [Tooltip("Tag that identifies the player (must be inside the trigger to interact).")]
        public string playerTag = "Player";
        private bool isPlayerInRange = false;
        
        
        /// <summary>
        /// Rotate the gripper to the catch angles (local: originalRotation * Euler(catchAngles)).
        /// </summary>
        private System.Collections.IEnumerator RotateGripsToCatchAngles()
        {
            if (leftGripTransform == null && rightGripTransform == null)
            {
                yield break;
            }
            
            // Compute the target rotation.
            Quaternion leftTargetRot = leftGripTransform != null
                ? leftGripOriginalRotation * Quaternion.Euler(leftGripCatchAngles)
                : Quaternion.identity;
            Quaternion rightTargetRot = rightGripTransform != null
                ? rightGripOriginalRotation * Quaternion.Euler(rightGripCatchAngles)
                : Quaternion.identity;
            
            // Estimate the duration based on the largest Euler angle divided by speed.
            float leftMax = Mathf.Max(Mathf.Abs(leftGripCatchAngles.x), Mathf.Abs(leftGripCatchAngles.y), Mathf.Abs(leftGripCatchAngles.z));
            float rightMax = Mathf.Max(Mathf.Abs(rightGripCatchAngles.x), Mathf.Abs(rightGripCatchAngles.y), Mathf.Abs(rightGripCatchAngles.z));
            float maxAngle = Mathf.Max(leftMax, rightMax);
            float duration = maxAngle / Mathf.Max(1f, gripSpeed);
            
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                
                if (leftGripTransform != null)
                {
                    leftGripTransform.localRotation = Quaternion.Slerp(leftGripTransform.localRotation, leftTargetRot, t);
                }
                if (rightGripTransform != null)
                {
                    rightGripTransform.localRotation = Quaternion.Slerp(rightGripTransform.localRotation, rightTargetRot, t);
                }
                
                yield return null;
            }
            
            if (leftGripTransform != null) leftGripTransform.localRotation = leftTargetRot;
            if (rightGripTransform != null) rightGripTransform.localRotation = rightTargetRot;
        }

        /// <summary>
        /// Rotate the gripper back to its initial angles.
        /// </summary>
        private System.Collections.IEnumerator RotateGripsToInitialAngles()
        {
            if (leftGripTransform == null && rightGripTransform == null)
            {
                yield break;
            }
            
            Quaternion leftTargetRot = leftGripTransform != null
                ? leftGripOriginalRotation * Quaternion.Euler(leftGripInitialAngles)
                : Quaternion.identity;
            Quaternion rightTargetRot = rightGripTransform != null
                ? rightGripOriginalRotation * Quaternion.Euler(rightGripInitialAngles)
                : Quaternion.identity;
            
            // Estimate the duration (using the same gripSpeed).
            float leftMax = Mathf.Max(Mathf.Abs(leftGripInitialAngles.x), Mathf.Abs(leftGripInitialAngles.y), Mathf.Abs(leftGripInitialAngles.z));
            float rightMax = Mathf.Max(Mathf.Abs(rightGripInitialAngles.x), Mathf.Abs(rightGripInitialAngles.y), Mathf.Abs(rightGripInitialAngles.z));
            float maxAngle = Mathf.Max(leftMax, rightMax);
            float duration = maxAngle / Mathf.Max(1f, gripSpeed);
            
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                
                if (leftGripTransform != null)
                {
                    leftGripTransform.localRotation = Quaternion.Slerp(leftGripTransform.localRotation, leftTargetRot, t);
                }
                if (rightGripTransform != null)
                {
                    rightGripTransform.localRotation = Quaternion.Slerp(rightGripTransform.localRotation, rightTargetRot, t);
                }
                
                yield return null;
            }
            
            if (leftGripTransform != null) leftGripTransform.localRotation = leftTargetRot;
            if (rightGripTransform != null) rightGripTransform.localRotation = rightTargetRot;
        }
        
        
        [Header("Forearm Reference")]
        public Forearm forearm;
        public Vector3 targetAngles = new Vector3(0f, 45f, 0f);
        
        [Header("Grippers")]
        [Tooltip("Transform of the left gripper (reference only, rotation logic not included).")]
        public Transform leftGripTransform;
        [Tooltip("Transform of the right gripper (reference only, rotation logic not included).")]
        public Transform rightGripTransform;

        [Header("Pillar")]
        [Tooltip("Pillar transform (rotate the pillar after the first forearm rotation, before gripper rotation).")]
        public Transform pillar;
        [Tooltip("Target pillar angles for this sequence (local, applied relative to the original rotation).")]
        public Vector3 pillarAngles = Vector3.zero;
        [Tooltip("Pillar rotation speed (degrees per second).")]
        public float pillarRotationSpeed = 180f;
        [Tooltip("Whether to control the pillar using world-space angles (checked: set rotation, unchecked: set localRotation).")]
        public bool pillarUseWorldSpace = true;
        
        [Header("Gripper Angle Settings")]
        [Tooltip("Left gripper angle while catching (local, applied relative to the original rotation).")]
        public Vector3 leftGripCatchAngles = Vector3.zero;
        [Tooltip("Right gripper angle while catching (local, applied relative to the original rotation).")]
        public Vector3 rightGripCatchAngles = Vector3.zero;
        [Tooltip("Left gripper angle for the initial/release pose (used after countdown or sequence complete).")]
        public Vector3 leftGripInitialAngles = Vector3.zero;
        [Tooltip("Right gripper angle for the initial/release pose (used after countdown or sequence complete).")]
        public Vector3 rightGripInitialAngles = Vector3.zero;
        [Tooltip("Gripper rotation speed (degrees per second).")]
        public float gripSpeed = 120f;
        
        
        
        
        [Header("Object Detection")]
        public Transform detectionCenter;
        public float detectionRadius = 2f;
        public string[] targetTags = { "CubeBlack", "CubeWhite", "CubeRed", "CubeBlue" };
        public LayerMask detectionLayerMask = -1;
        
        [Header("Object Handling")]
        public Transform holdPosition;
        public Transform clipPosition; // Add a clip position
        public float objectMoveSpeed = 5f;
        
        private bool hasTriggered = false;
        private bool isRotating = false;
        private Vector3 forearmInitialAngles;
        private Quaternion forearmInitialRotation;
        private Quaternion forearmInitialWorld;
        private float rotationSpeed = 90f; // Degrees per second
        [Header("Operation Claiming")]
        [Tooltip("Tag used to claim the OperationTime. Leave empty to use the GameObject's tag.")]
        public string claimTagOverride;

        // Each OperationTime cycle allows only one execution per tag.
        private static readonly System.Collections.Generic.HashSet<string> s_claimedTags = new System.Collections.Generic.HashSet<string>();
        private static bool s_lastOperationActive = false;
        
        // Cached original local rotations used as a baseline for blending.
        private Quaternion leftGripOriginalRotation;
        private Quaternion rightGripOriginalRotation;
        private Quaternion leftGripInitialWorld;
        private Quaternion rightGripInitialWorld;
        private Quaternion pillarInitialRotation;

        // Tracks the last object released by this forearm
        private GameObject lastReleasedObject;
        private string lastReleasedTag = string.Empty;

        // Cached target information for the next button press
        private GameObject pendingTargetObject;
        private string pendingTargetTag = string.Empty;
        private bool shouldGrabPendingTarget = false;

        private void OnEnable()
        {
            SubscribeToForearmEvents();
        }

        private void OnDisable()
        {
            if (forearm != null)
            {
                forearm.OnObjectReleased -= HandleForearmObjectReleased;
            }
        }

        private void Start()
        {
            if (forearm != null)
            {
                forearmInitialAngles = forearm.transform.localEulerAngles;
                forearmInitialRotation = forearm.transform.localRotation;
                forearmInitialWorld = forearm.transform.rotation;
                Debug.Log($"Button0922: Forearm initial angles cached: {forearmInitialAngles}");
            }
            
            // Cache the original local rotations of the grippers.
            if (leftGripTransform != null)
            {
                leftGripOriginalRotation = leftGripTransform.localRotation;
                leftGripInitialWorld = leftGripTransform.rotation;
            }
            if (rightGripTransform != null)
            {
                rightGripOriginalRotation = rightGripTransform.localRotation;
                rightGripInitialWorld = rightGripTransform.rotation;
            }
            if (pillar != null)
            {
                pillarInitialRotation = pillar.localRotation;
                if (showDebugInfo)
                {
                    Debug.Log($"Button0922: Pillar initial local rotation cached: {pillar.localEulerAngles}");
                }
            }
            if (pillar != null)
            {
                pillarInitialRotation = pillar.localRotation;
            }

            SubscribeToForearmEvents();
        }
        
        private void Update()
        {
            // Monitor the OperationTime edges and reset claim tracking when a new cycle starts.
            bool opActiveNow = IsOperationTimeActive();
            if (opActiveNow != s_lastOperationActive)
            {
                s_lastOperationActive = opActiveNow;
                if (opActiveNow)
                {
                    // A new OperationTime cycle has begun, so clear the claimed tag record.
                    s_claimedTags.Clear();
                    if (showDebugInfo)
                    {
                        Debug.Log("Button0922: New OperationTime cycle detected; cleared claimed tag list.");
                    }
                }
            }

            if (Input.GetKeyDown(interactKey))
            {
                if (showDebugInfo)
                {
                    Debug.Log("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
                    Debug.Log("Button0922: Interaction key pressed.");
                }
                
                if (hasTriggered)
                {
                    if (showDebugInfo)
                    {
                        Debug.Log("Button0922: Sequence already triggered; ignoring input.");
                    }
                    return;
                }
                
                // Require the player to be inside the trigger before the button can be used.
                if (requirePlayerInRange && !isPlayerInRange)
                {
                    if (showDebugInfo)
                    {
                        Debug.Log("Button0922: Player outside trigger range; ignoring input.");
                    }
                    return;
                }
                
                if (!opActiveNow)
                {
                    if (showDebugInfo)
                    {
                        Debug.LogWarning("Button0922: Not within Fixing Time window; input ignored.");
                    }
                    return;
                }

                string claimTag = GetOperationClaimTag();
                if (!string.IsNullOrEmpty(claimTag) && s_claimedTags.Contains(claimTag))
                {
                    if (showDebugInfo)
                    {
                        Debug.Log($"Button0922: Tag \"{claimTag}\" already used this cycle; ignoring input.");
                    }
                    return;
                }

                if (forearm == null)
                {
                    Debug.Log("Button0922: Forearm reference missing; aborting sequence.");
                    return;
                }
                
                Debug.Log("Button0922: Executing rotation sequence.");
                if (!string.IsNullOrEmpty(claimTag))
                {
                    s_claimedTags.Add(claimTag);
                }
                PreparePendingTargetFromLastRelease();
                ExecuteRotation();
            }
        }

        
        
        private bool IsOperationTimeActive()
        {
            SpawnCountdownDisplay spawnCountdownDisplay = FindObjectOfType<SpawnCountdownDisplay>();
            if (spawnCountdownDisplay == null)
            {
                return false;
            }
            
            bool isSpawning = spawnCountdownDisplay.IsSpawning;
            bool isWaitingForForearmReturn = spawnCountdownDisplay.IsWaitingForForearmReturn;
            bool isInFixingTimePhase = spawnCountdownDisplay.IsInFixingTimePhase;
            
            // Only allow button presses during the Fixing Time phase.
            bool result = isSpawning && !isWaitingForForearmReturn && isInFixingTimePhase;
            
            if (showDebugInfo && Input.GetKeyDown(interactKey))
            {
                Debug.Log("Button0922: Operation-time status check:");
                Debug.Log($"  - isSpawning: {isSpawning}");
                Debug.Log($"  - isWaitingForForearmReturn: {isWaitingForForearmReturn}");
                Debug.Log($"  - isInFixingTimePhase: {isInFixingTimePhase}");
                Debug.Log($"  - Result: {result}");
            }
            
            return result;
        }
        
        private void ExecuteRotation()
        {
            if (isRotating)
            {
                Debug.Log("Button0922: Rotation already in progress; ignoring request.");
                return;
            }
            
            hasTriggered = true;
            isRotating = true;
            
            Debug.Log($"Button0922: Starting smooth rotation to {targetAngles}.");
            StartCoroutine(SmoothRotateToTarget());
        }
        
        private System.Collections.IEnumerator SmoothRotateToTarget()
        {
            // Use the shortest quaternion path to avoid 360° detours caused by Euler angles (e.g., -110/-5/-5).
            Quaternion targetRot = forearmInitialRotation * Quaternion.Euler(this.targetAngles);
            while (Quaternion.Angle(forearm.transform.localRotation, targetRot) > 0.1f)
            {
                float step = rotationSpeed * Time.deltaTime; // Maximum rotation per frame in degrees.
                forearm.transform.localRotation = Quaternion.RotateTowards(
                    forearm.transform.localRotation,
                    targetRot,
                    step
                );
                yield return null;
            }
            // Snap to the exact target once the delta is small enough.
            forearm.transform.localRotation = targetRot;
            
            Debug.Log("Button0922: Primary rotation complete (shortest quaternion path).");
            
            // With the first forearm rotation complete, rotate the pillar next.
            if (pillar != null)
            {
                yield return StartCoroutine(RotatePillarToAngles());
            }
            
            // Rotate the grippers to the catch angles.
            yield return StartCoroutine(RotateGripsToCatchAngles());
            
            // Then detect the target object.
            GameObject targetObject = shouldGrabPendingTarget ? pendingTargetObject : null;
            if (shouldGrabPendingTarget && targetObject == null)
            {
                Debug.LogWarning("Button0922: Prepared target object reference missing or destroyed; proceeding without grab.");
            }
            
            if (targetObject != null)
            {
                Debug.Log($"Button0922: Using last released object {targetObject.name} (tag {targetObject.tag}).");
                
                // Move the object to the clip position.
                if (clipPosition != null)
                {
                    ClearLastReleasedRecord();
                    yield return StartCoroutine(MoveObjectToClipPosition(targetObject));
                }
                else
                {
                    Debug.LogWarning("Button0922: Clip position not assigned; skipping object move.");
                }
                
                // Perform the second rotation based on the object's tag.
                Vector3 releaseAngles = GetReleaseAnglesForTag(targetObject.tag);
                if (releaseAngles != Vector3.zero)
                {
                    Debug.Log($"Button0922: Rotating to release angles {releaseAngles}.");
                    yield return StartCoroutine(SmoothRotateToReleaseAngles(releaseAngles));
                }
                else
                {
                    Debug.Log($"Button0922: No release angles configured for tag '{targetObject.tag}'; skipping secondary rotation.");
                }
                
                // After the second rotation, return the grippers to their initial angles.
                yield return StartCoroutine(RotateGripsToInitialAngles());
                
                // Release the object.
                ReleaseObject(targetObject);

                // After releasing, return the pillar to its initial state.
                if (pillar != null)
                {
                    yield return StartCoroutine(RotatePillarBackToInitial());
                }
            }
            else
            {
                Debug.Log("Button0922: Last released tag not eligible; running empty-handed sequence.");
                // If no object was found, return the grippers to the initial angles.
                yield return StartCoroutine(RotateGripsToInitialAngles());

                // Ensure the pillar also returns to its initial rotation when no grab occurs.
                if (pillar != null)
                {
                    yield return StartCoroutine(RotatePillarBackToInitial());
                }
            }
            
            // Wait one second before returning to the initial position.
            yield return new WaitForSeconds(1f);
            
            // Return to the initial position.
            Debug.Log($"Button0922: Returning forearm to initial angles {forearmInitialAngles}.");
            yield return StartCoroutine(SmoothRotateToInitial());
        }
        
        private System.Collections.IEnumerator SmoothRotateToInitial()
        {
            // Use the shortest quaternion path to return to the initial local rotation.
            Quaternion targetRot = forearmInitialRotation;
            while (Quaternion.Angle(forearm.transform.localRotation, targetRot) > 0.1f)
            {
                float step = rotationSpeed * Time.deltaTime;
                forearm.transform.localRotation = Quaternion.RotateTowards(
                    forearm.transform.localRotation,
                    targetRot,
                    step
                );
                yield return null;
            }
            forearm.transform.localRotation = targetRot;
            
            Debug.Log("Button0922: Returned to initial rotation (shortest quaternion path).");
            
            // Reset the state.
            isRotating = false;
            Invoke(nameof(ResetTriggered), 1f);
        }
        
        private void ResetTriggered()
        {
            hasTriggered = false;
            Debug.Log("Button0922: Trigger state reset.");
            ClearPendingTargetState();
        }
        
        /// <summary>
        /// Detect the target object (choose the closest match).
        /// </summary>
        private GameObject DetectTargetObject()
        {
            Vector3 centerPosition = detectionCenter != null ? detectionCenter.position : transform.position;
            
            Debug.Log($"Button0922: Detection center: {centerPosition}");
            Debug.Log($"Button0922: Detection radius: {detectionRadius}");
            Debug.Log($"Button0922: Target tags: {string.Join(", ", targetTags)}");
            
            Collider[] colliders = Physics.OverlapSphere(centerPosition, detectionRadius, detectionLayerMask);
            
            Debug.Log($"Button0922: Found {colliders.Length} colliders.");
            
            // Store all matching objects together with their distances.
            System.Collections.Generic.List<(GameObject obj, float distance)> validObjects = new System.Collections.Generic.List<(GameObject, float)>();
            
            foreach (Collider col in colliders)
            {
                Debug.Log($"Button0922: Collider {col.name} (tag {col.tag}).");
                
                // Check whether the collider tag matches any of the configured target tags.
                bool tagMatches = false;
                foreach (string tag in targetTags)
                {
                    if (col.CompareTag(tag))
                    {
                        tagMatches = true;
                        break;
                    }
                }
                
                if (tagMatches)
                {
                    // Ignore the object if it is already in contact with its correct container.
                    if (IsTouchingCorrectContainer(col.gameObject))
                    {
                        if (showDebugInfo)
                        {
                            Debug.Log($"Button0922: {col.name} is already touching a correct container; skipping.");
                        }
                        continue;
                    }
                    // Measure the distance to the candidate.
                    float distance = Vector3.Distance(centerPosition, col.transform.position);
                    validObjects.Add((col.gameObject, distance));
                    
                    Debug.Log($"Button0922: Candidate {col.name} (tag {col.tag}) at distance {distance:F2}.");
                }
            }
            
            if (validObjects.Count == 0)
            {
                Debug.Log("Button0922: No matching objects detected.");
                return null;
            }
            
            // Choose the closest candidate.
            GameObject closestObject = null;
            float closestDistance = float.MaxValue;
            
            foreach (var (obj, distance) in validObjects)
            {
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestObject = obj;
                }
            }
            
            Debug.Log($"Button0922: Selected closest object {closestObject.name} (distance {closestDistance:F2}).");
            return closestObject;
        }

        // Determine whether the object is touching its correct container according to the ObjectSorter configuration.
        private bool IsTouchingCorrectContainer(GameObject obj)
        {
            if (obj == null) return false;
            var sorter = FindObjectOfType<ConveyorSystem.ObjectSorter>();
            if (sorter == null) return false;

            // Find the classification entry for the object's tag.
            System.Type sorterType = typeof(ConveyorSystem.ObjectSorter);
            // Use public data and replicate the finder logic because private helpers are not accessible here.
            var classifications = sorter.objectClassifications;
            if (classifications == null) return false;
            System.Collections.Generic.List<string> correctTags = null;
            foreach (var c in classifications)
            {
                if (c != null && c.objectATag == obj.tag)
                {
                    correctTags = c.correctTargetTags;
                    break;
                }
            }
            if (correctTags == null || correctTags.Count == 0) return false;

            // Search for correct containers near the object.
            const float contactRadius = 0.35f; // Adjust based on scene scale.
            Collider[] near = Physics.OverlapSphere(obj.transform.position, contactRadius);
            foreach (var n in near)
            {
                if (n == null || n.gameObject == obj) continue;
                if (n.transform.IsChildOf(obj.transform)) continue;
                if (correctTags.Contains(n.gameObject.tag))
                {
                    return true;
                }
            }
            return false;
        }
        
        /// <summary>
        /// Move the object to the clip position and attach it to the forearm.
        /// </summary>
        private System.Collections.IEnumerator MoveObjectToClipPosition(GameObject targetObject)
        {
            Vector3 startPosition = targetObject.transform.position;
            Vector3 targetPosition = clipPosition.position;
            float distance = Vector3.Distance(startPosition, targetPosition);
            float moveTime = distance / objectMoveSpeed;
            
            Debug.Log($"Button0922: Moving object from {startPosition} to {targetPosition}.");
            Debug.Log($"Button0922: Estimated move time: {moveTime:F2}s.");
            
            // At the grab moment reduce the count based on the stamped container or fall back to proximity lookup.
            TryDecreaseSorterCountAtGrab(targetObject);

            // Disable physics to keep the object from falling during the move.
            Rigidbody rb = targetObject.GetComponent<Rigidbody>();
            bool wasKinematic = false;
            if (rb != null)
            {
                wasKinematic = rb.isKinematic;
                rb.isKinematic = true; // Switch to kinematic so gravity no longer applies.
                Debug.Log("Button0922: Disabled object physics during transfer.");
            }
            
            float elapsedTime = 0f;
            while (elapsedTime < moveTime)
            {
                elapsedTime += Time.deltaTime;
                float progress = elapsedTime / moveTime;
                targetObject.transform.position = Vector3.Lerp(startPosition, targetPosition, progress);
                yield return null;
            }
            
            // Ensure the object ends exactly at the target position.
            targetObject.transform.position = targetPosition;
            
            // After the first forearm rotation and gripping pose, parent the object to the forearm to finalize the grab.
            targetObject.transform.SetParent(forearm.transform);
            Debug.Log("Button0922: Object parented to forearm for gripping.");
            Debug.Log("Button0922: Object move and grab sequence complete.");
        }

        // Try to reduce counts based on the container closest to the grab position.
        private void TryDecreaseSorterCountAtGrab(GameObject targetObject)
        {
            var sorter = FindObjectOfType<ConveyorSystem.ObjectSorter>();
            if (sorter == null || targetObject == null) return;
            
            // Check for the stamped source container first.
            string containerTag = null;
            var stamp = targetObject.GetComponent<ConveyorSystem.ContainerStamp>();
            if (stamp != null && !string.IsNullOrEmpty(stamp.lastContainerTag))
            {
                containerTag = stamp.lastContainerTag;
                // Consume the stamp and clear it so the decrement happens only once.
                stamp.lastContainerTag = string.Empty;
            }
            // If no stamp exists, fall back to the nearest trigger heuristic.
            if (string.IsNullOrEmpty(containerTag))
            {
                containerTag = DetectNearestTriggerTag(targetObject.transform.position, targetObject);
            }
            if (!string.IsNullOrEmpty(containerTag))
            {
                sorter.DecreaseCountByClassification(targetObject, containerTag);
                Debug.Log($"Button0922: Requested ObjectSorter decrement for container tag '{containerTag}'.");
            }
            else
            {
                Debug.LogWarning("Button0922: No nearby container trigger found; unable to decrement counts.");
            }
        }

        // Find the nearest container tag around the given position, preferring triggers then colliders.
        private string DetectNearestTriggerTag(Vector3 position, GameObject ignore)
        {
            const float searchRadius = 1.0f; // Adjust based on scene scale.
            Collider[] cols = Physics.OverlapSphere(position, searchRadius);
            float bestDist = float.MaxValue;
            string bestTag = null;
            // Check triggers first.
            foreach (var col in cols)
            {
                if (col == null || col.gameObject == null) continue;
                if (ignore != null && (col.gameObject == ignore || col.transform.IsChildOf(ignore.transform))) continue;
                if (!col.isTrigger) continue;
                float d = Vector3.Distance(position, col.ClosestPoint(position));
                if (d < bestDist)
                {
                    bestDist = d;
                    bestTag = col.gameObject.tag;
                }
            }
            if (!string.IsNullOrEmpty(bestTag)) return bestTag;
            // Fall back to non-trigger colliders.
            bestDist = float.MaxValue;
            foreach (var col in cols)
            {
                if (col == null || col.gameObject == null) continue;
                if (ignore != null && (col.gameObject == ignore || col.transform.IsChildOf(ignore.transform))) continue;
                float d = Vector3.Distance(position, col.ClosestPoint(position));
                if (d < bestDist)
                {
                    bestDist = d;
                    bestTag = col.gameObject.tag;
                }
            }
            return bestTag;
        }

        

        
        
        
        
        /// <summary>
        /// Retrieve the release angles for the given tag from the forearm rotation settings.
        /// </summary>
        private Vector3 GetReleaseAnglesForTag(string tag)
        {
            if (forearm == null)
            {
                Debug.LogWarning("Button0922: Forearm reference missing; cannot retrieve release angles.");
                return Vector3.zero;
            }
            
            // Retrieve the rotation settings from the forearm.
            var rotationSettings = forearm.rotationSettings;
            if (rotationSettings == null || rotationSettings.Count == 0)
            {
                Debug.LogWarning("Button0922: Forearm rotation settings list is empty.");
                return Vector3.zero;
            }
            
            // Search for a matching tag entry.
            foreach (var setting in rotationSettings)
            {
                if (setting.targetTag == tag)
                {
                    Debug.Log($"Button0922: Found release angles {setting.releaseAngles} for tag '{tag}'.");
                    return setting.releaseAngles;
                }
            }
            
            Debug.LogWarning($"Button0922: No release angles configured for tag '{tag}'.");
            return Vector3.zero;
        }
        
        /// <summary>
        /// Smoothly rotate to the release angles.
        /// </summary>
        private System.Collections.IEnumerator SmoothRotateToReleaseAngles(Vector3 releaseAngles)
        {
            // Build the target based on the initial world pose and convert it into the current pillar frame.
            Quaternion targetRot;
            if (pillar != null)
            {
                Quaternion forearmWorldTarget = forearmInitialWorld * Quaternion.Euler(releaseAngles);
                targetRot = Quaternion.Inverse(pillar.rotation) * forearmWorldTarget;
            }
            else
            {
                targetRot = forearmInitialRotation * Quaternion.Euler(releaseAngles);
            }

            // Drive the rotation using angular speed in degrees per second while preserving the shortest arc.
            while (Quaternion.Angle(forearm.transform.localRotation, targetRot) > 0.1f)
            {
                float step = rotationSpeed * Time.deltaTime; // Maximum rotation per frame in degrees.
                forearm.transform.localRotation = Quaternion.RotateTowards(
                    forearm.transform.localRotation,
                    targetRot,
                    step
                );
                yield return null;
            }
            // Snap to the exact target once the delta is small enough.
            forearm.transform.localRotation = targetRot;
            Debug.Log("Button0922: Secondary rotation complete (shortest quaternion path).");
        }
        
        // Rotate the pillar to the inspector-configured angles using the shortest quaternion path.
        private System.Collections.IEnumerator RotatePillarToAngles()
        {
            if (pillar == null) yield break;
            // Apply the incremental pillar rotation relative to the current pose.
            Quaternion currentBase = pillarUseWorldSpace ? pillar.rotation : pillar.localRotation;
            Quaternion target = currentBase * Quaternion.Euler(pillarAngles);
            if (showDebugInfo)
            {
                Debug.Log($"Button0922: Rotating pillar incrementally ({(pillarUseWorldSpace ? "World" : "Local")}) by {pillarAngles}. Current local {pillar.localEulerAngles}, world {pillar.eulerAngles}.");
            }
            // Preserve the forearm's local transform relative to the pillar.
            Vector3 savedForearmLocalPos = forearm != null ? forearm.transform.localPosition : Vector3.zero;
            Quaternion savedForearmLocalRot = forearm != null ? forearm.transform.localRotation : Quaternion.identity;
            while (Quaternion.Angle(pillarUseWorldSpace ? pillar.rotation : pillar.localRotation, target) > 0.1f)
            {
                float step = pillarRotationSpeed * Time.deltaTime;
                if (pillarUseWorldSpace)
                {
                    pillar.rotation = Quaternion.RotateTowards(pillar.rotation, target, step);
                }
                else
                {
                    pillar.localRotation = Quaternion.RotateTowards(pillar.localRotation, target, step);
                }
                // Reapply the local transform so the relative relationship to the pillar stays unchanged.
                if (forearm != null)
                {
                    forearm.transform.localPosition = savedForearmLocalPos;
                    forearm.transform.localRotation = savedForearmLocalRot;
                }
                yield return null;
            }
            if (pillarUseWorldSpace)
            {
                pillar.rotation = target;
            }
            else
            {
                pillar.localRotation = target;
            }
            if (forearm != null)
            {
                forearm.transform.localPosition = savedForearmLocalPos;
                forearm.transform.localRotation = savedForearmLocalRot;
            }
            if (showDebugInfo)
            {
                Debug.Log($"Button0922: Pillar rotation complete. Local {pillar.localEulerAngles}, world {pillar.eulerAngles}.");
            }
        }

        // Return the pillar to its initial local rotation using the shortest quaternion path.
        private System.Collections.IEnumerator RotatePillarBackToInitial()
        {
            if (pillar == null) yield break;
            // Determine the target based on whether world or local space is used.
            Quaternion targetLocal = pillarInitialRotation;
            Quaternion targetWorld = (pillar.parent != null)
                ? pillar.parent.rotation * targetLocal
                : targetLocal;

            if (showDebugInfo)
            {
                Debug.Log($"Button0922: Returning pillar to initial rotation. Target local {targetLocal.eulerAngles}, world {targetWorld.eulerAngles}.");
            }

            // Preserve the forearm relative to the pillar.
            Vector3 savedForearmLocalPos = forearm != null ? forearm.transform.localPosition : Vector3.zero;
            Quaternion savedForearmLocalRot = forearm != null ? forearm.transform.localRotation : Quaternion.identity;

            // Rotate using angular speed.
            while (true)
            {
                float step = pillarRotationSpeed * Time.deltaTime;
                if (pillarUseWorldSpace)
                {
                    pillar.rotation = Quaternion.RotateTowards(pillar.rotation, targetWorld, step);
                    if (Quaternion.Angle(pillar.rotation, targetWorld) <= 0.1f) break;
                }
                else
                {
                    pillar.localRotation = Quaternion.RotateTowards(pillar.localRotation, targetLocal, step);
                    if (Quaternion.Angle(pillar.localRotation, targetLocal) <= 0.1f) break;
                }

                if (forearm != null)
                {
                    forearm.transform.localPosition = savedForearmLocalPos;
                    forearm.transform.localRotation = savedForearmLocalRot;
                }
                yield return null;
            }

            // Snap to the exact target once the delta is small enough.
            if (pillarUseWorldSpace)
            {
                pillar.rotation = targetWorld;
            }
            else
            {
                pillar.localRotation = targetLocal;
            }

            if (forearm != null)
            {
                forearm.transform.localPosition = savedForearmLocalPos;
                forearm.transform.localRotation = savedForearmLocalRot;
            }

            if (showDebugInfo)
            {
                Debug.Log($"Button0922: Pillar restored to initial rotation. Local {pillar.localEulerAngles}, world {pillar.eulerAngles}.");
            }
        }

        // Rotate the pillar to the inspector-defined angles before the grippers move.
        
        
        /// <summary>
        /// Release the object.
        /// </summary>
        private void ReleaseObject(GameObject targetObject)
        {
            Debug.Log($"Button0922: Releasing object {targetObject.name}.");
            
            // Detach the object from the forearm hierarchy.
            targetObject.transform.SetParent(null);
            Debug.Log("Button0922: Object detached from forearm transform.");
            
            // Restore physics on the object.
            Rigidbody rb = targetObject.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false; // Resume dynamic physics.
                Debug.Log("Button0922: Physics re-enabled on released object.");

                // Add slight random impulse and torque to avoid stacking at the same spot.
                Vector3 randomDir = new Vector3(
                    UnityEngine.Random.Range(-0.15f, 0.15f),
                    UnityEngine.Random.Range(0.03f, 0.08f),
                    UnityEngine.Random.Range(-0.15f, 0.15f)
                );
                rb.AddForce(randomDir, ForceMode.Impulse);
                Vector3 randomTorque = new Vector3(
                    UnityEngine.Random.Range(-0.05f, 0.05f),
                    UnityEngine.Random.Range(-0.05f, 0.05f),
                    UnityEngine.Random.Range(-0.05f, 0.05f)
                );
                rb.AddTorque(randomTorque, ForceMode.Impulse);
            }

            // Manual correctCount increments were removed; rely on collision-driven classification instead.
            // Classification now relies on regular collision detection instead of manual increments.

            RecordLastReleasedObject(targetObject);
        }

        // At release, try to increase counts based on the nearest container.
        private void TryIncreaseSorterCountOnRelease(GameObject targetObject)
        {
            var sorter = FindObjectOfType( typeof(ConveyorSystem.ObjectSorter) ) as ConveyorSystem.ObjectSorter;
            if (sorter == null || targetObject == null) return;
            
            string containerTag = DetectNearestTriggerTag(targetObject.transform.position, targetObject);
            if (!string.IsNullOrEmpty(containerTag))
            {
                sorter.IncreaseCountByClassification(targetObject, containerTag);
                Debug.Log($"Button0922: Requested ObjectSorter increment for container tag '{containerTag}'.");
                // Stamp the object with the container tag so the next grab can decrement correctly.
                var stamp = targetObject.GetComponent<ConveyorSystem.ContainerStamp>();
                if (stamp == null) stamp = targetObject.AddComponent<ConveyorSystem.ContainerStamp>();
                stamp.lastContainerTag = containerTag;
            }
            else
            {
                Debug.LogWarning("Button0922: No nearby container trigger found during release; counts unchanged.");
            }
        }
        
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Vector3 centerPosition = detectionCenter != null ? detectionCenter.position : transform.position;
            Gizmos.DrawWireSphere(centerPosition, detectionRadius);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!requirePlayerInRange) return;
            if (other != null && other.CompareTag(playerTag))
            {
                isPlayerInRange = true;
                if (showDebugInfo)
                {
                    Debug.Log($"Button0922: Player {other.name} entered trigger range.");
                }
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (!requirePlayerInRange) return;
            if (other != null && other.CompareTag(playerTag))
            {
                isPlayerInRange = false;
                if (showDebugInfo)
                {
                    Debug.Log($"Button0922: Player {other.name} exited trigger range.");
                }
            }
        }

        private void SubscribeToForearmEvents()
        {
            if (forearm == null) return;
            forearm.OnObjectReleased -= HandleForearmObjectReleased;
            forearm.OnObjectReleased += HandleForearmObjectReleased;
        }

        private void HandleForearmObjectReleased(GameObject releasedObject)
        {
            RecordLastReleasedObject(releasedObject);
        }

        private void RecordLastReleasedObject(GameObject releasedObject)
        {
            if (releasedObject == null)
            {
                lastReleasedObject = null;
                lastReleasedTag = string.Empty;
                return;
            }

            lastReleasedObject = releasedObject;
            lastReleasedTag = releasedObject.tag;
            if (showDebugInfo)
            {
                Debug.Log($"Button0922: Recorded last released object {releasedObject.name} (tag {lastReleasedTag}).");
            }
        }

        private void ClearLastReleasedRecord()
        {
            lastReleasedObject = null;
            lastReleasedTag = string.Empty;
        }

        private void PreparePendingTargetFromLastRelease()
        {
            pendingTargetObject = null;
            pendingTargetTag = string.Empty;
            shouldGrabPendingTarget = false;

            if (lastReleasedObject == null)
            {
                if (!string.IsNullOrEmpty(lastReleasedTag) && showDebugInfo)
                {
                    Debug.Log("Button0922: Last released object reference lost; clearing tag record.");
                }
                lastReleasedTag = string.Empty;
                return;
            }

            pendingTargetObject = lastReleasedObject;
            pendingTargetTag = lastReleasedTag;

            bool tagAllowed = IsTagAllowed(pendingTargetTag);
            bool misclassified = IsObjectMisclassified(pendingTargetObject);

            if (tagAllowed && misclassified)
            {
                shouldGrabPendingTarget = true;
                if (showDebugInfo)
                {
                    Debug.Log($"Button0922: Prepared misclassified object {pendingTargetObject.name} (tag {pendingTargetTag}) for grabbing.");
                }
            }
            else
            {
                if (showDebugInfo)
                {
                    if (!tagAllowed)
                    {
                        Debug.Log($"Button0922: Last released tag '{pendingTargetTag}' not in target list; forearm will rotate without grabbing.");
                    }
                    else if (!misclassified)
                    {
                        Debug.Log($"Button0922: Last released object {pendingTargetObject.name} is not misclassified; forearm will rotate without grabbing.");
                    }
                }
            }
        }

        private void ClearPendingTargetState()
        {
            pendingTargetObject = null;
            pendingTargetTag = string.Empty;
            shouldGrabPendingTarget = false;
        }

        private bool IsTagAllowed(string tag)
        {
            if (string.IsNullOrEmpty(tag) || targetTags == null || targetTags.Length == 0)
            {
                return false;
            }

            foreach (string allowed in targetTags)
            {
                if (allowed == tag)
                {
                    return true;
                }
            }
            return false;
        }

        private bool IsObjectMisclassified(GameObject obj)
        {
            if (obj == null) return false;
            var sortable = obj.GetComponent<SortableObject>();
            if (sortable == null) return false;
            return sortable.IsSorted && !sortable.IsCorrectlySorted;
        }

        private string GetOperationClaimTag()
        {
            if (!string.IsNullOrWhiteSpace(claimTagOverride))
            {
                return claimTagOverride.Trim();
            }
            return gameObject != null ? gameObject.tag : string.Empty;
        }

        
    }
}