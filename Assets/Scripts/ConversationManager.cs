using UnityEngine;
using System.Collections;

// Manages the conversation flow between player voice input and NPC AI responses.
// Coordinates VoiceCapture (player speech) with NPCVoiceSystem (AI responses).
public class ConversationManager : MonoBehaviour
{
    [Header("Required Components")]
    [SerializeField] private VoiceCapture voiceCapture;
    [SerializeField] private NPCVoiceSystem npcVoiceSystem;
    [SerializeField] private ConversationDynamics conversationDynamics;
    [SerializeField] private ConversationMetricsTracker metricsTracker;

    [Header("Conversation Settings")]
    [Tooltip("Time to wait after player stops speaking before sending to AI")]
    [SerializeField] private float responseDelay = 0.5f;

    [Tooltip("Time to wait after NPC finishes speaking before unmuting microphone")]
    [SerializeField] private float micUnmuteDelay = 2.0f;

    [Tooltip("Automatically start conversation when game begins")]
    [SerializeField] private bool autoStart = false;

    [Tooltip("Greeting message from NPC to start conversation")]
    [SerializeField] private string npcGreeting = "Hey! Nice weather today, isn't it? What brings you to the coffee shop?";

    [Tooltip("Allow player to interrupt NPC by speaking")]
    [SerializeField] private bool allowInterruption = true;

    [Header("Auto-End Settings")]
    [Tooltip("Automatically end conversation after this many seconds (0 = disabled)")]
    [SerializeField] private float conversationDuration = 60f;

    [Tooltip("Start timer on first player response (not on greeting)")]
    [SerializeField] private bool startTimerOnFirstResponse = true;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    // Conversation state
    private bool isConversationActive = false;
    private bool isNPCSpeaking = false;
    private bool isWaitingForPlayer = false;
    private string lastRecognizedPhrase = "";
    private float timeSinceLastSpeech = 0f;
    private bool isPlayingGreeting = false; // Flag to prevent interruption during greeting

    // Auto-end timer
    private float conversationTimer = 0f;
    private bool timerStarted = false;
    private bool hasPlayerRespondedOnce = false;

    // Conversation history logging
    private System.Text.StringBuilder conversationLog = new System.Text.StringBuilder();

    void Start()
    {
        // Validate required components
        if (voiceCapture == null)
        {
            voiceCapture = FindObjectOfType<VoiceCapture>();
            if (voiceCapture == null)
            {
                Debug.LogError("[ConversationManager] VoiceCapture component not found!");
                return;
            }
        }

        if (npcVoiceSystem == null)
        {
            npcVoiceSystem = FindObjectOfType<NPCVoiceSystem>();
            if (npcVoiceSystem == null)
            {
                Debug.LogError("[ConversationManager] NPCVoiceSystem component not found!");
                return;
            }
        }

        if (conversationDynamics == null)
        {
            conversationDynamics = FindObjectOfType<ConversationDynamics>();
            if (conversationDynamics == null && showDebugLogs)
            {
                Debug.LogWarning("[ConversationManager] ConversationDynamics not found - personality adjustments disabled");
            }
        }

        if (metricsTracker == null)
        {
            metricsTracker = FindObjectOfType<ConversationMetricsTracker>();
            if (metricsTracker == null && showDebugLogs)
            {
                Debug.LogWarning("[ConversationManager] ConversationMetricsTracker not found - metrics tracking disabled");
            }
        }

        // Subscribe to instant speech detection event for zero-delay interruption
        if (voiceCapture != null)
        {
            voiceCapture.OnSpeechDetected += HandleInstantInterruption;
            // if (showDebugLogs) Debug.Log("[ConversationManager] Subscribed to OnSpeechDetected event for instant interruption.");
        }

        // Subscribe to NPC audio playback events to track when audio actually plays
        if (npcVoiceSystem != null)
        {
            npcVoiceSystem.OnAudioStarted += HandleNPCAudioStarted;
            npcVoiceSystem.OnAudioEnded += HandleNPCAudioEnded;
            // if (showDebugLogs) Debug.Log("[ConversationManager] Subscribed to NPC audio playback events.");
        }

        // Auto-start conversation if enabled
        if (autoStart)
        {
            StartConversation();
        }
    }

    void OnDestroy()
    {
        // Unsubscribe from events to prevent memory leaks
        if (voiceCapture != null)
        {
            voiceCapture.OnSpeechDetected -= HandleInstantInterruption;
        }

        if (npcVoiceSystem != null)
        {
            npcVoiceSystem.OnAudioStarted -= HandleNPCAudioStarted;
            npcVoiceSystem.OnAudioEnded -= HandleNPCAudioEnded;
        }
    }

