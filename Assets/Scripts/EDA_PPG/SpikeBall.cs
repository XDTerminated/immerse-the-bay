using OpenBCI.Network.Streams;
using UnityEngine;

// Creates a dynamic visualization of EDA (Electrodermal Activity) data using
// a morphing sphere with spikes that respond to changes in skin conductance.
public class SpikeBall : MonoBehaviour
{
    [Range(0,1)]
    public float Activation;

    [SerializeField] private GaleaAuxStream GaleaAuxStream;
    
    public SkinnedMeshRenderer SkinnedMeshRenderer;
    public AnimationCurve ShapeCurve;
    public Material SpikeMat;
    
    private static readonly int CenterID = Shader.PropertyToID("_Center");
    
    private void Update()
    {
        // Get latest EDA reading and smoothly update activation
        var edaBuffer = GaleaAuxStream.GetEDAData();
        var lastEda = edaBuffer[^1];
        Activation = Mathf.Lerp(Activation, lastEda, 0.1f);

        transform.Rotate(0, 2f * Time.deltaTime, 0);
        SkinnedMeshRenderer.SetBlendShapeWeight(0, ShapeCurve.Evaluate(Activation));
        SpikeMat.SetVector(CenterID, transform.position);
    }
}