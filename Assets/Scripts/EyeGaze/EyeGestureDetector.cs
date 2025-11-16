using UnityEngine;
using Varjo.XR;
using System.Collections.Generic;

/// <summary>
/// Detects eye gestures (blinks and winks) using Varjo eye tracking data
/// </summary>
public class EyeGestureDetector : MonoBehaviour
{
    [Header("Detection Thresholds")]
    [Tooltip("Pupil diameter (mm) below this is considered 'closed' - typical range when open: 2-8mm")]
    [SerializeField] private float closedThreshold = 1.0f;

    [Tooltip("Pupil diameter (mm) above this is considered 'open' - typical range when open: 2-8mm")]
    [SerializeField] private float openThreshold = 1.5f;

    [Header("Timing Settings")]
    [Tooltip("Maximum time between two blinks to count as double blink (seconds)")]
    [SerializeField] private float doubleBlinkMaxInterval = 0.4f;

    [Tooltip("Minimum time a gesture must be held to be recognized (seconds)")]
    [SerializeField] private float gestureHoldTime = 0.1f;

    [Tooltip("Cooldown period after detecting a gesture (seconds)")]
    [SerializeField] private float gestureCooldown = 0.2f;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    // Events for gesture detection
    public event System.Action OnDoubleBlink;
    public event System.Action OnLeftWink;
    public event System.Action OnRightWink;

    // State tracking
    private bool leftEyeWasClosed = false;
    private bool rightEyeWasClosed = false;
    private float lastBlinkTime = -999f;
    private float lastGestureTime = -999f;
    private bool waitingForSecondBlink = false;

    // Gesture hold tracking
    private float leftWinkStartTime = -999f;
    private float rightWinkStartTime = -999f;
    private bool leftWinkDetected = false;
    private bool rightWinkDetected = false;

    // Debug tracking
    private string lastDetectedGesture = "None";
    private float lastGestureDetectedTime = -999f;

    void Update()
    {
        // Check if Varjo eye tracking is available
        try
        {
            if (!VarjoEyeTracking.IsGazeAllowed())
            {
                if (showDebugLogs && Time.frameCount % 120 == 0)
                {
                    Debug.LogError("[EyeGestureDetector] *** EYE TRACKING NOT ALLOWED ***");
                    Debug.LogError("[EyeGestureDetector] → Run eye tracking calibration in Varjo Base!");
                    Debug.LogError("[EyeGestureDetector] → Make sure Varjo Base is running");
                }
                return;
            }
        }
        catch (System.Exception)
        {
            // Varjo XR not available - silently disable this script
            enabled = false;
            return;
        }

        // Get eye measurements from Varjo using the correct API
        List<VarjoEyeTracking.GazeData> gazeList;
        List<VarjoEyeTracking.EyeMeasurements> eyeMeasurementsList;
        int dataCount = VarjoEyeTracking.GetGazeList(out gazeList, out eyeMeasurementsList);

        // If no data available, skip this frame
        if (dataCount == 0 || eyeMeasurementsList.Count == 0)
        {
            // if (showDebugLogs && Time.frameCount % 120 == 0)
            // {
            //     Debug.LogWarning("[EyeGestureDetector] ⚠ No gaze data available - is eye tracking calibrated?");
            // }
            return;
        }

        // Get the most recent measurement
        VarjoEyeTracking.EyeMeasurements measurements = eyeMeasurementsList[eyeMeasurementsList.Count - 1];

        // Use pupil diameter instead of "eye openness" (Varjo API uses pupil diameter in mm)
        // When eye is closed, pupil diameter is 0. When open, typically 2-8mm
        float leftPupilDiameter = measurements.leftPupilDiameterInMM;
        float rightPupilDiameter = measurements.rightPupilDiameterInMM;

        // Debug: Log raw values every 2 seconds to monitor eye tracking
        // if (showDebugLogs && Time.frameCount % 120 == 0)
        // {
        //     Debug.Log($"[EyeGestureDetector] ✓ Eye tracking active - Pupil diameter (mm) → Left: {leftPupilDiameter:F3}, Right: {rightPupilDiameter:F3}");

        //     // Additional warning if values are stuck at 0
        //     if (leftPupilDiameter == 0f && rightPupilDiameter == 0f)
        //     {
        //         Debug.LogWarning("[EyeGestureDetector] ⚠ Pupil diameters are 0.0! Eyes may be closed or tracking lost.");
        //     }
        // }

        // Check for gestures using pupil diameter
        DetectBlinks(leftPupilDiameter, rightPupilDiameter);
        DetectWinks(leftPupilDiameter, rightPupilDiameter);
    }

