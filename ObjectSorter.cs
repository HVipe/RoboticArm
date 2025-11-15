using UnityEngine;
using System.Collections.Generic;

namespace ConveyorSystem
{
    [System.Serializable]
    public class SpecialCollisionRule
    {
        [Header("Target Tag")]
        [Tooltip("Tag of the specific target object")]
        public string targetTag;
        
        [Header("Handling Mode")]
        [Tooltip("How to handle this type of collision")]
        public SpecialHandlingType handlingType;
        
        [Header("Count Settings")]
        [Tooltip("Whether to include this collision in error statistics")]
        public bool countCollision = true;
        
        [Header("Destruction")]
        [Tooltip("Whether to trigger destruction logic for the object")]
        public bool triggerDestruction = false;
        
        [Header("Count Type")]
        [Tooltip("If counted, should it be considered correct or wrong")]
        public CollisionCountType countType = CollisionCountType.Correct;
    }

    public enum SpecialHandlingType
    {
        CountOnly,      // Count but do not destroy
        CountAndDestroy, // Count and destroy (default)
        Ignore          // Skip entirely
    }

    public enum CollisionCountType
    {
        Correct,        // Count as a correct classification
        Wrong,          // Count as a wrong classification
        Neutral         // Do not include in statistics
    }

    [System.Serializable]
    public class ObjectClassification
    {
        [Header("Object A Tag")]
        public string objectATag;
        
        [Header("Correct Target Tags")]
        [Tooltip("If object A collides with objects that have these tags, it is correct")]
        public List<string> correctTargetTags = new List<string>();
        
        [Header("Wrong Target Tags")]
        [Tooltip("If object A collides with objects that have these tags, it is wrong")]
        public List<string> wrongTargetTags = new List<string>();
        
        [Header("Special Rules")]
        [Tooltip("Special handling for specific tag combinations")]
        public List<SpecialCollisionRule> specialRules = new List<SpecialCollisionRule>();
        
        [Header("Display Name")]
        public string displayName;
    }

    public class ObjectSorter : MonoBehaviour
    {
        [Header("Object Classification Settings")]
        [Tooltip("Map object A tags to their correct and wrong target tags")]
        public List<ObjectClassification> objectClassifications = new List<ObjectClassification>();

        [Header("Statistics")]
        [SerializeField, HideInInspector] private int sortedCorrectlyCount = 0;
        [SerializeField, HideInInspector] private int sortedWrongCount = 0;
        [SerializeField, HideInInspector] private float errorRate = 0f;

        [Header("Debug")]
        [Tooltip("Print detailed classification information to the Console")]
        public bool showDebugInfo = true;

        [Header("Retention Settings")]
        [Tooltip("Keep sorted objects instead of destroying them")]
        public bool keepSortedObjects = true;
        
        [Header("Bounds Detection")]
        [Tooltip("Use bounds detection so objects count as sorted when inside a container volume")]
        public bool enableBoundsDetection = true;
        
        [Tooltip("Draw container bounds in the Scene view for debugging")]
        public bool showContainerBounds = true;

        // Public getters for other scripts
        public int SortedCorrectlyCount => sortedCorrectlyCount;
        public int SortedWrongCount => sortedWrongCount;
        public float ErrorRate => errorRate;

        // Static event for external collision reports
        public static event System.Action<GameObject, GameObject> OnObjectCollision;
        
        // Track sorted objects to prevent duplicate counts
        private HashSet<GameObject> sortedObjects = new HashSet<GameObject>();
        
        // Static helper for other scripts to report collisions
        public static void ReportCollision(GameObject objectA, GameObject objectB)
        {
            OnObjectCollision?.Invoke(objectA, objectB);
        }

        private void Start()
        {
            // Validate configuration data
            ValidateConfiguration();
            
            if (showDebugInfo)
            {
                Debug.Log("[ObjectSorter] Object classification system started");
                Debug.Log($"[ObjectSorter] Configured classifications: {objectClassifications.Count}");
                Debug.Log("[ObjectSorter] Using event-driven workflow; waiting for collision reports...");
            }
        }

        private void OnEnable()
        {
            // Subscribe to collision events
            OnObjectCollision += ProcessCollision;
        }

