using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace ConveyorSystem
{
	public class SimpleRotationButton : MonoBehaviour
	{
        [Header("Basic Settings")]
        [Tooltip("Interaction key")]
		public KeyCode interactKey = KeyCode.E;
        [Tooltip("Show debug logs in the Console")]
		public bool showDebugInfo = true;
        [Tooltip("Enforce Modified Time restriction")]
        public bool useModifiedTimeRestriction = true;
        
        [Header("Object Detection")]
        [Tooltip("Target tag list to search for")]
        public string[] targetTags = { "CubeBlack", "CubeWhite", "CubeRed", "CubeBlue" };
        [Tooltip("Detection center (defaults to button position when null)")]
        public Transform detectionCenter;
        [Tooltip("Detection radius")]
        public float detectionRadius = 1f;
        [Tooltip("Layer mask for detection")]
        public LayerMask detectionLayerMask = -1;
        
        [Header("Forearm Reference")]
        [Tooltip("Reference to the forearm component")]
        public Forearm forearm;
        [Tooltip("Forearm rotation speed (deg/s)")]
        public float forearmRotationSpeed = 90f;
        [Tooltip("Forearm grab rotation angles before picking")]
        public Vector3 forearmGrabAngles = new Vector3(0f, 45f, 0f);
        
        [Header("Gripper References")]
        [Tooltip("Transform of the left gripper")]
        public Transform leftGripTransform;
        [Tooltip("Transform of the right gripper")]
        public Transform rightGripTransform;
		[Tooltip("Gripper rotation speed (deg/s)")]
		public float gripRotationSpeed = 120f;
		
        [Header("Gripper Angles")]
        [Tooltip("Left gripper grab angles")]
        public Vector3 leftGripGrabAngles = new Vector3(0f, 0f, 0f);
        [Tooltip("Right gripper grab angles")]
        public Vector3 rightGripGrabAngles = new Vector3(0f, 0f, 0f);
        [Tooltip("Left gripper hold angles")]
        public Vector3 leftGripHoldAngles = new Vector3(0f, 0f, 0f);
        [Tooltip("Right gripper hold angles")]
        public Vector3 rightGripHoldAngles = new Vector3(0f, 0f, 0f);
        
        [Header("Object Handling")]
        [Tooltip("Clip position for holding the object")]
        public Transform clipPosition;
        [Tooltip("Speed when moving the object to the clip position")]
        public float objectMoveSpeed = 5f;
        [Tooltip("Time to hold the object before release")]
        public float objectHoldTime = 1f;
        
        [Header("Rotation Settings")]
        [Tooltip("Use quaternion interpolation for rotations")]
        public bool useQuaternionRotation = true;
        
        // Initial state cache
        private Vector3 forearmInitialAngles;
        private Quaternion leftGripOriginalRotation;
        private Quaternion rightGripOriginalRotation;
        private Vector3 leftGripOriginalAngles;
        private Vector3 rightGripOriginalAngles;
        
        // State management
        private static bool isSimpleRotationInProgress = false;
        private bool isExecutingSequence = false;
        private GameObject currentTargetObject;
        
        // External references
        private RoboticArmController roboticArmController;
        private ObjectSorter objectSorter;
        private SpawnCountdownDisplay spawnCountdownDisplay;
        
        // Static flag: track whether a button was used during the current Operation Time window
        private static bool isOperationTimeUsed = false;
        
        public static bool IsSimpleRotationInProgress => isSimpleRotationInProgress;

		private void Start()
		{
            // Resolve external references
            roboticArmController = FindObjectOfType<RoboticArmController>();
            objectSorter = FindObjectOfType<ObjectSorter>();
            spawnCountdownDisplay = FindObjectOfType<SpawnCountdownDisplay>();
            
            // Cache original gripper rotations
            if (leftGripTransform != null)
            {
                leftGripOriginalRotation = leftGripTransform.localRotation;
                leftGripOriginalAngles = leftGripTransform.localEulerAngles;
            }
            
            if (rightGripTransform != null)
            {
                rightGripOriginalRotation = rightGripTransform.localRotation;
                rightGripOriginalAngles = rightGripTransform.localEulerAngles;
			}
			
			if (showDebugInfo)
			{
				Debug.Log($"SimpleRotationButton: Initialization complete. interactKey: {interactKey}");
				Debug.Log($"Modified Time restriction: {(useModifiedTimeRestriction ? "Enabled" : "Disabled")}");
			}
		}

		private void Update()
		{
			if (Input.GetKeyDown(interactKey))
			{
				if (showDebugInfo)
				{
                    Debug.Log("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
                    Debug.Log("SimpleRotationButton: Key input detected");
                    Debug.Log($"SimpleRotationButton: interactKey: {interactKey}");
                    Debug.Log($"SimpleRotationButton: useModifiedTimeRestriction: {useModifiedTimeRestriction}");
                    Debug.Log($"SimpleRotationButton: spawnCountdownDisplay reference: {(spawnCountdownDisplay != null ? "Assigned" : "❌ Missing")}");
                    Debug.Log($"SimpleRotationButton: isOperationTimeUsed: {isOperationTimeUsed}");
                    Debug.Log($"SimpleRotationButton: isExecutingSequence: {isExecutingSequence}");
                    Debug.Log($"SimpleRotationButton: isSimpleRotationInProgress: {isSimpleRotationInProgress}");
                    Debug.Log($"SimpleRotationButton: forearm reference: {(forearm != null ? "Assigned" : "Missing")}");
                    Debug.Log($"SimpleRotationButton: forearmGrabAngles: {forearmGrabAngles}");
                    Debug.Log($"SimpleRotationButton: forearmRotationSpeed: {forearmRotationSpeed}");
				}
				
                // 🆕 Check Fixing Time window
                if (useModifiedTimeRestriction && !IsInFixingTimePhase())
					{
						if (showDebugInfo)
						{
                        Debug.LogWarning("SimpleRotationButton: ❌ Currently not in Fixing Time (Rotation Time active); button disabled");
						}
						return;
					}
					
					// Check Modified Time restriction flag
                if (useModifiedTimeRestriction && isOperationTimeUsed)
			{
				if (showDebugInfo)
				{
                        Debug.Log("SimpleRotationButton: Operation Time already used this cycle; skipping");
				}
						return;
			}
			
                // Skip if sequence already running
                if (isExecutingSequence)
			{
				if (showDebugInfo)
				{
                        Debug.Log("SimpleRotationButton: Sequence already running; skipping");
				}
                    return;
			}
			
                // Skip if another SimpleRotation is running
                if (isSimpleRotationInProgress)
			{
				if (showDebugInfo)
				{
                        Debug.Log("SimpleRotationButton: SimpleRotation in progress; skipping");
                    }
                    return;
                }
                
                // Mark Operation Time as used
                if (useModifiedTimeRestriction)
                {
                    isOperationTimeUsed = true;
                }
                
                // Start the sequence coroutine
                StartCoroutine(ExecuteNewSequence());
            }
		}
		
		/// <summary>
        /// Check whether we are in the Fixing Time phase.
		/// </summary>
        private bool IsInFixingTimePhase()
		{
            // When the SpawnCountdownDisplay reference is missing, allow by default (backwards compatibility)
            if (spawnCountdownDisplay == null)
			{
				if (showDebugInfo)
				{
                    Debug.LogWarning("SimpleRotationButton: ⚠️ SpawnCountdownDisplay reference missing; allowing button by default");
                    Debug.LogWarning("SimpleRotationButton: Please assign spawnCountdownDisplay in the Inspector!");
				}
				return true;
			}
			
            // Query SpawnCountdownDisplay
            bool isInFixingTime = spawnCountdownDisplay.IsInFixingTimePhase;
			
			if (showDebugInfo)
			{
                Debug.Log($"SimpleRotationButton: Fixing Time check - IsInFixingTimePhase = {isInFixingTime}");
                if (isInFixingTime)
                {
                    Debug.Log("SimpleRotationButton: ✅ Fixing Time active; button enabled");
                }
                else
                {
                    Debug.Log("SimpleRotationButton: ❌ Rotation Time active; button blocked");
                }
            }
            
            return isInFixingTime;
		}
		
		/// <summary>
        /// Execute the grab-and-release sequence.
		/// </summary>
        private IEnumerator ExecuteNewSequence()
        {
            isExecutingSequence = true;
            isSimpleRotationInProgress = true;
				
				if (showDebugInfo)
				{
                Debug.Log("SimpleRotationButton: Starting new grab and release sequence");
		}
		
            try
		{
                // 1. Capture initial state
                RecordInitialStates();
		
                // 2. Rotate forearm to grab pose
			if (showDebugInfo)
			{
                    Debug.Log("SimpleRotationButton: Preparing to rotate forearm to grab pose");
                    Debug.Log($"SimpleRotationButton: forearmGrabAngles: {forearmGrabAngles}");
                    Debug.Log($"SimpleRotationButton: forearm reference: {(forearm != null ? "Assigned" : "Missing")}");
                }
                
                if (forearmGrabAngles != Vector3.zero)
			{
			if (showDebugInfo)
			{
                        Debug.Log("SimpleRotationButton: Rotating forearm to grab pose");
                    }
                    
                    // Use the Forearm API to start rotation
                    forearm.RotateToRealTagAngles(null, forearmGrabAngles, forearmRotationSpeed);
                    
                    // Wait for rotation to finish with timeout
                    float waitTime = 0f;
                    float maxWaitTime = 5f; // Wait up to five seconds
                    while (forearm.IsRotating && waitTime < maxWaitTime)
                    {
                        waitTime += Time.deltaTime;
                        yield return null;
                    }
                    
                    if (waitTime >= maxWaitTime)
                    {
						if (showDebugInfo)
						{
                            Debug.LogWarning("SimpleRotationButton: Forearm rotation timed out; force stopping");
                        }
                        forearm.StopAllCoroutines();
				}
				
				if (showDebugInfo)
				{
                        Debug.Log($"SimpleRotationButton: Forearm grab rotation complete. Current angles: {forearm.transform.localEulerAngles}");
				}
			}
			else if (showDebugInfo)
			{
                    Debug.Log("SimpleRotationButton: Forearm grab angles are zero; skipping rotation");
                }
                
                // 3. Detect target object
                GameObject targetObject = DetectTargetObject();
                if (targetObject == null)
		{
			if (showDebugInfo)
			{
                        Debug.Log("SimpleRotationButton: No target found. Returning forearm to initial pose");
                    }
                    
                    // Return forearm to initial angles
                    if (forearmInitialAngles != Vector3.zero)
                    {
                        forearm.RotateToRealTagAngles(null, forearmInitialAngles, forearmRotationSpeed);
                        float waitTime = 0f;
                        float maxWaitTime = 5f;
                        while (forearm.IsRotating && waitTime < maxWaitTime)
                        {
                            waitTime += Time.deltaTime;
				yield return null;
			}
                        if (waitTime >= maxWaitTime)
                        {
                            forearm.StopAllCoroutines();
						}
					}
					else
					{
                        forearm.RotateToRealTagAngles(null, Vector3.zero, forearmRotationSpeed);
                        float waitTime = 0f;
                        float maxWaitTime = 5f;
                        while (forearm.IsRotating && waitTime < maxWaitTime)
                        {
                            waitTime += Time.deltaTime;
                            yield return null;
                        }
                        if (waitTime >= maxWaitTime)
                        {
                            forearm.StopAllCoroutines();
                        }
                    }
                    
                    // Exit sequence early
                    yield break;
			}

					if (showDebugInfo)
					{
                    Debug.Log($"SimpleRotationButton: Target detected: {targetObject.name}, tag: {targetObject.tag}");
                }
                
                currentTargetObject = targetObject;
                
                // 4. Rotate grippers to grab angles
                yield return StartCoroutine(RotateGrippersToAngles(leftGripGrabAngles, rightGripGrabAngles));
                
                // 5. Move object to clip position
                yield return StartCoroutine(MoveObjectToClipPosition(targetObject));
                
                // 6. Transition grippers from grab to hold angles
                yield return StartCoroutine(RotateGrippersToAngles(leftGripHoldAngles, rightGripHoldAngles));
                
                // 7. Wait for hold duration
                yield return new WaitForSeconds(objectHoldTime);
                
                // 8. Rotate forearm based on the object's tag
                Vector3 releaseAngles = GetReleaseAnglesForTag(targetObject.tag);
                if (releaseAngles != Vector3.zero)
                {
                    yield return StartCoroutine(RotateForearmToAngles(releaseAngles, forearmRotationSpeed));
                }
                else if (showDebugInfo)
                {
                    Debug.Log("SimpleRotationButton: Forearm release angles are zero; skipping rotation");
                }
                
                // 9. Release the object
                ReleaseObject(targetObject);
                
                // 10. Reset grippers to initial rotations
                yield return StartCoroutine(RotateGrippersToAngles(Vector3.zero, Vector3.zero));
                
                // 11. Reset forearm rotation
                if (forearmInitialAngles != Vector3.zero)
                {
                    forearm.RotateToRealTagAngles(null, forearmInitialAngles, forearmRotationSpeed);
                    float waitTime = 0f;
                    float maxWaitTime = 5f;
                    while (forearm.IsRotating && waitTime < maxWaitTime)
                    {
                        waitTime += Time.deltaTime;
                        yield return null;
                    }
                    if (waitTime >= maxWaitTime)
                    {
                        forearm.StopAllCoroutines();
                    }
			}
			else
			{
                    forearm.RotateToRealTagAngles(null, Vector3.zero, forearmRotationSpeed);
                    float waitTime = 0f;
                    float maxWaitTime = 5f;
                    while (forearm.IsRotating && waitTime < maxWaitTime)
                    {
                        waitTime += Time.deltaTime;
                        yield return null;
                    }
                    if (waitTime >= maxWaitTime)
                    {
                        forearm.StopAllCoroutines();
                    }
                }
				
				if (showDebugInfo)
				{
                    Debug.Log("SimpleRotationButton: Grab-and-release sequence finished");
                }
            }
            finally
            {
                // Reset state flags
                isExecutingSequence = false;
                isSimpleRotationInProgress = false;
                currentTargetObject = null;
			}
		}
		
		/// <summary>
        /// Record the initial state before running the sequence.
		/// </summary>
        private void RecordInitialStates()
			{
				if (showDebugInfo)
				{
                Debug.Log("SimpleRotationButton: Recording initial state");
            }
            
            // Cache the forearm's initial Euler angles
            if (forearm != null)
            {
                forearmInitialAngles = forearm.transform.localEulerAngles;
			if (showDebugInfo)
			{
                    Debug.Log($"SimpleRotationButton: Captured forearm initial angles: {forearmInitialAngles}");
			}
			}
		}
		
		/// <summary>
        /// Detect target object within the configured radius.
		/// </summary>
        private GameObject DetectTargetObject()
        {
            // Determine detection center
            Vector3 centerPosition = detectionCenter != null ? detectionCenter.position : transform.position;
				
				if (showDebugInfo)
				{
                Debug.Log("SimpleRotationButton: Scanning for target object");
                Debug.Log($"SimpleRotationButton: Detection center: {centerPosition}");
                Debug.Log($"SimpleRotationButton: Detection radius: {detectionRadius}");
                Debug.Log($"SimpleRotationButton: Target tags: {string.Join(", ", targetTags)}");
            }
            
            Collider[] colliders = Physics.OverlapSphere(centerPosition, detectionRadius, detectionLayerMask);
				
				if (showDebugInfo)
				{
                Debug.Log($"SimpleRotationButton: Detected {colliders.Length} colliders");
			}
			
            foreach (Collider col in colliders)
			{
				if (showDebugInfo)
				{
                    Debug.Log($"SimpleRotationButton: Collider: {col.name}, tag: {col.tag}");
                }
                
                if (targetTags.Contains(col.tag))
			{
				if (showDebugInfo)
				{
                        Debug.Log($"SimpleRotationButton: Found matching target: {col.name}, tag: {col.tag}");
                    }
                    return col.gameObject;
                }
			}
			
			if (showDebugInfo)
			{
                Debug.Log("SimpleRotationButton: No matching target found");
			}
			
			return null;
		}
		
		/// <summary>
        /// Rotate the grippers to the specified angles.
		/// </summary>
        private IEnumerator RotateGrippersToAngles(Vector3 leftAngles, Vector3 rightAngles)
		{
			if (showDebugInfo)
			{
                Debug.Log("SimpleRotationButton: Rotating grippers to target angles");
                Debug.Log($"Left grip target: {leftAngles}");
                Debug.Log($"Right grip target: {rightAngles}");
            }
            
            // Compute target rotations
            Quaternion leftTargetRotation = CalculateGripperTargetRotation(leftAngles, leftGripTransform);
            Quaternion rightTargetRotation = CalculateGripperTargetRotation(rightAngles, rightGripTransform);
            
            // Calculate duration needed for rotation
            float leftAngle = Quaternion.Angle(leftGripTransform.localRotation, leftTargetRotation);
            float rightAngle = Quaternion.Angle(rightGripTransform.localRotation, rightTargetRotation);
            float maxAngle = Mathf.Max(leftAngle, rightAngle);
            float duration = maxAngle / gripRotationSpeed;
            
            if (maxAngle < 0.1f)
            {
				if (showDebugInfo)
				{
                    Debug.Log("SimpleRotationButton: Angle delta very small; snapping directly");
                }
                leftGripTransform.localRotation = leftTargetRotation;
                rightGripTransform.localRotation = rightTargetRotation;
                yield break;
            }
            
            float elapsedTime = 0f;
            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;
                float t = Mathf.Clamp01(elapsedTime / duration);
                
                if (useQuaternionRotation)
                {
                    leftGripTransform.localRotation = Quaternion.Slerp(leftGripTransform.localRotation, leftTargetRotation, t);
                    rightGripTransform.localRotation = Quaternion.Slerp(rightGripTransform.localRotation, rightTargetRotation, t);
			}
			else
			{
                    Vector3 leftCurrentAngles = Vector3.Lerp(leftGripTransform.localEulerAngles, leftAngles, t);
                    Vector3 rightCurrentAngles = Vector3.Lerp(rightGripTransform.localEulerAngles, rightAngles, t);
                    leftGripTransform.localEulerAngles = leftCurrentAngles;
                    rightGripTransform.localEulerAngles = rightCurrentAngles;
                }
                
                yield return null;
            }
            
            // Snap to ensure final accuracy
            leftGripTransform.localRotation = leftTargetRotation;
            rightGripTransform.localRotation = rightTargetRotation;
				
			if (showDebugInfo)
			{
                Debug.Log("SimpleRotationButton: Gripper rotation complete");
            }
		}
		
		/// <summary>
        /// Calculate the desired rotation for a gripper.
		/// </summary>
        private Quaternion CalculateGripperTargetRotation(Vector3 angles, Transform gripperTransform)
			{
				if (showDebugInfo)
				{
                Debug.Log("SimpleRotationButton: Computing gripper target rotation");
                Debug.Log($"Input angles: {angles}");
                Debug.Log($"Gripper: {(gripperTransform == leftGripTransform ? "Left" : "Right")}");
            }
            
            if (angles == Vector3.zero)
            {
                // If zero angles, restore original rotation
                return gripperTransform == leftGripTransform ? leftGripOriginalRotation : rightGripOriginalRotation;
            }
            
            // Calculate the target rotation via quaternion
            Quaternion targetRotation = Quaternion.Euler(angles);
            return targetRotation;
		}
		
		/// <summary>
        /// Rotate the forearm to the given angles.
		/// </summary>
        private IEnumerator RotateForearmToAngles(Vector3 targetAngles, float speed)
        {
            if (forearm == null) 
			{
				if (showDebugInfo)
				{
                    Debug.LogWarning("SimpleRotationButton: Forearm reference is null; cannot rotate");
				}
                yield break;
			}
			
            // Use reflection to access the private isRotating flag
            var isRotatingField = typeof(Forearm).GetField("isRotating", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
			
            // Stop any ongoing rotation
            if (forearm.IsRotating)
			{
				if (showDebugInfo)
				{
                    Debug.Log("SimpleRotationButton: Stopping forearm rotation in progress");
                }
                forearm.StopAllCoroutines();
                // Update the private isRotating flag via reflection
                if (isRotatingField != null)
                {
                    isRotatingField.SetValue(forearm, false);
                }
            }
            
            // Hard stop all coroutines to prevent interference
            forearm.StopAllCoroutines();
            if (isRotatingField != null)
            {
                isRotatingField.SetValue(forearm, false);
            }
            
			if (showDebugInfo)
			{
                Debug.Log("SimpleRotationButton: Force-stopped all forearm coroutines");
			}
            
            // Detect hinge joint constraints
            HingeJoint hingeJoint = forearm.gameObject.GetComponent<HingeJoint>();
			
			if (showDebugInfo)
			{
                Debug.Log("SimpleRotationButton: Checking for HingeJoint constraints");
                Debug.Log($"SimpleRotationButton: forearm GameObject: {forearm.gameObject.name}");
                Debug.Log($"SimpleRotationButton: HingeJoint component: {(hingeJoint != null ? "Found" : "Not found")}");
			}
			
            if (hingeJoint != null)
			{
				if (showDebugInfo)
				{
                    Debug.LogWarning("SimpleRotationButton: HingeJoint constraint detected!");
                    Debug.Log($"HingeJoint axis: {hingeJoint.axis}");
                    Debug.Log($"HingeJoint limits: min={hingeJoint.limits.min}°, max={hingeJoint.limits.max}°");
                    Debug.Log($"Target angles: {targetAngles}");
                }
                
                // If the hinge only rotates on Z, clamp to that axis
                if (hingeJoint.axis == Vector3.forward) // Z axis
                {
                    float targetZAngle = targetAngles.z;
                    float minLimit = hingeJoint.limits.min;
                    float maxLimit = hingeJoint.limits.max;
                    
                    // Clamp angle to hinge limits
                    targetZAngle = Mathf.Clamp(targetZAngle, minLimit, maxLimit);
			
			if (showDebugInfo)
			{
                        Debug.Log($"SimpleRotationButton: Using Z axis angle due to hinge constraint: {targetZAngle}°");
                    }
                    
                    // Use spring system to drive the hinge
                    yield return StartCoroutine(RotateForearmWithHingeJoint(hingeJoint, targetZAngle, speed));
                    yield break;
                }
            }
            
            Vector3 startAngles = forearm.transform.localEulerAngles;
            
				if (showDebugInfo)
				{
                Debug.Log("SimpleRotationButton: Rotating forearm manually");
                Debug.Log($"SimpleRotationButton: forearm GameObject: {forearm.gameObject.name}");
                Debug.Log($"SimpleRotationButton: forearm Transform: {forearm.transform.name}");
                Debug.Log($"Start angles: {startAngles}");
                Debug.Log($"Target angles: {targetAngles}");
                Debug.Log($"SimpleRotationButton: Current angles before rotation: {forearm.transform.localEulerAngles}");
            }
            
            // Early exit when target is zero
            if (targetAngles == Vector3.zero)
			{
				if (showDebugInfo)
				{
                    Debug.Log("SimpleRotationButton: Target angles zero; snapping immediately");
                }
                forearm.transform.localEulerAngles = Vector3.zero;
                yield break;
            }
            
            Vector3 deltaAngles = new Vector3(
                Mathf.DeltaAngle(startAngles.x, targetAngles.x),
                Mathf.DeltaAngle(startAngles.y, targetAngles.y),
                Mathf.DeltaAngle(startAngles.z, targetAngles.z)
            );
            
            float maxAngle = Mathf.Max(Mathf.Abs(deltaAngles.x), Mathf.Abs(deltaAngles.y), Mathf.Abs(deltaAngles.z));
            float duration = maxAngle / speed;
				
				if (showDebugInfo)
				{
                Debug.Log($"Delta angles: {deltaAngles}");
                Debug.Log($"Max angle: {maxAngle}");
                Debug.Log($"Rotation speed: {speed}");
                Debug.Log($"Duration: {duration}");
            }
            
            // Snap when delta is negligible
            if (maxAngle < 0.1f)
			{
				if (showDebugInfo)
				{
                    Debug.Log("SimpleRotationButton: Angle delta very small; snapping to target");
                }
                forearm.transform.localEulerAngles = targetAngles;
                yield break;
            }
            
            float elapsedTime = 0f;
            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;
                float t = Mathf.Clamp01(elapsedTime / duration);
                
                Vector3 currentAngles = new Vector3(
                    Mathf.LerpAngle(startAngles.x, targetAngles.x, t),
                    Mathf.LerpAngle(startAngles.y, targetAngles.y, t),
                    Mathf.LerpAngle(startAngles.z, targetAngles.z, t)
                );
                
                forearm.transform.localEulerAngles = currentAngles;
                
                if (showDebugInfo && elapsedTime > 0.1f && elapsedTime < 0.2f) // Log once near start of rotation
                {
                    Debug.Log($"SimpleRotationButton: Rotating... set angles: {currentAngles}, actual: {forearm.transform.localEulerAngles}");
                }
                
                yield return null;
            }
            
            forearm.transform.localEulerAngles = targetAngles;
            
            // Ensure isRotating flag is false
            if (isRotatingField != null)
            {
                isRotatingField.SetValue(forearm, false);
            }
            
				if (showDebugInfo)
				{
                Debug.Log("SimpleRotationButton: Forearm rotation finished");
                Debug.Log($"SimpleRotationButton: Target angles: {targetAngles}");
                Debug.Log($"SimpleRotationButton: Final angles: {forearm.transform.localEulerAngles}");
                Debug.Log($"SimpleRotationButton: Angles match target: {Vector3.Distance(targetAngles, forearm.transform.localEulerAngles) < 0.1f}");
			}
		}
		
		/// <summary>
        /// Rotate the forearm using a HingeJoint.
		/// </summary>
        private IEnumerator RotateForearmWithHingeJoint(HingeJoint hingeJoint, float targetZAngle, float speed)
		{
			if (showDebugInfo)
			{
                Debug.Log($"SimpleRotationButton: Using HingeJoint to reach Z angle: {targetZAngle}°");
            }
            
            // Cache original joint settings
            JointSpring originalSpring = hingeJoint.spring;
            bool originalUseSpring = hingeJoint.useSpring;
            bool originalUseMotor = hingeJoint.useMotor;
            
            // Enable spring control
            hingeJoint.useSpring = true;
            hingeJoint.useMotor = false;
            
            // Configure spring parameters
            JointSpring spring = hingeJoint.spring;
            spring.spring = 100f;
            spring.damper = 10f;
            spring.targetPosition = targetZAngle * Mathf.Deg2Rad; // Convert to radians
            hingeJoint.spring = spring;
            
					if (showDebugInfo)
					{
                Debug.Log($"SimpleRotationButton: HingeJoint target position set to {spring.targetPosition} rad ({targetZAngle}°)");
            }
            
            // Wait for rotation to settle
            float startTime = Time.time;
            float maxWaitTime = 2f;
            
            while (Time.time - startTime < maxWaitTime)
            {
                float currentAngle = hingeJoint.angle;
                float angleDiff = Mathf.Abs(Mathf.DeltaAngle(currentAngle, targetZAngle));
                
                if (showDebugInfo && Time.time - startTime > 0.5f)
                {
                    Debug.Log($"SimpleRotationButton: Current angle: {currentAngle}°, target: {targetZAngle}°, delta: {angleDiff}°");
                }
                
                if (angleDiff < 1f)
			{
				if (showDebugInfo)
				{
                        Debug.Log($"SimpleRotationButton: HingeJoint rotation finished. Final angle: {currentAngle}°");
                    }
                    break;
                }
                
                yield return null;
            }
            
            // Restore original joint settings
            hingeJoint.spring = originalSpring;
            hingeJoint.useSpring = originalUseSpring;
            hingeJoint.useMotor = originalUseMotor;
            
				if (showDebugInfo)
				{
                Debug.Log("SimpleRotationButton: HingeJoint rotation complete; restored original settings");
            }
        }
        
        /// <summary>
        /// Return release angles based on object tag (aligned with Forearm configuration).
        /// </summary>
        private Vector3 GetReleaseAnglesForTag(string tag)
        {
            // Customize release angles per tag to match Forearm rotation settings
            switch (tag)
            {
                case "CubeBlack":
                    return new Vector3(0f, -45f, 0f);
                case "CubeWhite":
                    return new Vector3(0f, -30f, 0f);
                case "CubeRed":
                    return new Vector3(0f, -60f, 0f);
                case "CubeBlue":
                    return new Vector3(0f, -90f, 0f);
                default:
                    return Vector3.zero;
            }
		}
		
		/// <summary>
        /// Move the object into the clip position.
		/// </summary>
        private IEnumerator MoveObjectToClipPosition(GameObject targetObject)
		{
            if (clipPosition == null)
			{
			if (showDebugInfo)
			{
                    Debug.LogWarning("SimpleRotationButton: clipPosition is null; cannot move object");
                }
                yield break;
			}
			
			if (showDebugInfo)
			{
                Debug.Log($"SimpleRotationButton: Moving object to clip position: {clipPosition.position}");
            }
            
            Vector3 startPosition = targetObject.transform.position;
            float distance = Vector3.Distance(startPosition, clipPosition.position);
            float duration = distance / objectMoveSpeed;
            
            float elapsedTime = 0f;
            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;
                float t = Mathf.Clamp01(elapsedTime / duration);
                
                targetObject.transform.position = Vector3.Lerp(startPosition, clipPosition.position, t);
                yield return null;
            }
            
            targetObject.transform.position = clipPosition.position;
				
				if (showDebugInfo)
				{
                Debug.Log("SimpleRotationButton: Object move complete");
				}
			}
			
        /// <summary>
        /// Release the currently held object.
        /// </summary>
        private void ReleaseObject(GameObject targetObject)
        {
			if (showDebugInfo)
			{
                Debug.Log($"SimpleRotationButton: Releasing object: {targetObject.name}");
			}
			
            // Hook for release logic (e.g., enable Rigidbody, detach parenting).
		}
		
		/// <summary>
        /// Reset the Operation Time usage flag (invoked by SpawnCountdownDisplay).
		/// </summary>
        public static void ResetOperationTimeUsage()
        {
            isOperationTimeUsed = false;
            if (FindObjectOfType<SimpleRotationButton>()?.showDebugInfo == true)
            {
                Debug.Log("SimpleRotationButton: Operation Time usage flag reset");
            }
        }
        
        /// <summary>
        /// Compatibility hook: always use custom release angles.
        /// </summary>
        public bool GetUseCustomReleaseAngles()
        {
            return true;
        }
        
        /// <summary>
        /// Compatibility hook: restore grippers to release angles.
        /// </summary>
        public void SetGripsToReleaseAngles()
        {
            if (leftGripTransform != null)
            {
                leftGripTransform.localRotation = leftGripOriginalRotation;
            }
            if (rightGripTransform != null)
            {
                rightGripTransform.localRotation = rightGripOriginalRotation;
            }
		}
		
		/// <summary>
        /// Draw detection radius gizmos in the Scene view.
		/// </summary>
        private void OnDrawGizmosSelected()
        {
            Vector3 centerPosition = detectionCenter != null ? detectionCenter.position : transform.position;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(centerPosition, detectionRadius);
        }
    }
}