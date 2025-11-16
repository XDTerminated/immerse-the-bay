using UnityEngine;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// Controls the opening scene menu with 3 options navigable via eye gestures
/// </summary>
public class OpeningMenuController : MonoBehaviour
{
    [Header("Required Components")]
    [SerializeField] private EyeGestureDetector gestureDetector;

    [Header("Menu Options")]
    [SerializeField] private string[] menuOptions = { "Start", "Settings", "Exit" };

    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI optionText;
    [SerializeField] private TextMeshProUGUI leftArrowText;
    [SerializeField] private TextMeshProUGUI rightArrowText;
    [SerializeField] private Image highlightImage;

    [Header("Visual Feedback")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color highlightColor = Color.yellow;
    [SerializeField] private float pulseSpeed = 2f;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    // Menu state
    private int currentIndex = 0;
    private float selectAnimationTime = 0f;
    private bool isAnimatingSelection = false;

    void Start()
    {
        // Auto-find gesture detector if not assigned
        if (gestureDetector == null)
        {
            gestureDetector = FindObjectOfType<EyeGestureDetector>();
            if (gestureDetector == null)
            {
                Debug.LogError("[OpeningMenuController] EyeGestureDetector not found! Please add one to the scene.");
                enabled = false;
                return;
            }
        }

        // Subscribe to gesture events
        gestureDetector.OnLeftWink += HandleLeftWink;
        gestureDetector.OnRightWink += HandleRightWink;
        gestureDetector.OnDoubleBlink += HandleSelect;

        // Initialize UI
        UpdateUI();

        if (showDebugLogs)
        {
            Debug.Log("[OpeningMenuController] Menu initialized with options: " + string.Join(", ", menuOptions));
        }
    }

    void OnDestroy()
    {
        // Unsubscribe from events to prevent memory leaks
        if (gestureDetector != null)
        {
            gestureDetector.OnLeftWink -= HandleLeftWink;
            gestureDetector.OnRightWink -= HandleRightWink;
            gestureDetector.OnDoubleBlink -= HandleSelect;
        }
    }

    void Update()
    {
        // Animate selection feedback
        if (isAnimatingSelection)
        {
            selectAnimationTime += Time.deltaTime * pulseSpeed;

            if (highlightImage != null)
            {
                // Pulse effect
                float pulse = (Mathf.Sin(selectAnimationTime * Mathf.PI * 2) + 1f) * 0.5f;
                highlightImage.color = Color.Lerp(normalColor, highlightColor, pulse);
            }

            // Stop animation after 1 second
            if (selectAnimationTime > 1f)
            {
                isAnimatingSelection = false;
                if (highlightImage != null)
                {
                    highlightImage.color = normalColor;
                }
            }
        }
    }

    /// <summary>
    /// Handle left wink - scroll to previous option
    /// </summary>
    private void HandleLeftWink()
    {
        currentIndex--;
        if (currentIndex < 0)
        {
            currentIndex = menuOptions.Length - 1; // Wrap to last option
        }

        UpdateUI();

        if (showDebugLogs)
        {
            Debug.Log($"[OpeningMenuController] LEFT WINK - Scrolled to: {menuOptions[currentIndex]}");
        }
    }

    /// <summary>
    /// Handle right wink - scroll to next option
    /// </summary>
    private void HandleRightWink()
    {
        currentIndex++;
        if (currentIndex >= menuOptions.Length)
        {
            currentIndex = 0; // Wrap to first option
        }

        UpdateUI();

        if (showDebugLogs)
        {
            Debug.Log($"[OpeningMenuController] RIGHT WINK - Scrolled to: {menuOptions[currentIndex]}");
        }
    }

    /// <summary>
    /// Handle double blink - select current option
    /// </summary>
    private void HandleSelect()
    {
        string selectedOption = menuOptions[currentIndex];

        // Log the selection (for now, until actual functionality is implemented)
        Debug.Log($"[OpeningMenuController] *** SELECTED: {selectedOption} ***");

        // Visual feedback
        isAnimatingSelection = true;
        selectAnimationTime = 0f;

        // TODO: Add actual functionality for each option
        // For now, just logging to console as requested
        switch (selectedOption)
        {
            case "Start":
                Debug.Log("[OpeningMenuController] -> Would start game/load main scene");
                break;
            case "Settings":
                Debug.Log("[OpeningMenuController] -> Would open settings menu");
                break;
            case "Exit":
                Debug.Log("[OpeningMenuController] -> Would exit application");
                break;
        }
    }

    /// <summary>
    /// Update UI to show current selection
    /// </summary>
    private void UpdateUI()
    {
        if (optionText != null)
        {
            optionText.text = menuOptions[currentIndex];
        }

        // Update arrow visibility/opacity based on position
        if (leftArrowText != null)
        {
            // Always show arrows since we have wrapping
            leftArrowText.color = new Color(1f, 1f, 1f, 1f);
        }

        if (rightArrowText != null)
        {
            // Always show arrows since we have wrapping
            rightArrowText.color = new Color(1f, 1f, 1f, 1f);
        }
    }

    /// <summary>
    /// Public method to manually navigate (useful for testing/debugging)
    /// </summary>
    public void NavigateLeft()
    {
        HandleLeftWink();
    }

    /// <summary>
    /// Public method to manually navigate (useful for testing/debugging)
    /// </summary>
    public void NavigateRight()
    {
        HandleRightWink();
    }

    /// <summary>
    /// Public method to manually select (useful for testing/debugging)
    /// </summary>
    public void SelectCurrent()
    {
        HandleSelect();
    }

    /// <summary>
    /// Get current selected option (for external scripts)
    /// </summary>
    public string GetCurrentOption()
    {
        return menuOptions[currentIndex];
    }

    /// <summary>
    /// Get current selected index (for external scripts)
    /// </summary>
    public int GetCurrentIndex()
    {
        return currentIndex;
    }

    // Debug UI
    void OnGUI()
    {
        if (!showDebugLogs) return;

        GUILayout.BeginArea(new Rect(10, 570, 350, 100));
        GUILayout.Box("=== Opening Menu Controller ===");
        GUILayout.Label($"Current: {menuOptions[currentIndex]} (Index: {currentIndex})");
        GUILayout.Label($"Options: {string.Join(" | ", menuOptions)}");
        GUILayout.EndArea();
    }
}
