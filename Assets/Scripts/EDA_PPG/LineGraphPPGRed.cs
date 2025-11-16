
using OpenBCI.Network.Streams;
using UnityEngine;

// Visualizes the red channel of PPG data.
public class LineGraphPPGRed : LineGraph
{
    [SerializeField]
    private GaleaAuxStream GaleaAuxStream;

    protected override void AddSample()
    {
        var ppgBuffer = GaleaAuxStream.GetRedPPGData();
        var lastPPG = ppgBuffer[^1];
        Samples.Add(lastPPG);
    }
}
