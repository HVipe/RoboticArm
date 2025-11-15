using UnityEngine;
using System.Collections;

namespace ConveyorSystem
{
    /// <summary>
    /// 容器初始移动 - 新生成的容器先执行此脚本的移动，完成后再启用 ContainerMover
    /// </summary>
    public class ContainerInitialMovement : MonoBehaviour
    {
        [Header("Movement Settings")]
        [Tooltip("移动距离（单位）")]
        public float moveDistance = 6f;
        [Tooltip("移动速度（单位/秒）")]
        public float moveSpeed = 2f;
        [Tooltip("移动方向（1 = 正方向，-1 = 负方向）")]
        public float moveDirection = 1f;
        
        [Header("ContainerMover Integration")]
        [Tooltip("移动完成后要启用的 ContainerMover 组件")]
        public ContainerMover containerMover;
        [Tooltip("移动完成后是否自动启用 ContainerMover")]
        public bool enableContainerMoverAfterMovement = true;
        
        [Header("Debug Settings")]
        [Tooltip("是否显示调试信息")]
        public bool showDebugInfo = true;
        
        [Header("Status")]
        [Tooltip("是否正在移动")]
        public bool isMoving = false;
        [Tooltip("已移动的时间")]
        public float elapsedTime = 0f;
        [Tooltip("初始位置")]
        public Vector3 startPosition;
        [Tooltip("目标位置")]
        public Vector3 targetPosition;
        
        private Rigidbody rb;
        private bool movementCompleted = false;
        
        private void Awake()
        {
            // 获取或添加 Rigidbody
            rb = GetComponent<Rigidbody>();
            if (rb == null)
            {
                rb = gameObject.AddComponent<Rigidbody>();
                if (showDebugInfo)
                {
                    Debug.Log($"ContainerInitialMovement: 已为 '{gameObject.name}' 添加 Rigidbody");
                }
            }
            
            // 配置 Rigidbody（如果 ContainerMover 存在，保持一致）
            rb.isKinematic = true;
            rb.useGravity = false;
        }
        
        private void Start()
        {
            // 记录初始位置
            startPosition = transform.position;
            
            // 计算目标位置（基于距离）
            targetPosition = startPosition + transform.forward * (moveDistance * moveDirection);
            
            // 计算移动持续时间（距离 / 速度）
            float calculatedDuration = moveDistance / moveSpeed;
            
            if (showDebugInfo)
            {
                Debug.Log($"ContainerInitialMovement: '{gameObject.name}' 开始初始移动");
                Debug.Log($"  - 起点: {startPosition}");
                Debug.Log($"  - 终点: {targetPosition}");
                Debug.Log($"  - 移动距离: {moveDistance} 单位");
                Debug.Log($"  - 移动速度: {moveSpeed} 单位/秒");
                Debug.Log($"  - 计算时长: {calculatedDuration:F2} 秒");
            }
            
            // 如果 ContainerMover 存在，先禁用它
            if (containerMover != null)
            {
                containerMover.enabled = false;
                if (showDebugInfo)
                {
                    Debug.Log($"ContainerInitialMovement: 已禁用 ContainerMover，等待初始移动完成");
                }
            }
            
            // 开始移动
            StartCoroutine(InitialMovementCoroutine());
        }
        
        private IEnumerator InitialMovementCoroutine()
        {
            isMoving = true;
            elapsedTime = 0f;
            
            // 计算总移动时长
            float moveDuration = moveDistance / moveSpeed;
            float movedDistance = 0f;
            
            while (movedDistance < moveDistance)
            {
                // 等待物理帧
                yield return new WaitForFixedUpdate();
                
                // 计算本帧移动距离
                float deltaDistance = moveSpeed * Time.fixedDeltaTime;
                
                // 确保不超过目标距离
                if (movedDistance + deltaDistance > moveDistance)
                {
                    deltaDistance = moveDistance - movedDistance;
                }
                
                Vector3 moveVector = transform.forward * (deltaDistance * moveDirection);
                
                // 使用 Rigidbody 移动
                if (rb != null)
                {
                    rb.MovePosition(rb.position + moveVector);
                }
                else
                {
                    transform.position += moveVector;
                }
                
                // 更新已移动距离和时间
                movedDistance += deltaDistance;
                elapsedTime += Time.fixedDeltaTime;
            }
            
            // 确保精确到达目标位置
            if (rb != null)
            {
                rb.MovePosition(targetPosition);
            }
            else
            {
                transform.position = targetPosition;
            }
            
            isMoving = false;
            movementCompleted = true;
            
            if (showDebugInfo)
            {
                Debug.Log($"ContainerInitialMovement: '{gameObject.name}' 初始移动完成");
                Debug.Log($"  - 最终位置: {transform.position}");
                Debug.Log($"  - 实际移动距离: {movedDistance:F2} 单位");
                Debug.Log($"  - 实际用时: {elapsedTime:F2} 秒");
            }
            
            // 启用 ContainerMover
            if (enableContainerMoverAfterMovement && containerMover != null)
            {
                containerMover.enabled = true;
                if (showDebugInfo)
                {
                    Debug.Log($"ContainerInitialMovement: 已启用 ContainerMover");
                }
            }
            
            // 移动完成后可以选择保留或删除此脚本
            // 这里选择保留，以便查看状态
        }
        