    void Update()
    {
        if (!isConversationActive) return;

        // Update conversation timer
        if (timerStarted && conversationDuration > 0)
        {
            conversationTimer += Time.deltaTime;

            // Check if conversation time limit reached
            if (conversationTimer >= conversationDuration)
            {
                if (showDebugLogs) Debug.Log($"[ConversationManager] Conversation duration reached ({conversationDuration}s) - ending conversation and showing results!");
                StopConversation();
                return;
            }
        }

        // Check if NPC is currently speaking
        UpdateNPCSpeakingState();

        // Note: Interruption is now 100% handled by HandleInstantInterruption() event
        // CheckForInterruption() has been removed to prevent duplicate phrase counting issues

        // If waiting for player and they haven't spoken yet
        if (isWaitingForPlayer && !isNPCSpeaking)
        {
            CheckForPlayerSpeech();
        }
    }

    /// <summary>
    /// INSTANT interruption handler - fires immediately when VoiceCapture detects speech (zero frame delay)
    /// </summary>
    private void HandleInstantInterruption()
    {
        // CRITICAL: Do NOT allow interruption during greeting playback
        if (isPlayingGreeting)
        {
            Debug.LogWarning("[ConversationManager] *** INTERRUPTION BLOCKED - GREETING IS PLAYING! ***");
            Debug.LogWarning("[ConversationManager] Ignoring speech detection to allow greeting to finish.");
            return; // Exit immediately without stopping any audio
        }

        // Debug.Log("[ConversationManager] *** SPEECH DETECTED - STOPPING ALL AUDIO IMMEDIATELY! ***");

        // CAPTURE NPC speaking state BEFORE we modify anything
        // Check BOTH the flag AND if audio is actually playing
        bool wasNPCSpeaking = isNPCSpeaking && npcVoiceSystem != null && npcVoiceSystem.IsPlayingAudio();

        // if (showDebugLogs)
        // {
        //     Debug.Log($"[ConversationManager] DEBUG: isNPCSpeaking = {isNPCSpeaking}, IsPlayingAudio = {(npcVoiceSystem != null ? npcVoiceSystem.IsPlayingAudio().ToString() : "NULL")}, wasNPCSpeaking = {wasNPCSpeaking}");
        // }

        // ALWAYS stop ALL audio when player speaks, regardless of state
        AudioSource[] allAudioSources = FindObjectsOfType<AudioSource>();
        int stoppedCount = 0;
        foreach (AudioSource audio in allAudioSources)
        {
            if (audio != null && audio.isPlaying)
            {
                audio.Stop();
                stoppedCount++;
                // Debug.Log($"[ConversationManager] STOPPED AudioSource on {audio.gameObject.name}");
            }
        }
        // Debug.Log($"[ConversationManager] Instantly stopped {stoppedCount} audio sources.");

        // Check if interruption is allowed and NPC was speaking
        if (!allowInterruption)
        {
            Debug.LogWarning("[ConversationManager] allowInterruption is DISABLED in settings! Enable it in the inspector.");
        }

        // if (!wasNPCSpeaking)
        // {
        //     Debug.Log("[ConversationManager] NPC wasn't marked as speaking (might be AI processing or TTS loading). Stopping anyway.");
        // }

        // Mark NPC as interrupted so it can cleanly abort its response
        npcVoiceSystem.MarkAsInterrupted();

        // Stop NPC's coroutines (TTS and API calls) regardless of state
        npcVoiceSystem.StopAllCoroutines();

        // Notify ConversationDynamics about the interruption ONLY if NPC was actually speaking
        // if (showDebugLogs)
        // {
        //     Debug.Log($"[ConversationManager] DEBUG: conversationDynamics = {(conversationDynamics != null ? "EXISTS" : "NULL")}, wasNPCSpeaking = {wasNPCSpeaking}");
        // }

        if (conversationDynamics != null && wasNPCSpeaking)
        {
            conversationDynamics.OnPlayerInterruption();

            // Record interruption in metrics tracker
            if (metricsTracker != null)
            {
                metricsTracker.RecordInterruption();
            }

            // if (showDebugLogs)
            // {
            //     Debug.Log("[ConversationManager] Counted as INTERRUPTION - NPC was speaking");
            // }
        }
        // else if (conversationDynamics != null && showDebugLogs)
        // {
        //     Debug.Log("[ConversationManager] NOT counted as interruption - NPC wasn't speaking");
        // }
        else if (conversationDynamics == null && showDebugLogs)
        {
            Debug.LogError("[ConversationManager] ConversationDynamics is NULL - interruptions cannot be tracked!");
        }

        // Update state to reflect interruption
        isNPCSpeaking = false;
        isWaitingForPlayer = true;
        lastRecognizedPhrase = "";
        timeSinceLastSpeech = 0f;

        // DO NOT call SetIgnoreRecognizedPhrases(false) here!
        // The player is still speaking, and if we reset hasHypothesisTriggered, we'll get duplicate OnSpeechDetected events
        // The interruption phrase will still be saved because OnDictationResult checks: (!ignoreRecognizedPhrases || hasHypothesisTriggered)

        // Debug.Log("[ConversationManager] Now listening to player's interruption...");
    }

