using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

namespace ConveyorSystem
{
    public class ItemCounter : MonoBehaviour
    {
        [Header("UI References")]
        public TextMeshProUGUI expectedItemsText;     // Displays total expected items.
        public TextMeshProUGUI spawnedItemsText;      // Displays spawned item count.
        public TextMeshProUGUI remainingItemsText;    // Displays remaining time/quantity.
        public TextMeshProUGUI currentItemsText;      // Displays items currently on conveyors.
        
        [Header("ObjectSorter UI References")]
        public TextMeshProUGUI correctCountText;      // Displays correctly sorted count.
        public TextMeshProUGUI wrongCountText;        // Displays incorrectly sorted count.
        public TextMeshProUGUI errorRateText;         // Displays error rate.
        public TextMeshProUGUI totalSortedText;       // Displays total sorted items.
        
        [Header("Settings")]
        [Tooltip("List of conveyors to monitor (auto-filled if empty).")]
        public List<ConveyorBelt> conveyorBelts = new List<ConveyorBelt>();
        public ObjectSorter objectSorter;
        public ExpectedItemsCalculator expectedItemsCalculator;
        public float updateInterval = 0.1f;           // Seconds between UI updates.
        
        [Header("Display Settings")]
        public bool showExpectedItems = true;
        public bool showSpawnedItems = true;
        public bool showRemainingTimes = true;
        public bool showCurrentItems = true;
        public bool showSortingStats = true;          // Toggle display of sorting statistics.
        
        [Header("Text Format")]
        public string expectedItemsFormat = "Expected Total: {0}";
        public string spawnedItemsFormat = "Spawned: {0}";
        public string remainingTimesFormat = "Time Left: {0}";
        public string currentItemsFormat = "On Conveyor: {0}";
        
        [Header("Sorting Text Format")]
        public string correctCountFormat = "Correct: {0}";
        public string wrongCountFormat = "Incorrect: {0}";
        public string errorRateFormat = "Error Rate: {0:P1}";
        public string totalSortedFormat = "Total Sorted: {0}";
        
        [Header("Color Settings")]
        public Color correctColor = Color.green;      // Color used for correct count text.
        public Color wrongColor = Color.red;          // Color used for incorrect count text.
        public Color errorRateColor = Color.orange;   // Color used for error rate text.
        
        private Coroutine updateCoroutine;
        
        private void Start()
        {
            // Auto-populate conveyor list if none provided.
            if (conveyorBelts == null)
            {
                conveyorBelts = new List<ConveyorBelt>();
            }

            conveyorBelts.RemoveAll(belt => belt == null);

            if (conveyorBelts.Count == 0)
            {
                var foundBelts = FindObjectsOfType<ConveyorBelt>();
                if (foundBelts.Length == 0)
                {
                    Debug.LogWarning("ItemCounter: No ConveyorBelt components found.");
                }
                else
                {
                    conveyorBelts.AddRange(foundBelts);
                }
            }
            
            // Auto-find ObjectSorter if missing.
            if (objectSorter == null)
            {
                objectSorter = FindFirstObjectByType<ObjectSorter>();
                if (objectSorter == null)
                {
                    Debug.LogWarning("ItemCounter: ObjectSorter component not found.");
                }
            }
            
            // Auto-find ExpectedItemsCalculator if missing.
            if (expectedItemsCalculator == null)
            {
                expectedItemsCalculator = FindFirstObjectByType<ExpectedItemsCalculator>();
                if (expectedItemsCalculator == null)
                {
                    Debug.LogWarning("ItemCounter: ExpectedItemsCalculator component not found.");
                }
            }
            
            // Start the update loop.
            updateCoroutine = StartCoroutine(UpdateCounter());
            
            Debug.Log("ItemCounter: Counter system started.");
        }
        
        private void OnDestroy()
        {
            if (updateCoroutine != null)
            {
                StopCoroutine(updateCoroutine);
            }
        }
        
        private System.Collections.IEnumerator UpdateCounter()
        {
            while (true)
            {
                UpdateDisplay();
                yield return new WaitForSeconds(updateInterval);
            }
        }
        
        private void UpdateDisplay()
        {
            // Update conveyor-related statistics.
            UpdateConveyorStats();
            
            // Update sorting statistics.
            UpdateSortingStats();
        }
        
