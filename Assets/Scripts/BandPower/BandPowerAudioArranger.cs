using System;
using System.Collections;
using System.Text.RegularExpressions;
using OpenBCI.Network.Streams;
using UnityEngine;
using UnityEngine.Audio;

// Creates an adaptive audio experience based on EEG band power data. Different frequency bands
// control various aspects of the audio mix, creating a dynamic soundscape that reflects
// the user's brain activity patterns.
public class BandPowerAudioArranger : MonoBehaviour
{
    [Header("Biometrics")]
    [SerializeField] private AverageBandPowerStream Stream;
    
    [Space]
    [Header("Audio Mixer")]
    [SerializeField] private AudioMixer Mixer;
    [SerializeField] private float AudioClipStartFadeInTime = 5f;
    [SerializeField] private float AudioClipEndFadeOutTime = 0.75f;
    [SerializeField] private float AudioClipTransitionTime = 5f;

    [Space]
    [Header("Audio Sources")]
    [Header("Lows")]
    [SerializeField] private AudioSource LowRootA;
    [SerializeField] private AudioSource LowFifthA;
    [SerializeField] private AudioSource LowRootB;
    [SerializeField] private AudioSource LowFifthB;
    [Space]
    [Header("Mids")]
    [SerializeField] private AudioSource[] MidsA;
    [SerializeField] private AudioSource[] MidsB;
    [Space]
    [Header("Highs")]
    [SerializeField] private AudioSource[] HighsA;
    [SerializeField] private AudioSource[] HighsB;
    [Space]
    [Header("Tonal SFX")]
    [SerializeField] private AudioSource[] TonalSfx;
    
    //Mixer volume values range from -80f to 20f
    private const float MIXER_VOLUME_MINIMUM = -18f;
    private const float MIXER_VOLUME_MAXIMUM = 12f;
    private int mixerVolumeSensitivity;

    private bool lowRootIsTransitioning;
    private bool lowFifthIsTransitioning;
    private readonly bool[] midIsTransitioning = new bool[5];
    private readonly bool[] highIsTransitioning = new bool[5];
    private bool isStoppingAudio;
    private int audioFadeCoroutineCount;
    
    private float tonalSfxTimer;
    private int lastTonalSfxIndex = -1;
    [Tooltip("The minimum time interval between tonal SFX plays.")]
    [SerializeField] [Range(.1f, 10)]private float TonalSfxMinInterval = 1.5f;
    [Tooltip("All band powers add up to 1. If the dominant band power is above this threshold, a tonal SFX will play.")]
    [SerializeField] [Range(.1f, 1)] private float DominantBandPowerThreshold = 0.4f;

    private void OnEnable()
    {
        StartAudio();

        foreach (var source in MidsB) source.volume = 0f;
        foreach (var source in HighsB) source.volume = 0f;
    }
    
    private void Update()
    {
        var powers = GetBandPowers();
        
        MapBandPowersToAudioMixer(powers);
        
        MaintainContinuousAudio(LowRootA, LowRootB);
        MaintainContinuousAudio(LowFifthA, LowFifthB);
        MaintainContinuousAudio(MidsA, MidsB);
        MaintainContinuousAudio(HighsA, HighsB);

        PlayDominantBandPowerSfx(powers);
        
        if (isStoppingAudio && audioFadeCoroutineCount == 0)
        {
            isStoppingAudio = false;
            gameObject.SetActive(false);
        }
    }

    private void StartAudio()
    {
        StartCoroutine(CrossFadeAudioCoroutine(LowRootA, 1f, AudioClipStartFadeInTime));
        StartCoroutine(CrossFadeAudioCoroutine(LowFifthA, 1f, AudioClipStartFadeInTime));
        foreach (var source in MidsA)
        {
            StartCoroutine(CrossFadeAudioCoroutine(source, 1f, AudioClipStartFadeInTime));
        }
        foreach (var source in HighsA)
        {
            StartCoroutine(CrossFadeAudioCoroutine(source, 1f, AudioClipStartFadeInTime));
        }

        tonalSfxTimer = Time.time;
    }

