using UnityEngine;
using System.Collections;

namespace ConveyorSystem
{
    public class PressedButton : MonoBehaviour
    {
        [Header("Forearm Settings")]
        [Tooltip("Forearm 组件引用")]
        public Forearm forearm;
        
        [Header("Rotation Settings")]
        [Tooltip("目标旋转角度")]
        public Vector3 targetAngles = new Vector3(0f, 45f, 0f);
        [Tooltip("旋转速度（度/秒）")]
        public float rotationSpeed = 90f;
        
        [Header("Debug")]
        [Tooltip("是否显示调试信息")]
        public bool showDebugInfo = true;
        
        // 记录初始角度
        private Vector3 initialAngles;
        private bool isRotating = false;
        
        private void Start()
        {
            // 记录初始角度
            if (forearm != null)
            {
                initialAngles = forearm.transform.localEulerAngles;
                
                if (showDebugInfo)
                {
                    Debug.Log($"PressedButton: 初始化完成");
                    Debug.Log($"初始角度: {initialAngles}");
                    Debug.Log($"目标角度设置: {targetAngles}");
                    Debug.Log($"旋转速度: {rotationSpeed}");
                }
            }
            else if (showDebugInfo)
            {
                Debug.LogWarning("PressedButton: Forearm 引用为空");
            }
        }
        
        private void Update()
        {
            // 每帧检查按键状态（用于调试）
            if (showDebugInfo && Input.GetKey(KeyCode.H))
            {
                Debug.Log("PressedButton: H 键被按住");
            }
            
            // 检查 H 键按下（无论是否在 Operation Time 期间都检查）
            if (Input.GetKeyDown(KeyCode.H))
            {
                Debug.Log("PressedButton: 检测到 H 键按下");
                Debug.Log($"PressedButton: 当前目标角度设置: {targetAngles}");
                Debug.Log($"PressedButton: Forearm 引用状态: {(forearm != null ? "已设置" : "未设置")}");
                Debug.Log($"PressedButton: 正在旋转状态: {isRotating}");
                
                // 检查是否在 Operation Time 期间
                if (!IsOperationTimeActive())
                {
                    Debug.Log("PressedButton: 不在 Operation Time 期间，无法执行");
                    return;
                }
                
                // 检查是否正在旋转
                if (isRotating)
                {
                    Debug.Log("PressedButton: 正在旋转中，无法执行");
                    return;
                }
                
                // 检查 Forearm 引用
                if (forearm == null)
                {
                    Debug.LogError("PressedButton: Forearm 引用为空，无法执行旋转");
                    return;
                }
                
                Debug.Log("PressedButton: 开始执行旋转序列");
                StartCoroutine(ExecuteRotationSequence());
            }
        }
        
        /// <summary>
        /// 检查是否在 Operation Time 期间
        /// </summary>
        private bool IsOperationTimeActive()
        {
            // 检查 SpawnCountdownDisplay 是否在倒计时
            SpawnCountdownDisplay countdownDisplay = FindObjectOfType<SpawnCountdownDisplay>();
            if (countdownDisplay != null)
            {
                // 检查是否正在倒计时且不在等待前臂返回状态
                bool isActive = countdownDisplay.IsSpawning && !countdownDisplay.IsWaitingForForearmReturn;
                
                if (showDebugInfo)
                {
                    Debug.Log($"PressedButton: Operation Time 状态检查");
                    Debug.Log($"IsSpawning: {countdownDisplay.IsSpawning}");
                    Debug.Log($"IsWaitingForForearmReturn: {countdownDisplay.IsWaitingForForearmReturn}");
                    Debug.Log($"IsActive: {isActive}");
                }
                
                return isActive;
            }
            
            if (showDebugInfo)
            {
                Debug.LogWarning("PressedButton: 找不到 SpawnCountdownDisplay");
            }
            
            return false;
        }
        
        /// <summary>
        /// 执行旋转序列
        /// </summary>
        private IEnumerator ExecuteRotationSequence()
        {
            if (forearm == null)
            {
                if (showDebugInfo)
                {
                    Debug.LogWarning("PressedButton: Forearm 引用为空，无法执行旋转");
                }
                yield break;
            }
            
            isRotating = true;
            
            try
            {
                if (showDebugInfo)
                {
                    Debug.Log($"PressedButton: 开始旋转到目标角度: {targetAngles}");
                }
                
                // 旋转到目标角度
                yield return StartCoroutine(RotateForearmToAngles(targetAngles));
                
                if (showDebugInfo)
                {
                    Debug.Log("PressedButton: 旋转到目标角度完成");
                }
                
                // 等待一小段时间
                yield return new WaitForSeconds(0.5f);
                
                if (showDebugInfo)
                {
                    Debug.Log($"PressedButton: 开始回归到初始角度: {initialAngles}");
                }
                
                // 回归到初始角度
                yield return StartCoroutine(RotateForearmToAngles(initialAngles));
                
                if (showDebugInfo)
                {
                    Debug.Log("PressedButton: 回归到初始角度完成");
                }
            }
            finally
            {
                isRotating = false;
            }
        }
        
        /// <summary>
        /// 旋转 Forearm 到指定角度
        /// </summary>
        private IEnumerator RotateForearmToAngles(Vector3 targetAngles)
        {
            Debug.Log($"PressedButton: 开始旋转 Forearm");
            Debug.Log($"PressedButton: Forearm GameObject: {forearm.gameObject.name}");
            Debug.Log($"PressedButton: Forearm Transform: {forearm.transform.name}");
            
            Vector3 startAngles = forearm.transform.localEulerAngles;
            Debug.Log($"PressedButton: 旋转前角度: {startAngles}");
            
            Vector3 deltaAngles = new Vector3(
                Mathf.DeltaAngle(startAngles.x, targetAngles.x),
                Mathf.DeltaAngle(startAngles.y, targetAngles.y),
                Mathf.DeltaAngle(startAngles.z, targetAngles.z)
            );
            
            float maxAngle = Mathf.Max(Mathf.Abs(deltaAngles.x), Mathf.Abs(deltaAngles.y), Mathf.Abs(deltaAngles.z));
            float duration = maxAngle / rotationSpeed;
            
            Debug.Log($"PressedButton: 旋转详情");
            Debug.Log($"起始角度: {startAngles}");
            Debug.Log($"目标角度: {targetAngles}");
            Debug.Log($"角度差: {deltaAngles}");
            Debug.Log($"最大角度: {maxAngle}");
            Debug.Log($"旋转时间: {duration}");
            
            // 如果角度差太小，直接设置目标角度
            if (maxAngle < 0.1f)
            {
                Debug.Log("PressedButton: 角度差太小，直接设置目标角度");
                forearm.transform.localEulerAngles = targetAngles;
                Debug.Log($"PressedButton: 设置后角度: {forearm.transform.localEulerAngles}");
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
                
                Debug.Log($"PressedButton: 设置角度 {t:F2}: {currentAngles}");
                forearm.transform.localEulerAngles = currentAngles;
                
                // 检查设置后的实际角度
                Vector3 actualAngles = forearm.transform.localEulerAngles;
                Debug.Log($"PressedButton: 实际角度 {t:F2}: {actualAngles}");
                
                yield return null;
            }
            
            Debug.Log("PressedButton: 设置最终角度");
            forearm.transform.localEulerAngles = targetAngles;
            Vector3 finalAngles = forearm.transform.localEulerAngles;
            Debug.Log($"PressedButton: 最终角度: {finalAngles}");
        }
    }
}