    /// <summary>
    /// Event handler called when NPC audio actually starts playing
    /// </summary>
    private void HandleNPCAudioStarted()
    {
        isNPCSpeaking = true;
        // if (showDebugLogs)
        // {
        //     Debug.Log("[ConversationManager] *** NPC AUDIO STARTED *** - isNPCSpeaking = true");
        // }
    }

    /// <summary>
    /// Event handler called when NPC audio finishes playing
    /// </summary>
    private void HandleNPCAudioEnded()
    {
        isNPCSpeaking = false;
        // if (showDebugLogs)
        // {
        //     Debug.Log("[ConversationManager] *** NPC AUDIO ENDED *** - isNPCSpeaking = false");
        // }
    }

    /// <summary>
    /// Start a new conversation with the NPC greeting
    /// </summary>
    public void StartConversation()
    {
        if (isConversationActive)
        {
            // if (showDebugLogs) Debug.Log("[ConversationManager] Conversation already active.");
            return;
        }

        isConversationActive = true;

        // Clear conversation log and add header
        conversationLog.Clear();
        conversationLog.AppendLine("=== CONVERSATION START ===");
        conversationLog.AppendLine($"Time: {System.DateTime.Now:HH:mm:ss}");
        conversationLog.AppendLine("==========================\n");

        if (showDebugLogs) Debug.Log("[ConversationManager] Starting conversation...");

        // Reset timer
        conversationTimer = 0f;
        timerStarted = false;
        hasPlayerRespondedOnce = false;

        // Start metrics tracking
        if (metricsTracker != null)
        {
            metricsTracker.StartTracking();
            if (showDebugLogs) Debug.Log("[ConversationManager] Metrics tracking started");
        }

        // Start timer immediately if not waiting for first response
        if (!startTimerOnFirstResponse && conversationDuration > 0)
        {
            timerStarted = true;
            if (showDebugLogs) Debug.Log($"[ConversationManager] Timer started - conversation will end in {conversationDuration}s");
        }

        // NPC greets the player first (without AI processing)
        StartCoroutine(NPCGreet());
    }

