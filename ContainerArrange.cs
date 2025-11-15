using UnityEngine;
using System.Collections;

namespace ConveyorSystem
{
    /// <summary>
    /// 容器整理脚本：当特定物体接触容器时，容器会受到力的作用（震动效果），
    /// 通过物理引擎将接触的物体推开，避免堆叠
    /// 
    /// 使用方法：
    /// 1. 将此脚本挂载到容器物体上（有 Collider + Rigidbody）
    /// 2. 确保 Rigidbody 设置为 Kinematic（不会被推动）
    /// 3. 设置 targetTags 为需要触发的物体tag
    /// </summary>
    public class ContainerArrange : MonoBehaviour
    {
        [Header("触发设置")]
        [Tooltip("触发效果的物体tag列表（例如：CubeWhite, CubeBlack）")]
        public string[] targetTags = new string[0];
        
        [Header("力的设置")]
        [Tooltip("在X轴方向施加的力")]
        public float forceX = 5f;
        
        [Tooltip("在Y轴方向施加的力")]
        public float forceY = 0f;
        
        [Tooltip("在Z轴方向施加的力")]
        public float forceZ = 0f;
        
        [Tooltip("力的持续时间（秒）")]
        public float forceDuration = 0.1f;
        
        [Header("冷却设置")]
        [Tooltip("两次触发之间的最小间隔时间（防止频繁触发）")]
        public float cooldownTime = 0.5f;
        
        [Header("调试")]
        [Tooltip("是否显示调试信息")]
        public bool showDebugInfo = true;
        
        // 私有变量
        private bool isApplyingForce = false;
        private float lastTriggerTime = 0f;
        private Rigidbody rb;
        
        void Start()
        {
            // 获取 Rigidbody 组件
            rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                // 确保是 Kinematic，避免被推动
                rb.isKinematic = true;
            }
            else
            {
                Debug.LogWarning($"ContainerArrange: 物体 {gameObject.name} 没有 Rigidbody 组件！建议添加 Rigidbody 并设置为 Kinematic");
            }
            
            if (showDebugInfo)
            {
                Debug.Log($"ContainerArrange: 初始化完成");
                Debug.Log($"  - 物体: {gameObject.name}");
                Debug.Log($"  - 力: X={forceX}, Y={forceY}, Z={forceZ}");
                Debug.Log($"  - 持续时间: {forceDuration}秒");
            }
        }
        
        void OnCollisionEnter(Collision collision)
        {
            // 检查是否在冷却中
            if (Time.time - lastTriggerTime < cooldownTime)
            {
                if (showDebugInfo)
                {
                    Debug.Log($"ContainerArrange: 冷却中，忽略碰撞: {collision.gameObject.name}");
                }
                return;
            }
            
            // 检查是否为目标tag
            if (IsTargetTag(collision.gameObject))
            {
                if (showDebugInfo)
                {
                    Debug.Log($"ContainerArrange: 检测到目标物体: {collision.gameObject.name} (tag: {collision.gameObject.tag})");
                }
                
                // 触发力的施加
                if (!isApplyingForce)
                {
                    StartCoroutine(ApplyForceToContacts(collision));
                    lastTriggerTime = Time.time;
                }
            }
        }
        
        /// <summary>
        /// 检查物体是否为目标tag
        /// </summary>
        private bool IsTargetTag(GameObject obj)
        {
            if (targetTags == null || targetTags.Length == 0)
            {
                return false;
            }
            
            foreach (string tag in targetTags)
            {
                if (!string.IsNullOrEmpty(tag) && obj.CompareTag(tag))
                {
                    return true;
                }
            }
            
            return false;
        }
        
        /// <summary>
        /// 对接触物体施加力
        /// </summary>
        private IEnumerator ApplyForceToContacts(Collision collision)
        {
            isApplyingForce = true;
            
            // 获取碰撞物体的 Rigidbody
            Rigidbody otherRb = collision.gameObject.GetComponent<Rigidbody>();
            if (otherRb == null)
            {
                if (showDebugInfo)
                {
                    Debug.LogWarning($"ContainerArrange: 目标物体 {collision.gameObject.name} 没有 Rigidbody，无法施加力");
                }
                isApplyingForce = false;
                yield break;
            }
            
            // 构造力的向量（局部坐标）
            Vector3 forceVector = new Vector3(forceX, forceY, forceZ);
            
            // 转换为世界坐标
            Vector3 worldForce = transform.TransformDirection(forceVector);
            
            if (showDebugInfo)
            {
                Debug.Log($"ContainerArrange: 开始施加力");
                Debug.Log($"  - 目标物体: {collision.gameObject.name}");
                Debug.Log($"  - 力向量（局部）: {forceVector}");
                Debug.Log($"  - 力向量（世界）: {worldForce}");
                Debug.Log($"  - 持续时间: {forceDuration}秒");
            }
            
            // 施加力（使用 ForceMode.Impulse 产生瞬时冲量）
            otherRb.AddForce(worldForce, ForceMode.Impulse);
            
            // 等待力的持续时间
            yield return new WaitForSeconds(forceDuration);
            
            if (showDebugInfo)
            {
                Debug.Log($"ContainerArrange: 力施加完成");
            }
            
            isApplyingForce = false;
        }
        
        /// <summary>
        /// 在Scene视图中绘制力的方向
        /// </summary>
        private void OnDrawGizmosSelected()
        {
            // 绘制力的方向（红色箭头）
            Vector3 forceVector = new Vector3(forceX, forceY, forceZ);
            Vector3 worldForce = Application.isPlaying 
                ? transform.TransformDirection(forceVector) 
                : forceVector;
            
            Gizmos.color = Color.red;
            Gizmos.DrawRay(transform.position, worldForce.normalized * 2f);
            Gizmos.DrawSphere(transform.position + worldForce.normalized * 2f, 0.1f);
        }
    }
}

