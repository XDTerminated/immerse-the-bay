using TMPro;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.Audio;
using UnityEngine.InputSystem;

// Central manager for the game's audio system that handles audio snapshot transitions
// between different game states, plays confirmation sound effects, controls narration
// volume, and manages audio mixer groups.
public class GameAudioManager : MonoBehaviour
{
    public static GameAudioManager Instance;
    
    [Header("Audio Snapshots")]
    [SerializeField]
    private AudioMixerSnapshot GameStartSnapshot;
    [SerializeField]
    private AudioMixerSnapshot BandPowerSnapshot;
    [SerializeField]
    private AudioMixerSnapshot EmgCubeSnapshot;
    [SerializeField]
    private AudioMixerSnapshot GameEndSnapshot;
    [SerializeField]
    [Range(0f, 15f)]
    private float TransitionTime = 10f;
    
    [Header("Confirm Sounds")]
    public AudioSource HighConfirmSound;
    public AudioSource LowConfirmSound;
    public AudioSource HighConfirmSoundShort;
    public AudioSource LowConfirmSoundShort;
    
    [Header("Narration")]
    public AudioMixerGroup NarrationMixerGroup;
    public InputActionAsset InputAction;
    public TextMeshProUGUI NarrationMuteButtonText;
    [Range(-20f, 0f)] public float NarrationVolume = -9f;
    private const float NARRATION_MUTE_VOLUME = -80f;
    private bool isNarrationMuted;
    private InputAction toggleNarrationAction;

    public void Awake()
    {
        if (Instance != null && Instance != this) Destroy(gameObject);
        else Instance = this;
    }
    
    public void Start()
    {
        GameStartSnapshot.TransitionTo(TransitionTime);
        
        Assert.IsNotNull(InputAction);
        toggleNarrationAction = InputAction.FindAction("ToggleNarration");
        toggleNarrationAction.Enable();
        toggleNarrationAction.performed += ToggleNarrationActionOnPressed;
    }
    
    public void TransitionToBandPower()
    {
        BandPowerSnapshot.TransitionTo(TransitionTime);
    }

    public void TransitionToEmgCube()
    {
        EmgCubeSnapshot.TransitionTo(TransitionTime);
    }

    public void TransitionToGameEnd()
    {
        GameEndSnapshot.TransitionTo(TransitionTime);
    }

    public void PlaySuccessSound()
    {
        HighConfirmSound.PlayOneShot(HighConfirmSound.clip);
    }

    public void PlayLowConfirmSound()
    {
        LowConfirmSound.PlayOneShot(LowConfirmSound.clip);
    }

    public void PlayHighConfirmSoundShort()
    {
        HighConfirmSoundShort.PlayOneShot(HighConfirmSoundShort.clip);
    }
    
    public void PlayLowConfirmSoundShort()
    {
        LowConfirmSoundShort.PlayOneShot(LowConfirmSoundShort.clip);
    }
    
    private void ToggleNarrationActionOnPressed(InputAction.CallbackContext obj)
    {
        ToggleNarration();
    }

    public void ToggleNarration()
    {
        NarrationMixerGroup.audioMixer.SetFloat("NarrationVolume",
            isNarrationMuted ? NarrationVolume : NARRATION_MUTE_VOLUME);
        isNarrationMuted = !isNarrationMuted;
        NarrationMuteButtonText.text = isNarrationMuted ? "Unmute Narration" : "Mute Narration";
    }
}
