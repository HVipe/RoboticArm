using UnityEngine;
using System.Collections;
using System.Collections.Generic;
// using System.Linq; // no longer needed

namespace ConveyorSystem
{
    public class ContainerMover : MonoBehaviour
    {
        [Header("Trigger Settings")]
        [Tooltip("第几次operationtime结束触发移动")]
        public int triggerCount = 5;
        [Tooltip("达到触发次数后，延迟多少秒再开始移动")]
        public float delayBeforeMoving = 0f;
        
        [Header("Movement Settings")]
        [Tooltip("X轴移动距离")]
        public float moveX = 0f;
        [Tooltip("Y轴移动距离")]
        public float moveY = 0f;
        [Tooltip("Z轴移动距离")]
        public float moveZ = 0f;
        [Tooltip("移动速度（使用Rigidbody.MovePosition，支持连续碰撞检测）")]
        public float moveSpeed = 2f;
        [Tooltip("是否使用世界坐标")]
        public bool useWorldSpace = true;
        
        [Header("Destruction Settings")]
        [Tooltip("移动完成后是否自动销毁Container（包括子物体）")]
        public bool autoDestroyAfterMove = true;
        [Tooltip("销毁延迟时间（秒）")]
        public float destroyDelay = 1f;
        [Tooltip("销毁时一起销毁的物体标签")]
        public string[] destroyWithTags = new string[] { "CubeBlue", "CubeWhite", "CubeBlack" };
        
        [Header("Debug")]
        [Tooltip("显示调试信息")]
        public bool showDebugInfo = true;
        
        private Vector3 initialPosition;
        private bool hasMoved = false;
        private int currentCount = 0;
        private SpawnCountdownDisplay countdownDisplay;
        private Rigidbody rb;
        private bool wasKinematic;
        private bool wasGravityEnabled;
        
        // 追踪接触的物体
        private HashSet<GameObject> contactedObjects = new HashSet<GameObject>();
        
        void Start()
        {
            // 记录初始位置
            initialPosition = useWorldSpace ? transform.position : transform.localPosition;
            
            // 获取或添加Rigidbody组件
            rb = GetComponent<Rigidbody>();
            if (rb == null)
            {
                rb = gameObject.AddComponent<Rigidbody>();
                if (showDebugInfo)
                {
                    Debug.Log($"ContainerMover on {gameObject.name}: 自动添加Rigidbody组件");
                }
            }
            
            // 保存原始物理状态
            wasKinematic = rb.isKinematic;
            wasGravityEnabled = rb.useGravity;
            
            // 设置为Kinematic模式（移动不受物理影响，但参与碰撞检测）
            rb.isKinematic = true;
            rb.useGravity = false;
            
            // 设置连续碰撞检测模式，防止高速穿透
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            
            if (showDebugInfo)
            {
                Debug.Log($"ContainerMover on {gameObject.name}: Rigidbody配置完成 - Kinematic: true, Continuous Collision: enabled");
            }
            
            // 查找SpawnCountdownDisplay
            countdownDisplay = FindObjectOfType<SpawnCountdownDisplay>();
            if (countdownDisplay == null)
            {
                Debug.LogError($"ContainerMover on {gameObject.name}: 找不到SpawnCountdownDisplay组件！");
                return;
            }
            
            if (showDebugInfo)
            {
                Debug.Log($"ContainerMover on {gameObject.name}: 初始化完成，触发次数: {triggerCount}，移动距离: ({moveX}, {moveY}, {moveZ})");
            }
        }
        
        void OnEnable()
        {
            // 启用时订阅事件
            SpawnCountdownDisplay.OnOperationTimeEnded += OnOperationTimeEnded;
            
            if (showDebugInfo)
            {
                Debug.Log($"ContainerMover on {gameObject.name}: 已订阅 Operation Time 结束事件，当前计数: {currentCount}");
            }
        }
        
        void OnDisable()
        {
            // 禁用时取消订阅事件
            SpawnCountdownDisplay.OnOperationTimeEnded -= OnOperationTimeEnded;
            
            if (showDebugInfo)
            {
                Debug.Log($"ContainerMover on {gameObject.name}: 已取消订阅 Operation Time 结束事件，当前计数: {currentCount}");
            }
        }
        
        void OnCollisionEnter(Collision collision)
        {
            TryAddContact(collision.gameObject);
        }
        
        void OnCollisionStay(Collision collision)
        {
            TryAddContact(collision.gameObject);
        }
        
        void OnCollisionExit(Collision collision)
        {
            TryRemoveContact(collision.gameObject);
        }
        
        void OnTriggerEnter(Collider other)
        {
            TryAddContact(other.gameObject);
        }
        
        void OnTriggerStay(Collider other)
        {
            TryAddContact(other.gameObject);
        }
        
