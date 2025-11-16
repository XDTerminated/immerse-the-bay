using OpenBCI.Network.Streams;
using UnityEngine;
using UnityEngine.Assertions;

// Provides visual feedback for EMG-based controls by highlighting directional arrows
// detected by the GesturePad.
public class EmgJoystickGizmo : MonoBehaviour
{
    [SerializeField] private GesturePadStream GesturePadStream;

    [SerializeField] private  Material UpArrowMaterial;
    [SerializeField] private  Material DownArrowMaterial;
    [SerializeField] private Material LeftArrowMaterial;
    [SerializeField] private Material RightArrowMaterial;

    private static readonly int Fill = Shader.PropertyToID("_Fill");

    private void Awake()
    {
        Assert.IsNotNull(GesturePadStream);
        Assert.IsNotNull(UpArrowMaterial);
        Assert.IsNotNull(DownArrowMaterial);
        Assert.IsNotNull(LeftArrowMaterial);
        Assert.IsNotNull(RightArrowMaterial);
    }

    private void Update()
    {
        var upTrigger = GesturePadStream.GesturePad.UpTrigger ? 1 : 0;
        var downTrigger = GesturePadStream.GesturePad.DownTrigger ? 1 : 0;
        var leftTrigger = GesturePadStream.GesturePad.LeftTrigger ? 1 : 0;
        var rightTrigger = GesturePadStream.GesturePad.RightTrigger ? 1 : 0;
        UpArrowMaterial.SetFloat(Fill, upTrigger);
        DownArrowMaterial.SetFloat(Fill, downTrigger);
        LeftArrowMaterial.SetFloat(Fill, leftTrigger);
        RightArrowMaterial.SetFloat(Fill, rightTrigger);
    }
}
