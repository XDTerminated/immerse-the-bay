using UnityEngine;

// Provides smooth camera movement by interpolating position and rotation towards a target transform.
public class SmoothCamera : MonoBehaviour
{
    public Transform TargetCamera;
    [Range(0, 1)] public float SmoothingFactor;

    private void Update()
    {
        transform.position = Vector3.Lerp(transform.position, TargetCamera.position, SmoothingFactor);
        transform.rotation = Quaternion.Lerp(transform.rotation, TargetCamera.rotation, SmoothingFactor);
    }
}