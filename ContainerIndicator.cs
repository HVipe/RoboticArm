using UnityEngine;
using System.Collections.Generic;
using System.Linq;

namespace ConveyorSystem
{
    /// <summary>
    /// 容器指示器 - 检测指定标签的物体接触，控制指示器显示/隐藏
    /// </summary>
    public class ContainerIndicator : MonoBehaviour
    {
        [Header("Detection Settings")]
        public List<string> targetTags = new List<string> { "Item" }; // 要检测的物体标签列表
        public bool useTrigger = true; // 是否使用Trigger检测（推荐）
        
        [Header("Indicator Settings")]
        public GameObject indicatorObject; // 要显示/隐藏的指示器物体
        public bool invertLogic = false; // 是否反转逻辑（有物体时隐藏，无物体时显示）
        
        [Header("Advanced Settings")]
        public float detectionDelay = 0.1f; // 检测延迟，避免快速进出时的闪烁
        public bool showDebugInfo = true; // 是否显示调试信息
        
        [Header("Audio Feedback")]
        public bool enableAudioFeedback = false; // 是否启用音效反馈
        public AudioClip enterSound; // 物体进入时的音效
        public AudioClip exitSound; // 物体离开时的音效
        public AudioSource audioSource; // 音频源（为空则自动查找）
        
        // 私有变量
        private int contactCount = 0; // 当前接触的物体数量
        private bool isIndicatorActive = false; // 指示器当前状态
        private Coroutine detectionDelayCoroutine; // 检测延迟协程
        private AudioSource cachedAudioSource; // 缓存的音频源
        
        void Start()
        {
            // 自动查找音频源
            if (enableAudioFeedback && audioSource == null)
            {
                cachedAudioSource = GetComponent<AudioSource>();
                if (cachedAudioSource == null)
                {
                    cachedAudioSource = gameObject.AddComponent<AudioSource>();
                }
            }
            else
            {
                cachedAudioSource = audioSource;
            }
            
            // 初始化指示器状态为隐藏
            if (indicatorObject != null)
            {
                indicatorObject.SetActive(false);
                isIndicatorActive = false;
            }
            
            if (showDebugInfo)
            {
                Debug.Log($"ContainerIndicator: 初始化完成");
                Debug.Log($"目标标签: [{string.Join(", ", targetTags)}]");
                Debug.Log($"指示器物体: {(indicatorObject != null ? indicatorObject.name : "未设置")}");
                Debug.Log($"使用Trigger: {useTrigger}");
            }
        }
        
        void OnTriggerEnter(Collider other)
        {
            if (showDebugInfo)
            {
                Debug.Log($"ContainerIndicator: 检测到物体进入 - '{other.gameObject.name}' (标签: '{other.gameObject.tag}')");
                Debug.Log($"使用Trigger检测: {useTrigger}");
                Debug.Log($"目标标签列表: [{string.Join(", ", targetTags)}]");
                Debug.Log($"指示器物体: {(indicatorObject != null ? indicatorObject.name : "未设置")}");
            }
            
            if (!useTrigger) 
            {
                if (showDebugInfo)
                {
                    Debug.Log("ContainerIndicator: 未使用Trigger检测，跳过");
                }
                return;
            }
            
            if (targetTags.Contains(other.gameObject.tag))
            {
                contactCount++;
                
                if (showDebugInfo)
                {
                    Debug.Log($"ContainerIndicator: ✓ 匹配目标标签 - '{other.gameObject.name}' (标签: '{other.gameObject.tag}')");
                    Debug.Log($"当前接触数量: {contactCount}");
                }
                
                // 播放进入音效
                if (enableAudioFeedback && enterSound != null && cachedAudioSource != null)
                {
                    cachedAudioSource.PlayOneShot(enterSound);
                }
                
                // 延迟更新指示器，避免快速进出时的闪烁
                if (detectionDelay > 0)
                {
                    if (detectionDelayCoroutine != null)
                    {
                        StopCoroutine(detectionDelayCoroutine);
                    }
                    detectionDelayCoroutine = StartCoroutine(DelayedUpdateIndicator());
                }
                else
                {
                    UpdateIndicator(true);
                }
            }
            else
            {
                if (showDebugInfo)
                {
                    Debug.Log($"ContainerIndicator: ✗ 标签不匹配 - '{other.gameObject.tag}' 不在目标列表中");
                }
            }
        }
        
        void OnTriggerExit(Collider other)
        {
            if (!useTrigger) return;
            
            if (targetTags.Contains(other.gameObject.tag))
            {
                contactCount = Mathf.Max(0, contactCount - 1); // 确保不会小于0
                
                if (showDebugInfo)
                {
                    Debug.Log($"ContainerIndicator: 物体离开 - '{other.gameObject.name}' (标签: '{other.gameObject.tag}')");
                    Debug.Log($"当前接触数量: {contactCount}");
                }
                
                // 播放离开音效
                if (enableAudioFeedback && exitSound != null && cachedAudioSource != null)
                {
                    cachedAudioSource.PlayOneShot(exitSound);
                }
                
                // 延迟更新指示器
                if (detectionDelay > 0)
                {
                    if (detectionDelayCoroutine != null)
                    {
                        StopCoroutine(detectionDelayCoroutine);
                    }
                    detectionDelayCoroutine = StartCoroutine(DelayedUpdateIndicator());
                }
                else
                {
                    UpdateIndicator(false);
                }
            }
        }
        
