using UnityEngine;
using System.Collections.Generic;

namespace ConveyorSystem
{
    /// <summary>
    /// 物体回收系统 - 允许从箱子中取出物体
    /// </summary>
    public class ObjectRecycler : MonoBehaviour
    {
        [Header("回收设置")]
        public float pickupRange = 2f;
        public LayerMask objectLayerMask = -1;
        public KeyCode pickupKey = KeyCode.E;
        
        [Header("回收效果")]
        public GameObject pickupEffect;
        public AudioClip pickupSound;
        public float pickupForce = 5f;
        
        [Header("调试")]
        public bool showDebugInfo = true;
        public bool showGizmos = true;
        
        private Camera playerCamera;
        private AudioSource audioSource;
        
        private void Start()
        {
            // 获取主摄像机
            playerCamera = Camera.main;
            if (playerCamera == null)
            {
                playerCamera = FindFirstObjectByType<Camera>();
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
            // 检查拾取输入
            if (Input.GetKeyDown(pickupKey))
            {
                TryPickupObject();
            }
        }
        
        /// <summary>
        /// 尝试拾取物体
        /// </summary>
        private void TryPickupObject()
        {
            if (playerCamera == null) return;
            
            // 从摄像机中心发射射线
            Ray ray = playerCamera.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0));
            RaycastHit hit;
            
            if (Physics.Raycast(ray, out hit, pickupRange, objectLayerMask))
            {
                GameObject hitObject = hit.collider.gameObject;
                
                // 检查是否是已分类的物体
                SortableObject sortableObject = hitObject.GetComponent<SortableObject>();
                if (sortableObject != null && sortableObject.IsSorted)
                {
                    PickupObject(hitObject, sortableObject);
                }
                else
                {
                    if (showDebugInfo)
                    {
                        Debug.Log($"[ObjectRecycler] 物体 {hitObject.name} 未被分类，无法拾取");
                    }
                }
            }
            else
            {
                if (showDebugInfo)
                {
                    Debug.Log("[ObjectRecycler] 没有检测到可拾取的物体");
                }
            }
        }
        
        /// <summary>
        /// 拾取物体
        /// </summary>
        private void PickupObject(GameObject obj, SortableObject sortableObject)
        {
            if (showDebugInfo)
            {
                Debug.Log($"[ObjectRecycler] 拾取物体: {obj.name}, 分类状态: {sortableObject.GetSortInfo()}");
            }
            
            // 播放拾取音效
            if (pickupSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(pickupSound);
            }
            
            // 创建拾取效果
            if (pickupEffect != null)
            {
                Instantiate(pickupEffect, obj.transform.position, Quaternion.identity);
            }
            
            // 重置分类状态
            sortableObject.ResetSortState();
            
            // 从ObjectSorter的已分类集合中移除
            ObjectSorter objectSorter = FindFirstObjectByType<ObjectSorter>();
            if (objectSorter != null)
            {
                // 通过反射调用私有方法移除物体
                var method = typeof(ObjectSorter).GetMethod("RemoveFromSortedObjects", 
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (method != null)
                {
                    method.Invoke(objectSorter, new object[] { obj });
                }
            }
            
            // 给物体一个向上的力
            Rigidbody rb = obj.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.AddForce(Vector3.up * pickupForce, ForceMode.Impulse);
            }
            
            // 可选：将物体移动到玩家附近
            Vector3 pickupPosition = transform.position + Vector3.up * 1f + transform.forward * 1f;
            obj.transform.position = pickupPosition;
        }
        
        /// <summary>
        /// 获取可拾取物体列表
        /// </summary>
        public List<GameObject> GetPickupableObjects()
        {
            List<GameObject> pickupableObjects = new List<GameObject>();
            
            // 查找所有已分类的物体
            SortableObject[] sortableObjects = FindObjectsOfType<SortableObject>();
            foreach (var sortableObject in sortableObjects)
            {
                if (sortableObject.IsSorted)
                {
                    pickupableObjects.Add(sortableObject.gameObject);
                }
            }
            
            return pickupableObjects;
        }
        
        /// <summary>
        /// 显示拾取提示
        /// </summary>
        private void OnGUI()
        {
            if (!showDebugInfo) return;
            
            // 显示拾取提示
            GUILayout.BeginArea(new Rect(10, 10, 300, 100));
            GUILayout.Label($"按 {pickupKey} 键拾取已分类的物体");
            
            // 显示可拾取物体数量
            int pickupableCount = GetPickupableObjects().Count;
            GUILayout.Label($"可拾取物体数量: {pickupableCount}");
            GUILayout.EndArea();
        }
        
        /// <summary>
        /// 绘制拾取范围
        /// </summary>
        private void OnDrawGizmos()
        {
            if (!showGizmos) return;
            
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, pickupRange);
            
            // 绘制拾取方向
            Gizmos.color = Color.blue;
            Gizmos.DrawRay(transform.position, transform.forward * pickupRange);
        }
    }
}




