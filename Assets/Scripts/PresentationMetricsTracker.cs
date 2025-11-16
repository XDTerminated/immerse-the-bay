using System.Collections.Generic;
using UnityEngine;
using OpenBCI.Network.Streams;

/// <summary>
/// Tracks presentation metrics over time for end-of-session analysis
/// Collects: Quality Score, Heart Rate, Stress Level, Filler Words, Stutters
/// </summary>
public class PresentationMetricsTracker : MonoBehaviour
{
    [Header("Data Sources")]
    [SerializeField] private SpeechQualityAnalyzer qualityAnalyzer;
    [SerializeField] private PPGMetricsStream ppgMetricsStream;
    [SerializeField] private GaleaAuxStream galeaAuxStream;

    [Header("Tracking Settings")]
    [Tooltip("How often to record data points (seconds)")]
    [SerializeField] private float samplingInterval = 2f;

    [Header("Graph Display")]
    [SerializeField] private PresentationVRDisplay vrDisplay;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    // Tracked data over time
    private List<PresentationDataPoint> dataPoints = new List<PresentationDataPoint>();
    private float samplingTimer = 0f;
    private bool isTracking = false;
    private float sessionStartTime = 0f;

    void Start()
    {
        // Auto-find PresentationVRDisplay if not assigned
        if (vrDisplay == null)
        {
            vrDisplay = GetComponent<PresentationVRDisplay>();
            if (vrDisplay == null)
            {
                vrDisplay = FindObjectOfType<PresentationVRDisplay>();
            }

            if (vrDisplay != null && showDebugLogs)
            {
                Debug.Log("[PresentationMetricsTracker] ✓ Auto-found PresentationVRDisplay!");
            }
        }

        // Auto-find quality analyzer
        if (qualityAnalyzer == null)
        {
            qualityAnalyzer = FindObjectOfType<SpeechQualityAnalyzer>();
        }

        // Auto-find PPG stream
        if (ppgMetricsStream == null)
        {
            ppgMetricsStream = FindObjectOfType<PPGMetricsStream>();
        }

        // Auto-find Galea Aux stream
        if (galeaAuxStream == null)
        {
            galeaAuxStream = FindObjectOfType<GaleaAuxStream>();
        }
    }

    void Update()
    {
        if (!isTracking) return;

        samplingTimer += Time.deltaTime;

        if (samplingTimer >= samplingInterval)
        {
            CollectDataPoint();
            samplingTimer = 0f;
        }
    }

    /// <summary>
    /// Start tracking metrics
    /// </summary>
    public void StartTracking()
    {
        isTracking = true;
        sessionStartTime = Time.time;
        dataPoints.Clear();
        samplingTimer = 0f;

        if (showDebugLogs)
        {
            Debug.Log("[PresentationMetricsTracker] ✓ Started tracking presentation metrics");
        }
    }

    /// <summary>
    /// Stop tracking and display results
    /// </summary>
    public void StopTrackingAndDisplay()
    {
        isTracking = false;

        if (showDebugLogs)
        {
            Debug.Log("╔════════════════════════════════════════╗");
            Debug.Log("║  Presentation Metrics Tracking Stopped ║");
            Debug.Log($"║  Total Data Points: {dataPoints.Count}");
            Debug.Log($"║  Session Duration: {GetSessionDuration():F1}s");
            Debug.Log("╚════════════════════════════════════════╝");
        }

        // Display graphs in VR
        if (vrDisplay != null)
        {
            Debug.Log("[PresentationMetricsTracker] ✓✓✓ Displaying results in VR headset! ✓✓✓");
            vrDisplay.DisplayMetrics(dataPoints, GetSessionStats());
        }
        else
        {
            Debug.LogError("[PresentationMetricsTracker] ❌ PresentationVRDisplay not found! Cannot show graphs.");
        }
    }

    /// <summary>
    /// Collect a single data point with all current metrics
    /// </summary>
    private void CollectDataPoint()
    {
        float timestamp = Time.time - sessionStartTime;

        PresentationDataPoint dataPoint = new PresentationDataPoint
        {
            timestamp = timestamp,
            qualityScore = GetCurrentQualityScore(),
            heartRate = GetCurrentHeartRate(),
            stressLevel = GetCurrentStressLevel(),
            fillerWords = GetCurrentFillerWordCount(),
            stutters = GetCurrentStutterCount()
        };

        dataPoints.Add(dataPoint);

        if (showDebugLogs && dataPoints.Count % 5 == 0) // Log every 5 samples
        {
            Debug.Log($"[PresentationMetrics] t={timestamp:F1}s | Quality: {dataPoint.qualityScore:F2} | Fillers: {dataPoint.fillerWords} | Stutters: {dataPoint.stutters}");
        }
    }