    /// <summary>
    /// NPC speaks the opening greeting (no AI processing)
    /// </summary>
    private IEnumerator NPCGreet()
    {
        // SET GREETING FLAG FIRST - This prevents ANY interruption handling from stopping the greeting audio
        isPlayingGreeting = true;
        if (showDebugLogs) Debug.Log("[ConversationManager] *** GREETING FLAG SET - INTERRUPTIONS BLOCKED ***");

        // Reset NPC's interrupted flag to ensure greeting plays fully
        if (npcVoiceSystem != null)
        {
            npcVoiceSystem.ResetInterruptedFlag();
            if (showDebugLogs) Debug.Log("[ConversationManager] Reset NPCVoiceSystem interrupted flag for greeting.");
        }

        // Note: Microphone is NOT started yet (AutoStartListening = false in VoiceCapture)
        // This prevents ANY possibility of interruption during greeting
        // We'll start it manually after greeting completes

        // REMOVED: isNPCSpeaking = true;
        // Now controlled by OnAudioStarted/OnAudioEnded events

        if (showDebugLogs) Debug.Log($"[ConversationManager] NPC greeting: {npcGreeting}");

        // Speak the greeting with TTS (no AI processing)
        if (npcVoiceSystem != null)
        {
            // Log to conversation history
            conversationLog.AppendLine($"NPC: {npcGreeting}\n");
            Debug.Log(conversationLog.ToString());

            // Use TTS for the greeting
            // isNPCSpeaking will be set to true by OnAudioStarted event when audio actually plays
            yield return StartCoroutine(npcVoiceSystem.TextToSpeech(npcGreeting));
        }

        // REMOVED: isNPCSpeaking cleanup logic
        // Now handled by OnAudioEnded event

        // Check if we were interrupted during greeting
        if (!isNPCSpeaking && isWaitingForPlayer)
        {
            // We were interrupted, exit early
            isPlayingGreeting = false; // Clear greeting flag even if interrupted
            if (showDebugLogs) Debug.Log("[ConversationManager] Greeting was interrupted - exiting early.");
            yield break;
        }

        // CLEAR GREETING FLAG - Greeting has completed successfully
        isPlayingGreeting = false;
        if (showDebugLogs) Debug.Log("[ConversationManager] *** GREETING FLAG CLEARED - INTERRUPTIONS NOW ALLOWED ***");

        if (showDebugLogs) Debug.Log($"[ConversationManager] NPC finished greeting. Waiting {micUnmuteDelay} seconds before starting microphone...");

        // Wait before starting mic to prevent picking up residual audio or echoes
        yield return new WaitForSeconds(micUnmuteDelay);

        // Subscribe to speech detection event for interruptions
        if (voiceCapture != null)
        {
            voiceCapture.OnSpeechDetected += HandleInstantInterruption;
            if (showDebugLogs) Debug.Log("[ConversationManager] Subscribed to OnSpeechDetected event for interruptions.");
        }

        // START the player's microphone for the FIRST time (it was never started before)
        if (voiceCapture != null)
        {
            voiceCapture.StartListening();
            voiceCapture.SetIgnoreRecognizedPhrases(false); // Enable phrase recognition
            if (showDebugLogs) Debug.Log("[ConversationManager] *** MICROPHONE STARTED FOR FIRST TIME - Now listening for player! ***");
        }

        if (showDebugLogs) Debug.Log("[ConversationManager] Waiting for player to speak...");

        // Now wait for player to respond
        isWaitingForPlayer = true;
    }

    /// <summary>
    /// Stop the current conversation (but keep game running, return NPC to idle)
    /// </summary>
    public void StopConversation()
    {
        if (showDebugLogs) Debug.Log("[ConversationManager] ========== STOPPING CONVERSATION ==========");

        // CRITICAL: Ensure game is NOT paused when stopping conversation
        Time.timeScale = 1f;
        if (showDebugLogs) Debug.Log("[ConversationManager] ✓ Time.timeScale = 1 (game NOT paused)");

        isConversationActive = false;
        isWaitingForPlayer = false;
        isNPCSpeaking = false;

        // Stop all NPC audio
        if (npcVoiceSystem != null)
        {
            npcVoiceSystem.StopAllCoroutines();
            AudioSource npcAudio = npcVoiceSystem.GetComponent<AudioSource>();
            if (npcAudio != null && npcAudio.isPlaying)
            {
                npcAudio.Stop();
                if (showDebugLogs) Debug.Log("[ConversationManager] NPC audio stopped");
            }
        }

        // Return NPC to idle animation
        NPCAnimationController animController = FindObjectOfType<NPCAnimationController>();
        if (animController != null)
        {
            animController.StopTalking();
            if (showDebugLogs) Debug.Log("[ConversationManager] NPC returned to idle animation");
        }

        // Stop voice capture
        if (voiceCapture != null)
        {
            voiceCapture.StopListening();
            if (showDebugLogs) Debug.Log("[ConversationManager] Voice capture stopped");
        }

        // Stop metrics tracking and display results in VR
        if (metricsTracker != null && metricsTracker.IsTracking())
        {
            metricsTracker.StopTracking();
            if (showDebugLogs) Debug.Log("[ConversationManager] Metrics tracking stopped - displaying VR graphs");
        }

        if (showDebugLogs) Debug.Log("[ConversationManager] ========== CONVERSATION ENDED - GAME STILL RUNNING ==========");
    }

    /// <summary>
    /// Manually trigger NPC response to a specific phrase (for testing)
    /// </summary>
    public void SendMessageToNPC(string message)
    {
        if (string.IsNullOrEmpty(message)) return;

        // Analyze player dialogue for nice/mean content (even for manual testing)
        if (conversationDynamics != null)
        {
            conversationDynamics.AnalyzePlayerDialogue(message);
            if (showDebugLogs) Debug.Log($"[ConversationManager] Analyzed manual message for sentiment: \"{message}\"");
        }

        StartCoroutine(NPCSpeak(message));
    }

