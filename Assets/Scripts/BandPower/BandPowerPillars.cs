using OpenBCI.Network.Streams;
using UnityEngine;

// Creates a 3D bar graph visualization of EEG band powers, where each frequency band
// (Delta, Theta, Alpha, Beta, Gamma) is represented by an animated pillar that
// changes height based on the band's current power level.
public class BandPowerPillars : MonoBehaviour
{
    public AverageBandPowerStream Stream;

    [SerializeField] private int RevealIndex;
    // Pillar visualization parameters
    [SerializeField] private float PillarHeight;
    [SerializeField] private float PillarSensitivity = 1f;
    
    [Header("Band Powers")] 
    [Range(0, 1)] public float Delta;
    [Range(0, 1)] public float Theta;
    [Range(0, 1)] public float Alpha;
    [Range(0, 1)] public float Beta;
    [Range(0, 1)] public float Gamma;
    
    [Header("Pillars")] 
    [SerializeField] private GameObject DeltaPillar;
    [SerializeField] private GameObject ThetaPillar;
    [SerializeField] private GameObject AlphaPillar;
    [SerializeField] private GameObject BetaPillar;
    [SerializeField] private GameObject GammaPillar;
    
    [Header("Pillar Labels")] 
    [SerializeField] private GameObject DeltaLabel;
    [SerializeField] private GameObject ThetaLabel;
    [SerializeField] private GameObject AlphaLabel;
    [SerializeField] private GameObject BetaLabel;
    [SerializeField] private GameObject GammaLabel;
    
    private float revealTimer;
    
    private const float RevealInterval = 0.75f;

    public void ActivateBarGraph()
    {
        DeltaPillar.SetActive(true);
        ThetaPillar.SetActive(true);
        AlphaPillar.SetActive(true);
        BetaPillar.SetActive(true);
        GammaPillar.SetActive(true);
    }

    private void Update()
    {
        Delta = Mathf.Lerp(Delta, Stream.AverageBandPower.Delta, 0.1f);
        Theta = Mathf.Lerp(Theta, Stream.AverageBandPower.Theta, 0.1f);
        Alpha = Mathf.Lerp(Alpha, Stream.AverageBandPower.Alpha, 0.1f);
        Beta = Mathf.Lerp(Beta, Stream.AverageBandPower.Beta, 0.1f);
        Gamma = Mathf.Lerp(Gamma, Stream.AverageBandPower.Gamma, 0.1f);

        if (RevealIndex >= 1)
        {
            DeltaLabel.SetActive(true);
        }
        if (RevealIndex >= 2)
        {
            ThetaLabel.SetActive(true);
        }
        if (RevealIndex >= 3)
        {
            AlphaLabel.SetActive(true);
        }
        if (RevealIndex >= 4)
        {
            BetaLabel.SetActive(true);
        }
        if (RevealIndex >= 5)
        {
            GammaLabel.SetActive(true);
        }

        if(RevealIndex < 6) revealTimer += Time.deltaTime;
        
        if (revealTimer >= RevealInterval)
        {
            revealTimer = 0;
            RevealIndex++;
            if(RevealIndex >= 6) Director.Instance.SkipAhead();
        }
        
        SetHeight(DeltaPillar.transform, PillarHeight + Stream.AverageBandPower.Delta * PillarSensitivity);
        SetHeight(ThetaPillar.transform, PillarHeight + Stream.AverageBandPower.Theta * PillarSensitivity);
        SetHeight(AlphaPillar.transform, PillarHeight + Stream.AverageBandPower.Alpha * PillarSensitivity);
        SetHeight(BetaPillar.transform, PillarHeight + Stream.AverageBandPower.Beta * PillarSensitivity);
        SetHeight(GammaPillar.transform, PillarHeight + Stream.AverageBandPower.Gamma * PillarSensitivity);
    }

    private static void SetHeight(Transform target, float height)
    {
        target.localPosition = new Vector3(target.localPosition.x, height, target.localPosition.z);
    }
}