        private void OnDisable()
        {
            // Unsubscribe from collision events
            OnObjectCollision -= ProcessCollision;
        }

        private void ValidateConfiguration()
        {
            // Ensure objectA tags are not duplicated
            HashSet<string> objectATags = new HashSet<string>();
            foreach (var classification in objectClassifications)
            {
                if (string.IsNullOrEmpty(classification.objectATag))
                {
                    Debug.LogWarning("[ObjectSorter] Found an empty objectATag configuration");
                    continue;
                }

                if (objectATags.Contains(classification.objectATag))
                {
                    Debug.LogWarning($"[ObjectSorter] Duplicate objectATag detected: {classification.objectATag}");
                }
                else
                {
                    objectATags.Add(classification.objectATag);
                }

                // Validate correct target tags list
                if (classification.correctTargetTags == null || classification.correctTargetTags.Count == 0)
                {
                    Debug.LogWarning($"[ObjectSorter] objectATag '{classification.objectATag}' has an empty correctTargetTags list");
                }

                // Validate wrong target tags list
                if (classification.wrongTargetTags == null || classification.wrongTargetTags.Count == 0)
                {
                    Debug.LogWarning($"[ObjectSorter] objectATag '{classification.objectATag}' has an empty wrongTargetTags list");
                }
            }
        }

        private void ProcessCollision(GameObject objectA, GameObject objectB)
        {
            if (objectA == null || objectB == null) return;

            string objectATag = objectA.tag;
            string objectBTag = objectB.tag;
            
            // Find classification for this object tag
            ObjectClassification classification = FindObjectClassification(objectATag);
            if (classification == null)
            {
                // Not tracked by this sorter
                return;
            }
            
            // Prevent duplicate classification
            if (sortedObjects.Contains(objectA))
            {
                // 🆕 Check whether the classification state needs to flip (wrong <-> correct)
                SortableObject sortable = objectA.GetComponent<SortableObject>();
                if (sortable != null && sortable.IsSorted)
                {
                    // Determine the desired classification state
                    bool shouldBeCorrect = DetermineIfCorrect(objectA, objectB, classification);
                    
                    // Flip counts if the state changed
                    if (shouldBeCorrect != sortable.IsCorrectlySorted)
                    {
                        if (showDebugInfo)
                        {
                            Debug.Log($"[ObjectSorter] 🔄 {objectA.name} classification changed:");
                            Debug.Log($"  - Previous: {(sortable.IsCorrectlySorted ? "Correct" : "Wrong")}");
                            Debug.Log($"  - Current: {(shouldBeCorrect ? "Correct" : "Wrong")}");
                        }
                        
                        // Adjust counters
                        if (sortable.IsCorrectlySorted)
                        {
                            // Correct -> wrong
                            sortedCorrectlyCount--;
                            sortedWrongCount++;
                        }
                        else
                        {
                            // Wrong -> correct
                            sortedWrongCount--;
                            sortedCorrectlyCount++;
                        }
                        
                        // Update object state
                        sortable.SetSorted(true, shouldBeCorrect);
                        UpdateErrorRate();
                        
                        if (showDebugInfo)
                        {
                            Debug.Log($"[ObjectSorter] 📊 Totals updated - Correct: {sortedCorrectlyCount}, Wrong: {sortedWrongCount}");
                        }
                    }
                    else
                    {
                        if (showDebugInfo)
                        {
                            Debug.Log($"[ObjectSorter] ⚠️ {objectA.name} already classified with no change; skipping");
                        }
                    }
                }
                else
                {
                    if (showDebugInfo)
                    {
                        Debug.Log($"[ObjectSorter] ⚠️ {objectA.name} already recorded; skipping duplicate count");
                    }
                }
                return;
            }

            // Process special collision rules first
            SpecialCollisionRule specialRule = FindSpecialRule(classification, objectBTag);
            if (specialRule != null)
            {
                ProcessSpecialCollision(objectA, objectB, classification, specialRule);
                return;
            }

            // 🆕 Prefer bounds detection when it is enabled
            if (enableBoundsDetection)
            {
                // Correct container bounds
                if (IsPhysicallyInsideCorrectContainer(objectA, classification))
                {
                    ProcessCorrectClassification(objectA, objectB, classification);
                    return;
                }
                
                // Wrong container bounds
                if (IsPhysicallyInsideWrongContainer(objectA, classification))
                {
                    ProcessWrongClassification(objectA, objectB, classification);
                    return;
                }
            }

            // Direct contact: correct target list
            if (classification.correctTargetTags.Contains(objectBTag))
            {
                ProcessCorrectClassification(objectA, objectB, classification);
            }
            else if (classification.wrongTargetTags.Contains(objectBTag))
            {
                ProcessWrongClassification(objectA, objectB, classification);
            }
            else
            {
                if (showDebugInfo)
                {
                    Debug.Log($"[ObjectSorter] ⚪ Ignored: {classification.displayName} (Tag: {objectATag}) -> {objectB.name} (Tag: {objectBTag}) not listed");
                }
            }
        }

