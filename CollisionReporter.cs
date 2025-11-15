using UnityEngine;

namespace ConveyorSystem
{
    /// <summary>
    /// Reports collisions and triggers to the ObjectSorter for classification.
    /// Attach to object prefabs that should participate in sorting.
    /// </summary>
    public class CollisionReporter : MonoBehaviour
    {
        [Header("Debug Settings")]
        [Tooltip("Log collision information to the console.")]
        public bool showDebugInfo = false;

        private void OnCollisionEnter(Collision collision)
        {
            // Report the collision to the ObjectSorter.
            ObjectSorter.ReportCollision(this.gameObject, collision.gameObject);
            
            if (showDebugInfo)
            {
                Debug.Log($"[CollisionReporter] Collision detected: {this.name} (tag {this.tag}) -> {collision.gameObject.name} (tag {collision.gameObject.tag})");
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            // Report trigger contacts as collisions to the ObjectSorter.
            ObjectSorter.ReportCollision(this.gameObject, other.gameObject);
            
            if (showDebugInfo)
            {
                Debug.Log($"[CollisionReporter] Trigger contact detected: {this.name} (tag {this.tag}) -> {other.gameObject.name} (tag {other.gameObject.tag})");
            }
        }

        // Utility for manually reporting a collision via the context menu.
        [ContextMenu("Report Collision (Manual)")]
        public void ManuallyReportCollision()
        {
            Debug.Log($"[CollisionReporter] Manual collision report for {this.name} (tag {this.tag}).");
            // Add test invocation logic here if needed.
        }
    }
}