    //Use this method instead of setting the object to inactive for a smooth transition out
    public void StopAudio()
    {
        isStoppingAudio = true;
        StartCoroutine(CrossFadeAudioCoroutine(LowRootA, 0f, AudioClipEndFadeOutTime));
        StartCoroutine(CrossFadeAudioCoroutine(LowFifthA, 0f, AudioClipEndFadeOutTime));
        StartCoroutine(CrossFadeAudioCoroutine(LowRootB, 0f, AudioClipEndFadeOutTime));
        StartCoroutine(CrossFadeAudioCoroutine(LowFifthB, 0f, AudioClipEndFadeOutTime));
        foreach (var source in MidsA)
        {
            StartCoroutine(CrossFadeAudioCoroutine(source, 0f, AudioClipEndFadeOutTime));
        }
        foreach (var source in HighsA)
        {
            StartCoroutine(CrossFadeAudioCoroutine(source, 0f, AudioClipEndFadeOutTime));
        }
        foreach (var source in MidsB)
        {
            StartCoroutine(CrossFadeAudioCoroutine(source, 0f, AudioClipEndFadeOutTime));
        }
        foreach (var source in HighsB)
        {
            StartCoroutine(CrossFadeAudioCoroutine(source, 0f, AudioClipEndFadeOutTime));
        }
    }

    private float[] GetBandPowers()
    {
        return new[]
        {
            Stream.AverageBandPower.Delta,
            Stream.AverageBandPower.Theta,
            Stream.AverageBandPower.Alpha,
            Stream.AverageBandPower.Beta,
            Stream.AverageBandPower.Gamma
        };
    }

    private void MapBandPowersToAudioMixer(float[] powers)
    {
        //Lows
        AdjustAudioMixerVolume("LowRoot", powers[2]); //Alpha
        AdjustAudioMixerVolume("LowFifth", powers[3]); //Beta
        
        //Mids
        AdjustAudioMixerVolume("DeltaMids", powers[0]);
        AdjustAudioMixerVolume("ThetaMids", powers[1]);
        AdjustAudioMixerVolume("AlphaMids", powers[2]);
        AdjustAudioMixerVolume("BetaMids", powers[3]);
        AdjustAudioMixerVolume("GammaMids", powers[4]);
        
        //Highs
        AdjustAudioMixerVolume("DeltaHighs", powers[0]);
        AdjustAudioMixerVolume("ThetaHighs", powers[1]);
        AdjustAudioMixerVolume("AlphaHighs", powers[2]);
        AdjustAudioMixerVolume("BetaHighs", powers[3]);
        AdjustAudioMixerVolume("GammaHighs", powers[4]);
    }
    
    private void AdjustAudioMixerVolume(string parameter, float value)
    {
        var minimum = MIXER_VOLUME_MINIMUM + mixerVolumeSensitivity * 2f;
        var maximum = MIXER_VOLUME_MAXIMUM - mixerVolumeSensitivity * 2f;
        Mixer.SetFloat(parameter, Mathf.Lerp(minimum, maximum, value));
    }


    private void MaintainContinuousAudio(AudioSource[] aSources, AudioSource[] bSources)
    {
        AudioSource[] activeSources;
        AudioSource[] inactiveSources;

        if (aSources[0].isPlaying)
        {
            activeSources = aSources;
            inactiveSources = bSources;
        }
        else
        {
            activeSources = bSources;
            inactiveSources = aSources;
        }
        
        for (var i = 0; i < activeSources.Length; i++)
        {
            if (activeSources[i].time >= activeSources[i].clip.length - AudioClipTransitionTime)
            {
                if (GetAudioTransitionStatus(activeSources[i])) continue;
                CrossFadeAudio(activeSources[i], inactiveSources[i]);
            }
        }
    }
    
    private void MaintainContinuousAudio(AudioSource sourceA, AudioSource sourceB)
    {
        AudioSource activeSource;
        AudioSource inactiveSource;
        
        if (sourceA.isPlaying)
        {
            activeSource = sourceA;
            inactiveSource = sourceB;
        }
        else
        {
            activeSource = sourceB;
            inactiveSource = sourceA;
        }
        

        if (activeSource.time >= activeSource.clip.length - AudioClipTransitionTime)
        {
            if (GetAudioTransitionStatus(activeSource)) return;
            CrossFadeAudio(activeSource, inactiveSource);
        }
    }
    
    private void CrossFadeAudio(AudioSource sourceA, AudioSource sourceB)
    {
        StartCoroutine(CrossFadeAudioCoroutine(sourceA, 0f, AudioClipTransitionTime));
        StartCoroutine(CrossFadeAudioCoroutine(sourceB, 1f, AudioClipTransitionTime));
    }
    
