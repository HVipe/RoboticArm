using UnityEngine;
using System.Collections;
using System.Collections.Generic;

namespace ConveyorSystem
{
    /// <summary>
    /// Container configuration data for each prefab instance.
    /// </summary>
    [System.Serializable]
    public class ContainerConfig
    {
        [Header("Basic Settings")]
        [Tooltip("Container prefab reference")]
        public GameObject containerPrefab;
        [Tooltip("Spawn rotation in Euler angles")]
        public Vector3 spawnRotation = Vector3.zero;
        
        [Header("Initial Movement Settings")]
        [Tooltip("Enable initial movement")]
        public bool addInitialMovement = true;
        [Tooltip("Initial move distance (units)")]
        public float initialMoveDistance = 6f;
        [Tooltip("Initial move speed (units/sec)")]
        public float initialMoveSpeed = 2f;
        [Tooltip("Initial move direction (1 = forward, -1 = backward)")]
        public float initialMoveDirection = 1f;
        
        [Header("Container Mover Settings")]
        [Tooltip("Enable ContainerMover component")]
        public bool addContainerMover = true;
        [Tooltip("ContainerMover trigger count")]
        public int moverTriggerCount = 5;
        [Tooltip("Delay after trigger count before moving (seconds)")]
        public float moverDelayBeforeMoving = 0f;
        [Tooltip("Container movement distance on the X axis")]
        public float moveX = 0f;
        [Tooltip("Container movement distance on the Y axis")]
        public float moveY = 0f;
        [Tooltip("Container movement distance on the Z axis")]
        public float moveZ = 5f;
        [Tooltip("Container movement speed")]
        public float moveSpeed = 2f;
        [Tooltip("Automatically destroy after moving")]
        public bool autoDestroy = true;
        [Tooltip("Destroy delay (seconds)")]
        public float destroyDelay = 1f;
    }
    
    /// <summary>
    /// Container spawner that triggers when Operation Time ends.
    /// </summary>
    public class NewContainer : MonoBehaviour
    {
        [Header("Container Configurations")]
        [Tooltip("Container configuration list spawned sequentially")]
        public List<ContainerConfig> containerConfigs = new List<ContainerConfig>();
        
        [Header("Trigger Settings")]
        [Tooltip("Number of Operation Time completions required to start a spawn cycle (e.g., 3 = every third time)")]
        public int triggerCount = 1;
        [Tooltip("Delay after Operation Time ends before spawning (seconds)")]
        public float spawnDelay = 0.5f;
        [Tooltip("Delay between containers within a spawn cycle (seconds)")]
        public float intervalBetweenContainers = 1f;
        
        [Header("Spawn Position")]
        [Tooltip("Transform used as the spawn point (falls back to this object when null)")]
        public Transform spawnPoint;
        [Tooltip("Use a custom world-space spawn position")]
        public bool useCustomSpawnPosition = false;
        [Tooltip("Custom spawn position in world coordinates")]
        public Vector3 customSpawnPosition = Vector3.zero;
        
        [Header("References")]
        [Tooltip("Reference to the SpawnCountdownDisplay script")]
        public SpawnCountdownDisplay spawnCountdownDisplay;
        
        [Header("Debug Settings")]
        [Tooltip("Show debug information in the console")]
        public bool showDebugInfo = true;
        [Tooltip("Draw the spawn position in the Scene view")]
        public bool showGizmos = true;
        
        [Header("Statistics")]
        [Tooltip("Number of containers spawned so far")]
        public int spawnedContainerCount = 0;
        [Tooltip("Current count of Operation Time completions")]
        public int currentOperationTimeCount = 0;
        
        // Private fields
        private int operationTimeCounter = 0; // Internal counter
        private bool isSpawningCycle = false; // Is a spawn cycle currently running
        
