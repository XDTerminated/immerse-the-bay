using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Controls the entire presentation session
/// Captures voice, tracks all speech, manages duration, and shows final review
/// </summary>
public class PresentationSessionController : MonoBehaviour
{
    [Header("Required Components")]
    [SerializeField] private VoiceCapture voiceCapture;
    [SerializeField] private SpeechQualityAnalyzer qualityAnalyzer;
    [SerializeField] private PresentationAudioController audioController;
    [SerializeField] private PresentationMetricsTracker metricsTracker;

    [Header("Session Settings")]
    [Tooltip("Duration of presentation in seconds (0 = unlimited)")]
    [SerializeField] private float presentationDuration = 180f; // 3 minutes default

    [Tooltip("Automatically start presentation when scene loads")]
    [SerializeField] private bool autoStart = false;

    [Tooltip("Show countdown timer")]
    [SerializeField] private bool showTimer = true;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    // Session state
    private bool isSessionActive = false;
    private float sessionStartTime = 0f;
    private float sessionElapsedTime = 0f;

    // Speech transcript log (everything said during presentation)
    private List<TranscriptEntry> transcriptLog = new List<TranscriptEntry>();

    // Current session stats
    private int totalWordCount = 0;
    private int totalFillerCount = 0;
    private int totalStutterCount = 0;

    // Track processed phrases to detect new ones
    private int lastProcessedPhraseCount = 0;

