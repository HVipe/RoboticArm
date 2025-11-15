using UnityEngine;
using System.Collections.Generic;

namespace ConveyorSystem
{
	/// <summary>
	/// Destroy this GameObject when any currently-contacting object with a specified tag is destroyed.
	/// Tracks physics contacts (collision or trigger, configurable) and watches for destroyed references.
	/// </summary>
	public class ContactDestroyWatcher : MonoBehaviour
	{
		[Header("Detection Settings")]
		[Tooltip("Tags of objects that, when in contact, will be watched. If any is destroyed while in contact, this object destroys itself.")]
		public string[] watchedTags = new string[] { "CubeBlue", "CubeWhite", "CubeBlack" };

		[Tooltip("Also consider Trigger colliders as contact events.")]
		public bool includeTriggers = true;

		[Header("Destruction")]
		[Tooltip("Delay before destroying this GameObject after detection (seconds). 0 for immediate.")]
		public float destroyDelay = 0f;

		[Header("Debug")]
		public bool showDebugInfo = false;

		// Track current contacts that match the configured tags
		private readonly HashSet<GameObject> matchingContacts = new HashSet<GameObject>();

		private void Update()
		{
			// Detect any destroyed contact (Unity treats destroyed objects as null)
			if (matchingContacts.Count == 0) return;

			// Because we cannot modify a set while iterating, copy to a list
			List<GameObject> snapshot = tempList;
			snapshot.Clear();
			snapshot.AddRange(matchingContacts);

			for (int i = 0; i < snapshot.Count; i++)
			{
				GameObject go = snapshot[i];
				if (go == null)
				{
					TriggerSelfDestruct("A watched contact was destroyed.");
					return;
				}
			}
		}

		private void OnCollisionEnter(Collision collision)
		{
			TryAddContact(collision.gameObject);
		}

		private void OnCollisionExit(Collision collision)
		{
			TryRemoveContact(collision.gameObject);
		}

		private void OnTriggerEnter(Collider other)
		{
			if (!includeTriggers) return;
			TryAddContact(other.gameObject);
		}

		private void OnTriggerExit(Collider other)
		{
			if (!includeTriggers) return;
			TryRemoveContact(other.gameObject);
		}

		private void TryAddContact(GameObject candidate)
		{
			if (candidate == null) return;
			if (!HasWatchedTag(candidate)) return;
			matchingContacts.Add(candidate);
			if (showDebugInfo)
			{
				Debug.Log($"[ContactDestroyWatcher:{name}] +Contact {candidate.name} (Tag: {candidate.tag})");
			}
		}

		private void TryRemoveContact(GameObject candidate)
		{
			if (candidate == null) return;
			if (matchingContacts.Remove(candidate) && showDebugInfo)
			{
				Debug.Log($"[ContactDestroyWatcher:{name}] -Contact {candidate.name} (Tag: {candidate.tag})");
			}
		}

		private bool HasWatchedTag(GameObject go)
		{
			if (watchedTags == null || watchedTags.Length == 0) return false;
			string t = go.tag;
			for (int i = 0; i < watchedTags.Length; i++)
			{
				if (!string.IsNullOrEmpty(watchedTags[i]) && t == watchedTags[i]) return true;
			}
			return false;
		}

		private void TriggerSelfDestruct(string reason)
		{
			if (showDebugInfo)
			{
				Debug.Log($"[ContactDestroyWatcher:{name}] Self-destruct because: {reason}");
			}
			if (destroyDelay <= 0f)
			{
				Destroy(gameObject);
			}
			else
			{
				Destroy(gameObject, destroyDelay);
			}
		}

		// Reuse a static temp list to reduce GC pressure per-frame
		private static readonly List<GameObject> tempList = new List<GameObject>(16);
	}
}











