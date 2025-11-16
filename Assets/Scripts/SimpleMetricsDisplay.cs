using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Simple metrics display using OnGUI - works automatically in VR without Canvas setup
/// Shows conversation stats and graphs directly on screen
/// </summary>
public class SimpleMetricsDisplay : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private bool showGraphs = true;

    private List<MetricDataPoint> currentData;
    private SessionStats currentStats;
    private bool isDisplaying = false;

    // Graph settings - LARGE for VR visibility
    private const int GRAPH_WIDTH = 600;
    private const int GRAPH_HEIGHT = 250;
    private const int MARGIN = 30;

    // Colors
    private Color hrColor = new Color(1f, 0.3f, 0.3f); // Red
    private Color eyeColor = new Color(0.3f, 1f, 0.3f); // Green
    private Color stressColor = new Color(0.3f, 0.5f, 1f); // Blue
    private Color bgColor = new Color(0.1f, 0.1f, 0.1f, 0.95f);
    private Color panelColor = new Color(0.2f, 0.2f, 0.2f, 0.9f);

    private Texture2D bgTexture;
    private Texture2D panelTexture;

    void Start()
    {
        // Create textures for backgrounds
        bgTexture = MakeTex(2, 2, bgColor);
        panelTexture = MakeTex(2, 2, panelColor);

        Debug.Log("[SimpleMetricsDisplay] Initialized and ready!");
    }

    void Update()
    {
        // Keyboard shortcut to force show test graphs (for testing)
        if (Input.GetKeyDown(KeyCode.G))
        {
            Debug.Log("[SimpleMetricsDisplay] 'G' key pressed - showing test graphs!");
            CreateTestData();
            isDisplaying = true;
        }
    }

    /// <summary>
    /// Display metrics (called by ConversationMetricsTracker)
    /// </summary>
    public void DisplayMetrics(List<MetricDataPoint> dataPoints, SessionStats stats)
    {
        Debug.Log($"[SimpleMetricsDisplay] DisplayMetrics called with {(dataPoints == null ? 0 : dataPoints.Count)} data points");

        if (dataPoints == null || dataPoints.Count == 0)
        {
            Debug.LogWarning("[SimpleMetricsDisplay] No data to display! Creating test data...");
            CreateTestData();
        }
        else
        {
            currentData = dataPoints;
            currentStats = stats;
        }

        isDisplaying = true;
        Debug.Log("[SimpleMetricsDisplay] Graphs are now showing!");
    }

    /// <summary>
    /// Create test data for debugging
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
                interruptions = Random.Range(0, 5)
            });
        }

        currentStats = new SessionStats
        {
            duration = 60f,
            totalDataPoints = 30,
            averageHeartRate = 75f,
            averageEyeContact = 55f,
            averageStress = 2.5f,
            totalInterruptions = 3
        };

        Debug.Log("[SimpleMetricsDisplay] Test data created!");
    }

    /// <summary>
    /// Hide graphs
    /// </summary>
    public void HideGraphs()
    {
        isDisplaying = false;
    }

    /// <summary>
    /// Check if graphs are currently displaying
    /// </summary>
    public bool IsDisplaying()
    {
        return isDisplaying;
    }

    void OnGUI()
    {
        // Only show graphs when displaying
        if (!isDisplaying || !showGraphs || currentData == null) return;

        // Full screen overlay
        int screenWidth = Screen.width;
        int screenHeight = Screen.height;

        // Semi-transparent background
        GUI.DrawTexture(new Rect(0, 0, screenWidth, screenHeight), bgTexture);

        // Main container - POSITIONED FOR VR VIEWING
        int containerWidth = GRAPH_WIDTH * 2 + MARGIN * 3;
        int containerHeight = GRAPH_HEIGHT * 2 + MARGIN * 5 + 200;
        int containerX = (screenWidth - containerWidth) / 2;
        int containerY = screenHeight / 4;

        GUILayout.BeginArea(new Rect(containerX, containerY, containerWidth, containerHeight));

        // Title - LARGE for VR
        GUIStyle titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = 48;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment = TextAnchor.MiddleCenter;
        titleStyle.normal.textColor = Color.white;

        GUILayout.Label("CONVERSATION RESULTS", titleStyle);
        GUILayout.Space(15);

        // Summary stats - LARGE for VR
        GUIStyle statsStyle = new GUIStyle(GUI.skin.label);
        statsStyle.fontSize = 28;
        statsStyle.alignment = TextAnchor.MiddleCenter;
        statsStyle.normal.textColor = Color.white;

        string statsText = $"Duration: {currentStats.duration:F0}s  |  " +
                          $"Avg HR: {currentStats.averageHeartRate:F0} BPM  |  " +
                          $"Avg Eye Contact: {currentStats.averageEyeContact:F0}%  |  " +
                          $"Interruptions: {currentStats.totalInterruptions}";
        GUILayout.Label(statsText, statsStyle);
        GUILayout.Space(20);

        // Draw graphs in 2x2 grid
        int graphY = 100;

        // Row 1: Heart Rate and Eye Contact
        DrawGraph("Heart Rate (BPM)", currentData.Select(d => d.heartRate).ToList(), hrColor, 40f, 120f,
                  new Rect(MARGIN, graphY, GRAPH_WIDTH, GRAPH_HEIGHT));

        DrawGraph("Eye Contact (%)", currentData.Select(d => d.eyeContactPercentage).ToList(), eyeColor, 0f, 100f,
                  new Rect(MARGIN * 2 + GRAPH_WIDTH, graphY, GRAPH_WIDTH, GRAPH_HEIGHT));

        // Row 2: Stress and Interruptions
        int row2Y = graphY + GRAPH_HEIGHT + MARGIN;

        var stressValues = currentData.Select(d => d.stressLevel).ToList();
        float minStress = stressValues.Count > 0 ? stressValues.Min() : 0f;
        float maxStress = stressValues.Count > 0 ? stressValues.Max() : 1f;
        DrawGraph("Stress Level (EDA)", stressValues, stressColor, minStress, maxStress,
                  new Rect(MARGIN, row2Y, GRAPH_WIDTH, GRAPH_HEIGHT));

        DrawInterruptionsPanel(new Rect(MARGIN * 2 + GRAPH_WIDTH, row2Y, GRAPH_WIDTH, GRAPH_HEIGHT));

        GUILayout.Space(GRAPH_HEIGHT * 2 + MARGIN * 3 + 20);
        GUILayout.Space(20);

        // Close button - LARGE for VR
        GUIStyle buttonStyle = new GUIStyle(GUI.skin.button);
        buttonStyle.fontSize = 32;

        if (GUILayout.Button("CLOSE RESULTS", buttonStyle, GUILayout.Height(50)))
        {
            HideGraphs();
        }

        GUILayout.EndArea();
    }

    /// <summary>
    /// Draw a line graph
    /// </summary>
    private void DrawGraph(string title, List<float> values, Color lineColor, float minValue, float maxValue, Rect rect)
    {
        if (values.Count < 2) return;

        // Draw panel background
        GUI.DrawTexture(rect, panelTexture);

        // Title - LARGE for VR
        GUIStyle titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = 24;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment = TextAnchor.UpperCenter;
        titleStyle.normal.textColor = Color.white;
        GUI.Label(new Rect(rect.x, rect.y + 5, rect.width, 30), title, titleStyle);

        // Graph area
        float graphX = rect.x + 10;
        float graphY = rect.y + 35;
        float graphWidth = rect.width - 20;
        float graphHeight = rect.height - 45;

        // Draw graph lines
        float range = maxValue - minValue;
        if (range == 0) range = 1;

        for (int i = 0; i < values.Count - 1; i++)
        {
            float x1 = graphX + (i / (float)(values.Count - 1)) * graphWidth;
            float y1 = graphY + graphHeight - ((values[i] - minValue) / range) * graphHeight;
            float x2 = graphX + ((i + 1) / (float)(values.Count - 1)) * graphWidth;
            float y2 = graphY + graphHeight - ((values[i + 1] - minValue) / range) * graphHeight;

            DrawLine(new Vector2(x1, y1), new Vector2(x2, y2), lineColor, 4f);
        }

        // Draw min/max labels - LARGE for VR
        GUIStyle labelStyle = new GUIStyle(GUI.skin.label);
        labelStyle.fontSize = 18;
        labelStyle.normal.textColor = Color.white;
        GUI.Label(new Rect(rect.x + 5, graphY - 5, 60, 25), maxValue.ToString("F0"), labelStyle);
        GUI.Label(new Rect(rect.x + 5, graphY + graphHeight - 20, 60, 25), minValue.ToString("F0"), labelStyle);
    }

    /// <summary>
    /// Draw interruptions panel
    /// </summary>
    private void DrawInterruptionsPanel(Rect rect)
    {
        // Draw panel background
        GUI.DrawTexture(rect, panelTexture);

        // Title - LARGE for VR
        GUIStyle titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = 24;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment = TextAnchor.UpperCenter;
        titleStyle.normal.textColor = Color.white;
        GUI.Label(new Rect(rect.x, rect.y + 5, rect.width, 30), "Interruptions", titleStyle);

        // Large number - VERY LARGE for VR
        GUIStyle numberStyle = new GUIStyle(GUI.skin.label);
        numberStyle.fontSize = 120;
        numberStyle.fontStyle = FontStyle.Bold;
        numberStyle.alignment = TextAnchor.MiddleCenter;
        numberStyle.normal.textColor = currentStats.totalInterruptions > 5 ? Color.red : Color.white;
        GUI.Label(new Rect(rect.x, rect.y + 50, rect.width, rect.height - 50), currentStats.totalInterruptions.ToString(), numberStyle);
    }

    /// <summary>
    /// Draw a line between two points
    /// </summary>
    private void DrawLine(Vector2 start, Vector2 end, Color color, float width)
    {
        // Create a simple line texture
        Texture2D lineTexture = new Texture2D(1, 1);
        lineTexture.SetPixel(0, 0, color);
        lineTexture.Apply();

        Vector2 dir = end - start;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        float distance = dir.magnitude;

        GUIUtility.RotateAroundPivot(angle, start);
        GUI.DrawTexture(new Rect(start.x, start.y - width / 2, distance, width), lineTexture);
        GUIUtility.RotateAroundPivot(-angle, start);

        Object.Destroy(lineTexture);
    }

    /// <summary>
    /// Create a solid color texture
    /// </summary>
    private Texture2D MakeTex(int width, int height, Color col)
    {
        Color[] pix = new Color[width * height];
        for (int i = 0; i < pix.Length; i++)
            pix[i] = col;

        Texture2D result = new Texture2D(width, height);
        result.SetPixels(pix);
        result.Apply();
        return result;
    }
}
