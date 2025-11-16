using System;
using OpenBCI.Network.Streams;
using Shapes;
using UnityEngine;

// Visualizes EEG band power data (Delta, Theta, Alpha, Beta, Gamma) as a pentagon-shaped pattern
// with animated history trails and labeled vertices. This creates a unique real-time visualization
// of brain wave activity.
public class BandPowerGraph : ImmediateModeShapeDrawer
{
    // Defines the different stages of label reveal animation
    public enum LabelStage
    {
        None,
        Delta,
        Theta,
        Alpha,
        Beta,
        Gamma,
        End
    }

    [SerializeField] private AverageBandPowerStream Stream;

    [ColorUsage(false, true)] public Color DeltaColor, ThetaColor, AlphaColor, BetaColor, GammaColor;
    public float DepthInterval;

    public bool ShapeActive;
    public bool HistoryActive;

    public bool ScaleActive;
    public float ScaleTimer;

    public bool LabelsActive;
    public float LabelTimer;
    public LabelStage CurrentLabelStage;

    private TextElement deltaLabel;
    private TextElement thetaLabel;
    private TextElement alphaLabel;
    private TextElement betaLabel;
    private TextElement gammaLabel;
    
    private float timer;
    private int bufferIndex;
    
    private PolylinePath[] samples;
    private PolylinePath startPath;
    
    private readonly Vector3 deltaVector = new(Mathf.Cos(72 * 0 * Mathf.Deg2Rad), Mathf.Sin(72 * 0 * Mathf.Deg2Rad), 0);
    private readonly Vector3 thetaVector = new(Mathf.Cos(72 * 1 * Mathf.Deg2Rad), Mathf.Sin(72 * 1 * Mathf.Deg2Rad), 0);
    private readonly Vector3 alphaVector = new(Mathf.Cos(72 * 2 * Mathf.Deg2Rad), Mathf.Sin(72 * 2 * Mathf.Deg2Rad), 0);
    private readonly Vector3 betaVector = new(Mathf.Cos(72 * 3 * Mathf.Deg2Rad), Mathf.Sin(72 * 3 * Mathf.Deg2Rad), 0);
    private readonly Vector3 gammaVector = new(Mathf.Cos(72 * 4 * Mathf.Deg2Rad), Mathf.Sin(72 * 4 * Mathf.Deg2Rad), 0);
    
    private const float SAMPLE_TIME_INTERVAL = 0.2f;
    
    public void TurnOnFrontShape() => ShapeActive = true;
    public void TurnOnHistory() => HistoryActive = true;

    private void Start()
    {
        samples = new PolylinePath[200];
        bufferIndex = 0;
        
        startPath = new PolylinePath();
        startPath.AddPoint(Vector3.zero, DeltaColor);
        startPath.AddPoint(Vector3.zero, ThetaColor);
        startPath.AddPoint(Vector3.zero, AlphaColor);
        startPath.AddPoint(Vector3.zero, BetaColor);
        startPath.AddPoint(Vector3.zero, GammaColor);
        
        deltaLabel = new TextElement();
        thetaLabel = new TextElement();
        alphaLabel = new TextElement();
        betaLabel = new TextElement();
        gammaLabel = new TextElement();
    }

    private void Update()
    {
        if (HistoryActive)
        {
            timer -= Time.deltaTime;
            if (timer <= 0)
            {
                samples[bufferIndex] ??= new PolylinePath();
                samples[bufferIndex].ClearAllPoints();
                
                var vector = Vector3.right * Stream.AverageBandPower.Delta;
                samples[bufferIndex].AddPoint(vector, DeltaColor);

                vector = thetaVector * Stream.AverageBandPower.Theta;
                samples[bufferIndex].AddPoint(vector, ThetaColor);

                vector = alphaVector * Stream.AverageBandPower.Alpha;
                samples[bufferIndex].AddPoint(vector, AlphaColor);

                vector = betaVector * Stream.AverageBandPower.Beta;
                samples[bufferIndex].AddPoint(vector, BetaColor);

                vector = gammaVector * Stream.AverageBandPower.Gamma;
                samples[bufferIndex].AddPoint(vector, GammaColor);

                bufferIndex--;
                bufferIndex = (bufferIndex + samples.Length) % samples.Length - 1;

                timer = SAMPLE_TIME_INTERVAL;
            }
        }
        
        if(ScaleActive) UpdateScale();
        if(LabelsActive) UpdateLabels();
    }

