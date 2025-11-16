using OpenBCI.EyeTracking;
using UnityEngine;

public class MaskedEyeGazeManager : EyeGazeManager
{
    public LayerMask RaycastMask;
    
    protected override bool RaycastGazeTargets(Ray ray, out RaycastHit hit) => Physics.Raycast(ray, out hit, RaycastMask);
}