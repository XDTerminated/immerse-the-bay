using System.Collections.Generic;
using System.Linq;
using OpenBCI.Network.Streams;
using UnityEngine;

public class HeartDisplay : MonoBehaviour
{
    public Renderer HighlightMeshRenderer;
    public float Strength;
    public Color High;
    public Color Low;
    
    public float HeartRate;
    [SerializeField]
    private PPGMetricsStream PPGMetricsStream;
    
    [Tooltip("Pool of rings to display.")]
    public List<ParticleRing> RingPool;
    
    private float Interval => 1 / (HeartRate / 60);
    
    private float timer;
    private Material material;
    private int ringPoolIndex;
    private Queue<float> heartRateSamples;

    private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
    
    private void Start()
    {
        material = HighlightMeshRenderer.material;
        material.EnableKeyword("_EMISSION");
        material.SetColor(EmissionColor, Color.black);
        heartRateSamples = new Queue<float>();
    }

    private void Update()
    {
        var heartRateBuffer = PPGMetricsStream.GetHeartRateData();
        var lastHeartRate = heartRateBuffer[^1];
        heartRateSamples.Enqueue(lastHeartRate);
        if (heartRateSamples.Count > 20) heartRateSamples.Dequeue();
        var sum = heartRateSamples.Sum();
        HeartRate = sum / heartRateSamples.Count;

        timer += Time.deltaTime;
        if (timer >= Interval)
        {
            Strength = 1f;
            timer = 0f;
            
            RingPool[ringPoolIndex].Beat();
            ringPoolIndex++;
            
            if (ringPoolIndex >= RingPool.Count) ringPoolIndex = 0;
        }
        else
        {
            Strength *= 0.9f;
        }

        material.SetColor(EmissionColor, Color.Lerp(Low, High, Strength));
    }
}
