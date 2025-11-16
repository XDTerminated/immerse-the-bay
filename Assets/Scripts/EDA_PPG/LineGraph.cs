using System;
using System.Collections.Generic;
using OpenBCI.Network.Streams;
using Shapes;
using UnityEngine;

// Base class for real-time data visualization graphs. Provides common functionality
// for sampling, displaying, and scrolling time-series data.
public class LineGraph : ImmediateModeShapeDrawer
{
    public Color GraphColor;
    public bool IsVisible;
    
    private PolylinePath path;
    protected List<float> Samples;
    private float samplingTimer;
    
    private const float SamplingInterval = 0.1f;

    private void Start()
    {
        Samples = new List<float>();
        path = new PolylinePath();
    }

    private void Update()
    {
        samplingTimer += Time.deltaTime;
        if (samplingTimer >= SamplingInterval)
        {
            samplingTimer = 0f;
            AddSample();
            if (Samples.Count >= 81) Samples.RemoveAt(0);
        }
        if(IsVisible) RebuildPath(ref Samples, ref path);
    }

    public override void DrawShapes(Camera targetCamera)
    {
        if (!IsVisible) return;
        using (Draw.Command(targetCamera))
        {
            Draw.Matrix = transform.localToWorldMatrix;
            Draw.LineGeometry = LineGeometry.Volumetric3D;
            Draw.Thickness = 0.0075f;
            Draw.Color = GraphColor;
            if (path.Count > 1) Draw.Polyline(path);
        }
    }

    private void RebuildPath(ref List<float> samples, ref PolylinePath path)
    {
        const float spacing = 0.05f;

        // Find data range for normalization
        float min = float.MaxValue;
        float max = float.MinValue;
        foreach (float sample in samples)
        {
            if (sample < min) min = sample;
            if (sample > max) max = sample;
        }

        path.ClearAllPoints();
        for (int i = 0; i < Samples.Count; i++)
        {
            path.AddPoint(
                (i * spacing) - (spacing * 40f) - (samplingTimer * 0.5f),  // X position (scrolling)
                Mathf.InverseLerp(min, max, samples[i]) * 0.5f            // Y position (normalized)
            );
        }
    }

    public void SetVisible(bool shouldBeVisible)
    {
        IsVisible = shouldBeVisible;
    }
    
    protected virtual void AddSample()
    {
        Samples.Add(0);
    }
}