using OpenBCI.EyeTracking;
using UnityEngine;
using Shapes;
using TMPro;

// Represents a target in the eye-tracking section, fills a radial gauge.
public class EyeTarget : MonoBehaviour, IGazeTarget
{
    public delegate void CompleteDelegate();
    
    public Rectangle OutlineRectangle;
    public Rectangle FillRectangle;
    public TMP_Text DisplayText;

    public CompleteDelegate Complete;
    
    private bool isActive;
    private bool isLookedAt;
    private float fillAmount;

    public void StartGaze(EyeGazeManager source) => isLookedAt = true;
    public void StopGaze(EyeGazeManager source) => isLookedAt = false;

    private void OnValidate()
    {
        if (DisplayText == null) DisplayText = GetComponentInChildren<TMP_Text>(true);

        if (OutlineRectangle == null || FillRectangle == null)
        {
            var rectangles = GetComponentsInChildren<Rectangle>(true);
            if (OutlineRectangle == null) OutlineRectangle = rectangles[0];
            if (FillRectangle == null) FillRectangle = rectangles[1];
        }
    }

    private void Awake()
    {
        OnValidate();
    }

    private void Update()
    {
        var delta = Time.deltaTime;
        if (!isLookedAt) DrainTarget(delta);
        else if (FillTarget(delta)) Complete?.Invoke();
    }
    
    public void ClearTarget()
    {
        FillRectangle.FillRadialRadius = 0f;
        fillAmount = 0f;
        DisplayText.text = "";
        isActive = false;
    }
    
    public void Activate(char ch ='X')
    {
        FillRectangle.FillRadialRadius = 0f;
        DisplayText.text = ch.ToString();
        isActive = true;
    }

    private bool FillTarget(float time)
    {
        if (!isActive) return false;
        
        fillAmount += time * 1f;
        FillRectangle.FillRadialRadius = fillAmount;
        
        if (fillAmount >= 1f)
        {
            ClearTarget();
            GameAudioManager.Instance.PlaySuccessSound();
            return true;
        }
        return false;
    }

    private void DrainTarget(float time)
    {
        fillAmount -= time;
        fillAmount = Mathf.Max(0f, fillAmount);
        FillRectangle.FillRadialRadius = fillAmount;
    }
}