    /// <summary>
    /// Get current quality score (0-1)
    /// </summary>
    private float GetCurrentQualityScore()
    {
        if (qualityAnalyzer == null) return 1.0f;
        return qualityAnalyzer.GetQualityScore();
    }

    /// <summary>
    /// Get current heart rate from PPG stream
    /// </summary>
    private float GetCurrentHeartRate()
    {
        if (ppgMetricsStream == null) return 75f; // Default

        try
        {
            var heartRateData = ppgMetricsStream.GetHeartRateData();
            if (heartRateData != null && heartRateData.Length > 0)
            {
                // Get the most recent heart rate value
                return Mathf.Clamp(heartRateData[^1], 60f, 120f);
            }
        }
        catch
        {
            // Stream not available
        }

        return 75f; // Default
    }

    /// <summary>
    /// Calculate stress percentage from PPG (heart rate) and EDA
    /// Returns 0-100% stress level
    /// </summary>
    private float GetCurrentStressLevel()
    {
        float heartRate = GetCurrentHeartRate();
        float edaValue = GetCurrentEDAValue();

        // Normalize heart rate (60-120 BPM → 0-100%)
        float normalizedHR = Mathf.Clamp01((heartRate - 60f) / 60f) * 100f;

        // Normalize EDA (1.0-5.0 μS → 0-100%)
        float normalizedEDA = Mathf.Clamp01((edaValue - 1f) / 4f) * 100f;

        // Combine: 60% heart rate influence, 40% EDA influence
        float stressPercent = (normalizedHR * 0.6f) + (normalizedEDA * 0.4f);

        return Mathf.Clamp(stressPercent, 0f, 100f);
    }

    /// <summary>
    /// Get raw EDA value for stress calculation
    /// </summary>
    private float GetCurrentEDAValue()
    {
        if (galeaAuxStream == null) return 2.0f; // Default middle value

        try
        {
            var edaData = galeaAuxStream.GetEDAData();
            if (edaData != null && edaData.Length > 0)
            {
                return edaData[^1];
            }
        }
        catch
        {
            // Stream not available
        }

        return 2.0f; // Default middle value
    }

    /// <summary>
    /// Get current filler word count
    /// </summary>
    private int GetCurrentFillerWordCount()
    {
        if (qualityAnalyzer == null) return 0;
        return qualityAnalyzer.GetFillerWordCount();
    }

    /// <summary>
    /// Get current stutter count
    /// </summary>
    private int GetCurrentStutterCount()
    {
        if (qualityAnalyzer == null) return 0;
        return qualityAnalyzer.GetStutterCount();
    }

    /// <summary>
    /// Get session duration in seconds
    /// </summary>
    public float GetSessionDuration()
    {
        if (!isTracking && dataPoints.Count > 0)
        {
            return dataPoints[^1].timestamp;
        }
        return Time.time - sessionStartTime;
    }

    /// <summary>
    /// Calculate summary statistics
    /// </summary>
    public PresentationStats GetSessionStats()
    {
        if (dataPoints.Count == 0)
        {
            return new PresentationStats();
        }

        float avgQuality = 0f;
        float avgHeartRate = 0f;
        float avgStress = 0f;

        foreach (var point in dataPoints)
        {
            avgQuality += point.qualityScore;
            avgHeartRate += point.heartRate;
            avgStress += point.stressLevel;
        }

        avgQuality /= dataPoints.Count;
        avgHeartRate /= dataPoints.Count;
        avgStress /= dataPoints.Count;

        // Get final counts from last data point
        int finalFillers = dataPoints.Count > 0 ? dataPoints[^1].fillerWords : 0;
        int finalStutters = dataPoints.Count > 0 ? dataPoints[^1].stutters : 0;

        return new PresentationStats
        {
            duration = GetSessionDuration(),
            totalDataPoints = dataPoints.Count,
            averageQualityScore = avgQuality,
            averageHeartRate = avgHeartRate,
            averageStress = avgStress,
            totalFillerWords = finalFillers,
            totalStutters = finalStutters
        };
    }

    public bool IsTracking()
    {
        return isTracking;
    }
}

/// <summary>
/// Single data point captured at a moment in time
/// </summary>
[System.Serializable]
public class PresentationDataPoint
{
    public float timestamp;           // Time since session start (seconds)
    public float qualityScore;        // 0-1 quality score
    public float heartRate;           // BPM
    public float stressLevel;         // 0-100% stress
    public int fillerWords;           // Total filler words so far
    public int stutters;              // Total stutters so far
}

/// <summary>
/// Summary statistics for entire presentation session
/// </summary>
[System.Serializable]
public class PresentationStats
{
    public float duration;
    public int totalDataPoints;
    public float averageQualityScore;
    public float averageHeartRate;
    public float averageStress;
    public int totalFillerWords;
    public int totalStutters;
}
