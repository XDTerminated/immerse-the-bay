using OpenBCI.Network.Streams;
using Shapes;
using TMPro;
using UnityEngine;
using System.Linq;
using System.Collections.Generic;

// Displays the user's heart rate as text, using a rolling average to smooth the values.
public class HeartRateSimpleDisplay : MonoBehaviour
{
    public PPGMetricsStream PPGMetricsStream;
    public TextMeshProUGUI HeartRateText;

    private float heartRateValue;
    private Queue<float> heartRateSamples;
    private float samplingTimer;
    private const float SamplingInterval = 0.1f;

    private void Start()
    {
        heartRateSamples = new Queue<float>();
    }

    private void Update()
    {
        // Only update the heart rate display every SamplingInterval seconds for smoother display
        samplingTimer += Time.deltaTime / 1f;
        if (!(samplingTimer >= SamplingInterval)) return;

        samplingTimer = 0f;
        var lastHeartRate = PPGMetricsStream.GetHeartRateData().Last();
        heartRateSamples.Enqueue(lastHeartRate);
        if (heartRateSamples.Count > 20) heartRateSamples.Dequeue();
        
        // Calculate and display average heart rate
        var sum = heartRateSamples.Sum();
        heartRateValue = sum / heartRateSamples.Count;
        HeartRateText.text = heartRateValue.ToString("0") + " BPM";
    }
}
