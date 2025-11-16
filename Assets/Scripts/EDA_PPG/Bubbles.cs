using UnityEngine;
using UnityEngine.VFX;
using Shapes;

// Visualizes oxygen levels using rings and particle effects. The visualization
// intensity and color change based on the current oxygen level.
public class Bubbles : MonoBehaviour
{
    public VisualEffect VFX;

    public Torus LowerRing;
    public Torus UpperRing;
    public Gradient StrengthGradient;
    public float MinimumOxygenLevel = 60f;
    
    private float oxygenLevel;
    
    private void Start()
    {
        oxygenLevel = 100f;
    }
    
    private void Update()
    {
        UpperRing.Color = StrengthGradient.Evaluate(oxygenLevel / 100f);
        LowerRing.Color = StrengthGradient.Evaluate(oxygenLevel / 100f);

        // Remap the oxygen level from between the minimum oxygen level and 100 to between 0 and 100.
        // This makes the visualization (which works between 0 and 1) fully respond to the range of valid oxygen levels
        var clampedOxygenLevel = Mathf.Clamp(oxygenLevel, MinimumOxygenLevel, 100f);
        var vfxLevel = (clampedOxygenLevel - MinimumOxygenLevel) * 100f / (100 - MinimumOxygenLevel);
        
        VFX.SetFloat("Strength", vfxLevel / 100f);
    }
}
