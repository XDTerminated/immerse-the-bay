using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

// Manages audio mixer settings for EEG-based audio feedback
public class EegAudioSettings : MonoBehaviour
{
    
    [Header("Audio Mixer")]
    [SerializeField] private AudioMixer Mixer;
    
    [Header("Sliders")]
    [SerializeField] private Slider FullMixSlider;
    [SerializeField] private Slider LowsSlider;
    [SerializeField] private Slider MidsSlider;
    [SerializeField] private Slider HighsSlider;
    [SerializeField] private Slider TonalSfxSlider;
    
    [Header("Volume Values")]
    [SerializeField] private TextMeshProUGUI FullMixVolumeText;
    [SerializeField] private TextMeshProUGUI LowsVolumeText;
    [SerializeField] private TextMeshProUGUI MidsVolumeText;
    [SerializeField] private TextMeshProUGUI HighsVolumeText;
    [SerializeField] private TextMeshProUGUI TonalSfxVolumeText;
    
    private float fullMixVolume;
    private float lowsVolume;
    private float midsVolume;
    private float highsVolume;
    private float tonalSfxVolume;
    
    private void OnValidate()
    {
        Mixer.GetFloat("EEGAudioFullMix", out fullMixVolume);
        Mixer.GetFloat("LowsVolume", out lowsVolume);
        Mixer.GetFloat("MidsVolume", out midsVolume);
        Mixer.GetFloat("HighsVolume", out highsVolume);
        Mixer.GetFloat("TonalSfxVolume", out tonalSfxVolume);

        FullMixVolumeText.text = fullMixVolume.ToString("F2") + " dB";
        LowsVolumeText.text = lowsVolume.ToString("F2") + " dB";
        MidsVolumeText.text = midsVolume.ToString("F2") + " dB";
        HighsVolumeText.text = highsVolume.ToString("F2") + " dB";
        TonalSfxVolumeText.text = tonalSfxVolume.ToString("F2") + " dB";
    }

    private void Start()
    {
        //Mixer volume values range from -80f to 20f
        FullMixSlider.value = fullMixVolume;
        LowsSlider.value = lowsVolume;
        MidsSlider.value = midsVolume;
        HighsSlider.value = highsVolume;
        TonalSfxSlider.value = tonalSfxVolume;
    }

    public void SetFullMixVolume(float volume)
    {
        Mixer.SetFloat("EEGAudioFullMix", volume);
        FullMixVolumeText.text = volume.ToString("F2") + " dB";
    }
    
    public void SetLowsVolume(float volume)
    {
        Mixer.SetFloat("LowsVolume", volume);
        LowsVolumeText.text = volume.ToString("F2") + " dB";
    }
    
    public void SetMidsVolume(float volume)
    {
        Mixer.SetFloat("MidsVolume", volume);
        MidsVolumeText.text = volume.ToString("F2") + " dB";
    }
    
    public void SetHighsVolume(float volume)
    {
        Mixer.SetFloat("HighsVolume", volume);
        HighsVolumeText.text = volume.ToString("F2") + " dB";
    }
    
    public void SetTonalSfxVolume(float volume)
    {
        Mixer.SetFloat("TonalSfxVolume", volume);
        TonalSfxVolumeText.text = volume.ToString("F2") + " dB";
    }
}
