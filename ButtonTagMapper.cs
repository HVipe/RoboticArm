using UnityEngine;

namespace ConveyorSystem
{
    public class ButtonTagMapper : MonoBehaviour
    {
        [Header("References")]
        public ButtonManager buttonManager;           // 按钮管理器引用
        
        [Header("Settings")]
        public KeyCode triggerKey = KeyCode.E;        // 触发键（默认E键）
        public float interactionDistance = 3f;        // 交互距离
        
        [Header("Debug")]
        public bool showDebugInfo = true;             // 显示调试信息
        
        // 组件引用
        private ButtonManager localButtonManager;
        private Transform playerTransform;             // 玩家位置（用于距离检测）
        
        private void Start()
        {
            InitializeComponents();
            
            if (showDebugInfo)
            {
                Debug.Log($"ButtonTagMapper: 物体 '{gameObject.name}' 初始化完成，标签: '{gameObject.tag}'，按 {triggerKey} 键触发");
            }
        }
        
        private void Update()
        {
            // 检测按键输入
            if (Input.GetKeyDown(triggerKey))
            {
                CheckAndTriggerAction();
            }
        }
        
        /// <summary>
        /// 初始化组件
        /// </summary>
        private void InitializeComponents()
        {
            // 查找ButtonManager
            if (buttonManager == null)
            {
                buttonManager = FindFirstObjectByType<ButtonManager>();
                if (buttonManager == null)
                {
                    Debug.LogError($"ButtonTagMapper: 物体 '{gameObject.name}' 找不到ButtonManager！");
                }
            }
            
            localButtonManager = buttonManager;
            
            // 查找玩家位置（用于距离检测）
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                playerTransform = player.transform;
            }
            else
            {
                // 如果没有Player标签，使用Camera位置
                Camera mainCamera = Camera.main;
                if (mainCamera != null)
                {
                    playerTransform = mainCamera.transform;
                }
            }
        }
        
        /// <summary>
        /// 检查并触发动作
        /// </summary>
        private void CheckAndTriggerAction()
        {
            // 检查距离
            if (!IsPlayerInRange())
            {
                if (showDebugInfo)
                {
                    Debug.Log($"ButtonTagMapper: 玩家距离太远，无法触发 '{gameObject.name}'");
                }
                return;
            }
            
            if (showDebugInfo)
            {
                Debug.Log($"ButtonTagMapper: 玩家按 {triggerKey} 键触发物体 '{gameObject.name}'");
            }
            
            ProcessButtonAction();
        }
        
        /// <summary>
        /// 检查玩家是否在交互范围内
        /// </summary>
        /// <returns>是否在范围内</returns>
        private bool IsPlayerInRange()
        {
            if (playerTransform == null) return true; // 如果找不到玩家位置，默认允许
            
            float distance = Vector3.Distance(transform.position, playerTransform.position);
            return distance <= interactionDistance;
        }
        
        /// <summary>
        /// 处理按钮动作
        /// </summary>
        private void ProcessButtonAction()
        {
            if (localButtonManager == null)
            {
                Debug.LogError($"ButtonTagMapper: 物体 '{gameObject.name}' 没有ButtonManager引用！");
                return;
            }
            
            // 获取物体标签
            string objectTag = gameObject.tag;
            if (string.IsNullOrEmpty(objectTag))
            {
                Debug.LogWarning($"ButtonTagMapper: 物体 '{gameObject.name}' 没有设置标签！");
                return;
            }
            
            if (showDebugInfo)
            {
                Debug.Log($"ButtonTagMapper: 处理物体标签 '{objectTag}' 的动作");
            }
            
            // 获取对应的物体标签
            string targetObjectTag = localButtonManager.GetObjectTagForButton(objectTag);
            if (string.IsNullOrEmpty(targetObjectTag))
            {
                if (showDebugInfo)
                {
                    Debug.Log($"ButtonTagMapper: 物体标签 '{objectTag}' 没有对应的映射关系，无事发生");
                }
                return;
            }
            
            if (showDebugInfo)
            {
                Debug.Log($"ButtonTagMapper: 找到映射关系 {objectTag} → {targetObjectTag}，开始处理");
            }
            
            // 执行标签更改和旋转
            ExecuteTagChangeAndRotation(targetObjectTag);
        }
        
