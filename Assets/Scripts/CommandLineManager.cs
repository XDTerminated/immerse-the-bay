using UnityEngine;
using UnityEngine.Audio;

// Processes command line arguments at startup to configure application settings.
// Currently handles audio-related settings
public class CommandLineManager : MonoBehaviour
{
    public BandPowerAudioArranger BandPowerAudio;
    public AudioMixerGroup MusicMixerGroup;
    
    private void Awake()
    {
        var args = System.Environment.GetCommandLineArgs();
        
        for (var i = 0; i < args.Length; i++)
        {
            // Disable EEG sound visualization if requested
            if (args[i].ToLower() == "--noeegsound")
            {
                BandPowerAudio.gameObject.SetActive(false);
            }
            // Set background music volume if specified
            else if (args[i].ToLower() == "--backgroundVolume")
            {
                if (i + 1 >= args.Length) continue;
                
                if (float.TryParse(args[i + 1], out var volume))
                {
                    // Convert linear volume to decibels and apply
                    var v = Mathf.Log10(Mathf.Clamp01(volume) + 0.0001f) * 20f;
                    MusicMixerGroup.audioMixer.SetFloat("MusicVol", v);
                }
            }
        }
    }
}
