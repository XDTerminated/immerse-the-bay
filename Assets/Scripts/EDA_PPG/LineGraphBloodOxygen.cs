using OpenBCI.Network.Streams;
using UnityEngine;

public class LineGraphBloodOxygen : LineGraph
{
    [SerializeField]
    private PPGMetricsStream PPGMetricsStream;
    
    protected override void AddSample()
    {
        var bloodOxygenBuffer = PPGMetricsStream.GetBloodOxygenData();
        var lastBloodOxygen = bloodOxygenBuffer[^1];
        Samples.Add(lastBloodOxygen);
    }
}
