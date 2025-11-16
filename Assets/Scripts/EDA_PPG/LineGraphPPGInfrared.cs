using OpenBCI.Network.Streams;
using UnityEngine;

// Visualizes the infrared channel of PPG data.
public class LineGraphPPGInfrared : LineGraph
{
    [SerializeField]
    private GaleaAuxStream GaleaAuxStream;

    protected override void AddSample()
    {
        var ppgBuffer = GaleaAuxStream.GetInfraredPPGData();
        var lastPPG = ppgBuffer[^1];
        Samples.Add(lastPPG);
    }
}