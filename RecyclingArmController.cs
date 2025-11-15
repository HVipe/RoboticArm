using UnityEngine;

namespace ConveyorSystem
{
    /// <summary>
    /// 回收机械臂控制器 - 允许机械臂从箱子中取出物体
    /// </summary>
    public class RecyclingArmController : MonoBehaviour
    {
        [Header("机械臂引用")]
        public RoboticArmController roboticArm;
        public Forearm forearm;
        
        [Header("回收设置")]
        public float recyclingRange = 3f;
        public LayerMask recyclableLayerMask = -1;
        public KeyCode recyclingKey = KeyCode.R;
        
        [Header("回收效果")]
        public GameObject recyclingEffect;
        public AudioClip recyclingSound;
        
        [Header("调试")]
        public bool showDebugInfo = true;
        
        private AudioSource audioSource;
        
        private void Start()
        {
            // 自动查找机械臂组件
            if (roboticArm == null)
            {
                roboticArm = FindFirstObjectByType<RoboticArmController>();
            }
            
            if (forearm == null)
            {
                forearm = FindFirstObjectByType<Forearm>();
            }
            
            // 获取音频源
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }
        }
        
        private void Update()
        {
            // 检查回收输入
            if (Input.GetKeyDown(recyclingKey))
            {
                TryRecycleObject();
            }
        }
        
        /// <summary>
        /// 尝试回收物体
        /// </summary>
        private void TryRecycleObject()
        {
            if (roboticArm == null || forearm == null)
            {
                Debug.LogWarning("[RecyclingArmController] 机械臂组件未找到！");
                return;
            }
            
            // 查找可回收的物体
            GameObject recyclableObject = FindNearestRecyclableObject();
            if (recyclableObject != null)
            {
                StartRecyclingProcess(recyclableObject);
            }
            else
            {
                if (showDebugInfo)
                {
                    Debug.Log("[RecyclingArmController] 没有找到可回收的物体");
                }
            }
        }
        
        /// <summary>
        /// 查找最近的可回收物体
        /// </summary>
        private GameObject FindNearestRecyclableObject()
        {
            GameObject nearestObject = null;
            float nearestDistance = float.MaxValue;
            
            // 查找所有已分类的物体
            SortableObject[] sortableObjects = FindObjectsOfType<SortableObject>();
            foreach (var sortableObject in sortableObjects)
            {
                if (sortableObject.IsSorted)
                {
                    float distance = Vector3.Distance(transform.position, sortableObject.transform.position);
                    if (distance <= recyclingRange && distance < nearestDistance)
                    {
                        nearestObject = sortableObject.gameObject;
                        nearestDistance = distance;
                    }
                }
            }
            
            return nearestObject;
        }
        
        /// <summary>
        /// 开始回收过程
        /// </summary>
        private void StartRecyclingProcess(GameObject targetObject)
        {
            if (showDebugInfo)
            {
                Debug.Log($"[RecyclingArmController] 开始回收物体: {targetObject.name}");
            }
            
            // 播放回收音效
            if (recyclingSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(recyclingSound);
            }
            
            // 创建回收效果
            if (recyclingEffect != null)
            {
                Instantiate(recyclingEffect, targetObject.transform.position, Quaternion.identity);
            }
            
            // 重置物体分类状态
            SortableObject sortableObject = targetObject.GetComponent<SortableObject>();
            if (sortableObject != null)
            {
                sortableObject.ResetSortState();
            }
            
            // 从ObjectSorter的已分类集合中移除
            ObjectSorter objectSorter = FindFirstObjectByType<ObjectSorter>();
            if (objectSorter != null)
            {
                objectSorter.RemoveFromSortedObjects(targetObject);
            }
            
            // 可选：将物体移动到机械臂附近
            Vector3 recyclingPosition = transform.position + Vector3.up * 1f;
            targetObject.transform.position = recyclingPosition;
            
            // 可选：触发机械臂抓取
            if (roboticArm != null)
            {
                // 这里可以调用机械臂的抓取方法
                // roboticArm.GrabObject(targetObject);
            }
        }
        
        /// <summary>
        /// 获取可回收物体列表
        /// </summary>
        public System.Collections.Generic.List<GameObject> GetRecyclableObjects()
        {
            var recyclableObjects = new System.Collections.Generic.List<GameObject>();
            
            SortableObject[] sortableObjects = FindObjectsOfType<SortableObject>();
            foreach (var sortableObject in sortableObjects)
            {
                if (sortableObject.IsSorted)
                {
                    float distance = Vector3.Distance(transform.position, sortableObject.transform.position);
                    if (distance <= recyclingRange)
                    {
                        recyclableObjects.Add(sortableObject.gameObject);
                    }
                }
            }
            
            return recyclableObjects;
        }
        
        /// <summary>
        /// 显示回收提示
        /// </summary>
        private void OnGUI()
        {
            if (!showDebugInfo) return;
            
            GUILayout.BeginArea(new Rect(10, 120, 300, 100));
            GUILayout.Label($"按 {recyclingKey} 键回收已分类的物体");
            
            int recyclableCount = GetRecyclableObjects().Count;
            GUILayout.Label($"可回收物体数量: {recyclableCount}");
            GUILayout.EndArea();
        }
        
        /// <summary>
        /// 绘制回收范围
        /// </summary>
        private void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, recyclingRange);
        }
    }
}




