using UnityEngine;
using TMPro;

namespace ConveyorSystem
{
    /// <summary>
    /// 在UI上显示预期物品数量
    /// </summary>
    public class ExpectedItemsDisplay : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("ExpectedItemsCalculator 脚本引用")]
        public ExpectedItemsCalculator calculator;
        
        [Header("UI Elements")]
        [Tooltip("显示预期物品数的文本")]
        public TextMeshProUGUI expectedItemsText;
        
        [Header("Display Settings")]
        [Tooltip("是否显示详细信息")]
        public bool showDetailedInfo = false;
        [Tooltip("更新频率（秒）")]
        public float updateInterval = 1.0f;
        
        [Header("Formatting")]
        [Tooltip("文本前缀")]
        public string prefix = "预期物品数: ";
        [Tooltip("文本后缀")]
        public string suffix = " 个";
        [Tooltip("小数位数")]
        public int decimalPlaces = 1;
        
        private float lastUpdateTime = 0f;

        private void Start()
        {
            // 自动查找 ExpectedItemsCalculator（如果未指定）
            if (calculator == null)
            {
                calculator = FindObjectOfType<ExpectedItemsCalculator>();
                if (calculator == null)
                {
                    Debug.LogError("ExpectedItemsDisplay: 找不到 ExpectedItemsCalculator 脚本！");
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
            if (expectedItemsText == null || calculator == null)
                return;

            // 重新计算
            calculator.CalculateExpectedItems();

            float expectedItems = calculator.GetExpectedItems();
            float cycleTime = calculator.GetTotalCycleTime();
            
            if (showDetailedInfo)
            {
                // 显示详细信息
                expectedItemsText.text = $"{prefix}{expectedItems.ToString($"F{decimalPlaces}")}{suffix}\n" +
                                       $"(循环时间: {cycleTime:F1}秒)";
            }
            else
            {
                // 简单显示
                expectedItemsText.text = $"{prefix}{expectedItems.ToString($"F{decimalPlaces}")}{suffix}";
            }
        }
        
        /// <summary>
        /// 手动刷新显示
        /// </summary>
        [ContextMenu("手动刷新显示")]
        public void RefreshDisplay()
        {
            UpdateDisplay();
            Debug.Log("ExpectedItemsDisplay: 已手动刷新显示");
        }
    }
}