        private void Start()
        {
            // Auto-resolve SpawnCountdownDisplay reference if missing
            if (spawnCountdownDisplay == null)
            {
                spawnCountdownDisplay = FindFirstObjectByType<SpawnCountdownDisplay>();
                if (spawnCountdownDisplay == null)
                {
                    Debug.LogError("NewContainer: SpawnCountdownDisplay component not found!");
                    return;
                }
            }
            
            // Subscribe to Operation Time end event
            SpawnCountdownDisplay.OnOperationTimeEnded += OnOperationTimeEnded;
            
            if (showDebugInfo)
            {
                Debug.Log("NewContainer: Subscribed to Operation Time ended event");
            }
        }
        
        private void OnDestroy()
        {
            // Unsubscribe from the event
            SpawnCountdownDisplay.OnOperationTimeEnded -= OnOperationTimeEnded;
        }
        
        /// <summary>
        /// Callback invoked when Operation Time ends.
        /// </summary>
        private void OnOperationTimeEnded()
        {
            // Skip if a spawn cycle is already active
            if (isSpawningCycle)
            {
                if (showDebugInfo)
                {
                    Debug.Log("NewContainer: Spawn cycle already running, skipping Operation Time");
                }
                return;
            }
            
            // Update counters
            operationTimeCounter++;
            currentOperationTimeCount = operationTimeCounter;
            
            if (showDebugInfo)
            {
                Debug.Log($"NewContainer: Operation Time completions: {operationTimeCounter}/{triggerCount}");
            }
            
            // Check trigger threshold
            if (operationTimeCounter >= triggerCount)
            {
                if (showDebugInfo)
                {
                    Debug.Log($"NewContainer: Trigger threshold {triggerCount} reached. Starting spawn cycle in {spawnDelay} seconds.");
                }
                
                // Begin spawn cycle
                StartCoroutine(SpawnCycle());
                
                // Reset counters
                operationTimeCounter = 0;
                currentOperationTimeCount = 0;
            }
        }
        
        /// <summary>
        /// Spawn cycle coroutine that instantiates each configured container.
        /// </summary>
        private System.Collections.IEnumerator SpawnCycle()
        {
            isSpawningCycle = true;
            
            // Wait for the initial delay
            yield return new WaitForSeconds(spawnDelay);
            
            if (showDebugInfo)
            {
                Debug.Log($"NewContainer: Starting spawn cycle. Spawning {containerConfigs.Count} containers with {intervalBetweenContainers} second intervals.");
            }
            
            // Spawn all configured containers sequentially
            for (int i = 0; i < containerConfigs.Count; i++)
            {
                SpawnContainerByIndex(i);
                
                // Wait between spawns unless this is the last container
                if (i < containerConfigs.Count - 1)
                {
                    yield return new WaitForSeconds(intervalBetweenContainers);
                }
            }
            
            if (showDebugInfo)
            {
                Debug.Log("NewContainer: Spawn cycle complete");
            }
            
            isSpawningCycle = false;
        }
        
