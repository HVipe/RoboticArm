using UnityEngine;

namespace ConveyorSystem
{
    /// <summary>
    /// 可分类物体组件 - 用于标记已分类的物体
    /// </summary>
    public class SortableObject : MonoBehaviour
    {
        [Header("分类状态")]
        [SerializeField] private bool isSorted = false;
        [SerializeField] private bool isCorrectlySorted = false;
        [SerializeField] private float sortTime = 0f;
        
        // 🔴 已移除所有视觉反馈相关代码
        
        // 公共属性
        public bool IsSorted => isSorted;
        public bool IsCorrectlySorted => isCorrectlySorted;
        public float SortTime => sortTime;
        
        // 🔴 Start 方法已移除（不再需要获取渲染器）
        
        /// <summary>
        /// 设置分类状态
        /// </summary>
        public void SetSorted(bool sorted, bool isCorrect)
        {
            isSorted = sorted;
            isCorrectlySorted = isCorrect;
            sortTime = Time.time;
            
            // 🔴 已移除所有视觉反馈逻辑
            
            Debug.Log($"[SortableObject] {gameObject.name} 分类状态: {(isCorrect ? "正确" : "错误")}, 时间: {sortTime}");
        }
        
        // 🔴 UpdateVisualFeedback 方法已完全移除
        
        /// <summary>
        /// 重置分类状态
        /// </summary>
        public void ResetSortState()
        {
            isSorted = false;
            isCorrectlySorted = false;
            sortTime = 0f;
            
            // 🔴 已移除视觉反馈重置逻辑
            
            Debug.Log($"[SortableObject] {gameObject.name} 分类状态已重置");
        }
        
        /// <summary>
        /// 获取分类信息字符串
        /// </summary>
        public string GetSortInfo()
        {
            if (!isSorted)
            {
                return "未分类";
            }
            
            string status = isCorrectlySorted ? "正确" : "错误";
            return $"已分类({status}) - {sortTime:F1}s";
        }
        
        /// <summary>
        /// 检查物体是否可以被重新分类
        /// </summary>
        public bool CanBeResorted()
        {
            return !isSorted;
        }
        
        // 🔴 OnDestroy 和 OnValidate 方法已移除（不再需要清理材质）
    }
}




