using UnityEngine;

/// <summary>
/// Manages classroom presentation scenario
/// Player presents while classroom conversation audio plays
/// Audio gets louder as presentation quality improves
/// </summary>
public class PresentationManager : MonoBehaviour
{
    [Header("Required Components")]
    [SerializeField] private PresentationAudioController audioController;
    [SerializeField] private SpeechQualityAnalyzer qualityAnalyzer;
    [SerializeField] private VoiceCapture voiceCapture;

    [Header("Presentation Settings")]
    [Tooltip("Automatically start presentation when scene loads")]
    [SerializeField] private bool autoStart = false;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    private bool isPresentationActive = false;

    void Start()
    {
        // Auto-find components if not assigned
        if (audioController == null)
        {
            audioController = FindObjectOfType<PresentationAudioController>();
            if (audioController == null)
            {
                Debug.LogError("[PresentationManager] PresentationAudioController not found!");
            }
        }

        if (qualityAnalyzer == null)
        {
            qualityAnalyzer = FindObjectOfType<SpeechQualityAnalyzer>();
            if (qualityAnalyzer == null)
            {
                Debug.LogError("[PresentationManager] SpeechQualityAnalyzer not found!");
            }
        }

        if (voiceCapture == null)
        {
            voiceCapture = FindObjectOfType<VoiceCapture>();
            if (voiceCapture == null)
            {
                Debug.LogWarning("[PresentationManager] VoiceCapture not found - speech analysis disabled");
            }
        }

        // Subscribe to voice capture events if available
        if (voiceCapture != null)
        {
            voiceCapture.OnSpeechDetected += HandleSpeechDetected;
        }

        if (autoStart)
        {
            StartPresentation();
        }

        if (showDebugLogs)
        {
            Debug.Log("[PresentationManager] Initialized");
        }
    }

    void OnDestroy()
    {
        // Unsubscribe from events
        if (voiceCapture != null)
        {
            voiceCapture.OnSpeechDetected -= HandleSpeechDetected;
        }
    }

    /// <summary>
    /// Start the presentation
    /// </summary>
    public void StartPresentation()
    {
        if (isPresentationActive) return;

        isPresentationActive = true;

        // Reset quality analyzer
        if (qualityAnalyzer != null)
        {
            qualityAnalyzer.ResetAnalysis();
        }

        // Start looping conversation audio
        if (audioController != null)
        {
            audioController.StartConversationAudio();
        }

        // Start voice capture
        if (voiceCapture != null)
        {
            voiceCapture.StartListening();
        }

        if (showDebugLogs)
        {
            Debug.Log("╔════════════════════════════════════════╗");
            Debug.Log("║     PRESENTATION STARTED              ║");
            Debug.Log("║  Speak clearly and confidently!       ║");
            Debug.Log("║  Avoid: um, uh, like, stuttering      ║");
            Debug.Log("╚════════════════════════════════════════╝");
        }
    }

    /// <summary>
    /// Stop the presentation
    /// </summary>
    public void StopPresentation()
    {
        if (!isPresentationActive) return;

        isPresentationActive = false;

        // Stop conversation audio
        if (audioController != null)
        {
            audioController.StopConversationAudio();
        }

        // Stop voice capture
        if (voiceCapture != null)
        {
            voiceCapture.StopListening();
        }

        if (showDebugLogs)
        {
            Debug.Log("╔════════════════════════════════════════╗");
            Debug.Log("║     PRESENTATION ENDED                ║");
            if (qualityAnalyzer != null)
            {
                Debug.Log($"║  Final Stats: {qualityAnalyzer.GetStatistics()}");
            }
            Debug.Log("╚════════════════════════════════════════╝");
        }
    }

    /// <summary>
    /// Handle speech detected from voice capture
    /// </summary>
    private void HandleSpeechDetected()
    {
        if (!isPresentationActive || voiceCapture == null) return;

        // Get the last recognized phrase
        string transcription = voiceCapture.GetLastPhrase();

        if (string.IsNullOrEmpty(transcription)) return;

        if (showDebugLogs)
        {
            Debug.Log($"[PresentationManager] Player said: \"{transcription}\"");
        }

        // Analyze speech quality
        if (qualityAnalyzer != null)
        {
            qualityAnalyzer.AnalyzeSpeech(transcription);
        }
    }

    public bool IsPresentationActive()
    {
        return isPresentationActive;
    }

    // Debug UI
    void OnGUI()
    {
        if (!showDebugLogs) return;

        // Position on RIGHT side to avoid overlap
        GUILayout.BeginArea(new Rect(Screen.width - 360, 10, 350, 200));
        GUILayout.Box("=== Presentation Manager ===");
        GUILayout.Label($"Status: {(isPresentationActive ? "PRESENTING" : "STOPPED")}");

        if (qualityAnalyzer != null)
        {
            GUILayout.Label($"Quality: {qualityAnalyzer.GetQualityScore():F2}");
        }

        if (audioController != null)
        {
            GUILayout.Label($"Audio Volume: {audioController.GetQualityScore():F2}");
        }

        GUILayout.Space(10);

        if (!isPresentationActive)
        {
            if (GUILayout.Button("START PRESENTATION"))
            {
                StartPresentation();
            }
        }
        else
        {
            if (GUILayout.Button("STOP PRESENTATION"))
            {
                StopPresentation();
            }
        }

        GUILayout.EndArea();
    }
}