        private void UpdateConveyorStats()
        {
            if (conveyorBelts == null || conveyorBelts.Count == 0) return;

            int spawnedItemCount = 0;
            int currentItemCount = 0;
            bool hasValidBelt = false;

            for (int i = conveyorBelts.Count - 1; i >= 0; i--)
            {
                var belt = conveyorBelts[i];
                if (belt == null)
                {
                    conveyorBelts.RemoveAt(i);
                    continue;
                }

                spawnedItemCount += belt.SpawnedItemCount;
                currentItemCount += belt.CurrentItemCount;
                hasValidBelt = true;
            }
            
            if (!hasValidBelt) return;
            
            // Update expected item total.
            if (showExpectedItems && expectedItemsText != null)
            {
                if (expectedItemsCalculator != null)
                {
                    // Fetch the expected item count from the calculator.
                    float expectedItems = expectedItemsCalculator.GetExpectedItems();
                    expectedItemsText.text = string.Format(expectedItemsFormat, expectedItems.ToString("F1"));
                }
                else
                {
                    // If no calculator is present, display N/A.
                    expectedItemsText.text = string.Format(expectedItemsFormat, "N/A");
                }
            }
            
            if (showSpawnedItems && spawnedItemsText != null)
            {
                spawnedItemsText.text = string.Format(spawnedItemsFormat, spawnedItemCount);
            }
            
            if (showRemainingTimes && remainingItemsText != null)
            {
                // Show the global countdown timer.
                SpawnCountdownDisplay countdownDisplay = FindFirstObjectByType<SpawnCountdownDisplay>();
                if (countdownDisplay != null && countdownDisplay.GlobalCountdownActive)
                {
                    int totalSeconds = Mathf.FloorToInt(countdownDisplay.GlobalRemainingTime);
                    remainingItemsText.text = string.Format(remainingTimesFormat, $"{totalSeconds}s");
                }
                else
                {
                    remainingItemsText.text = string.Format(remainingTimesFormat, "Infinite");
                }
            }
            
            if (showCurrentItems && currentItemsText != null)
            {
                currentItemsText.text = string.Format(currentItemsFormat, currentItemCount);
            }
        }
        
        private void UpdateSortingStats()
        {
            if (objectSorter == null || !showSortingStats) return;
            
            // Pull statistics from the ObjectSorter.
            int correctCount = objectSorter.SortedCorrectlyCount;
            int wrongCount = objectSorter.SortedWrongCount;
            float errorRate = objectSorter.ErrorRate;
            int totalSorted = correctCount + wrongCount;
            
            // Update correct count.
            if (correctCountText != null)
            {
                correctCountText.text = string.Format(correctCountFormat, correctCount);
                correctCountText.color = correctColor;
            }
            
            // Update incorrect count.
            if (wrongCountText != null)
            {
                wrongCountText.text = string.Format(wrongCountFormat, wrongCount);
                wrongCountText.color = wrongColor;
            }
            
            // Update error rate.
            if (errorRateText != null)
            {
                errorRateText.text = string.Format(errorRateFormat, errorRate);
                errorRateText.color = errorRateColor;
            }
            
            // Update total sorted count.
            if (totalSortedText != null)
            {
                totalSortedText.text = string.Format(totalSortedFormat, totalSorted);
            }
        }
        
        // Public helper to force an immediate refresh.
        public void ForceUpdate()
        {
            UpdateDisplay();
        }
        
        // Assign a single conveyor.
        public void SetConveyorBelt(ConveyorBelt belt)
        {
            conveyorBelts ??= new List<ConveyorBelt>();
            conveyorBelts.Clear();
            if (belt != null)
            {
                conveyorBelts.Add(belt);
            }
        }

        // Assign multiple conveyors.
        public void SetConveyorBelts(IEnumerable<ConveyorBelt> belts)
        {
            conveyorBelts ??= new List<ConveyorBelt>();
            conveyorBelts.Clear();
            if (belts == null) return;

            foreach (var belt in belts)
            {
                if (belt != null && !conveyorBelts.Contains(belt))
                {
                    conveyorBelts.Add(belt);
                }
            }
        }
        
        // Assign the ObjectSorter reference.
        public void SetObjectSorter(ObjectSorter sorter)
        {
            objectSorter = sorter;
        }
        
        // Assign the ExpectedItemsCalculator reference.
        public void SetExpectedItemsCalculator(ExpectedItemsCalculator calculator)
        {
            expectedItemsCalculator = calculator;
        }
        
        // Toggle conveyor display sections.
        public void SetDisplayVisibility(bool expected, bool spawned, bool remaining, bool current)
        {
            showExpectedItems = expected;
            showSpawnedItems = spawned;
            showRemainingTimes = remaining;
            showCurrentItems = current;
        }
        
        // Toggle sorting statistics display.
        public void SetSortingStatsVisibility(bool visible)
        {
            showSortingStats = visible;
        }
        
        // Retrieve a formatted summary of current sorter statistics.
        public string GetSortingStatsString()
        {
            if (objectSorter == null) return "ObjectSorter not found";
            return objectSorter.GetStatisticsString();
        }
        
        // Ensure the ObjectSorter reference is available.
        public bool HasObjectSorter()
        {
            return objectSorter != null;
        }
        
        // Reset ObjectSorter statistics via inspector button.
        public void ResetSortingStats()
        {
            if (objectSorter != null)
            {
                objectSorter.ResetStatistics();
            }
        }
    }
}
