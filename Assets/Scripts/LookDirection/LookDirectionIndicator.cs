using Shapes;
using UnityEngine;

public class LookDirectionIndicator : ImmediateModeShapeDrawer
{
    public bool Active;
    
    public Transform CameraTransform;
    public Transform Target;
    
    [ColorUsage(true, true) ]
    public Color IndicatorColor;
    
    [Range(0.1f,0.2f), Tooltip("Used to set the width of the arrow")]
    public float Theta;

    private PolygonPath polygonPath;
    private bool onscreen;
    private float dot;

    private Vector3 rotation;
    
    public void Activate() => Active = true;
    public void Deactivate() => Active = false;
    public void SetTarget(Transform newTarget) => Target = newTarget;

    private void Start()
    {
        polygonPath = new PolygonPath();
    }

    private void Update()
    {
        if (!Active) return;
        
        var cameraForward = CameraTransform.forward;
        var targetPosition = Target.position;
        var cameraPosition = CameraTransform.position;
        
        dot = Vector3.Dot(cameraForward, (targetPosition - cameraPosition).normalized);
        rotation = Vector3.ProjectOnPlane((targetPosition - cameraPosition).normalized, cameraForward).normalized;

        polygonPath.ClearAllPoints();
        
        var left = new Vector3(
            rotation.x * Mathf.Cos(Theta) - rotation.y * Mathf.Sin(Theta),
            rotation.x * Mathf.Sin(Theta) + rotation.y * Mathf.Cos(Theta),
            0);
        
        var right = new Vector3(
            rotation.x * Mathf.Cos(-Theta) - rotation.y * Mathf.Sin(-Theta),
            rotation.x * Mathf.Sin(-Theta) + rotation.y * Mathf.Cos(-Theta),
            0);
        
        var front = new Vector3(rotation.x, rotation.y) * (1f + Theta);
        var back = new Vector3(rotation.x, rotation.y) * (1 + Theta / 2f);
        
        polygonPath.AddPoint(left.x,left.y);
        polygonPath.AddPoint(front.x, front.y);
        polygonPath.AddPoint( right.x, right.y);
        polygonPath.AddPoint(back.x, back.y);
    }

    public override void DrawShapes(Camera targetCamera)
    {
        if (!Active) return;
        
        using (Draw.Command(targetCamera))
        {
            // Set up parameters
            Draw.LineGeometry = LineGeometry.Volumetric3D;
            Draw.Thickness = 0.01f;
            Draw.Matrix = transform.localToWorldMatrix;

            if (dot is < 0.6f and > 0)
            {
                Draw.Line(
                    new Vector3(rotation.x, rotation.y, 0),
                    new Vector3(
                        rotation.x * Mathf.Cos(Theta) - rotation.y * Mathf.Sin(Theta),
                        rotation.x * Mathf.Sin(Theta) + rotation.y * Mathf.Cos(Theta),
                        0) * 0.9f,
                    IndicatorColor
                );

                Draw.Line(
                    new Vector3(rotation.x, rotation.y, 0),
                    new Vector3(
                        rotation.x * Mathf.Cos(-Theta) - rotation.y * Mathf.Sin(-Theta),
                        rotation.x * Mathf.Sin(-Theta) + rotation.y * Mathf.Cos(-Theta),
                        0) * 0.9f,
                    IndicatorColor
                );
            }
        }
    }
}