    /// <summary>
    /// Detect blink and double blink gestures using pupil diameter
    /// </summary>
    private void DetectBlinks(float leftPupilDiameter, float rightPupilDiameter)
    {
        bool leftClosed = leftPupilDiameter < closedThreshold;
        bool rightClosed = rightPupilDiameter < closedThreshold;
        bool bothClosed = leftClosed && rightClosed;

        // Detect when both eyes transition from open to closed (blink event)
        if (bothClosed && !leftEyeWasClosed && !rightEyeWasClosed)
        {
            float timeSinceLastBlink = Time.time - lastBlinkTime;

            // if (showDebugLogs)
            // {
            //     Debug.Log($"[EyeGestureDetector] BLINK detected (L:{leftPupilDiameter:F2}mm, R:{rightPupilDiameter:F2}mm, time since last: {timeSinceLastBlink:F2}s)");
            // }

            // Check if this is the second blink in a double blink
            if (waitingForSecondBlink && timeSinceLastBlink < doubleBlinkMaxInterval)
            {
                OnDoubleBlink?.Invoke();

                lastDetectedGesture = "DOUBLE BLINK";
                lastGestureDetectedTime = Time.time;

                // if (showDebugLogs)
                // {
                //     Debug.Log("╔════════════════════════════════════════╗");
                //     Debug.Log("║   *** DOUBLE BLINK DETECTED ***       ║");
                //     Debug.Log("║   Both eyes blinked twice quickly     ║");
                //     Debug.Log("╚════════════════════════════════════════╝");
                // }

                waitingForSecondBlink = false;
                lastGestureTime = Time.time;
            }
            else
            {
                // First blink - start waiting for second
                waitingForSecondBlink = true;
            }

            lastBlinkTime = Time.time;
        }

        // Reset double blink waiting if too much time has passed
        if (waitingForSecondBlink && Time.time - lastBlinkTime > doubleBlinkMaxInterval)
        {
            waitingForSecondBlink = false;
        }

        // Update eye state tracking
        leftEyeWasClosed = leftClosed;
        rightEyeWasClosed = rightClosed;
    }

    /// <summary>
    /// Detect left and right wink gestures using pupil diameter
    /// </summary>
    private void DetectWinks(float leftPupilDiameter, float rightPupilDiameter)
    {
        // Don't detect winks during cooldown period
        if (Time.time - lastGestureTime < gestureCooldown)
        {
            // if (showDebugLogs && (leftPupilDiameter < closedThreshold || rightPupilDiameter < closedThreshold))
            // {
            //     float cooldownRemaining = gestureCooldown - (Time.time - lastGestureTime);
            //     Debug.Log($"[EyeGestureDetector] Gesture blocked by cooldown ({cooldownRemaining:F2}s remaining)");
            // }
            return;
        }

        bool leftClosed = leftPupilDiameter < closedThreshold;
        bool rightClosed = rightPupilDiameter < closedThreshold;
        bool leftOpen = leftPupilDiameter > openThreshold;
        bool rightOpen = rightPupilDiameter > openThreshold;

        // Left wink: left eye closed, right eye open
        bool isLeftWinking = leftClosed && rightOpen;

        // Right wink: right eye closed, left eye open
        bool isRightWinking = rightClosed && leftOpen;

        // Debug: Log wink attempts
        // if (showDebugLogs && (isLeftWinking || isRightWinking))
        // {
        //     if (isLeftWinking) Debug.Log($"[EyeGestureDetector] LEFT WINK ATTEMPT (L:{leftPupilDiameter:F2}mm closed, R:{rightPupilDiameter:F2}mm open)");
        //     if (isRightWinking) Debug.Log($"[EyeGestureDetector] RIGHT WINK ATTEMPT (R:{rightPupilDiameter:F2}mm closed, L:{leftPupilDiameter:F2}mm open)");
        // }

        // Track left wink
        if (isLeftWinking)
        {
            if (leftWinkStartTime < 0)
            {
                leftWinkStartTime = Time.time;
            }
            else if (!leftWinkDetected && Time.time - leftWinkStartTime >= gestureHoldTime)
            {
                leftWinkDetected = true;
                OnLeftWink?.Invoke();
                lastGestureTime = Time.time;

                lastDetectedGesture = "LEFT EYE BLINK (Wink)";
                lastGestureDetectedTime = Time.time;

                // if (showDebugLogs)
                // {
                //     Debug.Log("╔════════════════════════════════════════╗");
                //     Debug.Log("║   *** LEFT EYE BLINK DETECTED ***     ║");
                //     Debug.Log("║   Left eye closed, right eye open     ║");
                //     Debug.Log("║   → Scroll LEFT                       ║");
                //     Debug.Log("╚════════════════════════════════════════╝");
                // }
            }
        }
        else
        {
            leftWinkStartTime = -999f;
            leftWinkDetected = false;
        }

        // Track right wink
        if (isRightWinking)
        {
            if (rightWinkStartTime < 0)
            {
                rightWinkStartTime = Time.time;
            }
            else if (!rightWinkDetected && Time.time - rightWinkStartTime >= gestureHoldTime)
            {
                rightWinkDetected = true;
                OnRightWink?.Invoke();
                lastGestureTime = Time.time;

                lastDetectedGesture = "RIGHT EYE BLINK (Wink)";
                lastGestureDetectedTime = Time.time;

                // if (showDebugLogs)
                // {
                //     Debug.Log("╔════════════════════════════════════════╗");
                //     Debug.Log("║   *** RIGHT EYE BLINK DETECTED ***    ║");
                //     Debug.Log("║   Right eye closed, left eye open     ║");
                //     Debug.Log("║   → Scroll RIGHT                      ║");
                //     Debug.Log("╚════════════════════════════════════════╝");
                // }
            }
        }
        else
        {
            rightWinkStartTime = -999f;
            rightWinkDetected = false;
        }
    }

    // Debug GUI removed to prevent overlap with metrics graphs in VR
    // All debug info is still available in Console logs when showDebugLogs = true
}
