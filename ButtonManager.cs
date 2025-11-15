using UnityEngine;
using System.Collections.Generic;

namespace ConveyorSystem
{
    [System.Serializable]
    public class TagMapping
    {
        public string buttonTag;      // 按钮标签（如 "TennisButton"）
        public string objectTag;      // 对应的物体标签（如 "Tennis"）
    }

    public class ButtonManager : MonoBehaviour
    {
        [Header("Tag Mappings")]
        public List<TagMapping> tagMappings = new List<TagMapping>();
        
        [Header("References")]
        public ConveyorBelt conveyorBelt;    // 传送带引用
        public Forearm forearm;              // 前臂引用
        
        [Header("Debug")]
        public bool showDebugInfo = true;    // 显示调试信息
        
        private void Start()
        {
            InitializeReferences();
            ValidateMappings();
            
            if (showDebugInfo)
            {
                Debug.Log($"ButtonManager: 初始化完成，共配置 {tagMappings.Count} 个标签映射");
                foreach (var mapping in tagMappings)
                {
                    Debug.Log($"  - {mapping.buttonTag} → {mapping.objectTag}");
                }
            }
        }
        
        /// <summary>
        /// 初始化引用
        /// </summary>
        private void InitializeReferences()
        {
            // 自动查找 ConveyorBelt
            if (conveyorBelt == null)
            {
                conveyorBelt = FindFirstObjectByType<ConveyorBelt>();
                if (conveyorBelt == null)
                {
                    Debug.LogError("ButtonManager: 找不到 ConveyorBelt！");
                }
            }
            
            // 自动查找 Forearm
            if (forearm == null)
            {
                forearm = FindFirstObjectByType<Forearm>();
                if (forearm == null)
                {
                    Debug.LogError("ButtonManager: 找不到 Forearm！");
                }
            }
        }
        
        /// <summary>
        /// 验证标签映射
        /// </summary>
        private void ValidateMappings()
        {
            for (int i = tagMappings.Count - 1; i >= 0; i--)
            {
                var mapping = tagMappings[i];
                if (string.IsNullOrEmpty(mapping.buttonTag) || string.IsNullOrEmpty(mapping.objectTag))
                {
                    Debug.LogWarning($"ButtonManager: 移除无效的标签映射 {i}");
                    tagMappings.RemoveAt(i);
                }
            }
        }
        
        /// <summary>
        /// 根据按钮标签获取对应的物体标签
        /// </summary>
        /// <param name="buttonTag">按钮标签</param>
        /// <returns>对应的物体标签，如果没有映射返回null</returns>
        public string GetObjectTagForButton(string buttonTag)
        {
            if (string.IsNullOrEmpty(buttonTag))
            {
                if (showDebugInfo)
                {
                    Debug.LogWarning("ButtonManager: 按钮标签为空");
                }
                return null;
            }
            
            foreach (var mapping in tagMappings)
            {
                if (mapping.buttonTag == buttonTag)
                {
                    if (showDebugInfo)
                    {
                        Debug.Log($"ButtonManager: 找到映射关系 {buttonTag} → {mapping.objectTag}");
                    }
                    return mapping.objectTag;
                }
            }
            
            if (showDebugInfo)
            {
                Debug.LogWarning($"ButtonManager: 找不到按钮标签 '{buttonTag}' 的映射关系");
            }
            
            return null;
        }
        
        /// <summary>
        /// 检查是否有按钮标签的映射关系
        /// </summary>
        /// <param name="buttonTag">按钮标签</param>
        /// <returns>是否有映射</returns>
        public bool HasMappingForButton(string buttonTag)
        {
            if (string.IsNullOrEmpty(buttonTag)) return false;
            
            foreach (var mapping in tagMappings)
            {
                if (mapping.buttonTag == buttonTag)
                {
                    return true;
                }
            }
            
            return false;
        }
        
        /// <summary>
        /// 获取 ConveyorBelt 引用
        /// </summary>
        /// <returns>ConveyorBelt 引用</returns>
        public ConveyorBelt GetConveyorBelt()
        {
            return conveyorBelt;
        }
        
        /// <summary>
        /// 获取 Forearm 引用
        /// </summary>
        /// <returns>Forearm 引用</returns>
        public Forearm GetForearm()
        {
            return forearm;
        }
        
        /// <summary>
        /// 添加标签映射
        /// </summary>
        /// <param name="buttonTag">按钮标签</param>
        /// <param name="objectTag">物体标签</param>
        public void AddTagMapping(string buttonTag, string objectTag)
        {
            if (string.IsNullOrEmpty(buttonTag) || string.IsNullOrEmpty(objectTag))
            {
                Debug.LogWarning("ButtonManager: 无法添加空的标签映射");
                return;
            }
            
            // 检查是否已存在
            foreach (var mapping in tagMappings)
            {
                if (mapping.buttonTag == buttonTag)
                {
                    mapping.objectTag = objectTag;
                    if (showDebugInfo)
                    {
                        Debug.Log($"ButtonManager: 更新映射关系 {buttonTag} → {objectTag}");
                    }
                    return;
                }
            }
            
            // 添加新的映射
            var newMapping = new TagMapping
            {
                buttonTag = buttonTag,
                objectTag = objectTag
            };
            
            tagMappings.Add(newMapping);
            
            if (showDebugInfo)
            {
                Debug.Log($"ButtonManager: 添加新映射关系 {buttonTag} → {objectTag}");
            }
        }
        
        /// <summary>
        /// 移除标签映射
        /// </summary>
        /// <param name="buttonTag">按钮标签</param>
        public void RemoveTagMapping(string buttonTag)
        {
            for (int i = tagMappings.Count - 1; i >= 0; i--)
            {
                if (tagMappings[i].buttonTag == buttonTag)
                {
                    tagMappings.RemoveAt(i);
                    if (showDebugInfo)
                    {
                        Debug.Log($"ButtonManager: 移除映射关系 {buttonTag}");
                    }
                    return;
                }
            }
        }
        
        /// <summary>
        /// 清空所有标签映射
        /// </summary>
        public void ClearAllMappings()
        {
            tagMappings.Clear();
            if (showDebugInfo)
            {
                Debug.Log("ButtonManager: 清空所有标签映射");
            }
        }
    }
}
