using UnityEngine;
using TMPro;

namespace ConveyorSystem
{
    public class ObjectSorterUI : MonoBehaviour
    {
        [Header("UI引用")]
        [Tooltip("显示正确分类数量的文本")]
        public TextMeshProUGUI correctCountText;
        
        [Tooltip("显示错误分类数量的文本")]
        public TextMeshProUGUI wrongCountText;
        
        [Tooltip("显示总分类数量的文本")]
        public TextMeshProUGUI totalCountText;
        
        [Tooltip("显示错误率的文本")]
        public TextMeshProUGUI errorRateText;
        
        [Tooltip("显示完整统计信息的文本")]
        public TextMeshProUGUI statsText;

        [Header("显示设置")]
        [Tooltip("是否显示百分比符号")]
        public bool showPercentage = true;
        
        [Tooltip("错误率的小数位数")]
        [Range(0, 3)]
        public int errorRateDecimalPlaces = 1;
        
        [Tooltip("更新频率（秒）")]
        [Range(0.1f, 2f)]
        public float updateInterval = 0.5f;

        [Header("颜色设置")]
        [Tooltip("正确分类文本颜色")]
        public Color correctColor = Color.green;
        
        [Tooltip("错误分类文本颜色")]
        public Color wrongColor = Color.red;
        
        [Tooltip("错误率文本颜色")]
        public Color errorRateColor = Color.orange;

        private ObjectSorter objectSorter;
        private float lastUpdateTime;

        private void Start()
        {
            // 查找ObjectSorter
            objectSorter = FindObjectOfType<ObjectSorter>();
            
            if (objectSorter == null)
            {
                Debug.LogWarning("[ObjectSorterUI] 找不到ObjectSorter组件！");
                return;
            }

            // 初始化显示
            UpdateDisplay();
        }

        private void Update()
        {
            if (objectSorter == null) return;

            // 按间隔更新显示
            if (Time.time - lastUpdateTime >= updateInterval)
            {
                UpdateDisplay();
                lastUpdateTime = Time.time;
            }
        }

        private void UpdateDisplay()
        {
            if (objectSorter == null) return;

            int correctCount = objectSorter.SortedCorrectlyCount;
            int wrongCount = objectSorter.SortedWrongCount;
            int totalCount = correctCount + wrongCount;
            float errorRate = objectSorter.ErrorRate;

            // 更新正确分类数量
            if (correctCountText != null)
            {
                correctCountText.text = $"正确分类: {correctCount}";
                correctCountText.color = correctColor;
            }

            // 更新错误分类数量
            if (wrongCountText != null)
            {
                wrongCountText.text = $"错误分类: {wrongCount}";
                wrongCountText.color = wrongColor;
            }

            // 更新总分类数量
            if (totalCountText != null)
            {
                totalCountText.text = $"总计: {totalCount}";
            }

            // 更新错误率
            if (errorRateText != null)
            {
                string errorRateString;
                if (showPercentage)
                {
                    errorRateString = string.Format("错误率: {0:P" + errorRateDecimalPlaces + "}", errorRate);
                }
                else
                {
                    errorRateString = string.Format("错误率: {0:F" + errorRateDecimalPlaces + "}", errorRate);
                }
                
                errorRateText.text = errorRateString;
                errorRateText.color = errorRateColor;
            }

            // 更新完整统计信息
            if (statsText != null)
            {
                statsText.text = objectSorter.GetStatisticsString();
            }
        }

        // 公共方法：手动更新显示
        [ContextMenu("手动更新显示")]
        public void ManualUpdateDisplay()
        {
            UpdateDisplay();
        }

        // 公共方法：重置所有文本
        [ContextMenu("重置显示")]
        public void ResetDisplay()
        {
            if (correctCountText != null) correctCountText.text = "正确分类: 0";
            if (wrongCountText != null) wrongCountText.text = "错误分类: 0";
            if (totalCountText != null) totalCountText.text = "总计: 0";
            if (errorRateText != null) errorRateText.text = "错误率: 0%";
            if (statsText != null) statsText.text = "正确分类: 0, 错误分类: 0, 总计: 0, 错误率: 0%";
        }

        // 公共方法：设置显示格式
        public void SetDisplayFormat(bool showPercent, int decimalPlaces)
        {
            showPercentage = showPercent;
            errorRateDecimalPlaces = Mathf.Clamp(decimalPlaces, 0, 3);
            UpdateDisplay();
        }

        // 公共方法：设置更新频率
        public void SetUpdateInterval(float interval)
        {
            updateInterval = Mathf.Clamp(interval, 0.1f, 2f);
        }

        // 公共方法：获取当前统计信息
        public string GetCurrentStats()
        {
            if (objectSorter == null) return "ObjectSorter未找到";
            return objectSorter.GetStatisticsString();
        }

        // 公共方法：检查ObjectSorter是否存在
        public bool HasObjectSorter()
        {
            return objectSorter != null;
        }

        // 在Inspector中验证设置
        private void OnValidate()
        {
            errorRateDecimalPlaces = Mathf.Clamp(errorRateDecimalPlaces, 0, 3);
            updateInterval = Mathf.Clamp(updateInterval, 0.1f, 2f);
        }
    }
}