        private ObjectClassification FindObjectClassification(string objectATag)
        {
            foreach (var classification in objectClassifications)
            {
                if (classification.objectATag == objectATag)
                {
                    return classification;
                }
            }
            return null;
        }

        /// <summary>
        /// Lookup a matching special collision rule.
        /// </summary>
        private SpecialCollisionRule FindSpecialRule(ObjectClassification classification, string objectBTag)
        {
            if (classification.specialRules == null || classification.specialRules.Count == 0)
            {
                return null;
            }

            foreach (var rule in classification.specialRules)
            {
                if (!string.IsNullOrEmpty(rule.targetTag) && rule.targetTag == objectBTag)
                {
                    return rule;
                }
            }

            return null;
        }

        /// <summary>
        /// Process a special collision rule.
        /// </summary>
        private void ProcessSpecialCollision(GameObject objectA, GameObject objectB, ObjectClassification classification, SpecialCollisionRule rule)
        {
            if (showDebugInfo)
            {
                Debug.Log($"[ObjectSorter] ⭐ Special rule: {classification.displayName} (Tag: {classification.objectATag}) -> {objectB.name} (Tag: {rule.targetTag})");
                Debug.Log($"[ObjectSorter]   Handling: {rule.handlingType}");
                Debug.Log($"[ObjectSorter]   Count collision: {rule.countCollision}");
                Debug.Log($"[ObjectSorter]   Trigger destruction: {rule.triggerDestruction}");
            }

            // Handle counters
            if (rule.countCollision)
            {
                switch (rule.countType)
                {
                    case CollisionCountType.Correct:
                        ProcessCorrectClassification(objectA, objectB, classification);
                        break;
                    case CollisionCountType.Wrong:
                        ProcessWrongClassification(objectA, objectB, classification);
                        break;
                    case CollisionCountType.Neutral:
                        if (showDebugInfo)
                        {
                            Debug.Log("[ObjectSorter] ⚪ Neutral collision; not counted");
                        }
                        break;
                }
            }

            // Handle destruction
            if (rule.triggerDestruction && rule.handlingType != SpecialHandlingType.CountOnly)
            {
                if (showDebugInfo)
                {
                    Debug.Log($"[ObjectSorter] 💥 Special rule triggered destruction: {objectA.name}");
                }
                Destroy(objectA);
            }
        }

        private void ProcessCorrectClassification(GameObject objectA, GameObject objectB, ObjectClassification classification)
        {
            sortedCorrectlyCount++;
            if (showDebugInfo)
            {
                Debug.Log($"[ObjectSorter] ✅ Correct: {classification.displayName} (Tag: {classification.objectATag}) -> Target: {objectB.name} (Tag: {objectB.tag})");
            }

            // Mark object as sorted
            MarkObjectAsSorted(objectA, true);
            UpdateErrorRate();
        }

        private void ProcessWrongClassification(GameObject objectA, GameObject objectB, ObjectClassification classification)
        {
            sortedWrongCount++;
            if (showDebugInfo)
            {
                Debug.Log($"[ObjectSorter] ❌ Wrong: {classification.displayName} (Tag: {classification.objectATag}) -> Target: {objectB.name} (Tag: {objectB.tag})");
            }

            MarkObjectAsSorted(objectA, false);
            UpdateErrorRate();
        }

