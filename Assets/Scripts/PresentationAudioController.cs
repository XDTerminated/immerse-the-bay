using UnityEngine;

/// <summary>
/// Controls looping classroom conversation audio that gets louder based on presentation quality
/// Better presentation (confident, no filler words, no stuttering) = louder conversation
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class PresentationAudioController : MonoBehaviour
{
    [Header("Audio Settings")]
    [Tooltip("Drag conversation.mp3 from Assets/Audio/ here")]
    [SerializeField] private AudioClip conversationAudio;

    [Tooltip("Minimum volume when presentation quality is poor")]
    [SerializeField] private float minVolume = 0.1f;

    [Tooltip("Maximum volume when presentation quality is excellent")]
    [SerializeField] private float maxVolume = 0.8f;

    [Tooltip("How smoothly volume changes (lower = smoother)")]
    [SerializeField] private float volumeChangeSpeed = 0.5f;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    private AudioSource audioSource;
    private float targetVolume;
    private float currentQualityScore = 0f; // 0-1 scale

    void Start()
    {
        // Get or add AudioSource
        audioSource = GetComponent<AudioSource>();

        // Check if audio clip is assigned
        if (conversationAudio == null)
        {
            Debug.LogError("[PresentationAudioController] No audio clip assigned!");
            Debug.LogError("[PresentationAudioController] Drag conversation.mp3 from Assets/Audio/ to the Inspector");
            enabled = false;
            return;
        }

        // Configure audio source
        audioSource.clip = conversationAudio;
        audioSource.loop = true;
        audioSource.volume = minVolume;
        audioSource.playOnAwake = false;

        targetVolume = minVolume;

        if (showDebugLogs)
        {
            Debug.Log($"[PresentationAudioController] Loaded audio: {conversationAudio.name}");
            Debug.Log($"[PresentationAudioController] Volume range: {minVolume} - {maxVolume}");
        }
    }

    void Update()
    {
        // Smoothly interpolate volume toward target
        if (audioSource != null && audioSource.isPlaying)
        {
            audioSource.volume = Mathf.Lerp(audioSource.volume, targetVolume, volumeChangeSpeed * Time.deltaTime);
        }
    }

    /// <summary>
    /// Start playing the conversation audio
    /// </summary>
    public void StartConversationAudio()
    {
        if (audioSource != null && !audioSource.isPlaying)
        {
            audioSource.Play();
            if (showDebugLogs)
            {
                Debug.Log("[PresentationAudioController] Started looping conversation audio");
            }
        }
    }

    /// <summary>
    /// Stop playing the conversation audio
    /// </summary>
    public void StopConversationAudio()
    {
        if (audioSource != null && audioSource.isPlaying)
        {
            audioSource.Stop();
            if (showDebugLogs)
            {
                Debug.Log("[PresentationAudioController] Stopped conversation audio");
            }
        }
    }

    /// <summary>
    /// Update presentation quality score (0-1 scale)
    /// 0 = Poor presentation (lots of filler words, stuttering)
    /// 1 = Excellent presentation (confident, fluent)
    /// </summary>
    public void UpdateQualityScore(float qualityScore)
    {
        currentQualityScore = Mathf.Clamp01(qualityScore);

        // Map quality score to volume (higher quality = louder conversation)
        targetVolume = Mathf.Lerp(minVolume, maxVolume, currentQualityScore);

        if (showDebugLogs)
        {
            Debug.Log($"[PresentationAudioController] Quality: {currentQualityScore:F2} → Volume: {targetVolume:F2}");
        }
    }

    /// <summary>
    /// Get current quality score
    /// </summary>
    public float GetQualityScore()
    {
        return currentQualityScore;
    }

    // Debug UI
    void OnGUI()
    {
        if (!showDebugLogs) return;

        GUILayout.BeginArea(new Rect(10, Screen.height - 120, 350, 110));
        GUILayout.Box("=== Presentation Audio ===");
        GUILayout.Label($"Playing: {(audioSource != null && audioSource.isPlaying ? "YES" : "NO")}");
        GUILayout.Label($"Quality Score: {currentQualityScore:F2} (0=poor, 1=excellent)");
        GUILayout.Label($"Volume: {(audioSource != null ? audioSource.volume : 0f):F2} (target: {targetVolume:F2})");
        GUILayout.EndArea();
    }
}
