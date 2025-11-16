using System;
using System.Collections.Generic;
using UnityEngine;
using Shapes;
using UnityEngine.Assertions;

// Controls a target object that moves between predefined grid positions when the user
// looks at it for a sufficient duration.
public class LookTargetMover : MonoBehaviour
{
    public enum TargetState
    {
        Off,
        Holding,
        Closing,
        Moving,
        Opening
    }
    
    public Camera XRHead;
    public LayerMask RaycastMask;
    public int DirectorIndex;
    
    public TargetState State;

    public Transform TargetObject;
    public Disc TargetDisc;
    public Disc ProgressDisc;
    public SphereCollider TargetCollider;

    private int oldPositionIndex;
    private int newPositionIndex;

    private float timer;

    public AnimationCurve OpenCloseCurve;
    public AnimationCurve MovementCurve;

    public List<Vector3> Positions;

    [Range(float.Epsilon, 10f)]
    public float RequiredFillTime;

    private void Start()
    {
        Assert.IsTrue(Positions.Count > 0, "No target positions set.");
        State = TargetState.Holding;
    }

    public void Update()
    {
        switch (State)
        {
            case TargetState.Off:
                ProgressDisc.enabled = false;
                TargetDisc.enabled = false;
                TargetCollider.enabled = false;
                break;
            case TargetState.Holding:
                HoldingUpdate();
                break;
            case TargetState.Closing:
                ClosingUpdate();
                break;
            case TargetState.Moving:
                MovingUpdate();
                break;
            case TargetState.Opening:
                OpeningUpdate();
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }
    
    public void Activate()
    {
        TargetDisc.enabled = true;
        TargetCollider.enabled = true;
        
        TargetObject.localPosition = Positions[0];
        oldPositionIndex = 0;
        newPositionIndex = 0;
        TargetDisc.Radius = 1f;
        State = TargetState.Holding;
        timer = 0f;
    }

    private void OpeningUpdate()
    {
        timer += Time.deltaTime;
        
        // Set the progress disc to be invisible
        ProgressDisc.AngRadiansEnd = 1.570796f;
        
        TargetDisc.Radius = OpenCloseCurve.Evaluate(timer);
        if (timer >= 0.98f)
        {
            State = TargetState.Holding;
            timer = 0;
        }
    }

    private void MovingUpdate()
    {
        timer += Time.deltaTime;
        
        // Set the progress disc to be invisible
        ProgressDisc.AngRadiansEnd = 1.570796f;
        ProgressDisc.enabled = false;
        
        // Set up an animation curve to handle easing. 
        TargetObject.localPosition =
            Vector3.Lerp(Positions[oldPositionIndex], Positions[newPositionIndex],
                MovementCurve.Evaluate(timer));

        if (timer >= 1f)
        {
            State = TargetState.Opening;
            timer = 0f;
        }
    }

    private void ClosingUpdate()
    {
        // Update the timer
        timer -= Time.deltaTime;
        
        // Set the progress disc to be invisible
        ProgressDisc.AngRadiansEnd = 1.570796f;
        ProgressDisc.enabled = false;
        
        // Adjust the size
        TargetDisc.Radius = OpenCloseCurve.Evaluate(timer);
        
        if (timer <= 0.02f)
        {
            State = TargetState.Moving;
            timer = 0f;
            
            // Update target position
            oldPositionIndex = newPositionIndex;
            newPositionIndex = (newPositionIndex + 1);
            if (newPositionIndex >= Positions.Count)
            {
                Director.Instance.AdvanceStage(DirectorIndex);
                State = TargetState.Off;
            }
        }
    }

    private void HoldingUpdate()
    {
        // Check to see if the target is visible, and if not show helpers arrows
        // Raycast from the head
        if(Physics.Raycast(XRHead.transform.position, XRHead.transform.forward, out var hit, 10, RaycastMask,QueryTriggerInteraction.Ignore) )
        {
            if(hit.collider == TargetCollider)
                timer += Time.deltaTime;
        }
        // Update progress indicator magic numbers for trigonometry reasons.
        
        // Start:   1.570796
        // End:     7.853982
        ProgressDisc.AngRadiansEnd = Mathf.Lerp(1.570796f,7.853982f, Mathf.InverseLerp(0, RequiredFillTime, timer));
        ProgressDisc.enabled = true;
        
        if (timer >= RequiredFillTime)
        {
            GameAudioManager.Instance.PlaySuccessSound();
            State = TargetState.Closing;
            timer = 1f;
        }
    }
}