        /// <summary>
        /// 执行标签更改和旋转
        /// </summary>
        /// <param name="targetObjectTag">目标物体标签</param>
        private void ExecuteTagChangeAndRotation(string targetObjectTag)
        {
            if (localButtonManager == null) return;
            
            ConveyorBelt conveyorBelt = localButtonManager.GetConveyorBelt();
            Forearm forearm = localButtonManager.GetForearm();
            
            if (conveyorBelt == null)
            {
                Debug.LogError($"ButtonTagMapper: 无法获取ConveyorBelt引用！");
                return;
            }
            
            if (forearm == null)
            {
                Debug.LogError($"ButtonTagMapper: 无法获取Forearm引用！");
                return;
            }
            
            // 🔴 核心逻辑：找到当前存在的由ConveyorBelt脚本生成的对象
            GameObject targetObject = FindConveyorBeltGeneratedObject();
            if (targetObject == null)
            {
                if (showDebugInfo)
                {
                    Debug.Log($"ButtonTagMapper: 没有找到ConveyorBelt生成的对象，无事发生");
                }
                return;
            }
            
            if (showDebugInfo)
            {
                Debug.Log($"ButtonTagMapper: 找到目标对象 '{targetObject.name}'，当前标签: '{targetObject.tag}'");
            }
            
            // 🔴 新增：检查物体是否已被夹取，如果已夹取则不允许改变标签
            bool isGrabbed = IsObjectGrabbed(targetObject);
            if (isGrabbed)
            {
                if (showDebugInfo)
                {
                    Debug.LogWarning($"ButtonTagMapper: 物体已被夹取，不允许通过按钮改变标签");
                }
                return;
            }
            
                        // 🔴 新增：禁用错误识别功能
            if (forearm != null)
            {
                forearm.DisableErrorRateByButton();
                if (showDebugInfo)
                {
                    Debug.Log($"ButtonTagMapper: 已禁用错误识别功能，机械臂将按正确标签旋转");
                }
            }
            
            // 更改物体标签
            string oldTag = targetObject.tag;
            targetObject.tag = targetObjectTag;

            if (showDebugInfo)
            {
                Debug.Log($"ButtonTagMapper: 物体标签已更改: '{oldTag}' → '{targetObjectTag}'");
            }
            
            // 🔴 触发前臂旋转到新标签对应的位置
            TriggerForearmRotation(forearm, targetObject);
        }
        
        /// <summary>
        /// 找到当前存在的由ConveyorBelt脚本生成的对象
        /// </summary>
        /// <returns>找到的对象，如果没找到返回null</returns>
        private GameObject FindConveyorBeltGeneratedObject()
        {
            if (showDebugInfo)
            {
                Debug.Log($"ButtonTagMapper: 开始查找ConveyorBelt生成的对象");
            }
            
            // 🔴 查找策略：查找所有可能的新生成物体
            // 通过名称判断（假设新生成的物体名称包含 "(Clone)"）
            GameObject[] allObjects = GameObject.FindObjectsOfType<GameObject>();
            var clonedObjects = new System.Collections.Generic.List<GameObject>();
            
            foreach (GameObject obj in allObjects)
            {
                if (obj.name.Contains("(Clone)"))
                {
                    clonedObjects.Add(obj);
                }
            }
            
            if (showDebugInfo)
            {
                Debug.Log($"ButtonTagMapper: 场景中所有包含 '(Clone)' 的物体数量: {clonedObjects.Count}");
                for (int i = 0; i < clonedObjects.Count; i++)
                {
                    Debug.Log($"  - Clone 物体 {i}: {clonedObjects[i].name} (标签: {clonedObjects[i].tag})");
                }
            }
            
            if (clonedObjects.Count > 0)
            {
                // 返回第一个找到的Clone物体
                GameObject targetObject = clonedObjects[0];
                
                if (showDebugInfo)
                {
                    Debug.Log($"ButtonTagMapper: 选择物体: {targetObject.name}");
                }
                
                return targetObject;
            }
            
            if (showDebugInfo)
            {
                Debug.LogWarning($"ButtonTagMapper: 没有找到任何Clone物体");
            }
            
            return null;
        }
        