        private void UpdateErrorRate()
        {
            int totalSorted = sortedCorrectlyCount + sortedWrongCount;
            if (totalSorted > 0)
            {
                errorRate = (float)sortedWrongCount / totalSorted;
            }
            else
            {
                errorRate = 0f;
            }

            if (showDebugInfo)
            {
                Debug.Log($"[ObjectSorter] 📊 Totals - Correct: {sortedCorrectlyCount}, Wrong: {sortedWrongCount}, Error rate: {errorRate:P1}");
            }
        }

        private void MarkObjectAsSorted(GameObject objectA, bool isCorrect)
        {
            // Track the object to avoid double counting
            sortedObjects.Add(objectA);
            
            // Destroy or keep the object depending on settings
            if (!keepSortedObjects)
            {
                Destroy(objectA);
            }
            else
            {
                // Keep the object and mark it as sorted
                var sortableComponent = objectA.GetComponent<SortableObject>();
                if (sortableComponent == null)
                {
                    sortableComponent = objectA.AddComponent<SortableObject>();
                }
                sortableComponent.SetSorted(true, isCorrect);
                
                if (showDebugInfo)
                {
                    Debug.Log($"[ObjectSorter] {objectA.name} marked as sorted and kept in the scene");
                }
            }
        }
        
        /// <summary>
        /// Clear the set of sorted objects.
        /// </summary>
        [ContextMenu("Reset Sorted Objects")]
        public void ResetSortedObjects()
        {
            sortedObjects.Clear();
            if (showDebugInfo)
            {
                Debug.Log("[ObjectSorter] Sorted objects set cleared");
            }
        }
        
        /// <summary>
        /// Remove an object from the sorted set (used by reclaim systems).
        /// </summary>
        public void RemoveFromSortedObjects(GameObject obj)
        {
            if (obj != null && sortedObjects.Contains(obj))
            {
                sortedObjects.Remove(obj);
                
                if (showDebugInfo)
                {
                    Debug.Log($"[ObjectSorter] Removed from sorted set: {obj.name}");
                }
            }
        }

        // Public API: reset statistics
        [ContextMenu("Reset Statistics")]
        public void ResetStatistics()
        {
            sortedCorrectlyCount = 0;
            sortedWrongCount = 0;
            errorRate = 0f;
            
            if (showDebugInfo)
            {
                Debug.Log("[ObjectSorter] Statistics reset");
            }
        }

        // Public API: formatted statistics string
        public string GetStatisticsString()
        {
            int totalSorted = sortedCorrectlyCount + sortedWrongCount;
            return $"Correct: {sortedCorrectlyCount}, Wrong: {sortedWrongCount}, Total: {totalSorted}, Error rate: {errorRate:P1}";
        }

        // Public API: add a correct count manually (testing helper)
        [ContextMenu("Add Correct Sort (Manual)")]
        public void ManuallyAddCorrectSort()
        {
            sortedCorrectlyCount++;
            UpdateErrorRate();
            Debug.Log($"[ObjectSorter] Manually incremented correct count. Stats: {GetStatisticsString()}");
        }

        // Public API: add a wrong count manually (testing helper)
        [ContextMenu("Add Wrong Sort (Manual)")]
        public void ManuallyAddWrongSort()
        {
            sortedWrongCount++;
            UpdateErrorRate();
            Debug.Log($"[ObjectSorter] Manually incremented wrong count. Stats: {GetStatisticsString()}");
        }

        /// <summary>
        /// Decrease the correct count (invoked when an object is picked up).
        /// </summary>
        /// <param name="obj">The picked object</param>
        public void DecreaseCorrectCount(GameObject obj)
        {
            sortedCorrectlyCount = Mathf.Max(0, sortedCorrectlyCount - 1);
            UpdateErrorRate();
            
            if (showDebugInfo)
            {
                Debug.Log($"[ObjectSorter] Decreased correct count. Stats: {GetStatisticsString()}");
            }
        }