        /// <summary>
        /// Spawn a container by configuration index.
        /// </summary>
        private void SpawnContainerByIndex(int configIndex)
        {
            // Validate configuration list
            if (containerConfigs == null || containerConfigs.Count == 0)
            {
                Debug.LogError("NewContainer: Container configuration list is empty. Add at least one configuration in the Inspector.");
                return;
            }
            
            // Validate index
            if (configIndex < 0 || configIndex >= containerConfigs.Count)
            {
                Debug.LogError($"NewContainer: Config index {configIndex} is out of range (0-{containerConfigs.Count - 1}).");
                return;
            }
            
            // Get configuration
            ContainerConfig config = containerConfigs[configIndex];
            
            if (config == null || config.containerPrefab == null)
            {
                Debug.LogError($"NewContainer: Config {configIndex} or its prefab is missing. Cannot spawn.");
                return;
            }
            
            // Determine spawn position
            Vector3 spawnPos = GetSpawnPosition();
            
            // Determine spawn rotation (use config rotation)
            Quaternion spawnRot = Quaternion.Euler(config.spawnRotation);
            
            // Instantiate container
            GameObject container = Instantiate(config.containerPrefab, spawnPos, spawnRot);
            container.name = $"{config.containerPrefab.name}_{spawnedContainerCount + 1}";
            
            // Update stats
            spawnedContainerCount++;
            
            if (showDebugInfo)
            {
                Debug.Log($"NewContainer: Spawned container '{container.name}' at {spawnPos} using config index {configIndex}.");
            }
            
            ContainerMover mover = null;
            
            // Automatically add ContainerMover when enabled
            if (config.addContainerMover)
            {
                mover = container.GetComponent<ContainerMover>();
                if (mover == null)
                {
                    mover = container.AddComponent<ContainerMover>();
                    
                    if (showDebugInfo)
                    {
                        Debug.Log($"NewContainer: Added ContainerMover component to '{container.name}'.");
                    }
                }
                
                // Apply ContainerMover settings from configuration
                mover.triggerCount = config.moverTriggerCount;
                mover.delayBeforeMoving = config.moverDelayBeforeMoving;
                mover.moveX = config.moveX;
                mover.moveY = config.moveY;
                mover.moveZ = config.moveZ;
                mover.moveSpeed = config.moveSpeed;
                mover.autoDestroyAfterMove = config.autoDestroy;
                mover.destroyDelay = config.destroyDelay;
                
                // Disable the mover until initial movement finishes
                if (config.addInitialMovement)
                {
                    mover.enabled = false;
                    if (showDebugInfo)
                    {
                        Debug.Log("NewContainer: ContainerMover configured but temporarily disabled until initial movement completes.");
                    }
                }
                else if (showDebugInfo)
                {
                    Debug.Log($"NewContainer: ContainerMover settings - triggers:{config.moverTriggerCount}, move:({config.moveX},{config.moveY},{config.moveZ}), speed:{config.moveSpeed}, autoDestroy:{config.autoDestroy}");
                }
            }
            
            // Automatically add ContainerInitialMovement when enabled
            if (config.addInitialMovement)
            {
                ContainerInitialMovement initialMovement = container.GetComponent<ContainerInitialMovement>();
                if (initialMovement == null)
                {
                    initialMovement = container.AddComponent<ContainerInitialMovement>();
                    
                    if (showDebugInfo)
                    {
                        Debug.Log($"NewContainer: Added ContainerInitialMovement component to '{container.name}'.");
                    }
                }
                
                // Apply ContainerInitialMovement settings from configuration
                initialMovement.moveSpeed = config.initialMoveSpeed;
                initialMovement.moveDistance = config.initialMoveDistance;
                initialMovement.moveDirection = config.initialMoveDirection;
                initialMovement.containerMover = mover;
                initialMovement.enableContainerMoverAfterMovement = (mover != null);
                initialMovement.showDebugInfo = showDebugInfo;
                
                // Calculate expected duration for logging
                float calculatedDuration = config.initialMoveDistance / config.initialMoveSpeed;
                
                if (showDebugInfo)
                {
                    Debug.Log($"NewContainer: ContainerInitialMovement settings - distance:{config.initialMoveDistance}, speed:{config.initialMoveSpeed}, direction:{(config.initialMoveDirection > 0 ? "forward" : "backward")}");
                    Debug.Log($"NewContainer: Container '{container.name}' will perform initial movement first (estimated duration: {calculatedDuration:F2}s) before enabling ContainerMover.");
                }
            }
        }
        
        /// <summary>
        /// Trigger a full spawn cycle manually for testing purposes.
        /// </summary>
        [ContextMenu("Manual Spawn Cycle")]
        public void ManualSpawnCycle()
        {
            if (!isSpawningCycle)
            {
                StartCoroutine(SpawnCycle());
            }
            else
            {
                Debug.LogWarning("NewContainer: Spawn cycle already running. Cannot trigger again.");
            }
        }
        
        /// <summary>
        /// Determine the spawn position.
        /// </summary>
        private Vector3 GetSpawnPosition()
        {
            if (useCustomSpawnPosition)
            {
                return customSpawnPosition;
            }
            else if (spawnPoint != null)
            {
                return spawnPoint.position;
            }
            else
            {
                return transform.position;
            }
        }
        
