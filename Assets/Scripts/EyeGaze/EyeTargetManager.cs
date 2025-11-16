using System.Collections.Generic;
using UnityEngine;

// Manages a collection of eye gaze targets, controlling their activation sequence
// and handling progression.
public class EyeTargetManager : MonoBehaviour
{
    public List<EyeTarget> EyeTargets;
    public int DirectorIndex;
    
    [Tooltip("Max targets should the player need to look at.")] [Range(1, 29)]
    public int MaxTargets;
    
    [Tooltip("Minimum number of target that the player needs to look at to advance.")] [Range(1, 29)]
    public int MinTargets;
    
    [Tooltip("Assuming the player has hit min targets, how long should the system wait until it automatically advances.")]
    public float AutoAdvanceTime;
    
    [Tooltip("Max number of targets active at one time")] [Range(1, 30)]
    public int TargetsActiveAtOnce;

    private float runtime;
    private int targetsCompleted;
    private int nextTargetIndex;

    private void Start()
    {
        foreach (var target in EyeTargets)
        {
            target.Complete += CompleteTarget;
        }
    }

    private void CompleteTarget()
    {
        if (nextTargetIndex <= MaxTargets)
        {
            EyeTargets[nextTargetIndex].Activate();
            nextTargetIndex++;
        }

        targetsCompleted++;
        if (targetsCompleted >= MaxTargets)
        {
            Director.Instance.AdvanceStage(DirectorIndex);
        }
    }
    
    private void Update()
    {
        runtime += Time.deltaTime;
        if (targetsCompleted >= MinTargets && runtime >= AutoAdvanceTime)
        {
            Director.Instance.AdvanceStage(DirectorIndex);
        }
    }
    
    /// Turns off all the targets, scrambles their order and resets the count
    public void Reset()
    {
        foreach (var eyeTarget in EyeTargets)
        {
            eyeTarget.ClearTarget();
        }

        for (var i = 0; i < EyeTargets.Count; i++)
        {
            var swap = Random.Range(i, EyeTargets.Count);
            (EyeTargets[i], EyeTargets[swap]) = (EyeTargets[swap], EyeTargets[i]);
        }

        for (var i = 0; i < TargetsActiveAtOnce; i++)
        {
            EyeTargets[i].Activate();
            nextTargetIndex = i + 1;
        }

        targetsCompleted = 0;
        runtime = 0f;
    }
}