        /// <summary>
        /// 触发前臂旋转（只有未夹取的物体会调用此方法）
        /// </summary>
        /// <param name="forearm">前臂引用</param>
        /// <param name="targetObject">目标物体</param>
        private void TriggerForearmRotation(Forearm forearm, GameObject targetObject)
        {
            if (forearm == null || targetObject == null) return;
            
            if (showDebugInfo)
            {
                Debug.Log($"ButtonTagMapper: 触发前臂旋转到物体 '{targetObject.name}' (标签: '{targetObject.tag}')");
            }
            
            // 🔴 物体未夹取，执行抓取前的旋转逻辑
            if (showDebugInfo)
            {
                Debug.Log($"ButtonTagMapper: 物体未夹取，执行抓取前旋转到新标签位置");
                Debug.Log($"ButtonTagMapper: 物体当前标签: {targetObject.tag}");
            }
            forearm.RotateToPreGrabPosition(targetObject);
            
            // 🔴 添加调试信息：检查forearm状态
            if (showDebugInfo)
            {
                Debug.Log($"ButtonTagMapper: 调用RotateToPreGrabPosition后，forearm.IsRotating: {forearm.IsRotating}");
            }
        }
        
        /// <summary>
        /// 检查物体是否已被夹取
        /// </summary>
        /// <param name="targetObject">目标物体</param>
        /// <returns>是否已被夹取</returns>
        private bool IsObjectGrabbed(GameObject targetObject)
        {
            if (targetObject == null) return false;
            
            // 🔴 检查物体的父物体是否为夹爪位置
            Transform parent = targetObject.transform.parent;
            if (parent != null)
            {
                // 检查父物体名称是否包含夹爪相关关键词
                string parentName = parent.name.ToLower();
                bool isClipPosition = parentName.Contains("clip") || 
                                    parentName.Contains("grip") || 
                                    parentName.Contains("grab") ||
                                    parentName.Contains("arm");
                
                if (showDebugInfo)
                {
                    Debug.Log($"ButtonTagMapper: 物体父物体: {parent.name}, 是否为夹爪位置: {isClipPosition}");
                }
                
                return isClipPosition;
            }
            
            return false;
        }
        

        
        /// <summary>
        /// 手动触发动作（供外部调用）
        /// </summary>
        public void TriggerAction()
        {
            if (showDebugInfo)
            {
                Debug.Log($"ButtonTagMapper: 手动触发物体 '{gameObject.name}' 动作");
            }
            
            ProcessButtonAction();
        }
        
        /// <summary>
        /// 设置ButtonManager引用
        /// </summary>
        /// <param name="manager">ButtonManager引用</param>
        public void SetButtonManager(ButtonManager manager)
        {
            buttonManager = manager;
            localButtonManager = manager;
            
            if (showDebugInfo)
            {
                Debug.Log($"ButtonTagMapper: 物体 '{gameObject.name}' 已设置ButtonManager引用");
            }
        }
        
        /// <summary>
        /// 获取物体标签
        /// </summary>
        /// <returns>物体标签</returns>
        public string GetObjectTag()
        {
            return gameObject.tag;
        }
        
        /// <summary>
        /// 检查是否有有效的映射关系
        /// </summary>
        /// <returns>是否有有效映射</returns>
        public bool HasValidMapping()
        {
            if (localButtonManager == null) return false;
            
            string objectTag = gameObject.tag;
            return !string.IsNullOrEmpty(objectTag) && localButtonManager.HasMappingForButton(objectTag);
        }
        
        /// <summary>
        /// 获取映射的物体标签
        /// </summary>
        /// <returns>映射的物体标签，如果没有映射返回null</returns>
        public string GetMappedObjectTag()
        {
            if (localButtonManager == null) return null;
            
            string objectTag = gameObject.tag;
            return localButtonManager.GetObjectTagForButton(objectTag);
        }
        
        /// <summary>
        /// 在Scene视图中显示交互范围
        /// </summary>
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, interactionDistance);
        }
    }
}
