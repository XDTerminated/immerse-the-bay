using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Displays conversation metrics in VR using a World Space Canvas
/// Automatically positions itself in front of the VR camera
/// </summary>
public class VRMetricsDisplay : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float distanceFromCamera = 2f;
    [SerializeField] private float canvasScale = 0.001f;

    private GameObject canvasObject;
    private Canvas canvas;
    private List<MetricDataPoint> currentData;
    private SessionStats currentStats;
    private bool isDisplaying = false;

    // UI Elements
    private GameObject contentPanel;
    private TextMeshProUGUI titleText;
    private TextMeshProUGUI statsText;
    private TextMeshProUGUI timerText;

    // Scene transition
    private float countdownTimer = 10f;
    private const float COUNTDOWN_DURATION = 10f;

    void Start()
    {
        CreateCanvas();
        HideGraphs();
        Debug.Log("[VRMetricsDisplay] Initialized for VR!");
    }

    void Update()
    {
        // Make sure canvas is created
        if (canvasObject == null)
        {
            CreateCanvas();
        }

        // CRITICAL: Keep game running while displaying graphs
        if (isDisplaying)
        {
            if (Time.timeScale != 1f)
            {
                Debug.LogWarning("[VRMetricsDisplay] Game was paused! Forcing Time.timeScale = 1");
                Time.timeScale = 1f;
            }
        }

        // Keep canvas facing camera while displaying
        if (isDisplaying && canvasObject != null)
        {
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                // Position canvas in front of camera
                Vector3 position = mainCam.transform.position + mainCam.transform.forward * distanceFromCamera;
                canvasObject.transform.position = position;

                // Face camera
                canvasObject.transform.LookAt(mainCam.transform);
                canvasObject.transform.Rotate(0, 180, 0); // Flip to face camera correctly
            }

            // Countdown timer for scene transition
            countdownTimer -= Time.deltaTime;
            if (timerText != null)
            {
                int secondsLeft = Mathf.CeilToInt(countdownTimer);
                timerText.text = $"NEXT SCENE IN: {secondsLeft}s";
            }

            // Load next scene when countdown reaches 0
            if (countdownTimer <= 0f)
            {
                LoadNextScene();
            }
        }

        // Test shortcut
        if (Input.GetKeyDown(KeyCode.G))
        {
            Debug.Log("[VRMetricsDisplay] 'G' key - showing test graphs!");
            CreateTestData();
            DisplayMetrics(currentData, currentStats);
        }
    }

    /// <summary>
    /// Create the World Space Canvas
    /// </summary>
    private void CreateCanvas()
    {
        // Create canvas GameObject
        canvasObject = new GameObject("VR_MetricsCanvas");
        canvasObject.transform.SetParent(transform);

        // Add Canvas component
        canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        // Add Canvas Scaler
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 10;

        // Add Graphic Raycaster (for button clicks)
        canvasObject.AddComponent<GraphicRaycaster>();

        // Set canvas size
        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(1920, 1080);
        canvasRect.localScale = Vector3.one * canvasScale;

        // Create background panel
        GameObject bgPanel = new GameObject("Background");
        bgPanel.transform.SetParent(canvasObject.transform, false);
        Image bgImage = bgPanel.AddComponent<Image>();
        bgImage.color = new Color(0.1f, 0.1f, 0.1f, 0.95f);
        RectTransform bgRect = bgPanel.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;

        // Create content panel
        contentPanel = new GameObject("ContentPanel");
        contentPanel.transform.SetParent(canvasObject.transform, false);
        RectTransform contentRect = contentPanel.AddComponent<RectTransform>();
        contentRect.anchorMin = Vector2.zero;
        contentRect.anchorMax = Vector2.one;
        contentRect.sizeDelta = Vector2.zero;

        // Create title
        GameObject titleObj = new GameObject("Title");
        titleObj.transform.SetParent(contentPanel.transform, false);
        titleText = titleObj.AddComponent<TextMeshProUGUI>();
        titleText.text = "CONVERSATION RESULTS";
        titleText.fontSize = 80;
        titleText.fontStyle = FontStyles.Bold;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = Color.white;
        RectTransform titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0, 0.85f);
        titleRect.anchorMax = new Vector2(1, 0.95f);
        titleRect.sizeDelta = Vector2.zero;

        // Create stats text
        GameObject statsObj = new GameObject("Stats");
        statsObj.transform.SetParent(contentPanel.transform, false);
        statsText = statsObj.AddComponent<TextMeshProUGUI>();
        statsText.fontSize = 40;
        statsText.alignment = TextAlignmentOptions.Center;
        statsText.color = Color.white;
        RectTransform statsRect = statsObj.GetComponent<RectTransform>();
        statsRect.anchorMin = new Vector2(0.1f, 0.7f);
        statsRect.anchorMax = new Vector2(0.9f, 0.8f);
        statsRect.sizeDelta = Vector2.zero;

        // Create 2x2 grid of metric panels
        // Top-left: Heart Rate
        CreateMetricPanel("HeartRate", "❤ HEART RATE", "#FF5555",
            new Vector2(0.05f, 0.48f), new Vector2(0.475f, 0.68f), contentPanel.transform);

        // Top-right: Eye Contact
        CreateMetricPanel("EyeContact", "👁 EYE CONTACT", "#55FF55",
            new Vector2(0.525f, 0.48f), new Vector2(0.95f, 0.68f), contentPanel.transform);

        // Bottom-left: Stress Level
        CreateMetricPanel("StressLevel", "😰 STRESS LEVEL", "#5555FF",
            new Vector2(0.05f, 0.26f), new Vector2(0.475f, 0.46f), contentPanel.transform);

        // Bottom-right: Interruptions
        CreateMetricPanel("Interruptions", "🚫 INTERRUPTIONS", "#FFAA55",
            new Vector2(0.525f, 0.26f), new Vector2(0.95f, 0.46f), contentPanel.transform);

        // Center-bottom: AI Mood (below 2x2 grid) - LARGER SIZE
        CreateMetricPanel("AIMood", "🤖 AI MOOD", "#FF55FF",
            new Vector2(0.2f, 0.12f), new Vector2(0.8f, 0.24f), contentPanel.transform);

        // Create countdown timer display
        GameObject timerObj = new GameObject("CountdownTimer");
        timerObj.transform.SetParent(contentPanel.transform, false);

        // Timer background
        Image timerBg = timerObj.AddComponent<Image>();
        timerBg.color = new Color(0.8f, 0.2f, 0.2f, 0.9f);

        // Timer text
        GameObject timerTextObj = new GameObject("Text");
        timerTextObj.transform.SetParent(timerObj.transform, false);
        timerText = timerTextObj.AddComponent<TextMeshProUGUI>();
        timerText.text = "NEXT SCENE IN: 10s";
        timerText.fontSize = 50;
        timerText.fontStyle = FontStyles.Bold;
        timerText.alignment = TextAlignmentOptions.Center;
        timerText.color = Color.white;
        RectTransform timerTextRect = timerTextObj.GetComponent<RectTransform>();
        timerTextRect.anchorMin = Vector2.zero;
        timerTextRect.anchorMax = Vector2.one;
        timerTextRect.sizeDelta = Vector2.zero;

        RectTransform timerRect = timerObj.GetComponent<RectTransform>();
        timerRect.anchorMin = new Vector2(0.25f, 0.03f);
        timerRect.anchorMax = new Vector2(0.75f, 0.11f);
        timerRect.sizeDelta = Vector2.zero;

        Debug.Log("[VRMetricsDisplay] Canvas created!");
    }

    /// <summary>
    /// Create a metric display panel
    /// </summary>
    private void CreateMetricPanel(string name, string title, string colorHex, Vector2 anchorMin, Vector2 anchorMax, Transform parent)
    {
        GameObject panel = new GameObject(name);
        panel.transform.SetParent(parent, false);

        // Add background
        Image bgImage = panel.AddComponent<Image>();
        bgImage.color = new Color(0.15f, 0.15f, 0.15f, 0.9f);

        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = anchorMin;
        panelRect.anchorMax = anchorMax;
        panelRect.sizeDelta = Vector2.zero;

        // Title
        GameObject titleObj = new GameObject("Title");
        titleObj.transform.SetParent(panel.transform, false);
        TextMeshProUGUI titleText = titleObj.AddComponent<TextMeshProUGUI>();
        titleText.text = title;
        titleText.fontSize = 30;
        titleText.fontStyle = FontStyles.Bold;
        titleText.alignment = TextAlignmentOptions.Top;
        titleText.color = Color.white;
        RectTransform titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.05f, 0.7f);
        titleRect.anchorMax = new Vector2(0.95f, 0.95f);
        titleRect.sizeDelta = Vector2.zero;

        // Value
        GameObject valueObj = new GameObject("Value");
        valueObj.transform.SetParent(panel.transform, false);
        TextMeshProUGUI valueText = valueObj.AddComponent<TextMeshProUGUI>();
        valueText.fontSize = 60;
        valueText.fontStyle = FontStyles.Bold;
        valueText.alignment = TextAlignmentOptions.Center;

        // Parse color
        Color valueColor;
        if (ColorUtility.TryParseHtmlString(colorHex, out valueColor))
        {
            valueText.color = valueColor;
        }
        else
        {
            valueText.color = Color.white;
        }

        RectTransform valueRect = valueObj.GetComponent<RectTransform>();
        valueRect.anchorMin = new Vector2(0.05f, 0.2f);
        valueRect.anchorMax = new Vector2(0.95f, 0.7f);
        valueRect.sizeDelta = Vector2.zero;
    }

    /// <summary>
    /// Display metrics
    /// </summary>
    public void DisplayMetrics(List<MetricDataPoint> dataPoints, SessionStats stats)
    {
        Debug.Log($"[VRMetricsDisplay] DisplayMetrics called with {(dataPoints == null ? 0 : dataPoints.Count)} points");

        // Make sure canvas is created
        if (canvasObject == null)
        {
            Debug.LogWarning("[VRMetricsDisplay] Canvas not created yet! Creating now...");
            CreateCanvas();
        }

        if (dataPoints == null || dataPoints.Count == 0)
        {
            Debug.LogWarning("[VRMetricsDisplay] No data! Using test data.");
            CreateTestData();
            dataPoints = currentData;
            stats = currentStats;
        }
        else
        {
            currentData = dataPoints;
            currentStats = stats;
        }

        // Safety check
        if (statsText == null || contentPanel == null)
        {
            Debug.LogError("[VRMetricsDisplay] UI elements are null! Cannot display.");
            return;
        }

        // Update stats text
        string statsString = $"Duration: {currentStats.duration:F0}s  |  " +
                            $"Avg HR: {currentStats.averageHeartRate:F0} BPM  |  " +
                            $"Avg Eye Contact: {currentStats.averageEyeContact:F0}%  |  " +
                            $"Stress: {currentStats.averageStress:F0}%  |  " +
                            $"AI Mood: {currentStats.averageAIMood:F0}%  |  " +
                            $"Interruptions: {currentStats.totalInterruptions}";
        statsText.text = statsString;

        // Update 2x2 grid panels
        UpdateMetricPanel("HeartRate", $"{currentStats.averageHeartRate:F0}", "BPM");
        UpdateMetricPanel("EyeContact", $"{currentStats.averageEyeContact:F0}", "%");
        UpdateMetricPanel("StressLevel", $"{currentStats.averageStress:F0}", "%");
        UpdateMetricPanel("Interruptions", $"{currentStats.totalInterruptions}", "");

        // Update AI Mood panel (with mood descriptor)
        string moodDescriptor = GetMoodDescriptor(currentStats.averageAIMood);
        UpdateMetricPanel("AIMood", $"{currentStats.averageAIMood:F0}%\n<size=25>{moodDescriptor}</size>", "");

        // CRITICAL: Make sure game is NOT paused
        Time.timeScale = 1f;
        Debug.Log("[VRMetricsDisplay] ✓ Game unpaused (Time.timeScale = 1)");

        // Reset countdown timer
        countdownTimer = COUNTDOWN_DURATION;

        // Show canvas
        canvasObject.SetActive(true);
        isDisplaying = true;

        Debug.Log("[VRMetricsDisplay] Graphs now showing in VR! Countdown started.");
    }

    /// <summary>
    /// Update a metric panel's value
    /// </summary>
    private void UpdateMetricPanel(string panelName, string value, string unit)
    {
        Transform panel = contentPanel.transform.Find(panelName);
        if (panel == null)
        {
            Debug.LogWarning($"[VRMetricsDisplay] Panel '{panelName}' not found!");
            return;
        }

        Transform valueTransform = panel.Find("Value");
        if (valueTransform == null)
        {
            Debug.LogWarning($"[VRMetricsDisplay] Value not found in panel '{panelName}'!");
            return;
        }

        TextMeshProUGUI valueText = valueTransform.GetComponent<TextMeshProUGUI>();
        if (valueText != null)
        {
            if (string.IsNullOrEmpty(unit))
            {
                valueText.text = value;
            }
            else
            {
                valueText.text = $"{value}\n<size=30>{unit}</size>";
            }
        }
    }

    /// <summary>
    /// Load the next scene based on current scene
    /// Order: Classroom Scene -> Test Scene -> gf
    /// </summary>
    private void LoadNextScene()
    {
        string currentScene = SceneManager.GetActiveScene().name;
        string nextScene = "";

        // Determine next scene based on current scene
        if (currentScene.ToLower().Contains("test"))
        {
            nextScene = "gf";
            Debug.Log("[VRMetricsDisplay] Test Scene complete → Loading gf scene");
        }
        else if (currentScene.ToLower().Contains("classroom"))
        {
            nextScene = "Test Scene";
            Debug.Log("[VRMetricsDisplay] Classroom Scene complete → Loading Test Scene");
        }
        else if (currentScene.ToLower().Contains("gf"))
        {
            nextScene = "Classroom Scene";
            Debug.Log("[VRMetricsDisplay] gf scene complete → Loading Classroom Scene");
        }
        else
        {
            Debug.LogWarning($"[VRMetricsDisplay] Unknown scene '{currentScene}' - cannot determine next scene");
            return;
        }

        // Load the next scene
        SceneManager.LoadScene(nextScene);
    }

    /// <summary>
    /// Hide graphs
    /// </summary>
    public void HideGraphs()
    {
        if (canvasObject != null)
        {
            canvasObject.SetActive(false);
        }
        isDisplaying = false;
        Debug.Log("[VRMetricsDisplay] Graphs hidden");
    }

    /// <summary>
    /// Create test data
    /// </summary>
    private void CreateTestData()
    {
        currentData = new List<MetricDataPoint>();
        for (int i = 0; i < 30; i++)
        {
            currentData.Add(new MetricDataPoint
            {
                timestamp = i * 2f,
                heartRate = 70f + Random.Range(-10f, 10f),
                eyeContactPercentage = 50f + Random.Range(-20f, 20f),
                stressLevel = 2.5f + Random.Range(-0.5f, 0.5f),
                interruptions = Random.Range(0, 5),
                aiMood = 50f + Random.Range(-20f, 20f) // Random mood around neutral
            });
        }

        currentStats = new SessionStats
        {
            duration = 60f,
            totalDataPoints = 30,
            averageHeartRate = 75f,
            averageEyeContact = 55f,
            averageStress = 2.5f,
            averageAIMood = 60f, // Slightly happy
            totalInterruptions = 3
        };
    }

    /// <summary>
    /// Convert mood percentage to text descriptor
    /// </summary>
    private string GetMoodDescriptor(float moodPercent)
    {
        if (moodPercent < 20f) return "Very Upset";
        if (moodPercent < 40f) return "Upset";
        if (moodPercent < 60f) return "Neutral";
        if (moodPercent < 80f) return "Happy";
        return "Very Happy";
    }

    public bool IsDisplaying()
    {
        return isDisplaying;
    }
}
