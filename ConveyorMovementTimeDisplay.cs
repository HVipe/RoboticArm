using UnityEngine;
using TMPro;

namespace ConveyorSystem
{
    /// <summary>
    /// 显示ConveyorBelt移动时间的UI组件
    /// </summary>
    public class ConveyorMovementTimeDisplay : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("要显示移动时间的ConveyorBelt脚本")]
        public ConveyorBelt conveyorBelt;
        
        [Header("UI Elements")]
        [Tooltip("显示移动时间的文本")]
        public TextMeshProUGUI movementTimeText;
        
        [Header("Display Settings")]
        [Tooltip("是否显示详细信息")]
        public bool showDetailedInfo = false;
        [Tooltip("更新频率（秒）")]
        public float updateInterval = 0.5f;
        
        [Header("Formatting")]
        [Tooltip("文本前缀")]
        public string prefix = "传送带移动时间: ";
        [Tooltip("文本后缀")]
        public string suffix = "秒";
        [Tooltip("小数位数")]
        public int decimalPlaces = 2;
        
        private float lastUpdateTime = 0f;

        private void Start()
        {
            // 自动查找ConveyorBelt（如果未指定）
            if (conveyorBelt == null)
            {
                conveyorBelt = FindObjectOfType<ConveyorBelt>();
                if (conveyorBelt == null)
                {
                    Debug.LogError("ConveyorMovementTimeDisplay: 找不到ConveyorBelt脚本！");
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
            if (movementTimeText == null || conveyorBelt == null)
                return;

            float currentTime = conveyorBelt.CalculatedMovementTime;
            
            if (showDetailedInfo)
            {
                // 显示详细信息（包含所有三个档次）
                movementTimeText.text = $"传送带移动时间:\n" +
                                       $"快速: {conveyorBelt.FastMovementTime:F1}秒\n" +
                                       $"中速: {conveyorBelt.MediumMovementTime:F1}秒\n" +
                                       $"慢速: {conveyorBelt.SlowMovementTime:F1}秒\n" +
                                       $"当前: {currentTime:F1}秒";
            }
            else
            {
                // 简单显示（只显示当前档次）
                movementTimeText.text = $"{prefix}{currentTime.ToString($"F{decimalPlaces}")}{suffix}";
            }
        }
        
        /// <summary>
        /// 手动刷新显示
        /// </summary>
        [ContextMenu("手动刷新显示")]
        public void RefreshDisplay()
        {
            UpdateDisplay();
            Debug.Log("ConveyorMovementTimeDisplay: 已手动刷新显示");
        }
    }
}

