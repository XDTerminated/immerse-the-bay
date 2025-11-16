using UnityEngine;
using OpenBCI.Network.Streams;

/// <summary>
/// Simple test script for PPG heart rate - similar to EDA_TEST
/// Averages PPG1 (Red) and PPG2 (Infrared) and displays the value
/// </summary>
public class PPG_TEST : MonoBehaviour
{
    [SerializeField] private GaleaAuxStream Stream;

    [Header("References")]
    public GameObject TargetObject; // Optional: object to control with heart rate

    [Header("Settings")]
    [Tooltip("Use the built-in PPGMetricsStream for direct heart rate (easier)")]
    public bool useDirectHeartRate = true;

    [Tooltip("If using direct HR, assign PPGMetricsStream here")]
    [SerializeField] private PPGMetricsStream ppgMetricsStream;

    private float currentHeartRate = 0f;
    private float averagedPPG = 0f;

    void Update()
    {
        if (Stream == null)
        {
            Debug.LogWarning("Stream is null");
            return;
        }

        // METHOD 1: Use built-in heart rate calculation (RECOMMENDED - most accurate)
        if (useDirectHeartRate && ppgMetricsStream != null)
        {
            var hrData = ppgMetricsStream.GetHeartRateData();

            if (hrData != null && hrData.Length > 0)
            {
                currentHeartRate = hrData[^1]; // Get latest heart rate
                Debug.Log($"Heart Rate: {currentHeartRate:F1} BPM");
            }
        }
        // METHOD 2: Manual averaging of PPG1 and PPG2
        else
        {
            // Get PPG data buffers
            var ppg1Buffer = Stream.GetRedPPGData();        // PPG1 (Red channel)
            var ppg2Buffer = Stream.GetInfraredPPGData();   // PPG2 (Infrared channel)

            // Check if buffers have data
            if (ppg1Buffer != null && ppg1Buffer.Length > 0 &&
                ppg2Buffer != null && ppg2Buffer.Length > 0)
            {
                // Get latest values
                float ppg1 = ppg1Buffer[^1];
                float ppg2 = ppg2Buffer[^1];

                // Average PPG1 and PPG2
                averagedPPG = (ppg1 + ppg2) / 2f;

                Debug.Log($"PPG1: {ppg1:F3}, PPG2: {ppg2:F3}, Average: {averagedPPG:F3}");

                // Example: Move object based on averaged PPG value
                if (TargetObject != null)
                {
                    // Scale the movement (PPG values are usually small decimals)
                    float movement = averagedPPG * 10f;
                    TargetObject.transform.position = new Vector3(
                        TargetObject.transform.position.x,
                        movement,
                        TargetObject.transform.position.z
                    );
                }
            }
        }

        // Example: Do something when heart rate is high
        if (currentHeartRate > 100f)
        {
            Debug.Log("Heart rate is elevated!");

            if (TargetObject != null)
            {
                // Make object bigger when heart rate is high
                float scale = 1f + (currentHeartRate - 60f) / 100f;
                TargetObject.transform.localScale = Vector3.one * scale;
            }
        }
    }

    void OnGUI()
    {
        GUILayout.BeginArea(new Rect(Screen.width - 310, 10, 300, 150));
        GUILayout.Box("=== PPG TEST ===");

        if (useDirectHeartRate && ppgMetricsStream != null)
        {
            GUILayout.Label($"Heart Rate: {currentHeartRate:F1} BPM");
        }
        else
        {
            GUILayout.Label($"PPG Average: {averagedPPG:F3}");
            GUILayout.Label("(Assign PPGMetricsStream for HR)");
        }

        GUILayout.EndArea();
    }
}
