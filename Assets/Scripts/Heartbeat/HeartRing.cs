using UnityEngine;
using Shapes;

// Controls a visual ring effect that expands outward to represent heartbeats.
// It manages the animation, color, and lifecycle of each pulse ring.
public class HeartRing : MonoBehaviour
{
    public Disc Ring;
    public bool Active;
    public float MaxRadius;
    public Gradient ColorOverTime;
    
    private float radius;

    private void Update()
    {
        if (!Active) return;
        
        radius += Time.deltaTime * 2f;
        
        if (radius >= MaxRadius)
        {
            Active = false;
            Ring.enabled = false;
            return;
        }
        
        Ring.Radius = radius;
        Ring.ColorOuter = ColorOverTime.Evaluate(Mathf.InverseLerp(0, MaxRadius, radius));
    }

    // Triggers a new heartbeat ring animation
    public void Beat()
    {
        radius = 0f;
        Active = true;
        Ring.enabled = true;
    }
}
