using TMPro;
using UnityEngine;

// Controls the display and movement of subtitles. Called in ScriptManager.
public class SubtitleUpdater : MonoBehaviour
{
    [Tooltip("Where the subtitle should move to.")]
    public Transform MountPoint;
    
    [Tooltip("Text object to display the text.")]
    public TMP_Text Subtitle;
    
    private float timer;
    private float holdTime;
    private bool textActive;

    private void Update()
    {
        if (!textActive) return;

        // Update display timer
        timer += Time.deltaTime;
        if (timer >= holdTime)
        {
            // Turn off the subtitle
            Subtitle.text = "";
            textActive = false;
        }

        // Smoothly move subtitle to mount point
        var t = transform;
        t.position = Vector3.Lerp(t.position, MountPoint.position, Time.deltaTime);
        t.rotation = Quaternion.Lerp(t.rotation, MountPoint.rotation, Time.deltaTime);
    }
    
    // Show a subtitle for a specified length of time
    public void SetText(string displayText, float displayTime)
    {
        // Turn on the caption
        Subtitle.text = displayText;

        var t = transform;
        t.position = MountPoint.position;
        t.rotation = MountPoint.rotation;
        
        holdTime = displayTime;
        timer = 0f;
        textActive = true;
    }
}
