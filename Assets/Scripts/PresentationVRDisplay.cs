using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Displays presentation metrics in VR using a World Space Canvas
/// Shows: Quality Score, Heart Rate, Stress Level, Filler Words, Stutters
/// </summary>
public class PresentationVRDisplay : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float distanceFromCamera = 2f;
    [SerializeField] private float canvasScale = 0.001f;

    private GameObject canvasObject;
    private Canvas canvas;
    private List<PresentationDataPoint> currentData;
    private PresentationStats currentStats;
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
        Debug.Log("[PresentationVRDisplay] Initialized for VR!");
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
                Debug.LogWarning("[PresentationVRDisplay] Game was paused! Forcing Time.timeScale = 1");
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

                // Make canvas face camera
                canvasObject.transform.LookAt(mainCam.transform);
                canvasObject.transform.Rotate(0, 180, 0); // Flip to face camera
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
    }

    /// <summary>
    /// Create the VR canvas
    /// </summary>
    private void CreateCanvas()
    {
        // Create canvas GameObject
        canvasObject = new GameObject("PresentationVRCanvas");
        canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        // Scale for VR (very small scale so it appears at proper size in world space)
        canvasObject.transform.localScale = new Vector3(canvasScale, canvasScale, canvasScale);

        // Add CanvasScaler
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 10;

        // Add GraphicRaycaster for button clicks
        canvasObject.AddComponent<GraphicRaycaster>();

        // Get RectTransform and set size
        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(2000, 1500); // Large canvas in world space

        // Create dark background panel
        GameObject bgPanel = new GameObject("Background");
        bgPanel.transform.SetParent(canvasObject.transform, false);
        Image bgImage = bgPanel.AddComponent<Image>();
        bgImage.color = new Color(0.1f, 0.1f, 0.1f, 0.95f);
        RectTransform bgRect = bgPanel.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;

        // Create content panel
        contentPanel = new GameObject("Content");
        contentPanel.transform.SetParent(canvasObject.transform, false);
        RectTransform contentRect = contentPanel.AddComponent<RectTransform>();
        contentRect.anchorMin = Vector2.zero;
        contentRect.anchorMax = Vector2.one;
        contentRect.sizeDelta = Vector2.zero;

        // Create title
        GameObject titleObj = new GameObject("Title");
        titleObj.transform.SetParent(contentPanel.transform, false);
        titleText = titleObj.AddComponent<TextMeshProUGUI>();
        titleText.text = "📊 PRESENTATION RESULTS 📊";
        titleText.fontSize = 70;
        titleText.fontStyle = FontStyles.Bold;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = Color.white;
        RectTransform titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.1f, 0.85f);
        titleRect.anchorMax = new Vector2(0.9f, 0.95f);
        titleRect.sizeDelta = Vector2.zero;

        // Create stats text
        GameObject statsObj = new GameObject("Stats");
        statsObj.transform.SetParent(contentPanel.transform, false);
        statsText = statsObj.AddComponent<TextMeshProUGUI>();
        statsText.fontSize = 40;
        statsText.alignment = TextAlignmentOptions.Center;
        statsText.color = Color.white;
        RectTransform statsRect = statsObj.GetComponent<RectTransform>();
        statsRect.anchorMin = new Vector2(0.1f, 0.75f);
        statsRect.anchorMax = new Vector2(0.9f, 0.83f);
        statsRect.sizeDelta = Vector2.zero;

        // Create 5 metric panels in a grid layout
        // Top row: Quality Score, Heart Rate, Stress Level
        CreateMetricPanel("QualityScore", "⭐ QUALITY SCORE", "#FFD700",
            new Vector2(0.05f, 0.5f), new Vector2(0.35f, 0.73f), contentPanel.transform);

        CreateMetricPanel("HeartRate", "❤ HEART RATE", "#FF5555",
            new Vector2(0.375f, 0.5f), new Vector2(0.625f, 0.73f), contentPanel.transform);

        CreateMetricPanel("StressLevel", "😰 STRESS LEVEL", "#5555FF",
            new Vector2(0.65f, 0.5f), new Vector2(0.95f, 0.73f), contentPanel.transform);

        // Bottom row: Filler Words, Stutters (centered)
        CreateMetricPanel("FillerWords", "🔴 FILLER WORDS", "#FF9955",
            new Vector2(0.15f, 0.27f), new Vector2(0.475f, 0.48f), contentPanel.transform);

        CreateMetricPanel("Stutters", "🔄 STUTTERS", "#AA55FF",
            new Vector2(0.525f, 0.27f), new Vector2(0.85f, 0.48f), contentPanel.transform);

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
        timerRect.anchorMin = new Vector2(0.25f, 0.05f);
        timerRect.anchorMax = new Vector2(0.75f, 0.15f);
        timerRect.sizeDelta = Vector2.zero;

        Debug.Log("[PresentationVRDisplay] Canvas created!");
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
    public void DisplayMetrics(List<PresentationDataPoint> dataPoints, PresentationStats stats)
    {
        Debug.Log($"[PresentationVRDisplay] DisplayMetrics called with {(dataPoints == null ? 0 : dataPoints.Count)} points");

        // Make sure canvas is created
        if (canvasObject == null)
        {
            Debug.LogWarning("[PresentationVRDisplay] Canvas not created yet! Creating now...");
            CreateCanvas();
        }

        if (dataPoints == null || dataPoints.Count == 0)
        {
            Debug.LogWarning("[PresentationVRDisplay] No data! Using test data.");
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
            Debug.LogError("[PresentationVRDisplay] UI elements are null! Cannot display.");
            return;
        }

        // Update stats text
        string statsString = $"Duration: {currentStats.duration:F0}s  |  " +
                            $"Avg Quality: {currentStats.averageQualityScore:F2}  |  " +
                            $"Avg HR: {currentStats.averageHeartRate:F0} BPM  |  " +
                            $"Avg Stress: {currentStats.averageStress:F0}%  |  " +
                            $"Total Fillers: {currentStats.totalFillerWords}  |  " +
                            $"Total Stutters: {currentStats.totalStutters}";
        statsText.text = statsString;

        // Update metric panels
        UpdateMetricPanel("QualityScore", $"{currentStats.averageQualityScore:F2}", "/ 1.00");
        UpdateMetricPanel("HeartRate", $"{currentStats.averageHeartRate:F0}", "BPM");
        UpdateMetricPanel("StressLevel", $"{currentStats.averageStress:F0}", "%");
        UpdateMetricPanel("FillerWords", $"{currentStats.totalFillerWords}", "TOTAL");
        UpdateMetricPanel("Stutters", $"{currentStats.totalStutters}", "TOTAL");

        // CRITICAL: Make sure game is NOT paused
        Time.timeScale = 1f;
        Debug.Log("[PresentationVRDisplay] ✓ Game unpaused (Time.timeScale = 1)");

        // Reset countdown timer
        countdownTimer = COUNTDOWN_DURATION;

        // Show canvas
        canvasObject.SetActive(true);
        isDisplaying = true;

        Debug.Log("[PresentationVRDisplay] Results now showing in VR! Countdown started.");
    }

    /// <summary>
    /// Update a metric panel's value
    /// </summary>
    private void UpdateMetricPanel(string panelName, string value, string unit)
    {
        Transform panel = contentPanel.transform.Find(panelName);
        if (panel == null)
        {
            Debug.LogWarning($"[PresentationVRDisplay] Panel '{panelName}' not found!");
            return;
        }

        Transform valueTransform = panel.Find("Value");
        if (valueTransform == null)
        {
            Debug.LogWarning($"[PresentationVRDisplay] Value not found in panel '{panelName}'!");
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
        if (currentScene.ToLower().Contains("classroom"))
        {
            nextScene = "Test Scene";
            Debug.Log("[PresentationVRDisplay] Classroom Scene complete → Loading Test Scene");
        }
        else if (currentScene.ToLower().Contains("test"))
        {
            nextScene = "gf";
            Debug.Log("[PresentationVRDisplay] Test Scene complete → Loading gf scene");
        }
        else if (currentScene.ToLower().Contains("gf"))
        {
            nextScene = "Classroom Scene";
            Debug.Log("[PresentationVRDisplay] gf scene complete → Loading Classroom Scene");
        }
        else
        {
            Debug.LogWarning($"[PresentationVRDisplay] Unknown scene '{currentScene}' - cannot determine next scene");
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
        Debug.Log("[PresentationVRDisplay] Graphs hidden");
    }

    /// <summary>
    /// Create test data for debugging
    /// </summary>
    private void CreateTestData()
    {
        currentData = new List<PresentationDataPoint>();

        for (int i = 0; i < 30; i++)
        {
            currentData.Add(new PresentationDataPoint
            {
                timestamp = i * 2f,
                qualityScore = 0.7f + Random.Range(-0.2f, 0.2f),
                heartRate = 75f + Random.Range(-10f, 10f),
                stressLevel = 40f + Random.Range(-15f, 15f),
                fillerWords = i * 2,
                stutters = i
            });
        }

        currentStats = new PresentationStats
        {
            duration = 180f,
            totalDataPoints = 30,
            averageQualityScore = 0.75f,
            averageHeartRate = 78f,
            averageStress = 42f,
            totalFillerWords = 58,
            totalStutters = 29
        };
    }

    public bool IsDisplaying()
    {
        return isDisplaying;
    }
}
