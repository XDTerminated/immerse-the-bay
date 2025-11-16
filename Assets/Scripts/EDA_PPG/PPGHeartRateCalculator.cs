using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using OpenBCI.Network.Streams;

/// <summary>
/// Calculates heart rate from PPG1 (Red) and PPG2 (Infrared) by averaging them
/// and detecting peaks to determine BPM
/// </summary>
public class PPGHeartRateCalculator : MonoBehaviour
{
    [Header("Data Stream")]
    [SerializeField] private GaleaAuxStream galeaAuxStream;

    [Header("Heart Rate Settings")]
    [Tooltip("Window size in seconds to calculate heart rate over")]
    [SerializeField] private float windowSize = 10f;

    [Tooltip("Minimum time between heartbeats (seconds) - prevents false peaks")]
    [SerializeField] private float minPeakDistance = 0.4f; // Max ~150 BPM

    [Tooltip("Peak detection threshold (value must be this much above average to count as peak)")]
    [SerializeField] private float peakThreshold = 0.1f;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;
    [SerializeField] private bool showDebugUI = true;

    // Heart rate tracking
    private float currentHeartRate = 0f;
    private List<float> averagedPPGBuffer = new List<float>();
    private List<float> peakTimestamps = new List<float>();
    private float lastPeakTime = -999f;
    private float lastPPGValue = 0f;

    // Smoothing
    private Queue<float> heartRateSamples = new Queue<float>();
    private const int maxSamples = 10;

    void Update()
    {
        if (galeaAuxStream == null)
        {
            if (showDebugLogs && Time.frameCount % 120 == 0)
            {
                Debug.LogWarning("[PPGHeartRateCalculator] GaleaAuxStream not assigned!");
            }
            return;
        }

        // Get PPG data from both channels
        var ppg1Buffer = galeaAuxStream.GetRedPPGData();
        var ppg2Buffer = galeaAuxStream.GetInfraredPPGData();

        // Check if we have data
        if (ppg1Buffer == null || ppg1Buffer.Length == 0 ||
            ppg2Buffer == null || ppg2Buffer.Length == 0)
        {
            return;
        }

        // Get latest values from each channel
        float ppg1 = ppg1Buffer[^1];
        float ppg2 = ppg2Buffer[^1];

        // Average PPG1 and PPG2
        float averagedPPG = (ppg1 + ppg2) / 2f;

        // Add to buffer
        averagedPPGBuffer.Add(averagedPPG);

        // Keep buffer size manageable (windowSize seconds at ~100Hz sampling = windowSize * 100 samples)
        int maxBufferSize = Mathf.CeilToInt(windowSize * 100);
        if (averagedPPGBuffer.Count > maxBufferSize)
        {
            averagedPPGBuffer.RemoveAt(0);
        }

        // Detect peaks (heartbeats) in the averaged PPG signal
        DetectPeaksAndCalculateHeartRate(averagedPPG);

        // Debug logging
        if (showDebugLogs && Time.frameCount % 60 == 0)
        {
            Debug.Log($"[PPG HR] PPG1: {ppg1:F3}, PPG2: {ppg2:F3}, Avg: {averagedPPG:F3}, HR: {currentHeartRate:F1} BPM");
        }
    }

    /// <summary>
    /// Detect peaks in PPG signal and calculate heart rate
    /// </summary>
    private void DetectPeaksAndCalculateHeartRate(float currentValue)
    {
        // Need at least some samples to calculate average
        if (averagedPPGBuffer.Count < 10)
        {
            lastPPGValue = currentValue;
            return;
        }

        // Calculate moving average for baseline
        float average = averagedPPGBuffer.Skip(Mathf.Max(0, averagedPPGBuffer.Count - 20)).Take(20).Average();

        // Peak detection: look for local maxima above threshold
        // A peak is when: previous value < current value > next value (but we approximate by checking if we're going down now)
        bool isPeak = lastPPGValue < currentValue &&
                      currentValue > average + peakThreshold &&
                      Time.time - lastPeakTime > minPeakDistance;

        if (isPeak)
        {
            // Record peak time
            peakTimestamps.Add(Time.time);
            lastPeakTime = Time.time;

            // Remove old peaks outside the window
            peakTimestamps.RemoveAll(t => Time.time - t > windowSize);

            // Calculate heart rate from number of peaks in window
            if (peakTimestamps.Count >= 2)
            {
                // Calculate average time between peaks
                float totalTime = peakTimestamps[peakTimestamps.Count - 1] - peakTimestamps[0];
                float avgTimeBetweenPeaks = totalTime / (peakTimestamps.Count - 1);

                // Convert to BPM (60 seconds / avg time between peaks)
                float instantHeartRate = 60f / avgTimeBetweenPeaks;

                // Sanity check: heart rate should be between 40-200 BPM
                if (instantHeartRate >= 40f && instantHeartRate <= 200f)
                {
                    // Add to smoothing queue
                    heartRateSamples.Enqueue(instantHeartRate);
                    if (heartRateSamples.Count > maxSamples)
                    {
                        heartRateSamples.Dequeue();
                    }

                    // Calculate smoothed heart rate
                    currentHeartRate = heartRateSamples.Average();

                    if (showDebugLogs)
                    {
                        Debug.Log($"[PPG HR] ❤ Peak detected! Instant: {instantHeartRate:F1} BPM, Smoothed: {currentHeartRate:F1} BPM");
                    }
                }
            }
        }

        lastPPGValue = currentValue;
    }

    /// <summary>
    /// Get the current heart rate in BPM
    /// </summary>
    public float GetHeartRate()
    {
        return currentHeartRate;
    }

    /// <summary>
    /// Get the latest averaged PPG value
    /// </summary>
    public float GetAveragedPPG()
    {
        return averagedPPGBuffer.Count > 0 ? averagedPPGBuffer[^1] : 0f;
    }

    /// <summary>
    /// Check if heart rate data is valid
    /// </summary>
    public bool HasValidHeartRate()
    {
        return currentHeartRate > 0f && peakTimestamps.Count >= 2;
    }

    void OnGUI()
    {
        if (!showDebugUI) return;

        GUILayout.BeginArea(new Rect(10, 200, 400, 180));
        GUILayout.Box("=== PPG Heart Rate Calculator ===");

        if (galeaAuxStream == null)
        {
            GUILayout.Label("Stream: NOT ASSIGNED");
        }
        else
        {
            GUILayout.Label($"Heart Rate: {currentHeartRate:F1} BPM");
            GUILayout.Label($"Peaks Detected: {peakTimestamps.Count}");
            GUILayout.Label($"Valid: {(HasValidHeartRate() ? "YES" : "NO")}");

            if (averagedPPGBuffer.Count > 0)
            {
                GUILayout.Label($"Averaged PPG: {averagedPPGBuffer[^1]:F3}");
            }

            GUILayout.Label($"Buffer Size: {averagedPPGBuffer.Count}/{Mathf.CeilToInt(windowSize * 100)}");
        }

        GUILayout.EndArea();
    }
}