        void OnTriggerExit(Collider other)
        {
            TryRemoveContact(other.gameObject);
        }
        
        private void TryAddContact(GameObject obj)
        {
            if (obj == null) return;
            if (!HasDestroyTag(obj)) return;
            
            if (contactedObjects.Add(obj) && showDebugInfo)
            {
                Debug.Log($"[ContainerMover] {name}: 检测到接触物体 {obj.name} (Tag: {obj.tag})，当前接触数: {contactedObjects.Count}");
            }
        }
        
        private void TryRemoveContact(GameObject obj)
        {
            if (obj == null) return;
            
            if (contactedObjects.Remove(obj) && showDebugInfo)
            {
                Debug.Log($"[ContainerMover] {name}: 物体离开 {obj.name}，当前接触数: {contactedObjects.Count}");
            }
        }
        
        private bool HasDestroyTag(GameObject obj)
        {
            if (destroyWithTags == null || destroyWithTags.Length == 0) return false;
            
            string objTag = obj.tag;
            foreach (string tag in destroyWithTags)
            {
                if (!string.IsNullOrEmpty(tag) && objTag == tag)
                    return true;
            }
            return false;
        }
        
        void OnDestroy()
        {
            // 添加销毁确认日志
            if (showDebugInfo)
            {
                Debug.Log($"[ContainerMover] OnDestroy {name} - 对象正在被销毁！当前计数: {currentCount}");
            }
        }
        
        // Child attachment via collision removed
        
        void OnOperationTimeEnded()
        {
            currentCount++;
            
            if (showDebugInfo)
            {
                Debug.Log($"ContainerMover on {gameObject.name}: 第{currentCount}次operationtime结束，触发条件: {currentCount} >= {triggerCount} && !{hasMoved}");
            }
            
            // 检查是否达到触发次数
            if (currentCount >= triggerCount && !hasMoved)
            {
                if (showDebugInfo)
                {
                    if (delayBeforeMoving > 0f)
                    {
                        Debug.Log($"ContainerMover on {gameObject.name}: 触发条件满足，将在 {delayBeforeMoving} 秒后开始移动！");
                    }
                    else
                    {
                        Debug.Log($"ContainerMover on {gameObject.name}: 触发条件满足，立即开始移动！");
                    }
                }
                StartCoroutine(MoveByOffsetWithDelay());
            }
            else
            {
                if (showDebugInfo)
                {
                    Debug.Log($"ContainerMover on {gameObject.name}: 触发条件不满足，跳过移动");
                }
            }
        }
        
        IEnumerator MoveByOffsetWithDelay()
        {
            // 如果设置了延迟，先等待
            if (delayBeforeMoving > 0f)
            {
                yield return new WaitForSeconds(delayBeforeMoving);
                
                if (showDebugInfo)
                {
                    Debug.Log($"ContainerMover on {gameObject.name}: 延迟结束，现在开始移动！");
                }
            }
            
            // 开始移动
            yield return StartCoroutine(MoveByOffset());
        }
        
        IEnumerator MoveByOffset()
        {
            hasMoved = true;
            
            // 计算目标位置
            Vector3 offset = new Vector3(moveX, moveY, moveZ);
            Vector3 startPos = useWorldSpace ? transform.position : transform.localPosition;
            Vector3 endPos = startPos + offset;
            
            if (showDebugInfo)
            {
                Debug.Log($"ContainerMover on {gameObject.name}: 开始移动，起始位置: {startPos}，目标位置: {endPos}，移动距离: {offset}");
            }
            
            // 清零速度
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            
            float distance = Vector3.Distance(startPos, endPos);
            float duration = distance / moveSpeed;
            float elapsedTime = 0f;
            
            // 使用FixedUpdate的等待方式
            WaitForFixedUpdate waitForFixed = new WaitForFixedUpdate();
            
            while (elapsedTime < duration)
            {
                elapsedTime += Time.fixedDeltaTime;
                float progress = Mathf.Clamp01(elapsedTime / duration);
                
                Vector3 targetPos = Vector3.Lerp(startPos, endPos, progress);
                
                // 使用Rigidbody.MovePosition进行物理移动
                if (useWorldSpace)
                {
                    rb.MovePosition(targetPos);
                }
                else
                {
                    // 本地坐标需要转换为世界坐标
                    Vector3 worldPos = transform.parent != null 
                        ? transform.parent.TransformPoint(targetPos) 
                        : targetPos;
                    rb.MovePosition(worldPos);
                }
                
                yield return waitForFixed; // 等待下一个物理帧
            }
            
            // 确保到达目标位置
            if (useWorldSpace)
            {
                rb.MovePosition(endPos);
            }
            else
            {
                Vector3 worldPos = transform.parent != null 
                    ? transform.parent.TransformPoint(endPos) 
                    : endPos;
                rb.MovePosition(worldPos);
            }
            
            // 移动完成后清零速度
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            
            if (showDebugInfo)
            {
                Debug.Log($"ContainerMover on {gameObject.name}: 移动完成！最终位置: {rb.position}");
            }
            
            // 移动完成后自动销毁
            if (autoDestroyAfterMove)
            {
                StartCoroutine(DestroyAfterDelay());
            }
        }
        