        void OnCollisionEnter(Collision collision)
        {
            if (useTrigger) return;
            
            if (targetTags.Contains(collision.gameObject.tag))
            {
                contactCount++;
                
                if (showDebugInfo)
                {
                    Debug.Log($"ContainerIndicator: 物体碰撞进入 - '{collision.gameObject.name}' (标签: '{collision.gameObject.tag}')");
                    Debug.Log($"当前接触数量: {contactCount}");
                }
                
                UpdateIndicator(true);
            }
        }
        
        void OnCollisionExit(Collision collision)
        {
            if (useTrigger) return;
            
            if (targetTags.Contains(collision.gameObject.tag))
            {
                contactCount = Mathf.Max(0, contactCount - 1);
                
                if (showDebugInfo)
                {
                    Debug.Log($"ContainerIndicator: 物体碰撞离开 - '{collision.gameObject.name}' (标签: '{collision.gameObject.tag}')");
                    Debug.Log($"当前接触数量: {contactCount}");
                }
                
                UpdateIndicator(false);
            }
        }
        
        /// <summary>
        /// 延迟更新指示器
        /// </summary>
        private System.Collections.IEnumerator DelayedUpdateIndicator()
        {
            yield return new WaitForSeconds(detectionDelay);
            UpdateIndicator(contactCount > 0);
        }
        
        /// <summary>
        /// 更新指示器状态
        /// </summary>
        private void UpdateIndicator(bool hasContact)
        {
            if (showDebugInfo)
            {
                Debug.Log($"ContainerIndicator: 开始更新指示器状态");
                Debug.Log($"指示器物体: {(indicatorObject != null ? indicatorObject.name : "未设置")}");
                Debug.Log($"接触状态: {(hasContact ? "有物体" : "无物体")}");
                Debug.Log($"反转逻辑: {invertLogic}");
                Debug.Log($"当前指示器状态: {(isIndicatorActive ? "显示" : "隐藏")}");
            }
            
            if (indicatorObject == null)
            {
                if (showDebugInfo)
                {
                    Debug.LogError("ContainerIndicator: 指示器物体未设置！请检查 Inspector 中的 indicatorObject 字段");
                }
                return;
            }
            
            // 应用反转逻辑
            bool shouldBeActive = invertLogic ? !hasContact : hasContact;
            
            if (showDebugInfo)
            {
                Debug.Log($"ContainerIndicator: 计算后的目标状态 - {(shouldBeActive ? "显示" : "隐藏")}");
            }
            
            // 更新指示器状态
            if (isIndicatorActive != shouldBeActive)
            {
                indicatorObject.SetActive(shouldBeActive);
                isIndicatorActive = shouldBeActive;
                
                if (showDebugInfo)
                {
                    Debug.Log($"ContainerIndicator: ✓ 指示器状态已更新 - {(shouldBeActive ? "显示" : "隐藏")}");
                    Debug.Log($"指示器物体激活状态: {indicatorObject.activeInHierarchy}");
                }
            }
            else
            {
                if (showDebugInfo)
                {
                    Debug.Log($"ContainerIndicator: 指示器状态无需更改，当前状态: {(shouldBeActive ? "显示" : "隐藏")}");
                }
            }
        }
        
        /// <summary>
        /// 手动设置指示器状态
        /// </summary>
        public void SetIndicatorActive(bool active)
        {
            if (indicatorObject != null)
            {
                indicatorObject.SetActive(active);
                isIndicatorActive = active;
                
                if (showDebugInfo)
                {
                    Debug.Log($"ContainerIndicator: 手动设置指示器状态 - {(active ? "显示" : "隐藏")}");
                }
            }
        }
        
        /// <summary>
        /// 获取当前接触的物体数量
        /// </summary>
        public int GetContactCount()
        {
            return contactCount;
        }
        
        /// <summary>
        /// 检查是否有目标物体接触
        /// </summary>
        public bool HasContact()
        {
            return contactCount > 0;
        }
        
        /// <summary>
        /// 重置接触计数
        /// </summary>
        public void ResetContactCount()
        {
            contactCount = 0;
            UpdateIndicator(false);
            
            if (showDebugInfo)
            {
                Debug.Log("ContainerIndicator: 接触计数已重置");
            }
        }
        
        void OnDrawGizmosSelected()
        {
            if (indicatorObject != null)
            {
                // 绘制从容器到指示器的连接线
                Gizmos.color = Color.cyan;
                Gizmos.DrawLine(transform.position, indicatorObject.transform.position);
                
                // 绘制指示器位置
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireCube(indicatorObject.transform.position, Vector3.one * 0.5f);
            }
        }
    }
}