    /// <summary>
    /// Check if player has said something new
    /// </summary>
    private void CheckForPlayerSpeech()
    {
        string latestPhrase = voiceCapture.GetLastPhrase();

        // Player said something new
        if (!string.IsNullOrEmpty(latestPhrase) && latestPhrase != lastRecognizedPhrase)
        {
            lastRecognizedPhrase = latestPhrase;
            timeSinceLastSpeech = 0f;

            // Start timer on first player response
            if (!hasPlayerRespondedOnce && startTimerOnFirstResponse && conversationDuration > 0)
            {
                hasPlayerRespondedOnce = true;
                timerStarted = true;
                conversationTimer = 0f;
                if (showDebugLogs) Debug.Log($"[ConversationManager] ⏱ Timer started! Conversation will end in {conversationDuration}s");
            }

            // Log to conversation history
            conversationLog.AppendLine($"You: {latestPhrase}\n");

            if (showDebugLogs) Debug.Log($"[ConversationManager] Player said: \"{latestPhrase}\"");
        }

        // Wait for responseDelay after last speech before sending to NPC
        if (!string.IsNullOrEmpty(lastRecognizedPhrase))
        {
            timeSinceLastSpeech += Time.deltaTime;

            if (timeSinceLastSpeech >= responseDelay)
            {
                // Player finished speaking, send to NPC
                isWaitingForPlayer = false;
                string phraseToSend = lastRecognizedPhrase;
                lastRecognizedPhrase = ""; // Clear so we don't send again
                timeSinceLastSpeech = 0f;

                // Analyze player dialogue for nice/mean content
                if (conversationDynamics != null)
                {
                    conversationDynamics.AnalyzePlayerDialogue(phraseToSend);
                    if (showDebugLogs) Debug.Log($"[ConversationManager] Analyzed player dialogue for sentiment: \"{phraseToSend}\"");
                }

                // Clear the voice capture buffer to prevent re-sending the same phrase
                if (voiceCapture != null)
                {
                    voiceCapture.ClearPhrases();
                    if (showDebugLogs) Debug.Log("[ConversationManager] Cleared voice capture buffer.");
                }

                StartCoroutine(NPCSpeak(phraseToSend));
            }
        }
    }

    /// <summary>
    /// NPC generates and speaks a response
    /// </summary>
    private IEnumerator NPCSpeak(string playerMessage)
    {
        // REMOVED: isNPCSpeaking = true;
        // Now controlled by OnAudioStarted/OnAudioEnded events to ensure it's only true when audio is ACTUALLY playing

        // If interruption is enabled, keep mic active and ignore recognized phrases (prevent echo)
        if (allowInterruption)
        {
            if (voiceCapture != null)
            {
                voiceCapture.SetIgnoreRecognizedPhrases(true); // Ignore NPC echo
                if (showDebugLogs) Debug.Log("[ConversationManager] Microphone active for interruption detection (ignoring recognized phrases to prevent echo).");
            }
        }
        else
        {
            // Otherwise, mute the microphone while NPC is speaking
            if (voiceCapture != null)
            {
                voiceCapture.StopListening();
                if (showDebugLogs) Debug.Log("[ConversationManager] Microphone muted - NPC is speaking.");
            }
        }

        if (showDebugLogs) Debug.Log("[ConversationManager] NPC is THINKING (not speaking yet)...");

        // Call NPC system to generate and speak response
        // isNPCSpeaking will be set to true by OnAudioStarted event when audio actually plays
        yield return StartCoroutine(npcVoiceSystem.NPCRespond(playerMessage));

        // Log NPC's response to conversation history
        string npcResponse = npcVoiceSystem.GetLastResponse();
        if (!string.IsNullOrEmpty(npcResponse))
        {
            conversationLog.AppendLine($"NPC: {npcResponse}\n");

            // Set context for voice capture to enable context-aware corrections
            if (voiceCapture != null)
            {
                voiceCapture.SetLastNPCMessage(npcResponse);
            }

            // Print the full conversation so far
            Debug.Log("=== CONVERSATION LOG ===");
            Debug.Log(conversationLog.ToString());
            Debug.Log("========================");
        }

        // REMOVED: isNPCSpeaking = false; cleanup
        // Now handled by OnAudioEnded event which fires when audio actually finishes

        // Check if we were interrupted during audio playback
        if (!isNPCSpeaking && isWaitingForPlayer)
        {
            // We were interrupted, exit early
            if (showDebugLogs) Debug.Log("[ConversationManager] NPCSpeak detected interruption - exiting early.");
            yield break;
        }

        if (showDebugLogs) Debug.Log($"[ConversationManager] NPC finished speaking. Waiting {micUnmuteDelay} seconds before unmuting mic...");

        // Wait before unmuting to prevent picking up residual audio or echoes
        yield return new WaitForSeconds(micUnmuteDelay);

        // Unmute the player's microphone and re-enable phrase recognition
        if (voiceCapture != null)
        {
            voiceCapture.StartListening();
            voiceCapture.SetIgnoreRecognizedPhrases(false); // Re-enable phrase recognition
            if (showDebugLogs) Debug.Log("[ConversationManager] Microphone unmuted - Listening for player.");
        }

        if (showDebugLogs) Debug.Log("[ConversationManager] Waiting for player to speak...");

        // Now wait for player to respond
        isWaitingForPlayer = true;
    }

