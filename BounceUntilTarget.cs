using UnityEngine;

namespace ConveyorSystem
{
    /// <summary>
    /// 反弹脚本：物体碰撞时反弹，直到碰到特定tag物体为止
    /// </summary>
    public class BounceUntilTarget : MonoBehaviour
    {
        [Header("反弹设置")]
        [Tooltip("目标tag，碰到此tag的物体时停止反弹")]
        public string targetTag = "Target";
        
        [Tooltip("不会反弹的物体tag列表（碰到这些tag的物体时不反弹，直接穿过或停止）")]
        public string[] noBounceTag = new string[0];
        
        [Tooltip("反弹力度（0-1，1为完全弹性碰撞）")]
        [Range(0f, 1f)]
        public float bounceForce = 0.8f;
        
        [Tooltip("反弹时的速度衰减（0-1，1为不衰减）")]
        [Range(0f, 1f)]
        public float velocityDamping = 0.9f;
        
        [Tooltip("是否在碰到目标后停止移动")]
        public bool stopOnTarget = true;
        
        [Header("反堆叠设置")]
        [Tooltip("启用反堆叠推力：碰到同类物体时，给对方施加随机推力")]
        public bool enableAntiStackPush = true;
        
        [Tooltip("同类物体tag列表：碰到这些tag的物体时，会给对方施加推力")]
        public string[] sameTypeTag = new string[0];
        
        [Tooltip("推力强度范围（最小值）")]
        public float pushForceMin = 0.5f;
        
        [Tooltip("推力强度范围（最大值）")]
        public float pushForceMax = 1.5f;
        
        [Tooltip("向上推力的比例（0-1，0为纯水平，1为纯向上）")]
        [Range(0f, 1f)]
        public float upwardBias = 0.3f;
        
        [Header("调试")]
        [Tooltip("是否显示调试信息")]
        public bool showDebugInfo = true;
        
        // 私有变量
        private Rigidbody rb;
        private bool hasReachedTarget = false;
        private int bounceCount = 0;
        private Vector3 lastVelocity;
        
        void Start()
        {
            // 获取Rigidbody组件
            rb = GetComponent<Rigidbody>();
            if (rb == null)
            {
                Debug.LogError($"BounceUntilTarget: 物体 {gameObject.name} 没有Rigidbody组件！");
                enabled = false;
                return;
            }
            
            
            if (showDebugInfo)
            {
                Debug.Log($"BounceUntilTarget: 物体 {gameObject.name} 开始反弹，目标tag: {targetTag}");
            }
        }
        
        void Update()
        {
            // 记录当前速度
            if (rb != null)
            {
                lastVelocity = rb.linearVelocity;
            }
        }
        
        void OnCollisionEnter(Collision collision)
        {
            // 反堆叠推力：如果碰到同类物体，给对方施加推力
            if (enableAntiStackPush && IsSameTypeObject(collision.gameObject))
            {
                ApplyAntiStackPush(collision);
            }
            
            // 如果已经到达目标，不再处理碰撞
            if (hasReachedTarget)
            {
                return;
            }
            
            // 检查是否碰到目标tag
            if (collision.gameObject.CompareTag(targetTag))
            {
                OnReachTarget(collision);
                return;
            }
            
            // 检查是否碰到不反弹的tag
            if (HasNoBounceTag(collision.gameObject))
            {
                OnHitNoBounceObject(collision);
                return;
            }
            
            // 处理反弹
            HandleBounce(collision);
        }
        
        /// <summary>
        /// 处理反弹逻辑
        /// </summary>
        private void HandleBounce(Collision collision)
        {
            if (rb == null) return;
            
            // 计算反弹方向
            Vector3 bounceDirection = Vector3.Reflect(lastVelocity.normalized, collision.contacts[0].normal);
            
            // 应用反弹力度（不衰减，保持原始速度）
            float currentSpeed = lastVelocity.magnitude;
            float newSpeed = currentSpeed * bounceForce;
            
            // 设置新的速度（不应用速度衰减）
            rb.linearVelocity = bounceDirection * newSpeed;
            
            bounceCount++;
            
            if (showDebugInfo)
            {
                Debug.Log($"BounceUntilTarget: 物体 {gameObject.name} 第 {bounceCount} 次反弹，碰撞物体: {collision.gameObject.name}, 新速度: {rb.linearVelocity.magnitude:F2}");
            }
        }
        
        /// <summary>
        /// 到达目标时的处理
        /// </summary>
        private void OnReachTarget(Collision collision)
        {
            hasReachedTarget = true;
            
            if (stopOnTarget && rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            
            if (showDebugInfo)
            {
                Debug.Log($"BounceUntilTarget: 物体 {gameObject.name} 到达目标 {collision.gameObject.name}，反弹次数: {bounceCount}");
            }
        }
        
        /// <summary>
        /// 检查物体是否有不反弹的tag
        /// </summary>
        private bool HasNoBounceTag(GameObject obj)
        {
            if (noBounceTag == null || noBounceTag.Length == 0)
            {
                return false;
            }
            
            foreach (string tag in noBounceTag)
            {
                if (!string.IsNullOrEmpty(tag) && obj.CompareTag(tag))
                {
                    return true;
                }
            }
            
            return false;
        }
        
        /// <summary>
        /// 碰到不反弹物体时的处理
        /// </summary>
        private void OnHitNoBounceObject(Collision collision)
        {
            if (showDebugInfo)
            {
                Debug.Log($"BounceUntilTarget: 物体 {gameObject.name} 碰到不反弹物体 {collision.gameObject.name} (tag: {collision.gameObject.tag})，不进行反弹");
            }
            
            // 不做任何处理，让物理引擎自然处理碰撞
            // 物体会根据物理材质的摩擦力和弹性系数来表现
        }
        
        /// <summary>
        /// 检查是否为同类物体
        /// </summary>
        private bool IsSameTypeObject(GameObject obj)
        {
            if (sameTypeTag == null || sameTypeTag.Length == 0)
            {
                return false;
            }
            
            foreach (string tag in sameTypeTag)
            {
                if (!string.IsNullOrEmpty(tag) && obj.CompareTag(tag))
                {
                    return true;
                }
            }
            
            return false;
        }
        
        /// <summary>
        /// 施加反堆叠推力
        /// </summary>
        private void ApplyAntiStackPush(Collision collision)
        {
            // 获取被碰撞物体的 Rigidbody
            Rigidbody otherRb = collision.gameObject.GetComponent<Rigidbody>();
            if (otherRb == null)
            {
                return; // 对方没有刚体，无法施加力
            }
            
            // 计算随机推力方向（主要是水平方向 + 一点向上）
            Vector3 horizontalDir = new Vector3(
                Random.Range(-1f, 1f),
                0f,
                Random.Range(-1f, 1f)
            ).normalized;
            
            // 混合水平和向上方向
            Vector3 pushDirection = Vector3.Lerp(horizontalDir, Vector3.up, upwardBias).normalized;
            
            // 随机推力强度
            float pushForce = Random.Range(pushForceMin, pushForceMax);
            
            // 施加力
            otherRb.AddForce(pushDirection * pushForce, ForceMode.Impulse);
            
            if (showDebugInfo)
            {
                Debug.Log($"BounceUntilTarget: 物体 {gameObject.name} 碰到同类物体 {collision.gameObject.name}");
                Debug.Log($"  - 施加推力: 方向={pushDirection}, 强度={pushForce:F2}");
            }
        }
    }
}