    void Start()
    {
        // Auto-find components if not assigned
        if (voiceCapture == null)
        {
            voiceCapture = FindObjectOfType<VoiceCapture>();
            if (voiceCapture == null)
            {
                Debug.LogError("[PresentationSessionController] VoiceCapture not found!");
            }
        }

        if (qualityAnalyzer == null)
        {
            qualityAnalyzer = FindObjectOfType<SpeechQualityAnalyzer>();
            if (qualityAnalyzer == null)
            {
                Debug.LogError("[PresentationSessionController] SpeechQualityAnalyzer not found!");
            }
        }

        if (audioController == null)
        {
            audioController = FindObjectOfType<PresentationAudioController>();
            if (audioController == null)
            {
                Debug.LogError("[PresentationSessionController] PresentationAudioController not found!");
            }
        }

        if (metricsTracker == null)
        {
            metricsTracker = FindObjectOfType<PresentationMetricsTracker>();
            if (metricsTracker == null)
            {
                Debug.LogError("[PresentationSessionController] PresentationMetricsTracker not found!");
            }
        }

        // Subscribe to voice capture events
        if (voiceCapture != null)
        {
            voiceCapture.OnSpeechDetected += HandleSpeechDetected;
            if (showDebugLogs) Debug.Log("[PresentationSessionController] ✓ Subscribed to VoiceCapture events");
        }
        else
        {
            if (showDebugLogs) Debug.LogError("[PresentationSessionController] ❌ VoiceCapture not found! Speech detection will not work.");
        }

        if (autoStart)
        {
            StartPresentation();
        }

        if (showDebugLogs)
        {
            Debug.Log("╔════════════════════════════════════════╗");
            Debug.Log("║  Presentation Session Controller      ║");
            Debug.Log("╠════════════════════════════════════════╣");
            Debug.Log($"║  VoiceCapture: {(voiceCapture != null ? "✓ Found" : "❌ Missing")}");
            Debug.Log($"║  Quality Analyzer: {(qualityAnalyzer != null ? "✓ Found" : "❌ Missing")}");
            Debug.Log($"║  Audio Controller: {(audioController != null ? "✓ Found" : "❌ Missing")}");
            Debug.Log($"║  Metrics Tracker: {(metricsTracker != null ? "✓ Found" : "❌ Missing")}");
            Debug.Log($"║  Duration: {(presentationDuration > 0 ? presentationDuration + "s" : "Unlimited")}");
            Debug.Log("╚════════════════════════════════════════╝");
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

    void Update()
    {
        if (!isSessionActive) return;

        // Update elapsed time
        sessionElapsedTime = Time.time - sessionStartTime;

        // Check if duration limit reached
        if (presentationDuration > 0 && sessionElapsedTime >= presentationDuration)
        {
            StopPresentation();
        }

        // Check for new phrases from VoiceCapture
        if (voiceCapture != null)
        {
            var allPhrases = voiceCapture.GetRecognizedPhrases();
            int currentPhraseCount = allPhrases.Count;

            // Process any new phrases
            if (currentPhraseCount > lastProcessedPhraseCount)
            {
                // Process each new phrase
                for (int i = lastProcessedPhraseCount; i < currentPhraseCount; i++)
                {
                    string transcription = allPhrases[i].text;
                    ProcessNewPhrase(transcription);
                }

                lastProcessedPhraseCount = currentPhraseCount;
            }
        }
    }

    /// <summary>
    /// Start the presentation session
    /// </summary>
    public void StartPresentation()
    {
        if (isSessionActive) return;

        isSessionActive = true;
        sessionStartTime = Time.time;
        sessionElapsedTime = 0f;

        // Clear previous session data
        transcriptLog.Clear();
        totalWordCount = 0;
        totalFillerCount = 0;
        totalStutterCount = 0;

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

        // Start metrics tracking
        if (metricsTracker != null)
        {
            metricsTracker.StartTracking();
        }

        // Start voice capture
        if (voiceCapture != null)
        {
            // Reset the interruption flag so OnSpeechDetected events will fire
            voiceCapture.SetIgnoreRecognizedPhrases(false);

            // Track current phrase count to detect new ones
            lastProcessedPhraseCount = voiceCapture.GetRecognizedPhrases().Count;

            voiceCapture.StartListening();
        }

        if (showDebugLogs)
        {
            Debug.Log("╔════════════════════════════════════════╗");
            Debug.Log("║     PRESENTATION SESSION STARTED      ║");
            if (presentationDuration > 0)
            {
                Debug.Log($"║  Duration: {presentationDuration}s ({presentationDuration / 60f:F1} minutes)     ║");
            }
            else
            {
                Debug.Log("║  Duration: Unlimited                  ║");
            }
            Debug.Log("║  Speak clearly and confidently!       ║");
            Debug.Log("╚════════════════════════════════════════╝");
        }
    }

    /// <summary>
    /// Stop the presentation session and show review
    /// </summary>
    public void StopPresentation()
    {
        if (!isSessionActive) return;

        isSessionActive = false;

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

        // Get final statistics from quality analyzer
        if (qualityAnalyzer != null)
        {
            totalWordCount = GetTotalWords();
            totalFillerCount = GetTotalFillerWords();
            totalStutterCount = GetTotalStutters();
        }

        if (showDebugLogs)
        {
            ShowFinalReview();
        }

        // Stop metrics tracking and display VR graphs
        if (metricsTracker != null)
        {
            metricsTracker.StopTrackingAndDisplay();
        }
    }

    /// <summary>
    /// Handle speech detected from voice capture (for instant interruption feedback)
    /// </summary>
    private void HandleSpeechDetected()
    {
        if (showDebugLogs)
        {
            Debug.Log($"[PresentationSessionController] ✓ Speech detected event fired!");
        }
    }

    /// <summary>
    /// Process a new phrase that was recognized and saved by VoiceCapture
    /// </summary>
    private void ProcessNewPhrase(string transcription)
    {
        if (string.IsNullOrEmpty(transcription))
        {
            if (showDebugLogs) Debug.LogWarning("[PresentationSessionController] Transcription is empty!");
            return;
        }

        // Log the transcript with timestamp
        float timestamp = Time.time - sessionStartTime;
        TranscriptEntry entry = new TranscriptEntry
        {
            timestamp = timestamp,
            text = transcription
        };
        transcriptLog.Add(entry);

        if (showDebugLogs)
        {
            Debug.Log($"[PresentationSessionController] ✓✓✓ [{timestamp:F1}s] Player: \"{transcription}\"");
            Debug.Log($"[PresentationSessionController] Sending to quality analyzer...");
        }

        // Analyze speech quality
        if (qualityAnalyzer != null)
        {
            qualityAnalyzer.AnalyzeSpeech(transcription);

            if (showDebugLogs)
            {
                Debug.Log($"[PresentationSessionController] ✓ Analysis complete. Quality: {qualityAnalyzer.GetQualityScore():F2}, Words: {qualityAnalyzer.GetTotalWords()}");
            }
        }
        else
        {
            if (showDebugLogs) Debug.LogError("[PresentationSessionController] Quality Analyzer is null!");
        }
    }

    /// <summary>
    /// Show final review of presentation
    /// </summary>
    private void ShowFinalReview()
    {
        Debug.Log("╔════════════════════════════════════════════════════════╗");
        Debug.Log("║           PRESENTATION SESSION ENDED                   ║");
        Debug.Log("╚════════════════════════════════════════════════════════╝");
        Debug.Log("");
        Debug.Log("=== FINAL STATISTICS ===");
        Debug.Log($"Duration: {sessionElapsedTime:F1}s ({sessionElapsedTime / 60f:F1} minutes)");
        Debug.Log($"Total Words: {totalWordCount}");
        Debug.Log($"Filler Words: {totalFillerCount} ({(totalWordCount > 0 ? (totalFillerCount / (float)totalWordCount) * 100f : 0f):F1}%)");
        Debug.Log($"Stutters: {totalStutterCount}");
        Debug.Log($"Final Quality Score: {(qualityAnalyzer != null ? qualityAnalyzer.GetQualityScore() : 0f):F2}");
        Debug.Log("");
        Debug.Log("=== FULL TRANSCRIPT ===");

        if (transcriptLog.Count == 0)
        {
            Debug.Log("(No speech detected)");
        }
        else
        {
            foreach (var entry in transcriptLog)
            {
                Debug.Log($"[{FormatTimestamp(entry.timestamp)}] {entry.text}");
            }
        }

        Debug.Log("");
        Debug.Log("╚════════════════════════════════════════════════════════╝");
    }

    /// <summary>
    /// Format timestamp as MM:SS
    /// </summary>
    private string FormatTimestamp(float seconds)
    {
        int minutes = Mathf.FloorToInt(seconds / 60f);
        int secs = Mathf.FloorToInt(seconds % 60f);
        return $"{minutes:D2}:{secs:D2}";
    }

    /// <summary>
    /// Get remaining time in seconds
    /// </summary>
    public float GetRemainingTime()
    {
        if (presentationDuration <= 0) return 0f; // Unlimited
        return Mathf.Max(0f, presentationDuration - sessionElapsedTime);
    }

    /// <summary>
    /// Get elapsed time in seconds
    /// </summary>
    public float GetElapsedTime()
    {
        return sessionElapsedTime;
    }

    /// <summary>
    /// Get total words spoken (from quality analyzer)
    /// </summary>
    private int GetTotalWords()
    {
        if (qualityAnalyzer == null) return 0;
        return qualityAnalyzer.GetTotalWords();
    }

    /// <summary>
    /// Get total filler words (from quality analyzer)
    /// </summary>
    private int GetTotalFillerWords()
    {
        if (qualityAnalyzer == null) return 0;
        return qualityAnalyzer.GetFillerWordCount();
    }

    /// <summary>
    /// Get total stutters (from quality analyzer)
    /// </summary>
    private int GetTotalStutters()
    {
        if (qualityAnalyzer == null) return 0;
        return qualityAnalyzer.GetStutterCount();
    }

    /// <summary>
    /// Get full transcript log
    /// </summary>
    public List<TranscriptEntry> GetTranscriptLog()
    {
        return new List<TranscriptEntry>(transcriptLog);
    }

    /// <summary>
    /// Save transcript to file
    /// </summary>
    public void SaveTranscriptToFile()
    {
        string filename = $"Presentation_Transcript_{System.DateTime.Now:yyyy-MM-dd_HH-mm-ss}.txt";
        string path = System.IO.Path.Combine(Application.persistentDataPath, filename);

        using (System.IO.StreamWriter writer = new System.IO.StreamWriter(path))
        {
            writer.WriteLine("=== PRESENTATION TRANSCRIPT ===");
            writer.WriteLine($"Date: {System.DateTime.Now}");
            writer.WriteLine($"Duration: {sessionElapsedTime:F1}s ({sessionElapsedTime / 60f:F1} minutes)");
            writer.WriteLine("");
            writer.WriteLine("=== STATISTICS ===");
            writer.WriteLine($"Total Words: {totalWordCount}");
            writer.WriteLine($"Filler Words: {totalFillerCount} ({(totalWordCount > 0 ? (totalFillerCount / (float)totalWordCount) * 100f : 0f):F1}%)");
            writer.WriteLine($"Stutters: {totalStutterCount}");
            writer.WriteLine($"Final Quality Score: {(qualityAnalyzer != null ? qualityAnalyzer.GetQualityScore() : 0f):F2}");
            writer.WriteLine("");
            writer.WriteLine("=== TRANSCRIPT ===");

            foreach (var entry in transcriptLog)
            {
                writer.WriteLine($"[{FormatTimestamp(entry.timestamp)}] {entry.text}");
            }
        }

        Debug.Log($"[PresentationSessionController] Transcript saved to: {path}");
    }

    public bool IsSessionActive()
    {
        return isSessionActive;
    }

    // Debug UI
    void OnGUI()
    {
        if (!showDebugLogs) return;

        // Position on LEFT side
        GUILayout.BeginArea(new Rect(10, 10, 400, 280));
        GUILayout.Box("=== Presentation Session ===");

        GUILayout.Label($"Status: {(isSessionActive ? "ACTIVE" : "STOPPED")}");

        if (isSessionActive)
        {
            GUILayout.Label($"Elapsed: {FormatTimestamp(sessionElapsedTime)}");

            if (presentationDuration > 0)
            {
                float remaining = GetRemainingTime();
                GUILayout.Label($"Remaining: {FormatTimestamp(remaining)}");

                // Progress bar
                float progress = sessionElapsedTime / presentationDuration;
                Rect progressRect = GUILayoutUtility.GetRect(380, 20);
                GUI.Box(progressRect, "");
                GUI.color = Color.green;
                GUI.Box(new Rect(progressRect.x, progressRect.y, progressRect.width * progress, progressRect.height), "");
                GUI.color = Color.white;
            }
        }

        GUILayout.Space(10);

        // Real-time stats
        if (qualityAnalyzer != null)
        {
            GUILayout.Label($"Words Spoken: {GetTotalWords()}");
            GUILayout.Label($"Filler Words: {GetTotalFillerWords()}");
            GUILayout.Label($"Stutters: {GetTotalStutters()}");
            GUILayout.Label($"Quality Score: {qualityAnalyzer.GetQualityScore():F2}");
        }

        if (audioController != null)
        {
            GUILayout.Label($"Audio Volume: {audioController.GetQualityScore():F2}");
        }

        GUILayout.Space(10);

        if (!isSessionActive)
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

        if (!isSessionActive && transcriptLog.Count > 0)
        {
            if (GUILayout.Button("SAVE TRANSCRIPT TO FILE"))
            {
                SaveTranscriptToFile();
            }
        }

        GUILayout.EndArea();
    }
}

/// <summary>
/// Single transcript entry with timestamp
/// </summary>
[System.Serializable]
public class TranscriptEntry
{
    public float timestamp;
    public string text;
}