    private IEnumerator CrossFadeAudioCoroutine(AudioSource source, float targetVolume, float fadeTime)
    {
        audioFadeCoroutineCount++;
        if (!source.isPlaying) source.Play();
        
        var startVolume = source.volume;
        var startTime = Time.time;
        var endTime = startTime + fadeTime;
        while (Time.time < endTime)
        {
            source.volume = Mathf.Lerp(startVolume, targetVolume, (Time.time - startTime) / fadeTime);
            yield return null;
        }
        source.volume = targetVolume;
        
        if (targetVolume == 0f) source.Stop();
        SetAudioTransitionStatus(source, false);
        audioFadeCoroutineCount--;
    }

    private void SetAudioTransitionStatus(AudioSource source, bool status)
    {
        if (source == LowRootA || source == LowRootB)
        {
            lowRootIsTransitioning = status;
        }
        if (source == LowFifthA || source == LowFifthB)
        {
            lowFifthIsTransitioning = status;
        }
        foreach (var midSource in MidsA){
            if (source == midSource)
            {
                var index = int.Parse(source.name.Substring(5, 1)) - 1;
                midIsTransitioning[index] = status;
                break;
            }
        }
        foreach (var midSource in MidsB){
            if (source == midSource)
            {
                var index = int.Parse(source.name.Substring(5, 1)) - 1;
                midIsTransitioning[index] = status;
                break;
            }
        }
        foreach (var highSource in HighsA){
            if (source == highSource)
            {
                var index = int.Parse(source.name.Substring(6, 1)) - 1;
                highIsTransitioning[index] = status;
                break;
            }
        }
        foreach (var highSource in HighsB){
            if (source == highSource)
            {
                var index = int.Parse(source.name.Substring(6, 1)) - 1;
                highIsTransitioning[index] = status;
                break;
            }
        }
    }

    private bool GetAudioTransitionStatus(AudioSource source)
    {
        if (source == LowRootA || source == LowRootB)
        {
            return lowRootIsTransitioning;
        }
        if (source == LowFifthA || source == LowFifthB)
        {
            return lowFifthIsTransitioning;
        }
        foreach (var midSource in MidsA){
            if (source == midSource)
            {
                return midIsTransitioning[GetAudioSourceIndex(source.name)];
            }
        }
        foreach (var midSource in MidsB){
            if (source == midSource)
            {
                return midIsTransitioning[GetAudioSourceIndex(source.name)];
            }
        }
        foreach (var highSource in HighsA){
            if (source == highSource)
            {
                return highIsTransitioning[GetAudioSourceIndex(source.name)];
            }
        }
        foreach (var highSource in HighsB){
            if (source == highSource)
            {
                return highIsTransitioning[GetAudioSourceIndex(source.name)];
            }
        }

        return false;
    }

    public void RaiseSensitivity()
    {
        if (mixerVolumeSensitivity == 2) return;
        mixerVolumeSensitivity++;
        Debug.Log("Mixer Volume Sensitivity: " + mixerVolumeSensitivity);
    }

    public void LowerSensitivity()
    {
        if (mixerVolumeSensitivity == 0) return;
        mixerVolumeSensitivity--;
        Debug.Log("Mixer Volume Sensitivity: " + mixerVolumeSensitivity);
    }

    private int GetAudioSourceIndex(String sourceName)
    {
        var resultString = Regex.Match(sourceName, @"\d+").Value;
        return int.Parse(resultString) - 1;
    }

    private void PlayDominantBandPowerSfx(float[] powers)
    {
        var maxPower = 0f;
        var maxPowerIndex = -1;
        foreach (var power in powers)
        {
            if (power > DominantBandPowerThreshold && power > maxPower)
            {
                maxPowerIndex = Array.IndexOf(powers, power);
            }
        }
        
        if (maxPowerIndex == -1 || maxPowerIndex == lastTonalSfxIndex) return;

        if (Time.time > tonalSfxTimer + TonalSfxMinInterval)
        {
            Debug.Log("Playing Dominant Band Power SFX: " + maxPowerIndex + " at " + Time.time);
            TonalSfx[maxPowerIndex].Play();
            tonalSfxTimer = Time.time;
            lastTonalSfxIndex = maxPowerIndex;
        }
    }
}