    /// <summary>
    /// Check if NPC audio is currently playing
    /// </summary>
    private void UpdateNPCSpeakingState()
    {
        // Access the NPC's AudioSource to check if it's playing
        AudioSource npcAudio = npcVoiceSystem.GetComponent<AudioSource>();

        if (npcAudio != null && isNPCSpeaking)
        {
            // If audio stopped playing, NPC finished speaking
            if (!npcAudio.isPlaying)
            {
                // Give a small buffer before marking as finished
                // (in case there's a delay between API call and audio playback)
            }
        }
    }

    /// <summary>
    /// Get current conversation state for debugging
    /// </summary>
    public string GetConversationState()
    {
        if (!isConversationActive) return "Inactive";
        if (isNPCSpeaking) return "NPC Speaking";
        if (isWaitingForPlayer) return "Waiting for Player";
        return "Processing";
    }

    /// <summary>
    /// Print the full conversation log to console
    /// </summary>
    public void PrintConversationLog()
    {
        Debug.Log("=== FULL CONVERSATION LOG ===");
        Debug.Log(conversationLog.ToString());
        Debug.Log("=============================");
    }

    /// <summary>
    /// Save conversation log to file
    /// </summary>
    public void SaveConversationLog()
    {
        string path = System.IO.Path.Combine(UnityEngine.Application.persistentDataPath, $"conversation_{System.DateTime.Now:yyyy-MM-dd_HH-mm-ss}.txt");
        try
        {
            System.IO.File.WriteAllText(path, conversationLog.ToString());
            Debug.Log($"[ConversationManager] Saved conversation log to: {path}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[ConversationManager] Error saving conversation log: {e.Message}");
        }
    }

    // UI/Debug helper
    void OnGUI()
    {
        if (!showDebugLogs) return;

        // Position on RIGHT side to avoid overlap with other debug info
        GUILayout.BeginArea(new Rect(Screen.width - 360, 10, 350, 250));
        GUILayout.Box("=== Conversation Manager ===");
        GUILayout.Label($"Status: {GetConversationState()}");
        GUILayout.Label($"Active: {isConversationActive}");
        GUILayout.Label($"NPC Speaking: {isNPCSpeaking}");
        GUILayout.Label($"Waiting for Player: {isWaitingForPlayer}");

        // Show timer if active
        if (conversationDuration > 0)
        {
            if (timerStarted)
            {
                float timeRemaining = conversationDuration - conversationTimer;
                GUILayout.Label($"Time Remaining: {timeRemaining:F1}s");
            }
            else if (startTimerOnFirstResponse)
            {
                GUILayout.Label($"Timer: Waiting for first response");
            }
        }

        if (!isConversationActive && GUILayout.Button("Start Conversation"))
        {
            StartConversation();
        }

        if (isConversationActive && GUILayout.Button("Stop Conversation"))
        {
            StopConversation();
        }

        // Test buttons
        GUILayout.Space(10);
        GUILayout.Label("Quick Test Phrases:");
        if (GUILayout.Button("Test: Hello"))
        {
            SendMessageToNPC("Hello there!");
        }
        if (GUILayout.Button("Test: How are you?"))
        {
            SendMessageToNPC("How are you doing?");
        }

        // Conversation log buttons
        GUILayout.Space(10);
        GUILayout.Label("Conversation Log:");
        if (GUILayout.Button("Print Full Log"))
        {
            PrintConversationLog();
        }
        if (GUILayout.Button("Save Log to File"))
        {
            SaveConversationLog();
        }

        GUILayout.EndArea();
    }
}
