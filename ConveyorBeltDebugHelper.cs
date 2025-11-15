using UnityEngine;
using ConveyorSystem;
using System.Collections.Generic;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Conveyor belt diagnostic helper used to check and auto-fix configuration issues.
/// </summary>
public class ConveyorBeltDebugHelper : MonoBehaviour
{
    [ContextMenu("🔍 Diagnose Conveyor Configuration")]
    public void DiagnoseConveyorSetup()
    {
        ConveyorBelt conveyor = GetComponent<ConveyorBelt>();
        if (conveyor == null)
        {
            Debug.LogError($"❌ [{gameObject.name}] ConveyorBelt component not found.");
            return;
        }

        Debug.Log("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        Debug.Log($"🔍 Diagnosing conveyor: <b>{gameObject.name}</b>");
        Debug.Log("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");

        // 1. Spawn point check
        Debug.Log("\n[1️⃣ Spawn Point]");
        if (conveyor.spawnPoint == null)
        {
            Debug.LogWarning("  ⚠️ spawnPoint is NULL.");
            if (conveyor.useCustomSpawnPosition)
            {
                Debug.Log($"  ℹ️ Using custom spawn position: {conveyor.customSpawnPosition}");
            }
            else
            {
                Debug.LogError("  ❌ No spawnPoint assigned and custom spawn position disabled; items will spawn at the conveyor origin.");
            }
        }
        else
        {
            Debug.Log($"  ✅ spawnPoint: {conveyor.spawnPoint.name}");
            Debug.Log($"  📍 Position: {conveyor.spawnPoint.position}");

            if (conveyor.spawnPoint.IsChildOf(transform))
            {
                Debug.Log($"  ✅ spawnPoint is a child of [{gameObject.name}] (correct).");
            }
            else
            {
                Debug.LogWarning($"  ⚠️ spawnPoint is not a child of [{gameObject.name}].");
                Debug.LogWarning($"  ⚠️ Parent object: {conveyor.spawnPoint.parent?.name ?? "Scene root"}");
                Debug.LogWarning("  💡 Multiple conveyors might share the same spawn point.");
            }
        }

        // 2. Pickup point check
        Debug.Log("\n[2️⃣ Pickup Point]");
        if (conveyor.pickupPoint == null)
        {
            Debug.LogWarning("  ⚠️ pickupPoint is NULL.");
            if (conveyor.useCustomPickupPosition)
            {
                Debug.Log($"  ℹ️ Using custom pickup position: {conveyor.customPickupPosition}");
            }
            else
            {
                Debug.LogError("  ❌ No pickupPoint assigned and custom pickup position disabled; pickups revert to conveyor origin.");
            }
        }
        else
        {
            Debug.Log($"  ✅ pickupPoint: {conveyor.pickupPoint.name}");
            Debug.Log($"  📍 Position: {conveyor.pickupPoint.position}");
            Debug.Log($"  🎯 Detection radius: {conveyor.pickupDetectionRadius}");

            if (conveyor.pickupPoint.IsChildOf(transform))
            {
                Debug.Log($"  ✅ pickupPoint is a child of [{gameObject.name}] (correct).");
            }
            else
            {
                Debug.LogWarning($"  ⚠️ pickupPoint is not a child of [{gameObject.name}].");
                Debug.LogWarning($"  ⚠️ Parent object: {conveyor.pickupPoint.parent?.name ?? "Scene root"}");
                Debug.LogWarning("  💡 Multiple conveyors might share the same pickup point.");
            }
        }

        // 3. Prefab list check
        Debug.Log("\n[3️⃣ Prefab List]");
        var prefabs = typeof(ConveyorBelt).GetField("randomItemPrefabs",
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
            ?.GetValue(conveyor) as List<RandomItemPrefab>;

        if (prefabs == null || prefabs.Count == 0)
        {
            Debug.LogError("  ❌ randomItemPrefabs list is empty; no items will spawn.");
        }
        else
        {
            Debug.Log($"  ✅ Prefab entries: {prefabs.Count}");
            int totalWeight = 0;
            bool hasInvalidPrefab = false;

            for (int i = 0; i < prefabs.Count; i++)
            {
                var item = prefabs[i];
                if (item.prefab == null)
                {
                    Debug.LogError($"  ❌ [{i}] Prefab reference is NULL.");
                    hasInvalidPrefab = true;
                    continue;
                }

                if (item.spawnWeight <= 0)
                {
                    Debug.LogWarning($"  ⚠️ [{i}] {item.prefab.name} has invalid spawn weight {item.spawnWeight} (should be > 0).");
                    hasInvalidPrefab = true;
                }
                else
                {
                    Debug.Log($"  ✅ [{i}] {item.prefab.name} (weight {item.spawnWeight})");
                    totalWeight += item.spawnWeight;
                }
            }

            if (hasInvalidPrefab)
            {
                Debug.LogError("  ❌ Invalid prefab configuration detected.");
            }
            else
            {
                Debug.Log($"  ✅ Total spawn weight: {totalWeight}");
            }
        }

        // 4. Spawn mode
        Debug.Log("\n[4️⃣ Spawn Mode]");
        Debug.Log($"  • spawnOnlyOnCountdownEnd: {conveyor.spawnOnlyOnCountdownEnd}");
        if (conveyor.spawnOnlyOnCountdownEnd)
        {
            Debug.Log("  ℹ️ Items spawn only when the global countdown finishes (first item spawns at startup).");
            Debug.Log("  💡 TriggerSpawn() must be called externally to continue spawning.");
        }
        else
        {
            Debug.Log("  ℹ️ Continuous spawn mode.");
            Debug.Log($"  • spawnInterval: {conveyor.spawnInterval} seconds");
            Debug.Log($"  • maxItemsOnConveyor: {conveyor.maxItemsOnConveyor}");
        }

        // 5. Runtime stats
        Debug.Log("\n[5️⃣ Runtime Status]");
        Debug.Log($"  • Current conveyor items: {conveyor.CurrentItemCount}");
        Debug.Log($"  • Total spawned items: {conveyor.SpawnedItemCount}");

        // 6. Speed configuration
        Debug.Log("\n[6️⃣ Speed Settings]");
        Debug.Log($"  • Current speed level: {conveyor.currentSpeedLevel}");
        Debug.Log($"  • Move speed: {conveyor.moveSpeed} units/second");
        Debug.Log($"  • Travel distance: {conveyor.totalDistance} units");
        Debug.Log($"  • Movement time: {conveyor.CalculatedMovementTime:F2} seconds");

        Debug.Log("\n━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        Debug.Log("✅ Conveyor diagnosis complete.");
        Debug.Log("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\n");
    }

    [ContextMenu("🔧 Auto Fix References")]
    public void AutoFixReferences()
    {
        ConveyorBelt conveyor = GetComponent<ConveyorBelt>();
        if (conveyor == null)
        {
            Debug.LogError($"❌ [{gameObject.name}] ConveyorBelt component not found.");
            return;
        }

        Debug.Log($"🔧 Attempting to auto-fix references for [{gameObject.name}]…");

        bool hasFixedAnything = false;

        // Fix spawnPoint
        if (conveyor.spawnPoint == null || !conveyor.spawnPoint.IsChildOf(transform))
        {
            Transform foundSpawn = transform.Find("SpawnPoint");
            if (foundSpawn == null)
            {
                string[] commonNames = { "Spawn Point", "spawn", "SpawnPos", "Spawn" };
                foreach (string name in commonNames)
                {
                    foundSpawn = transform.Find(name);
                    if (foundSpawn != null) break;
                }
            }

            if (foundSpawn != null)
            {
                var spawnPointField = typeof(ConveyorBelt).GetField("spawnPoint",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                spawnPointField?.SetValue(conveyor, foundSpawn);
                Debug.Log($"  ✅ spawnPoint updated to {foundSpawn.name}");
                hasFixedAnything = true;
            }
            else
            {
                Debug.LogWarning("  ⚠️ SpawnPoint child not found; please assign manually.");
            }
        }

        // Fix pickupPoint
        if (conveyor.pickupPoint == null || !conveyor.pickupPoint.IsChildOf(transform))
        {
            Transform foundPickup = transform.Find("PickupPoint");
            if (foundPickup == null)
            {
                string[] commonNames = { "Pickup Point", "pickup", "PickupPos", "Pickup" };
                foreach (string name in commonNames)
                {
                    foundPickup = transform.Find(name);
                    if (foundPickup != null) break;
                }
            }

            if (foundPickup != null)
            {
                var pickupPointField = typeof(ConveyorBelt).GetField("pickupPoint",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                pickupPointField?.SetValue(conveyor, foundPickup);
                Debug.Log($"  ✅ pickupPoint updated to {foundPickup.name}");
                hasFixedAnything = true;
            }
            else
            {
                Debug.LogWarning("  ⚠️ PickupPoint child not found; please assign manually.");
            }
        }

        if (hasFixedAnything)
        {
            Debug.Log("✅ Auto-fix complete.");
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(conveyor);
#endif
        }
        else
        {
            Debug.Log("ℹ️ No references required fixing.");
        }
    }
}