        /// <summary>
        /// 延迟销毁Container（包括子物体）
        /// </summary>
        IEnumerator DestroyAfterDelay()
        {
            if (showDebugInfo)
            {
                Debug.Log($"ContainerMover on {gameObject.name}: 开始销毁倒计时，延迟: {destroyDelay}秒");
            }
            
            yield return new WaitForSeconds(destroyDelay);
            
            // 先销毁所有接触的物体
            if (contactedObjects.Count > 0)
            {
                if (showDebugInfo)
                {
                    Debug.Log($"[ContainerMover] {name}: 准备销毁 {contactedObjects.Count} 个接触物体");
                }
                
                // 复制到列表避免迭代时修改集合
                List<GameObject> objectsToDestroy = new List<GameObject>(contactedObjects);
                
                foreach (GameObject obj in objectsToDestroy)
                {
                    if (obj != null)
                    {
                        if (showDebugInfo)
                        {
                            Debug.Log($"[ContainerMover] {name}: 销毁接触物体 {obj.name}");
                        }
                        Destroy(obj);
                    }
                }
                
                contactedObjects.Clear();
            }
            
            // 等待一帧确保接触物体先销毁
            yield return null;
            
            // 销毁Container本身
            if (showDebugInfo)
            {
                Debug.Log($"ContainerMover on {gameObject.name}: 销毁Container本身");
            }
            
            // 添加销毁前的详细信息
            Debug.Log($"[ContainerMover] 准备销毁对象: {gameObject.name}, 位置: {transform.position}, 层级: {transform.root.name}");
            
            // 销毁根对象（确保销毁整个容器）
            Destroy(transform.root.gameObject);
        }
        
        // Child attachment helpers removed
        
        // 手动触发移动（用于测试）
        [ContextMenu("Test Move")]
        public void TestMove()
        {
            if (!hasMoved)
            {
                if (showDebugInfo)
                {
                    Debug.Log($"ContainerMover on {gameObject.name}: 手动测试移动");
                }
                StartCoroutine(MoveByOffset());
            }
            else
            {
                if (showDebugInfo)
                {
                    Debug.Log($"ContainerMover on {gameObject.name}: 已经移动过了，无法再次移动");
                }
            }
        }
        
        // 强制移动（忽略hasMoved状态）
        [ContextMenu("Force Move")]
        public void ForceMove()
        {
            if (showDebugInfo)
            {
                Debug.Log($"ContainerMover on {gameObject.name}: 强制移动");
            }
            StartCoroutine(MoveByOffset());
        }
        
        // Child attachment test removed
        
        // 手动销毁Container（包括子物体）
        [ContextMenu("Manual Destroy")]
        public void ManualDestroy()
        {
            if (showDebugInfo)
            {
                Debug.Log($"ContainerMover on {gameObject.name}: 手动销毁Container");
            }
            StartCoroutine(DestroyAfterDelay());
        }
        
        // 重置到初始位置
        [ContextMenu("Reset Position")]
        public void ResetPosition()
        {
            hasMoved = false;
            currentCount = 0;
            
            if (useWorldSpace)
            {
                transform.position = initialPosition;
            }
            else
            {
                transform.localPosition = initialPosition;
            }
            
            if (showDebugInfo)
            {
                Debug.Log($"ContainerMover on {gameObject.name}: 已重置到初始位置");
            }
        }
        
        void OnDrawGizmosSelected()
        {
            // 在Scene视图中绘制移动路径
            Vector3 startPos = useWorldSpace ? transform.position : transform.localPosition;
            Vector3 endPos = startPos + new Vector3(moveX, moveY, moveZ);
            
            // 绘制起始位置
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(startPos, 0.5f);
            
            // 绘制目标位置
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(endPos, 0.5f);
            
            // 绘制移动路径
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(startPos, endPos);
            
            // 绘制移动方向箭头
            Vector3 direction = (endPos - startPos).normalized;
            Vector3 arrowEnd = startPos + direction * 1f;
            Gizmos.DrawLine(startPos, arrowEnd);
            
            // 绘制接触物体连线
            if (Application.isPlaying && contactedObjects != null && contactedObjects.Count > 0)
            {
                Gizmos.color = Color.cyan;
                foreach (GameObject obj in contactedObjects)
                {
                    if (obj != null)
                    {
                        Gizmos.DrawLine(transform.position, obj.transform.position);
                        Gizmos.DrawWireSphere(obj.transform.position, 0.3f);
                    }
                }
            }
        }
    }
}