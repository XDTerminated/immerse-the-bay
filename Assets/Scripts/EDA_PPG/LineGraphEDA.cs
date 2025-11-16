using OpenBCI.Network.Streams;
using UnityEngine;

// Visualizes Electrodermal Activity (EDA) data, showing changes in skin conductance
// which can indicate emotional arousal or stress levels.
public class LineGraphEDA : LineGraph
{
    [SerializeField]
    private GaleaAuxStream GaleaAuxStream;

    protected override void AddSample()
    {
        var edaBuffer = GaleaAuxStream.GetEDAData();
        var lastEda = edaBuffer[^1];
        Samples.Add(lastEda);
    }
}