        /// <summary>
        /// 立即停止移动
        /// </summary>
        [ContextMenu("停止移动")]
        public void StopMovement()
        {
            StopAllCoroutines();
            isMoving = false;
            if (showDebugInfo)
            {
                Debug.Log($"ContainerInitialMovement: '{gameObject.name}' 移动已停止");
            }
        }
        
        /// <summary>
        /// 手动启用 ContainerMover
        /// </summary>
        [ContextMenu("手动启用 ContainerMover")]
        public void ManualEnableContainerMover()
        {
            if (containerMover != null)
            {
                containerMover.enabled = true;
                Debug.Log($"ContainerInitialMovement: 已手动启用 ContainerMover");
            }
            else
            {
                Debug.LogWarning($"ContainerInitialMovement: ContainerMover 组件为空！");
            }
        }
        
        /// <summary>
        /// 显示详细信息
        /// </summary>
        [ContextMenu("显示详细信息")]
        public void DisplayInfo()
        {
            float calculatedDuration = moveDistance / moveSpeed;
            
            Debug.Log("=== ContainerInitialMovement 详细信息 ===");
            Debug.Log($"物体名称: {gameObject.name}");
            Debug.Log($"移动距离: {moveDistance} 单位");
            Debug.Log($"移动速度: {moveSpeed} 单位/秒");
            Debug.Log($"计算时长: {calculatedDuration:F2} 秒");
            Debug.Log($"移动方向: {(moveDirection > 0 ? "正向" : "负向")}");
            Debug.Log($"是否正在移动: {isMoving}");
            Debug.Log($"移动是否完成: {movementCompleted}");
            Debug.Log($"已移动时间: {elapsedTime:F2} 秒");
            Debug.Log($"起点: {startPosition}");
            Debug.Log($"终点: {targetPosition}");
            Debug.Log($"当前位置: {transform.position}");
            Debug.Log($"ContainerMover 是否存在: {(containerMover != null ? "是" : "否")}");
            if (containerMover != null)
            {
                Debug.Log($"ContainerMover 是否启用: {containerMover.enabled}");
            }
            Debug.Log("==========================================");
        }
        
        private void OnDrawGizmosSelected()
        {
            // 绘制移动路径
            if (Application.isPlaying)
            {
                Gizmos.color = isMoving ? Color.yellow : Color.green;
                Gizmos.DrawLine(startPosition, targetPosition);
                Gizmos.DrawWireSphere(startPosition, 0.2f);
                Gizmos.DrawWireSphere(targetPosition, 0.2f);
            }
            else
            {
                // 编辑器模式下预览
                Vector3 start = transform.position;
                Vector3 end = start + transform.forward * (moveDistance * moveDirection);
                float calculatedDuration = moveDistance / moveSpeed;
                
                Gizmos.color = Color.cyan;
                Gizmos.DrawLine(start, end);
                Gizmos.DrawWireSphere(start, 0.2f);
                Gizmos.DrawWireSphere(end, 0.2f);
                
                #if UNITY_EDITOR
                UnityEditor.Handles.Label(end + Vector3.up * 0.5f, $"预计终点\n距离:{moveDistance:F1}单位\n时长:{calculatedDuration:F1}秒", new GUIStyle()
                {
                    normal = new GUIStyleState() { textColor = Color.cyan },
                    fontSize = 11,
                    fontStyle = FontStyle.Bold
                });
                #endif
            }
        }
    }
}