    public override void DrawShapes(Camera targetCamera)
    {
        using (Draw.Command(targetCamera))
        {
            Draw.Matrix = transform.localToWorldMatrix;
            Draw.LineGeometry = LineGeometry.Volumetric3D;
            Draw.Thickness = 0.01f;
            
            if (HistoryActive)
            {
                for (var i = samples.Length - 1; i >= 1; i--)
                {
                    var index = (i + bufferIndex) % samples.Length;
                    if (samples[index] == null) continue;

                    var depth = (Vector3.forward * i * DepthInterval) + (Vector3.forward * (1 - timer) * 2f);
                    Draw.PushMatrix();
                    Draw.Translate(depth);
                    Draw.Polyline(samples[index], true, PolylineJoins.Round);
                    Draw.PopMatrix();
                }
            }

            var zOffset = Vector3.forward * 2f;

            // Spokes
            Draw.Line(zOffset, (deltaVector * ScaleTimer) + zOffset, Color.clear, Color.gray);
            Draw.Line(zOffset, (thetaVector * ScaleTimer) + zOffset, Color.clear, Color.gray);
            Draw.Line(zOffset, (alphaVector * ScaleTimer) + zOffset, Color.clear, Color.gray);
            Draw.Line(zOffset, (betaVector * ScaleTimer) + zOffset, Color.clear, Color.gray);
            Draw.Line(zOffset, (gammaVector * ScaleTimer) + zOffset, Color.clear, Color.gray);

            if (ShapeActive)
            {
                var vector = Vector3.right * Stream.AverageBandPower.Delta + zOffset;
                startPath.SetPoint(0, vector);
                
                vector = thetaVector * Stream.AverageBandPower.Theta + zOffset;
                startPath.SetPoint(1, vector);

                vector = alphaVector * Stream.AverageBandPower.Alpha + zOffset;
                startPath.SetPoint(2, vector);

                vector = betaVector * Stream.AverageBandPower.Beta + zOffset;
                startPath.SetPoint(3, vector);

                vector = gammaVector * Stream.AverageBandPower.Gamma + zOffset;
                startPath.SetPoint(4, vector);

                Draw.Polyline(startPath, true, PolylineJoins.Round);
            }
            
            Draw.Line(deltaVector * ScaleTimer + zOffset, thetaVector * ScaleTimer + zOffset, DeltaColor, ThetaColor);
            Draw.Line(thetaVector * ScaleTimer + zOffset, alphaVector * ScaleTimer + zOffset, ThetaColor, AlphaColor);
            Draw.Line(alphaVector * ScaleTimer + zOffset, betaVector * ScaleTimer + zOffset, AlphaColor, BetaColor);
            Draw.Line(betaVector * ScaleTimer + zOffset, gammaVector * ScaleTimer + zOffset, BetaColor, GammaColor);
            Draw.Line(gammaVector * ScaleTimer + zOffset, deltaVector * ScaleTimer + zOffset, GammaColor, DeltaColor);

            switch (CurrentLabelStage)
            {
                case LabelStage.None:
                    break;
                case LabelStage.Delta:
                    Draw.Text(deltaLabel, deltaVector * 1.1f + zOffset, "δ", TextAlign.Baseline, DeltaColor);
                    break;
                case LabelStage.Theta:
                    Draw.Text(deltaLabel, deltaVector * 1.1f + zOffset, "δ", TextAlign.Baseline, DeltaColor);
                    Draw.Text(thetaLabel, thetaVector * 1.1f + zOffset, "θ", TextAlign.Baseline, ThetaColor);
                    break;
                case LabelStage.Alpha:
                    Draw.Text(deltaLabel, deltaVector * 1.1f + zOffset, "δ", TextAlign.Baseline, DeltaColor);
                    Draw.Text(thetaLabel, thetaVector * 1.1f + zOffset, "θ", TextAlign.Baseline, ThetaColor);
                    Draw.Text(alphaLabel, alphaVector * 1.1f + zOffset, "α", TextAlign.Baseline, AlphaColor);
                    break;
                case LabelStage.Beta:
                    Draw.Text(deltaLabel, deltaVector * 1.1f + zOffset, "δ", TextAlign.Baseline, DeltaColor);
                    Draw.Text(thetaLabel, thetaVector * 1.1f + zOffset, "θ", TextAlign.Baseline, ThetaColor);
                    Draw.Text(alphaLabel, alphaVector * 1.1f + zOffset, "α", TextAlign.Baseline, AlphaColor);
                    Draw.Text(betaLabel, betaVector * 1.1f + zOffset, "β", TextAlign.Baseline, BetaColor);
                    break;
                case LabelStage.Gamma:
                    Draw.Text(deltaLabel, deltaVector * 1.1f + zOffset, "δ", TextAlign.Baseline, DeltaColor);
                    Draw.Text(thetaLabel, thetaVector * 1.1f + zOffset, "θ", TextAlign.Baseline, ThetaColor);
                    Draw.Text(alphaLabel, alphaVector * 1.1f + zOffset, "α", TextAlign.Baseline, AlphaColor);
                    Draw.Text(betaLabel, betaVector * 1.1f + zOffset, "β", TextAlign.Baseline, BetaColor);
                    Draw.Text(gammaLabel, gammaVector * 1.1f + zOffset, "γ", TextAlign.Baseline, GammaColor);
                    break;
                case LabelStage.End:
                    Draw.Text(deltaLabel, deltaVector * 1.1f + zOffset, "δ", TextAlign.Baseline, DeltaColor);
                    Draw.Text(thetaLabel, thetaVector * 1.1f + zOffset, "θ", TextAlign.Baseline, ThetaColor);
                    Draw.Text(alphaLabel, alphaVector * 1.1f + zOffset, "α", TextAlign.Baseline, AlphaColor);
                    Draw.Text(betaLabel, betaVector * 1.1f + zOffset, "β", TextAlign.Baseline, BetaColor);
                    Draw.Text(gammaLabel, gammaVector * 1.1f + zOffset, "γ", TextAlign.Baseline, GammaColor);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
    }
    
    public void ScaleRing()
    {
        ScaleActive = true;
        ScaleTimer = 0;
    }

    private void UpdateScale()
    {
        if (!ScaleActive || ScaleTimer >= 1f) return;
        ScaleTimer += Time.deltaTime;
        if(ScaleTimer>= 1f) Director.Instance.SkipAhead();
    }
    
    public void TurnOnLabels()
    {
        LabelsActive = true;
        LabelTimer = 0;
        CurrentLabelStage = LabelStage.None;
    }

    private void UpdateLabels()
    {
        if (!LabelsActive || CurrentLabelStage == LabelStage.End) return;
        LabelTimer += Time.deltaTime;
        if (LabelTimer >= 1)
            switch (CurrentLabelStage)
            {
                case LabelStage.None:
                    CurrentLabelStage = LabelStage.Delta;
                    LabelTimer = 0;
                    break;
                case LabelStage.Delta:
                    CurrentLabelStage = LabelStage.Theta;
                    LabelTimer = 0;
                    break;
                case LabelStage.Theta:
                    CurrentLabelStage = LabelStage.Alpha;
                    LabelTimer = 0;
                    break;
                case LabelStage.Alpha:
                    CurrentLabelStage = LabelStage.Beta;
                    LabelTimer = 0;
                    break;
                case LabelStage.Beta:
                    CurrentLabelStage = LabelStage.Gamma;
                    LabelTimer = 0;
                    break;
                case LabelStage.Gamma:
                    //send
                    Director.Instance.SkipAhead();
                    CurrentLabelStage = LabelStage.End;
                    break;
                case LabelStage.End:
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
    }
}
