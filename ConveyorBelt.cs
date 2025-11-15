using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace ConveyorSystem
{
    /// <summary>
    /// Speed level presets for the conveyor.
    /// </summary>
    public enum SpeedLevel
    {
        Fast,    // Fast speed preset
        Medium,  // Medium speed preset
        Slow     // Slow speed preset
    }

    [System.Serializable]
    public class ConveyorGoal
    {
        public string targetTag;
        public int targetCount;
        [HideInInspector] public int currentCount;
    }

    [System.Serializable]
    public class RandomItemPrefab
    {
        public GameObject prefab;
        [Range(1, 100)]
        public int spawnWeight = 1; // Spawn weight; higher values increase spawn probability
    }

    public class ConveyorBelt : MonoBehaviour
    {
        [Header("Spawn Settings")]
        public List<RandomItemPrefab> randomItemPrefabs = new List<RandomItemPrefab>();
        public float spawnInterval = 2.0f;
        public int maxItemsOnConveyor = 10;
        public bool useWeightedRandom = true;
        [Tooltip("When true: spawn only when the countdown ends (spawns one item immediately on start). When false: spawn repeatedly using spawnInterval.")]
        public bool spawnOnlyOnCountdownEnd = true;
        
        [Header("Spawn Position")]
        public Transform spawnPoint; // Transform used as the spawn position
        public bool useCustomSpawnPosition = false; // Use a custom world-space spawn position
        public Vector3 customSpawnPosition = Vector3.zero; // Custom spawn position fallback
        
        [Header("Object Rotation")]
        [Tooltip("Spawn rotation in Euler angles")]
        public Vector3 spawnRotation = new Vector3(0, 90, 0); // Rotation applied at spawn

        [Header("Movement Settings")]
        public Vector3 moveDirection = Vector3.forward;
        public bool useLocalDirection = true;
        public float totalDistance = 10.0f;
        
        [Header("Speed Presets")]
        [Tooltip("Movement speed for the fast preset")]
        public float fastSpeed = 5.0f;
        [Tooltip("Movement speed for the medium preset")]
        public float mediumSpeed = 2.5f;
        [Tooltip("Movement speed for the slow preset")]
        public float slowSpeed = 1.0f;
        
        [Header("Current Speed Setting")]
        [Tooltip("Select which speed preset to use")]
        public SpeedLevel currentSpeedLevel = SpeedLevel.Medium;
        
        [Header("Calculated Movement Times")]
        [Tooltip("Movement time in seconds for the fast preset (auto-calculated)")]
        public float fastMovementTime = 0f;
        [Tooltip("Movement time in seconds for the medium preset (auto-calculated)")]
        public float mediumMovementTime = 0f;
        [Tooltip("Movement time in seconds for the slow preset (auto-calculated)")]
        public float slowMovementTime = 0f;
        [Tooltip("Movement time in seconds for the active preset (auto-calculated)")]
        public float currentMovementTime = 0f;

        [Header("Pickup Settings")]
        public Transform pickupPoint; // Transform representing the pickup location
        public bool useCustomPickupPosition = false; // Use a custom pickup position
        public Vector3 customPickupPosition = Vector3.zero; // Custom pickup position fallback
        public float pickupDetectionRadius = 0.5f;

        [Header("Goals Settings")]
        public List<ConveyorGoal> goals = new List<ConveyorGoal>();



        public event System.Action<List<ConveyorGoal>> OnGoalsUpdated;

        private HashSet<Rigidbody> objectsOnConveyor = new HashSet<Rigidbody>();
        private Dictionary<Rigidbody, ConveyorItemState> itemStates = new Dictionary<Rigidbody, ConveyorItemState>();
        private Coroutine spawnCoroutine;
        private int currentItemCount = 0;
        private int spawnedItemCount = 0;
        private bool isActivated = false;

        // Public counters available to other systems
        public int CurrentItemCount => currentItemCount;
        public int SpawnedItemCount => spawnedItemCount;
        
        // Speed-related accessors
        public float moveSpeed => GetCurrentSpeed(); // Speed based on the selected preset
        public float CalculatedMovementTime => currentMovementTime; // Movement time for the selected preset
        public float FastMovementTime => fastMovementTime;
        public float MediumMovementTime => mediumMovementTime;
        public float SlowMovementTime => slowMovementTime;

        [System.Serializable]
        private class ConveyorItemState
        {
            public Vector3 startPosition;
            public bool hasReachedTriggerPoint = false;
            public bool hasReachedEndPoint = false;
            public bool isGrabbedByArm = false; // Flag: grabbed by the robotic arm
            public bool hasBeenReleased = false; // Flag: released by the arm
            public bool hasLeftConveyor = false; // Flag: has previously left the conveyor
        }

        private void Start()
        {
            // Pre-compute movement durations
            CalculateMovementTime();
            
            // Validate global gravity settings
            CheckAndFixGravity();
            
            // Validate spawn weight values
            ValidateSpawnWeights();
            
            ActivateConveyor();
            foreach (var goal in goals)
            {
                goal.currentCount = 0;
            }
            OnGoalsUpdated?.Invoke(goals);
        }
        
        /// <summary>
        /// Return the movement speed for the active speed preset.
        /// </summary>
        private float GetCurrentSpeed()
        {
            switch (currentSpeedLevel)
            {
                case SpeedLevel.Fast:
                    return fastSpeed;
                case SpeedLevel.Medium:
                    return mediumSpeed;
                case SpeedLevel.Slow:
                    return slowSpeed;
                default:
                    return mediumSpeed;
            }
        }
        
        /// <summary>
        /// Calculate movement time for every preset (time = distance / speed).
        /// </summary>
        private void CalculateMovementTime()
        {
            // Fast preset duration
            if (fastSpeed > 0f)
            {
                fastMovementTime = totalDistance / fastSpeed;
            }
            else
            {
                fastMovementTime = 0f;
                Debug.LogWarning("ConveyorBelt: fastSpeed is 0; cannot calculate movement time.");
            }
            
            // Medium preset duration
            if (mediumSpeed > 0f)
            {
                mediumMovementTime = totalDistance / mediumSpeed;
            }
            else
            {
                mediumMovementTime = 0f;
                Debug.LogWarning("ConveyorBelt: mediumSpeed is 0; cannot calculate movement time.");
            }
            
            // Slow preset duration
            if (slowSpeed > 0f)
            {
                slowMovementTime = totalDistance / slowSpeed;
            }
            else
            {
                slowMovementTime = 0f;
                Debug.LogWarning("ConveyorBelt: slowSpeed is 0; cannot calculate movement time.");
            }
            
            // Active preset duration
            currentMovementTime = GetCurrentSpeed() > 0f ? totalDistance / GetCurrentSpeed() : 0f;
        }
        
        /// <summary>
        /// Inspect and normalize gravity settings.
        /// </summary>
        private void CheckAndFixGravity()
        {
            // Ensure project-wide gravity matches expectations
            Vector3 currentGravity = Physics.gravity;
            Vector3 expectedGravity = new Vector3(0f, -9.81f, 0f); // Default gravity
            
            if (currentGravity != expectedGravity)
            {
                Physics.gravity = expectedGravity;
            }
            
            // Force all rigidbodies to use gravity
            Rigidbody[] allRigidbodies = FindObjectsOfType<Rigidbody>();
            
            foreach (var rb in allRigidbodies)
            {
                if (rb != null && !rb.useGravity)
                {
                    rb.useGravity = true;
                }
            }
        }

        private void ValidateSpawnWeights()
        {
            bool hasInvalidWeights = false;
            for (int i = 0; i < randomItemPrefabs.Count; i++)
            {
                var item = randomItemPrefabs[i];
                
                if (item.spawnWeight <= 0)
                {
                    hasInvalidWeights = true;
                }
            }

            if (hasInvalidWeights)
            {
                // Apply default weight only to invalid entries
                for (int i = 0; i < randomItemPrefabs.Count; i++)
                {
                    if (randomItemPrefabs[i].spawnWeight <= 0)
                    {
                        randomItemPrefabs[i].spawnWeight = 1;
                    }
                }
            }
        }



        public void ActivateConveyor()
        {
            if (isActivated) return;
            isActivated = true;
            spawnedItemCount = 0;
            currentItemCount = 0;
            
            if (spawnOnlyOnCountdownEnd)
            {
                // Spawn the first item immediately; subsequent spawns depend on the countdown event
                SpawnRandomItem();
            }
            else
            {
            spawnCoroutine = StartCoroutine(SpawnItems());
            }
        }

        public void DeactivateConveyor()
        {
            if (!isActivated) return;
            isActivated = false;
            
            if (spawnCoroutine != null)
            {
                StopCoroutine(spawnCoroutine);
                spawnCoroutine = null;
            }
        }

        private IEnumerator SpawnItems()
        {
            while (isActivated)
            {
                // Enforce max item count on the conveyor
                if (currentItemCount < maxItemsOnConveyor)
                {
                    SpawnRandomItem();
                }
                
                yield return new WaitForSeconds(spawnInterval);
            }
        }

        private void SpawnRandomItem()
        {
            GameObject prefab = useWeightedRandom ? GetRandomPrefabByWeight() : GetRandomPrefabSimple();
            if (prefab == null) return;

            Vector3 spawnPosition = GetSpawnPosition();
            // Spawn with configured rotation
            Quaternion rotation = Quaternion.Euler(spawnRotation);
            GameObject newItem = Instantiate(prefab, spawnPosition, rotation);
            Rigidbody rb = newItem.GetComponent<Rigidbody>();
            
            if (rb == null)
            {
                rb = newItem.AddComponent<Rigidbody>();
            }

            // Apply damping to stabilize movement and prevent tumbling
            rb.linearDamping = 0.1f;   // Light linear damping
            rb.angularDamping = 1.0f;  // Strong angular damping

            objectsOnConveyor.Add(rb);
            itemStates[rb] = new ConveyorItemState { startPosition = spawnPosition };
            currentItemCount++;
            spawnedItemCount++; // Track total spawned items
        }

        /// <summary>
        /// Manually spawn an item (used by SpawnCountdownDisplay).
        /// </summary>
        public void TriggerSpawn()
        {
            SpawnRandomItem();
        }

        private GameObject GetRandomPrefabSimple()
        {
            if (randomItemPrefabs.Count == 0) 
            {
                return null;
            }

            int randomIndex = UnityEngine.Random.Range(0, randomItemPrefabs.Count);
            var selectedItem = randomItemPrefabs[randomIndex];
            
            return selectedItem.prefab;
        }

        private GameObject GetRandomPrefabByWeight()
        {
            if (randomItemPrefabs.Count == 0) 
            {
                return null;
            }

            // Sum weights
            int totalWeight = 0;
            foreach (var item in randomItemPrefabs)
            {
                totalWeight += item.spawnWeight;
            }

            if (totalWeight <= 0) 
            {
                return null;
            }

            // Pick based on weighted random
            int randomValue = UnityEngine.Random.Range(1, totalWeight + 1);
            int currentWeight = 0;

            for (int i = 0; i < randomItemPrefabs.Count; i++)
            {
                var item = randomItemPrefabs[i];
                currentWeight += item.spawnWeight;
                
                if (randomValue <= currentWeight)
                {
                    return item.prefab;
                }
            }

            return randomItemPrefabs[randomItemPrefabs.Count - 1].prefab;
        }

        private void Update()
        {
            if (!isActivated) return;

            // Move active items along the conveyor
            MoveObjectsOnConveyor();
            
            // Evaluate item statuses
            CheckObjectStates();
        }


        private void MoveObjectsOnConveyor()
        {
            Vector3 direction = useLocalDirection ? transform.TransformDirection(moveDirection) : moveDirection;
            direction.Normalize();
            
            
            foreach (var rb in objectsOnConveyor.ToList())
            {
                if (rb == null) continue;
                
                ConveyorItemState state = itemStates[rb];
                
                // Skip items currently grabbed by the robotic arm
                if (state.isGrabbedByArm) continue;
                
                // Released items should not move
                if (state.hasBeenReleased) continue;
                
                // Items that reached the pickup point remain stationary
                if (state.hasReachedTriggerPoint) continue;
                
                // Detect if the item has settled inside a container
                bool isInContainer = false;
                Collider[] nearbyColliders = Physics.OverlapSphere(rb.position, 10.0f); // Extended search radius
                
                foreach (Collider col in nearbyColliders)
                {
                    if (col != null && col.gameObject != rb.gameObject) // Ignore self-collisions
                    {
                        float distance = Vector3.Distance(rb.position, col.transform.position);
                        
                        if (col.CompareTag("Container") || (col.transform.parent != null && col.transform.parent.name.Contains("UnderPalet")))
                        {
                            // Confirm the item is really inside the container bounds
                            Bounds containerBounds = col.bounds;
                            bool isInside = containerBounds.Contains(rb.position);
                            if (isInside)
                            {
                                isInContainer = true;
                                break;
                            }
                        }
                    }
                }
                
                if (isInContainer)
                {
                    // Stop motion immediately
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                    
                    // Lock the object by making it kinematic
                    rb.isKinematic = true;
                    
                    // Remove to avoid further conveyor updates
                    if (objectsOnConveyor.Contains(rb))
                    {
                        objectsOnConveyor.Remove(rb);
                        currentItemCount = Mathf.Max(0, currentItemCount - 1);
                    }
                    
                    continue;
                }
                
                // Move the item by setting velocity and eliminating angular motion
                rb.linearVelocity = direction * moveSpeed;
                
                // Ensure no angular velocity to prevent rolling
                rb.angularVelocity = Vector3.zero;
                
                // Freeze rotations for extra stability
                rb.constraints = RigidbodyConstraints.FreezeRotation;
            }
        }

        private void CheckObjectStates()
        {
            Vector3 pickupPos = GetPickupPosition();
            
            foreach (var rb in objectsOnConveyor.ToList())
            {
                if (rb == null) continue;
                
                ConveyorItemState state = itemStates[rb];
                
                // Evaluate pickup trigger
                CheckTriggerPoint(rb, state, pickupPos);
                
                // Evaluate end-of-conveyor condition
                CheckEndPoint(rb);
            }
        }

        private void CheckTriggerPoint(Rigidbody rb, ConveyorItemState state, Vector3 pickupPos)
        {
            if (state.hasReachedTriggerPoint) return;
            if (state.isGrabbedByArm) return;
            
            float distance = Vector3.Distance(rb.position, pickupPos);
            if (distance <= pickupDetectionRadius)
            {
                state.hasReachedTriggerPoint = true;
                
                // Stop motion once it reaches the pickup radius
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                
                // Restore rotation freedom so the arm can interact
                rb.constraints = RigidbodyConstraints.None;
                
                // The robotic arm handles detection automatically once the item is stationary
            }
        }

        private void CheckEndPoint(Rigidbody rb)
        {
            if (!itemStates.ContainsKey(rb)) return;
            ConveyorItemState state = itemStates[rb];

            // Determine if the item reached the end position
            if (!state.hasReachedEndPoint)
            {
                float progress = Vector3.Distance(state.startPosition, rb.position) / totalDistance;
                if (progress >= 1.0f)
                {
                    state.hasReachedEndPoint = true;
                }
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            // Only react to the Conveyor layer
            if (collision.gameObject.layer != LayerMask.NameToLayer("Conveyor"))
            {
                return;
            }

            // Add colliding rigidbodies to conveyor tracking
            Rigidbody rb = collision.gameObject.GetComponent<Rigidbody>();
            if (rb != null && !objectsOnConveyor.Contains(rb))
            {
                // Do not re-add items that were already released
                if (itemStates.ContainsKey(rb))
                {
                    ConveyorItemState state = itemStates[rb];
                    if (state.hasBeenReleased)
                    {
                        // Skip items explicitly marked as released
                        return;
                    }
                }
                
                // Track items that are still active
                objectsOnConveyor.Add(rb);
                currentItemCount++;
            }
        }

        private void OnCollisionExit(Collision collision)
        {
            // Only react to the Conveyor layer
            if (collision.gameObject.layer != LayerMask.NameToLayer("Conveyor"))
            {
                return;
            }

            // Remove items when they leave the conveyor
            Rigidbody rb = collision.gameObject.GetComponent<Rigidbody>();
            if (rb != null && objectsOnConveyor.Contains(rb))
            {
                // Immediately stop motion
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                
                // Restore rotation freedom for normal physics interactions
                rb.constraints = RigidbodyConstraints.None;
                
                // Remove from tracking
                objectsOnConveyor.Remove(rb);
                currentItemCount = Mathf.Max(0, currentItemCount - 1);
                
                // Clear cached state to avoid leaks
                if (itemStates.ContainsKey(rb))
                {
                    itemStates.Remove(rb);
                }
                
                
            }
        }

        /// <summary>
        /// Mark an item as released (invoked by the robotic arm).
        /// </summary>
        public void MarkObjectAsReleased(GameObject obj)
        {
            if (obj == null) return;
            
            Rigidbody rb = obj.GetComponent<Rigidbody>();
            if (rb != null)
            {
                // Stop residual motion
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                
                // Restore rotation freedom for regular physics
                rb.constraints = RigidbodyConstraints.None;
                
                // Remove from conveyor tracking immediately
                if (objectsOnConveyor.Contains(rb))
                {
                    objectsOnConveyor.Remove(rb);
                    currentItemCount = Mathf.Max(0, currentItemCount - 1);
                }
                
                // Clear cached state
                if (itemStates.ContainsKey(rb))
                {
                    itemStates.Remove(rb);
                }
                
            }
        }

        /// <summary>
        /// Flag the item as grabbed by the robotic arm.
        /// </summary>
        public void MarkObjectAsGrabbed(GameObject obj)
        {
            if (obj == null) return;
            
            Rigidbody rb = obj.GetComponent<Rigidbody>();
            if (rb != null && itemStates.ContainsKey(rb))
            {
                ConveyorItemState state = itemStates[rb];
                state.isGrabbedByArm = true;
            }
        }
        

        /// <summary>
        /// Resolve the pickup position used by other systems.
        /// </summary>
        public Vector3 GetPickupPosition()
        {
            // Prefer the assigned pickup transform
            if (pickupPoint != null)
            {
                return pickupPoint.position;
            }
            
            // Fall back to a custom coordinate
            if (useCustomPickupPosition)
            {
                return customPickupPosition;
            }
            
            // Default to the conveyor transform position
            return transform.position;
        }

        /// <summary>
        /// Return the pickup detection radius.
        /// </summary>
        public float GetPickupDetectionRadius()
        {
            return pickupDetectionRadius;
        }

        /// <summary>
        /// Resolve the position used when spawning items.
        /// </summary>
        private Vector3 GetSpawnPosition()
        {
            if (useCustomSpawnPosition)
            {
                return customSpawnPosition;
            }
            
            if (spawnPoint != null)
            {
                return spawnPoint.position;
            }
            
            // Default to the conveyor transform position
            return transform.position;
        }

        private void StopAllObjects()
        {
            foreach (var rb in objectsOnConveyor)
            {
                if (rb != null)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
            }
            objectsOnConveyor.Clear();
            itemStates.Clear();
            currentItemCount = 0;
        }

        private void OnDrawGizmos()
        {
            // Draw a quick reference sphere at the conveyor origin
            Gizmos.color = Color.white;
            Gizmos.DrawWireSphere(transform.position, 0.5f);
            
            // Visualize the conveyor path (starting at current position)
            Vector3 startPos = transform.position;
            Vector3 direction = useLocalDirection ? transform.TransformDirection(moveDirection) : moveDirection;
            direction.Normalize();
            Vector3 endPos = startPos + direction * totalDistance;

            // Draw the travel line
            Gizmos.color = Color.green;
            Gizmos.DrawLine(startPos, endPos);

            // Draw start and end markers
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(startPos, 0.2f);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(endPos, 0.2f);

            // Draw the movement direction
            Gizmos.color = Color.blue;
            Gizmos.DrawRay(transform.position, direction.normalized * 2f);

            // Draw pickup visualization
            Vector3 pickupPos = GetPickupPosition();
            if (pickupPoint != null)
            {
                // Draw pickup point transform radius
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(pickupPos, pickupDetectionRadius);
                Gizmos.DrawLine(pickupPos, pickupPos + Vector3.up * 0.3f);
            }
            else if (useCustomPickupPosition)
            {
                // Draw custom pickup position radius
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(customPickupPosition, pickupDetectionRadius);
            }

            // Draw spawn location
            Vector3 spawnPos = GetSpawnPosition();
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(spawnPos, 0.4f);
            Gizmos.DrawLine(spawnPos, spawnPos + Vector3.up * 0.5f);
        }


        // Reset trigger state so the item can be grabbed again
        public void ResetObjectTriggerState(GameObject obj)
        {
            if (obj == null) return;
            
            Rigidbody rb = obj.GetComponent<Rigidbody>();
            if (rb != null && itemStates.ContainsKey(rb))
            {
                ConveyorItemState state = itemStates[rb];
                state.hasReachedTriggerPoint = false;
                state.isGrabbedByArm = false;
            }
        }







        /// <summary>
        /// Recalculate derived values whenever properties change in the Inspector.
        /// </summary>
        private void OnValidate()
        {
            CalculateMovementTime();
        }

        // Reset spawn counters
        [ContextMenu("Reset Spawn Count")]
        public void ResetSpawnCount()
            {
            spawnedItemCount = 0;
            currentItemCount = 0;
        }

        /// <summary>
        /// Apply a new speed preset and refresh calculated movement times.
        /// </summary>
        /// <param name="speedLevel">Speed preset to apply.</param>
        public void ApplySpeedLevel(SpeedLevel speedLevel)
        {
            currentSpeedLevel = speedLevel;
            CalculateMovementTime();
        }

        // Display movement timing info
        [ContextMenu("Display Movement Time Info")]
        public void DisplayMovementTimeInfo()
        {
            Debug.Log("=== ConveyorBelt Movement Time Info ===");
            Debug.Log($"Total distance: {totalDistance} units");
            Debug.Log("");
            Debug.Log("--- Speed Presets ---");
            Debug.Log($"Fast: {fastSpeed} units/s → Travel time: {fastMovementTime:F2} s");
            Debug.Log($"Medium: {mediumSpeed} units/s → Travel time: {mediumMovementTime:F2} s");
            Debug.Log($"Slow: {slowSpeed} units/s → Travel time: {slowMovementTime:F2} s");
            Debug.Log("");
            Debug.Log($"--- Current Selection: {currentSpeedLevel} ---");
            Debug.Log($"Current speed: {GetCurrentSpeed()} units/s");
            Debug.Log($"Current travel time: {currentMovementTime:F2} s");
            Debug.Log($"Formula: time = distance ÷ speed = {totalDistance} ÷ {GetCurrentSpeed()} = {currentMovementTime:F2}");
            Debug.Log("=== End of Movement Time Info ===");
        }

        // Display conveyor state information
        [ContextMenu("Display Conveyor Info")]
        public void DisplayConveyorInfo()
        {
            Debug.Log("=== Conveyor Belt Info ===");
            Debug.Log($"Spawn interval: {spawnInterval} s");
            Debug.Log($"Spawn only at countdown end: {spawnOnlyOnCountdownEnd}");
            Debug.Log($"Is active: {isActivated}");
            Debug.Log($"Total spawned items: {spawnedItemCount}");
            Debug.Log($"Current item count: {currentItemCount}");
            Debug.Log("=== End of Conveyor Belt Info ===");
        }

    }
}
