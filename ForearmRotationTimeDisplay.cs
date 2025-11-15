using UnityEngine;
using TMPro;

namespace ConveyorSystem
{
    /// <summary>
    /// 显示Forearm旋转时间的UI组件
    /// </summary>
    public class ForearmRotationTimeDisplay : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("要显示旋转时间的Forearm脚本")]
        public Forearm forearm;
        
        [Header("UI Elements")]
        [Tooltip("显示旋转时间的文本")]
        public TextMeshProUGUI rotationTimeText;
        
        [Header("Display Settings")]
        [Tooltip("是否显示详细信息")]
        public bool showDetailedInfo = false;
        [Tooltip("更新频率（秒）")]
        public float updateInterval = 0.5f;
        
        [Header("Formatting")]
        [Tooltip("文本前缀")]
        public string prefix = "旋转时间: ";
        [Tooltip("文本后缀")]
        public string suffix = "秒";
        [Tooltip("小数位数")]
        public int decimalPlaces = 1;
        
        private float lastUpdateTime = 0f;

        private void Start()
        {
            // 自动查找Forearm（如果未指定）
            if (forearm == null)
            {
                forearm = FindObjectOfType<Forearm>();
                if (forearm == null)
                {
                    Debug.LogError("ForearmRotationTimeDisplay: 找不到Forearm脚本！");
                }
            }
            
            // 立即更新一次
            UpdateDisplay();
        }

        private void Update()
        {
            // 按更新频率更新显示
            if (Time.time - lastUpdateTime >= updateInterval)
            {
                UpdateDisplay();
                lastUpdateTime = Time.time;
            }
        }

        /// <summary>
        /// 更新显示内容
        /// </summary>
        private void UpdateDisplay()
        {
            if (rotationTimeText == null || forearm == null)
                return;

            float rotationTime = forearm.FixedTotalRotationTime;
            
            if (showDetailedInfo)
            {
                // 显示详细信息
                rotationTimeText.text = $"{prefix}{rotationTime.ToString($"F{decimalPlaces}")}{suffix}\n" +
                                       $"(所有标签统一)";
            }
            else
            {
                // 简单显示
                rotationTimeText.text = $"{prefix}{rotationTime.ToString($"F{decimalPlaces}")}{suffix}";
            }
        }
        
        /// <summary>
        /// 手动刷新显示
        /// </summary>
        [ContextMenu("手动刷新显示")]
        public void RefreshDisplay()
        {
            UpdateDisplay();
            Debug.Log("ForearmRotationTimeDisplay: 已手动刷新显示");
        }
    }
}








