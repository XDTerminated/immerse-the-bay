using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Assertions;

// Manages the game's subtitle and voiceover system, controlling the timing and display
// of text along with synchronized audio playback. Handles script entries that can
// automatically advance stages and integrates with the Director system for flow control.
public class ScriptManager : MonoBehaviour
{
    [Serializable]
    public class ScriptEntry
    {
        public string ID;
        [Range(0, 60)] public float Duration;
        [Multiline(2)] public string SubtitleText;
        public AudioClip VoiceoverClip;
        public bool AdvanceOnFinish;
        public int DirectorIndex;
    }
    
    [Tooltip("The subtitle display object.")]
    public SubtitleUpdater SubtitleUpdater;
    
    [Tooltip("The audio source to play the script audio.")]
    public AudioSource AudioSource;

    public List<ScriptEntry> Entries;
    
    private int directorIndex; 
    
    // Returns the first script entry that matches the given id or null of no matches were found
    private ScriptEntry GetEntryByID(string id)
    {
        return Entries.FirstOrDefault(scriptEntry => scriptEntry.ID == id);
    }
    
    // Plays the script entry with the specified ID, including subtitle and audio
    public void PlayScriptByID(string id)
    {
        var entry = GetEntryByID(id);
        Assert.IsNotNull(entry);

        var time = Mathf.Clamp(entry.Duration, 0, 60);
        if (entry.VoiceoverClip != null)
        {
            AudioSource.clip = entry.VoiceoverClip;
            AudioSource.Play();
        }
        
        SubtitleUpdater.SetText(entry.SubtitleText, entry.Duration);
        if (entry.AdvanceOnFinish) StartCoroutine(AdvanceStage(time));
    }

    private IEnumerator AdvanceStage(float time)
    {
        yield return new WaitForSeconds(time);
        AudioSource.Stop();
        Director.Instance.AdvanceStage(directorIndex);
    }
    
    // Hold for the specified time and then advance
    public void HoldForSeconds(float time)
    {
        StartCoroutine(AdvanceStage(time));
    }

    // Sets the stage index for the Director system
    public void SetStageID(int directorStageIndex)
    {
        directorIndex = directorStageIndex;
    }

    // Stops all current subtitle and audio playback
    public void Stop()
    {
        SubtitleUpdater.SetText("", 0);
        AudioSource.Stop();
        StopAllCoroutines();
    }
}