        /// <summary>
        /// Decrease the wrong count (invoked when an object is picked up).
        /// </summary>
        /// <param name="obj">The picked object</param>
        public void DecreaseWrongCount(GameObject obj)
        {
            sortedWrongCount = Mathf.Max(0, sortedWrongCount - 1);
            UpdateErrorRate();
            
            if (showDebugInfo)
            {
                Debug.Log($"[ObjectSorter] Decreased wrong count. Stats: {GetStatisticsString()}");
            }
        }

        /// <summary>
        /// Decrement counts based on the object's tag and its source container tag.
        /// </summary>
        /// <param name="obj">The picked object</param>
        /// <param name="containerTag">Tag of the source container</param>
        public void DecreaseCountByClassification(GameObject obj, string containerTag)
        {
            if (obj == null) 
            {
                Debug.LogWarning("[ObjectSorter] DecreaseCountByClassification: object is null");
                return;
            }
            
            string objectTag = obj.tag;
            
            Debug.Log($"[ObjectSorter] DecreaseCountByClassification: Object '{obj.name}' (Tag: {objectTag}), container tag: {containerTag}");
            
            // Lookup classification data
            ObjectClassification classification = FindObjectClassification(objectTag);
            if (classification == null)
            {
                Debug.LogWarning($"[ObjectSorter] No classification found for object tag '{objectTag}'");
                return;
            }
            
            Debug.Log($"[ObjectSorter] Classification found: Correct tags [{string.Join(", ", classification.correctTargetTags)}], Wrong tags [{string.Join(", ", classification.wrongTargetTags)}]");
            
            // Determine correct versus wrong
            if (classification.correctTargetTags.Contains(containerTag))
            {
                Debug.Log($"[ObjectSorter] Detected correct classification: {objectTag} -> {containerTag}");
                DecreaseCorrectCount(obj);
            }
            else if (classification.wrongTargetTags.Contains(containerTag))
            {
                Debug.Log($"[ObjectSorter] Detected wrong classification: {objectTag} -> {containerTag}");
                DecreaseWrongCount(obj);
            }
            else
            {
                Debug.LogWarning($"[ObjectSorter] Container tag '{containerTag}' is not listed for object '{objectTag}'");
                Debug.LogWarning($"[ObjectSorter] Correct tags: [{string.Join(", ", classification.correctTargetTags)}]");
                Debug.LogWarning($"[ObjectSorter] Wrong tags: [{string.Join(", ", classification.wrongTargetTags)}]");
                Debug.LogWarning("[ObjectSorter] Verify your ObjectSorter Inspector configuration!");
                return;
            }
            
            UpdateErrorRate();
        }
        

        /// <summary>
        /// Increment counts based on the object's tag and its destination container tag.
        /// </summary>
        /// <param name="obj">The released object</param>
        /// <param name="containerTag">Tag of the destination container</param>
        public void IncreaseCountByClassification(GameObject obj, string containerTag)
        {
            if (obj == null) 
            {
                Debug.LogWarning("[ObjectSorter] IncreaseCountByClassification: object is null");
                return;
            }
            
            string objectTag = obj.tag;
            
            Debug.Log($"[ObjectSorter] IncreaseCountByClassification: Object '{obj.name}' (Tag: {objectTag}), container tag: {containerTag}");
            
            // Lookup classification data
            ObjectClassification classification = FindObjectClassification(objectTag);
            if (classification == null)
            {
                Debug.LogWarning($"[ObjectSorter] No classification found for object tag '{objectTag}'");
                return;
            }
            
            Debug.Log($"[ObjectSorter] Classification found: Correct tags [{string.Join(", ", classification.correctTargetTags)}], Wrong tags [{string.Join(", ", classification.wrongTargetTags)}]");
            
            // Determine correct versus wrong
            if (classification.correctTargetTags.Contains(containerTag))
            {
                Debug.Log($"[ObjectSorter] Detected correct classification: {objectTag} -> {containerTag}");
                sortedCorrectlyCount++;
            }
            else if (classification.wrongTargetTags.Contains(containerTag))
            {
                Debug.Log($"[ObjectSorter] Detected wrong classification: {objectTag} -> {containerTag}");
                sortedWrongCount++;
            }
            else
            {
                Debug.LogWarning($"[ObjectSorter] Container tag '{containerTag}' is not listed for object '{objectTag}'");
                Debug.LogWarning($"[ObjectSorter] Correct tags: [{string.Join(", ", classification.correctTargetTags)}]");
                Debug.LogWarning($"[ObjectSorter] Wrong tags: [{string.Join(", ", classification.wrongTargetTags)}]");
                Debug.LogWarning("[ObjectSorter] Verify your ObjectSorter Inspector configuration!");
                return;
            }
            
            UpdateErrorRate();
        }

