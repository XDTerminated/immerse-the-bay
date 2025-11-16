using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RotateWidget : MonoBehaviour
{
    public Vector3 StartRotation;
    public Vector3 EndRotation;

    public bool rotating;

    public AnimationCurve curve;

    private float animationProgress;
    // Start is called before the first frame update
    void Start()
    {
        transform.rotation = Quaternion.Euler(StartRotation);
        animationProgress = 0;
        rotating = false;
    }

    // Update is called once per frame
    private void Update()
    {
        if (!rotating) return;
        animationProgress += Time.deltaTime;
        transform.rotation = Quaternion.Slerp(Quaternion.Euler(StartRotation), Quaternion.Euler(EndRotation),curve.Evaluate(animationProgress) );
        if (animationProgress >= 1) rotating = false;
    }

    public void Rotate()
    {
        rotating = true;
    }
}
