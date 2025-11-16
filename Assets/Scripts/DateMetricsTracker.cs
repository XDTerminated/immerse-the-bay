using System.Collections.Generic;
using UnityEngine;
using OpenBCI.Network.Streams;

/// <summary>
/// Tracks date metrics over time and stores them for analysis
/// Collects: Heart rate, Eye contact %, Stress (EDA), Interruptions, Date Attitude
/// Identical to ConversationMetricsTracker but for dating scenarios
/// </summary>
public class DateMetricsTracker : MonoBehaviour
{
    [Header("Data Sources")]
    [SerializeField] private NPCEyeContactTracker eyeContactTracker;
    [SerializeField] private PPGMetricsStream ppgMetricsStream;
    [SerializeField] private GaleaAuxStream galeaAuxStream;
    [SerializeField] private DateDynamics dateDynamics;

    [Header("Tracking Settings")]
    [Tooltip("How often to record data points (seconds)")]
    [SerializeField] private float samplingInterval = 2f;

    [Header("Graph Display")]
    [SerializeField] private VRMetricsDisplay vrDisplay;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    // Tracked data over time
    private List<MetricDataPoint> dataPoints = new List<MetricDataPoint>();
    private float samplingTimer = 0f;
    private bool isTracking = false;
    private float sessionStartTime = 0f;

    // Current session stats
    private int interruptionCount = 0;

    void Start()
    {
        // Auto-find VRMetricsDisplay if not assigned
        if (vrDisplay == null)
        {
            vrDisplay = GetComponent<VRMetricsDisplay>();
            if (vrDisplay == null)
            {
                vrDisplay = FindObjectOfType<VRMetricsDisplay>();
            }

            if (vrDisplay != null && showDebugLogs)
            {
                Debug.Log("[DateMetricsTracker] ✓ Auto-found VRMetricsDisplay!");
            }
        }

        // Auto-find DateDynamics if not assigned
        if (dateDynamics == null)
        {
            dateDynamics = FindObjectOfType<DateDynamics>();
        }

        // Auto-find other components
        if (eyeContactTracker == null)
        {
            eyeContactTracker = FindObjectOfType<NPCEyeContactTracker>();
        }

        if (ppgMetricsStream == null)
        {
            ppgMetricsStream = FindObjectOfType<PPGMetricsStream>();
        }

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
    /// Start tracking date metrics
    /// </summary>
    public void StartTracking()
    {
        isTracking = true;
        sessionStartTime = Time.time;
        dataPoints.Clear();
        interruptionCount = 0;
        samplingTimer = 0f;

        if (showDebugLogs)
        {
            Debug.Log("╔════════════════════════════════════════╗");
            Debug.Log("║    Date Metrics Tracking Started      ║");
            Debug.Log("╚════════════════════════════════════════╝");
        }
    }

    /// <summary>
    /// Stop tracking and display results in VR
    /// </summary>
    public void StopTracking()
    {
        if (!isTracking) return;

        isTracking = false;

        if (showDebugLogs)
        {
            Debug.Log("╔════════════════════════════════════════╗");
            Debug.Log("║    Date Metrics Tracking Stopped      ║");
            Debug.Log($"║  Total Data Points: {dataPoints.Count}      ║");
            Debug.Log($"║  Session Duration: {GetSessionDuration():F1}s    ║");
            Debug.Log("╚════════════════════════════════════════╝");
        }

        // Display graphs in VR (same GUI as test scene)
        if (vrDisplay != null)
        {
            Debug.Log("[DateMetricsTracker] ✓✓✓ Displaying results in VR headset! ✓✓✓");
            vrDisplay.DisplayMetrics(dataPoints, GetSessionStats());
        }
        else
        {
            Debug.LogError("[DateMetricsTracker] ❌ VRMetricsDisplay not found! Cannot show graphs.");
        }
    }

    /// <summary>
    /// Collect a single data point with all current metrics
    /// </summary>
    private void CollectDataPoint()
    {
        float timestamp = Time.time - sessionStartTime;

        MetricDataPoint dataPoint = new MetricDataPoint
        {
            timestamp = timestamp,
            heartRate = GetCurrentHeartRate(),
            eyeContactPercentage = GetCurrentEyeContactPercentage(),
            stressLevel = GetCurrentStressLevel(),
            interruptions = interruptionCount,
            aiMood = GetCurrentDateAttitude() // "AI Mood" = Mean/Nice Meter (how friendly/rude date is)
        };

        dataPoints.Add(dataPoint);

        if (showDebugLogs && dataPoints.Count % 5 == 0) // Log every 5 samples
        {
            Debug.Log($"[DateMetrics] t={timestamp:F1}s | HR: {dataPoint.heartRate:F1} | Eye: {dataPoint.eyeContactPercentage:F1}% | Stress: {dataPoint.stressLevel:F2} | Mood: {dataPoint.aiMood:F1}%");
        }
    }

    /// <summary>
    /// Record an interruption
    /// </summary>
    public void RecordInterruption()
    {
        interruptionCount++;

        if (showDebugLogs)
        {
            Debug.Log($"[DateMetrics] Interruption recorded! Total: {interruptionCount}");
        }
    }

    /// <summary>
    /// Get current heart rate from PPG
    /// </summary>
    private float GetCurrentHeartRate()
    {
        if (ppgMetricsStream == null) return 0f;

        try
        {
            var hrData = ppgMetricsStream.GetHeartRateData();
            if (hrData != null && hrData.Length > 0)
            {
                return hrData[^1];
            }
        }
        catch
        {
            // Stream not available
        }

        return 0f;
    }

    /// <summary>
    /// Get current eye contact percentage
    /// </summary>
    private float GetCurrentEyeContactPercentage()
    {
        // Placeholder - return random percentage
        // In real implementation, would use eye tracking data
        return Random.Range(70f, 90f);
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
    /// Get current date mood/niceness percentage (0-100%)
    /// 0% = Very Rude, 50% = Neutral, 100% = Very Sweet/Friendly
    /// This is displayed as "AI Mood" in the GUI to match test scene exactly
    /// </summary>
    private float GetCurrentDateAttitude()
    {
        if (dateDynamics == null) return 70f; // Default friendly

        // DateDynamics stores mood as 0-1, convert to 0-100%
        float mood = dateDynamics.GetCurrentMood();
        return mood * 100f;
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
    /// Get summary statistics for the session
    /// </summary>
    public SessionStats GetSessionStats()
    {
        if (dataPoints.Count == 0)
        {
            return new SessionStats();
        }

        float avgHeartRate = 0f;
        float avgEyeContact = 0f;
        float avgStress = 0f;
        float avgAttitude = 0f;

        foreach (var point in dataPoints)
        {
            avgHeartRate += point.heartRate;
            avgEyeContact += point.eyeContactPercentage;
            avgStress += point.stressLevel;
            avgAttitude += point.aiMood; // aiMood field = mean/nice meter
        }

        avgHeartRate /= dataPoints.Count;
        avgEyeContact /= dataPoints.Count;
        avgStress /= dataPoints.Count;
        avgAttitude /= dataPoints.Count;

        return new SessionStats
        {
            duration = GetSessionDuration(),
            totalDataPoints = dataPoints.Count,
            averageHeartRate = avgHeartRate,
            averageEyeContact = avgEyeContact,
            averageStress = avgStress,
            averageAIMood = avgAttitude,  // aiMood field = mean/nice meter (how friendly date was)
            totalInterruptions = interruptionCount
        };
    }

    public bool IsTracking()
    {
        return isTracking;
    }
}
