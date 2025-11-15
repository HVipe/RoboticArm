using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ConveyorSystem
{
    /// <summary>
    /// 倒计时UI控制器 - 管理倒计时显示的UI元素
    /// </summary>
    public class CountdownUI : MonoBehaviour
    {
        [Header("UI 组件")]
        public TextMeshProUGUI countdownText;
        public Slider countdownSlider;
        public Image countdownFill;
        public Image backgroundImage;
        
        [Header("动画设置")]
        public bool enablePulseAnimation = true;
        public float pulseSpeed = 2f;
        public float pulseScale = 1.1f;
        
        [Header("颜色设置")]
        public Color normalColor = Color.white;
        public Color warningColor = Color.yellow;
        public Color criticalColor = Color.red;
        public Color backgroundColor = new Color(0, 0, 0, 0.5f);
        
        [Header("调试")]
        public bool showDebugInfo = true;
        
        private SpawnCountdownDisplay countdownDisplay;
        private Vector3 originalScale;
        private bool isPulsing = false;
        
        private void Start()
        {
            // 查找倒计时显示组件
            countdownDisplay = FindFirstObjectByType<SpawnCountdownDisplay>();
            if (countdownDisplay == null)
            {
                Debug.LogError("CountdownUI: 找不到 SpawnCountdownDisplay 组件！");
                return;
            }
            
            // 保存原始缩放
            originalScale = transform.localScale;
            
            // 初始化UI
            InitializeUI();
            
            if (showDebugInfo)
            {
                Debug.Log("CountdownUI: UI控制器已启动");
            }
        }
        
        private void Update()
        {
            if (countdownDisplay == null) return;
            
            UpdateCountdownDisplay();
            UpdatePulseAnimation();
        }
        
        /// <summary>
        /// 初始化UI
        /// </summary>
        private void InitializeUI()
        {
            // 设置背景颜色
            if (backgroundImage != null)
            {
                backgroundImage.color = backgroundColor;
            }
            
            // 设置进度条初始值
            if (countdownSlider != null)
            {
                countdownSlider.value = 0f;
                countdownSlider.maxValue = 1f;
            }
            
            // 设置文本初始值
            if (countdownText != null)
            {
                countdownText.text = "准备中...";
                countdownText.color = normalColor;
            }
        }
        
        /// <summary>
        /// 更新倒计时显示
        /// </summary>
        private void UpdateCountdownDisplay()
        {
            float modifiedTime = countdownDisplay.GetModifiedTime();
            float progress = countdownDisplay.GetCountdownProgress();
            
            // 更新文本
            if (countdownText != null)
            {
                countdownText.text = $"Operation Time: {modifiedTime:F1}s";
                
                // 根据剩余时间改变颜色
                if (modifiedTime <= 0.5f)
                {
                    countdownText.color = criticalColor;
                    isPulsing = true;
                }
                else if (modifiedTime <= 1f)
                {
                    countdownText.color = warningColor;
                    isPulsing = true;
                }
                else
                {
                    countdownText.color = normalColor;
                    isPulsing = false;
                }
            }
            
            // 更新进度条
            if (countdownSlider != null)
            {
                countdownSlider.value = progress;
                
                // 更新进度条颜色
                if (countdownFill != null)
                {
                    if (modifiedTime <= 0.5f)
                    {
                        countdownFill.color = criticalColor;
                    }
                    else if (modifiedTime <= 1f)
                    {
                        countdownFill.color = warningColor;
                    }
                    else
                    {
                        countdownFill.color = normalColor;
                    }
                }
            }
        }
        
        /// <summary>
        /// 更新脉冲动画
        /// </summary>
        private void UpdatePulseAnimation()
        {
            if (!enablePulseAnimation || !isPulsing) return;
            
            float pulse = Mathf.Sin(Time.time * pulseSpeed) * 0.1f + 1f;
            transform.localScale = originalScale * pulse * pulseScale;
        }
        
        /// <summary>
        /// 显示倒计时UI
        /// </summary>
        public void ShowCountdown()
        {
            gameObject.SetActive(true);
            
            if (showDebugInfo)
            {
                Debug.Log("CountdownUI: 显示倒计时UI");
            }
        }
        
        /// <summary>
        /// 隐藏倒计时UI
        /// </summary>
        public void HideCountdown()
        {
            gameObject.SetActive(false);
            
            if (showDebugInfo)
            {
                Debug.Log("CountdownUI: 隐藏倒计时UI");
            }
        }
        
        /// <summary>
        /// 切换倒计时UI显示状态
        /// </summary>
        public void ToggleCountdown()
        {
            gameObject.SetActive(!gameObject.activeInHierarchy);
            
            if (showDebugInfo)
            {
                Debug.Log($"CountdownUI: 切换倒计时UI显示状态为: {gameObject.activeInHierarchy}");
            }
        }
        
        /// <summary>
        /// 设置倒计时文本格式
        /// </summary>
        /// <param name="format">文本格式</param>
        public void SetCountdownFormat(string format)
        {
            if (countdownText != null)
            {
                // 这里可以添加自定义格式设置
                if (showDebugInfo)
                {
                    Debug.Log($"CountdownUI: 设置倒计时格式为: {format}");
                }
            }
        }
        
        /// <summary>
        /// 设置颜色主题
        /// </summary>
        /// <param name="normal">正常颜色</param>
        /// <param name="warning">警告颜色</param>
        /// <param name="critical">危险颜色</param>
        public void SetColorTheme(Color normal, Color warning, Color critical)
        {
            normalColor = normal;
            warningColor = warning;
            criticalColor = critical;
            
            if (showDebugInfo)
            {
                Debug.Log("CountdownUI: 已更新颜色主题");
            }
        }
        
        /// <summary>
        /// 显示调试信息
        /// </summary>
        [ContextMenu("显示调试信息")]
        public void DisplayDebugInfo()
        {
            Debug.Log("=== 倒计时UI调试信息 ===");
            Debug.Log($"倒计时显示组件: {(countdownDisplay != null ? "已连接" : "未连接")}");
            Debug.Log($"文本组件: {(countdownText != null ? "已设置" : "未设置")}");
            Debug.Log($"进度条组件: {(countdownSlider != null ? "已设置" : "未设置")}");
            Debug.Log($"填充图片: {(countdownFill != null ? "已设置" : "未设置")}");
            Debug.Log($"背景图片: {(backgroundImage != null ? "已设置" : "未设置")}");
            Debug.Log($"启用脉冲动画: {enablePulseAnimation}");
            Debug.Log($"正在脉冲: {isPulsing}");
            Debug.Log($"原始缩放: {originalScale}");
            Debug.Log($"当前缩放: {transform.localScale}");
            
            if (countdownDisplay != null)
            {
                Debug.Log($"修改后的时间: {countdownDisplay.GetModifiedTime()}");
                Debug.Log($"倒计时进度: {countdownDisplay.GetCountdownProgress() * 100:F1}%");
            }
            
            Debug.Log("=== 调试信息结束 ===");
        }
    }
}