        /// <summary>
        /// Determine whether the object should currently be classified as correct or wrong.
        /// </summary>
        private bool DetermineIfCorrect(GameObject objectA, GameObject objectB, ObjectClassification classification)
        {
            string objectBTag = objectB.tag;
            
            // 🆕 Prefer bounds detection when enabled
            if (enableBoundsDetection)
            {
                // Correct container bounds
                if (IsPhysicallyInsideCorrectContainer(objectA, classification))
                {
                    return true;
                }
                
                // Wrong container bounds
                if (IsPhysicallyInsideWrongContainer(objectA, classification))
                {
                    return false;
                }
            }
            
            // Direct contact fallback
            if (classification.correctTargetTags.Contains(objectBTag))
            {
                return true;
            }
            else if (classification.wrongTargetTags.Contains(objectBTag))
            {
                return false;
            }
            
            // Unable to determine; keep current state
            SortableObject sortable = objectA.GetComponent<SortableObject>();
            if (sortable != null)
            {
                return sortable.IsCorrectlySorted;
            }
            
            return false;
        }
        
        /// <summary>
        /// Bounds-based check for correct containers.
        /// </summary>
        private bool IsPhysicallyInsideCorrectContainer(GameObject obj, ObjectClassification classification)
        {
            if (classification == null || classification.correctTargetTags.Count == 0)
            {
                return false;
            }
            
            foreach (string containerTag in classification.correctTargetTags)
            {
                GameObject[] containers = GameObject.FindGameObjectsWithTag(containerTag);
                
                foreach (GameObject container in containers)
                {
                    Bounds containerBounds = GetCombinedBounds(container);
                    containerBounds.Expand(-0.1f);  // Slightly shrink to avoid edge cases
                    
                    if (containerBounds.Contains(obj.transform.position))
                    {
                        if (showDebugInfo)
                        {
                            Debug.Log($"[ObjectSorter] 📦 {obj.name} inside correct container {container.name} bounds");
                            Debug.Log($"  - Object position: {obj.transform.position}");
                            Debug.Log($"  - Container bounds: center={containerBounds.center}, size={containerBounds.size}");
                        }
                        return true;
                    }
                }
            }
            
            return false;
        }
        
        /// <summary>
        /// Bounds-based check for wrong containers.
        /// </summary>
        private bool IsPhysicallyInsideWrongContainer(GameObject obj, ObjectClassification classification)
        {
            if (classification == null || classification.wrongTargetTags == null || classification.wrongTargetTags.Count == 0)
            {
                return false;
            }
            
            foreach (string containerTag in classification.wrongTargetTags)
            {
                GameObject[] containers = GameObject.FindGameObjectsWithTag(containerTag);
                
                foreach (GameObject container in containers)
                {
                    Bounds containerBounds = GetCombinedBounds(container);
                    containerBounds.Expand(-0.1f);  // Slightly shrink to avoid edge cases
                    
                    if (containerBounds.Contains(obj.transform.position))
                    {
                        if (showDebugInfo)
                        {
                            Debug.Log($"[ObjectSorter] 📦 {obj.name} inside wrong container {container.name} bounds");
                            Debug.Log($"  - Object position: {obj.transform.position}");
                            Debug.Log($"  - Container bounds: center={containerBounds.center}, size={containerBounds.size}");
                        }
                        return true;
                    }
                }
            }
            
            return false;
        }
        
