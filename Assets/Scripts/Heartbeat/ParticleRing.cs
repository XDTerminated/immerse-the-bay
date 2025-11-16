using UnityEngine;
using UnityEngine.VFX;

// Controls a particle effect ring that can be triggered to visualize events like heartbeats.
public class ParticleRing : MonoBehaviour
{
    [SerializeField] private VisualEffect VFXGraph;

    public bool Active;
    public float Speed;

    // Current position/progress of the ring animation (0-1)
    [Range(0,1)]
    public float RingPosition;

    private void Update()
    {
        if (!Active) return;
        RingPosition += Time.deltaTime * Speed;
        VFXGraph.SetFloat("HeartRate", RingPosition);
        if (RingPosition > 1) Active = false;
    }

    // Triggers a new ring effect
    public void Beat()
    {
        RingPosition = 0;
        Active = true;
    }
}
