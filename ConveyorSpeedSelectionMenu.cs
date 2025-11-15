using System;
using UnityEngine;
using ConveyorSystem;

public class ConveyorSpeedSelectionMenu : MonoBehaviour
{
    [Header("Selection Settings")]
    [SerializeField] private SpeedLevel defaultSpeedLevel = SpeedLevel.Medium;
    [SerializeField, TextArea]
    private string instructionLine = "Please press \"W/S\" and \"Enter\" to select conveyor belt speed:";
    [SerializeField] private float optionSpacing = 30f;

    private readonly SpeedLevel[] speedLevels = { SpeedLevel.Fast, SpeedLevel.Medium, SpeedLevel.Slow };
    private string[] optionLabels;
    private int selectedIndex;
    private bool selectionComplete;
    private ConveyorBelt[] conveyorBelts;

    private float previousTimeScale;
    private CursorLockMode previousCursorLockMode;
    private bool previousCursorVisibility;

    private GUIStyle instructionStyle;
    private GUIStyle optionStyle;
    private GUIStyle selectedOptionStyle;

    private void Awake()
    {
        optionLabels = new string[speedLevels.Length];
        for (int i = 0; i < speedLevels.Length; i++)
        {
            optionLabels[i] = speedLevels[i].ToString();
        }

        conveyorBelts = FindObjectsOfType<ConveyorBelt>();

        int defaultIndex = Array.IndexOf(speedLevels, defaultSpeedLevel);
        selectedIndex = defaultIndex >= 0 ? defaultIndex : 0;

        previousTimeScale = Time.timeScale;
        previousCursorLockMode = Cursor.lockState;
        previousCursorVisibility = Cursor.visible;

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Start()
    {
        BuildGuiStyles();
    }

    private void OnDestroy()
    {
        if (!selectionComplete)
        {
            RestorePreviousState();
        }
    }

    private void Update()
    {
        if (selectionComplete) return;

        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
        {
            ChangeSelection(-1);
        }
        else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
        {
            ChangeSelection(1);
        }

        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            ApplySelection();
        }
    }

    private void ChangeSelection(int direction)
    {
        selectedIndex = (selectedIndex + direction + speedLevels.Length) % speedLevels.Length;
    }

    private void ApplySelection()
    {
        SpeedLevel chosenSpeed = speedLevels[selectedIndex];

        foreach (var belt in conveyorBelts)
        {
            if (belt != null)
            {
                belt.ApplySpeedLevel(chosenSpeed);
            }
        }

        Debug.Log($"Conveyor speed preset selected: {chosenSpeed}");

        selectionComplete = true;
        RestorePreviousState();
        enabled = false;
    }

    private void RestorePreviousState()
    {
        Time.timeScale = previousTimeScale;
        Cursor.lockState = previousCursorLockMode;
        Cursor.visible = previousCursorVisibility;
    }

    private void BuildGuiStyles()
    {
        instructionStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 20,
            wordWrap = true
        };

        optionStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 18
        };

        selectedOptionStyle = new GUIStyle(optionStyle)
        {
            fontStyle = FontStyle.Bold
        };
    }

    private void OnGUI()
    {
        if (selectionComplete) return;

        if (instructionStyle == null)
        {
            BuildGuiStyles();
        }

        float boxWidth = 540f;
        float boxHeight = 240f;
        Rect boxRect = new Rect(
            (Screen.width - boxWidth) * 0.5f,
            (Screen.height - boxHeight) * 0.5f,
            boxWidth,
            boxHeight);

        GUI.Box(boxRect, GUIContent.none);

        Rect instructionRect = new Rect(boxRect.x, boxRect.y + 25f, boxRect.width, 40f);
        GUI.Label(instructionRect, instructionLine, instructionStyle);

        float optionsStartY = instructionRect.yMax + 20f;
        for (int i = 0; i < optionLabels.Length; i++)
        {
            Rect optionRect = new Rect(boxRect.x, optionsStartY + i * optionSpacing, boxRect.width, optionSpacing);
            string label = optionLabels[i];
            string display = i == selectedIndex ? $"> {label} <" : label;
            GUIStyle style = i == selectedIndex ? selectedOptionStyle : optionStyle;
            GUI.Label(optionRect, display, style);
        }
    }
}