        /// <summary>
        /// Calculate combined bounds for a container (aggregate child colliders/renderers).
        /// </summary>
        private Bounds GetCombinedBounds(GameObject container)
        {
            Collider[] colliders = container.GetComponentsInChildren<Collider>();
            
            // Fallback to renderers when no colliders exist
            if (colliders.Length == 0)
            {
                Renderer[] renderers = container.GetComponentsInChildren<Renderer>();
                if (renderers.Length > 0)
                {
                    Bounds bounds = renderers[0].bounds;
                    for (int i = 1; i < renderers.Length; i++)
                    {
                        bounds.Encapsulate(renderers[i].bounds);
                    }
                    return bounds;
                }
                
                // No colliders or renderers; return a default bound
                return new Bounds(container.transform.position, Vector3.one);
            }
            
            // Combine all non-trigger collider bounds
            Bounds combinedBounds = colliders[0].bounds;
            for (int i = 1; i < colliders.Length; i++)
            {
                if (!colliders[i].isTrigger)
                {
                    combinedBounds.Encapsulate(colliders[i].bounds);
                }
            }
            
            return combinedBounds;
        }

        // Keep inspector statistics within a valid range
        private void OnValidate()
        {
            errorRate = Mathf.Clamp01(errorRate);
        }

        // Draw gizmos for debugging
        private void OnDrawGizmosSelected()
        {
            if (!showDebugInfo) return;

            Gizmos.color = Color.blue;
            Gizmos.DrawWireSphere(transform.position, 0.5f);
            
            if (Application.isPlaying)
            {
                Gizmos.color = Color.white;
                Vector3 textPos = transform.position + Vector3.up * 2f;
                // Gizmos cannot draw text directly; this only marks the position
            }
            
            if (showContainerBounds)
            {
                DrawAllContainerBounds();
            }
        }
        
        // 🆕 Draw bounds while editing too
        private void OnDrawGizmos()
        {
            if (showContainerBounds && !Application.isPlaying)
            {
                DrawAllContainerBounds();
            }
        }
        
        /// <summary>
        /// Draw the bounds of every container referenced by the configuration.
        /// </summary>
        private void DrawAllContainerBounds()
        {
            if (objectClassifications == null) return;
            
            HashSet<string> drawnTags = new HashSet<string>();
            
            foreach (var classification in objectClassifications)
            {
                // Correct containers (green)
                if (classification.correctTargetTags != null)
                {
                    foreach (string tag in classification.correctTargetTags)
                    {
                        if (drawnTags.Contains(tag)) continue;
                        drawnTags.Add(tag);
                        
                        GameObject[] containers = GameObject.FindGameObjectsWithTag(tag);
                        foreach (GameObject container in containers)
                        {
                            Bounds bounds = GetCombinedBounds(container);
                            
                            Gizmos.color = new Color(0f, 1f, 0f, 0.3f);
                            Gizmos.DrawWireCube(bounds.center, bounds.size);
                            
                            Bounds shrunkBounds = bounds;
                            shrunkBounds.Expand(-0.1f);
                            Gizmos.color = new Color(1f, 1f, 0f, 0.5f);
                            Gizmos.DrawWireCube(shrunkBounds.center, shrunkBounds.size);
                            
                            Gizmos.color = Color.red;
                            Gizmos.DrawSphere(bounds.center, 0.1f);
                        }
                    }
                }
                
                // Wrong containers (red)
                if (classification.wrongTargetTags != null)
                {
                    foreach (string tag in classification.wrongTargetTags)
                    {
                        if (drawnTags.Contains(tag)) continue;
                        drawnTags.Add(tag);
                        
                        GameObject[] containers = GameObject.FindGameObjectsWithTag(tag);
                        foreach (GameObject container in containers)
                        {
                            Bounds bounds = GetCombinedBounds(container);
                            
                            Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
                            Gizmos.DrawWireCube(bounds.center, bounds.size);
                            
                            Bounds shrunkBounds = bounds;
                            shrunkBounds.Expand(-0.1f);
                            Gizmos.color = new Color(1f, 0.5f, 0f, 0.5f);
                            Gizmos.DrawWireCube(shrunkBounds.center, shrunkBounds.size);
                            
                            Gizmos.color = Color.white;
                            Gizmos.DrawSphere(bounds.center, 0.1f);
                        }
                    }
                }
            }
        }
    }
}