        /// <summary>
        /// Reset internal statistics.
        /// </summary>
        [ContextMenu("Reset Statistics")]
        public void ResetStats()
        {
            spawnedContainerCount = 0;
            operationTimeCounter = 0;
            currentOperationTimeCount = 0;
            isSpawningCycle = false;
            if (showDebugInfo)
            {
                Debug.Log("NewContainer: Statistics reset.");
            }
        }
        
        /// <summary>
        /// Print detailed information to the console.
        /// </summary>
        [ContextMenu("Show Detailed Info")]
        public void DisplayInfo()
        {
            Debug.Log("=== NewContainer Details ===");
            Debug.Log($"Container configurations: {(containerConfigs != null ? containerConfigs.Count : 0)}");
            Debug.Log("Spawn mode: sequentially spawn every configuration each cycle");
            Debug.Log($"Trigger setting: every {triggerCount} Operation Time completions triggers one cycle");
            Debug.Log($"Current progress: {currentOperationTimeCount}/{triggerCount}");
            Debug.Log($"Spawn position: {GetSpawnPosition()}");
            Debug.Log($"Initial delay: {spawnDelay} s");
            Debug.Log($"Interval between containers: {intervalBetweenContainers} s");
            Debug.Log($"Containers spawned: {spawnedContainerCount}");
            Debug.Log($"Spawn cycle running: {isSpawningCycle}");
            
            if (containerConfigs != null && containerConfigs.Count > 0)
            {
                Debug.Log("\n--- Container configuration list (spawn order per cycle) ---");
                float totalCycleTime = spawnDelay;
                for (int i = 0; i < containerConfigs.Count; i++)
                {
                    var config = containerConfigs[i];
                    float spawnTime = spawnDelay + (i * intervalBetweenContainers);
                    float calculatedDuration = config.addInitialMovement ? (config.initialMoveDistance / config.initialMoveSpeed) : 0f;
                    
                    Debug.Log($"Config {i}: {(config.containerPrefab != null ? config.containerPrefab.name : "Prefab not assigned")} → spawns {spawnTime}s after cycle start");
                    Debug.Log($"  - Initial movement: {config.addInitialMovement} (distance:{config.initialMoveDistance}, speed:{config.initialMoveSpeed}, duration:{calculatedDuration:F2}s)");
                    Debug.Log($"  - ContainerMover: {config.addContainerMover} (move:{config.moveX},{config.moveY},{config.moveZ}, speed:{config.moveSpeed})");
                    
                    if (i < containerConfigs.Count - 1)
                    {
                        totalCycleTime += intervalBetweenContainers;
                    }
                }
                Debug.Log($"\nTotal spawn cycle duration: {totalCycleTime} seconds");
            }
            Debug.Log("============================");
        }
        
        /// <summary>
        /// Draw gizmos in the Scene view for debugging.
        /// </summary>
        private void OnDrawGizmosSelected()
        {
            if (!showGizmos) return;
            
            // Determine spawn position
            Vector3 spawnPos = GetSpawnPosition();
            
            // Draw spawn position markers
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(spawnPos, 0.3f);
            Gizmos.DrawLine(spawnPos + Vector3.up * 0.5f, spawnPos - Vector3.up * 0.5f);
            Gizmos.DrawLine(spawnPos + Vector3.right * 0.5f, spawnPos - Vector3.right * 0.5f);
            Gizmos.DrawLine(spawnPos + Vector3.forward * 0.5f, spawnPos - Vector3.forward * 0.5f);
            
            // Draw label (editor only)
            #if UNITY_EDITOR
            UnityEditor.Handles.Label(spawnPos + Vector3.up * 0.8f, "Spawn Point", new GUIStyle()
            {
                normal = new GUIStyleState() { textColor = Color.green },
                fontSize = 12,
                fontStyle = FontStyle.Bold
            });
            #endif
        }
    }
}
