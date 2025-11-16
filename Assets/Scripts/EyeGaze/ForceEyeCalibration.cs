using UnityEngine;
using Varjo.XR;

/// <summary>
/// Simple script to force eye tracking calibration
/// Press C key to trigger calibration
/// </summary>
public class ForceEyeCalibration : MonoBehaviour
{
    private bool varjoAvailable = true;

    void Start()
    {
        // Check if Varjo is available
        try
        {
            bool test = VarjoEyeTracking.IsGazeAllowed();
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[ForceEyeCalibration] Varjo XR not available - script disabled");
            Debug.LogWarning($"Error: {e.Message}");
            varjoAvailable = false;
            enabled = false;
        }
    }

    void Update()
    {
        if (!varjoAvailable) return;

        try
        {
            // Press C to calibrate
            if (Input.GetKeyDown(KeyCode.C))
            {
                Debug.Log("=== FORCING EYE TRACKING CALIBRATION ===");
                Debug.Log("Look at the dots that appear and follow them with your eyes");
                VarjoEyeTracking.RequestGazeCalibration(VarjoEyeTracking.GazeCalibrationMode.Fast);
            }

            // Show status every 2 seconds
            if (Time.frameCount % 120 == 0)
            {
                bool allowed = VarjoEyeTracking.IsGazeAllowed();
                bool calibrated = VarjoEyeTracking.IsGazeCalibrated();

                Debug.Log($"[Eye Tracking] Allowed: {allowed} | Calibrated: {calibrated}");

                if (allowed && !calibrated)
                {
                    Debug.Log("[Eye Tracking] >>> PRESS 'C' TO START CALIBRATION <<<");
                }
            }
        }
        catch (System.Exception)
        {
            varjoAvailable = false;
            enabled = false;
        }
    }

    // Debug GUI removed to prevent overlap with metrics graphs in VR
    // All debug info is still available in Console logs
    // Press 'C' key to manually trigger eye tracking calibration
}
