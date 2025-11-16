using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Windows.Speech;
using System.Linq;

// Captures user voice input and converts it to text using Windows Speech Recognition.
// Logs recognized phrases to console and can save them for conversation practice analysis.
public class VoiceCapture : MonoBehaviour
{
    [Header("Speech Recognition Settings")]
    [Tooltip("Enable to save all recognized speech to a list")]
    public bool SaveRecognizedSpeech = true;

    [Tooltip("Automatically start listening on game start (set to false if controlled by ConversationManager)")]
    public bool AutoStartListening = false;

    [Header("Timeout Settings")]
    [Tooltip("Auto-submit hypothesis if no final result after this many seconds")]
    [SerializeField] private float hypothesisTimeout = 3.0f;

    [Header("Debug Settings")]
    public bool ShowDebugLogs = true;

    // Stores all recognized phrases with their confidence levels
    private List<RecognizedPhrase> recognizedPhrases = new List<RecognizedPhrase>();
    private int lastProcessedPhraseIndex = 0; // Track which phrases have been processed

    // Windows Speech Recognition components
    private DictationRecognizer dictationRecognizer;
    private bool isListening = false;
    private bool shouldIgnoreInput = false; // Flag to ignore speech while NPC is talking
    private bool hasHypothesisTriggered = false; // Track if hypothesis already triggered interruption
    private bool ignoreRecognizedPhrases = false; // Flag to ignore final recognized phrases (to prevent echo)
    private string lastHypothesis = ""; // Store last hypothesis in case dictation times out before final result
    private bool receivedFinalResultThisSession = false; // Track if OnDictationResult fired during current session
    private float timeSinceLastHypothesis = 0f; // Track time since last hypothesis update
    private bool hasHypothesisWaiting = false; // Track if we have a hypothesis waiting to be submitted

    // Event to notify when speech is detected (for instant interruption)
    public event System.Action OnSpeechDetected;

    // Store last NPC message for context-aware phrase correction
    private string lastNPCMessage = "";

    // Struct to store phrase
    [System.Serializable]
    public struct RecognizedPhrase
    {
        public string text;
        public ConfidenceLevel confidence; // Stored for logging only, not used for filtering
        public string timestamp;

        public RecognizedPhrase(string text, ConfidenceLevel confidence)
        {
            this.text = text;
            this.confidence = confidence;
            this.timestamp = System.DateTime.Now.ToString("HH:mm:ss");
        }
    }

    void Start()
    {
        // Check if microphone devices are available
        if (Microphone.devices.Length == 0)
        {
            Debug.LogError("[VoiceCapture] No microphone devices found! Check Windows microphone settings.");
            return;
        }
        else
        {
            Debug.Log($"[VoiceCapture] Found {Microphone.devices.Length} microphone device(s):");
            for (int i = 0; i < Microphone.devices.Length; i++)
            {
                Debug.Log($"  {i}: {Microphone.devices[i]}");
            }
        }

        // Initialize the dictation recognizer
        InitializeDictationRecognizer();

        // Only auto-start if enabled (otherwise ConversationManager will start it after greeting)
        if (AutoStartListening)
        {
            StartListening();
        }
        else
        {
            if (ShowDebugLogs) Debug.Log("[VoiceCapture] AutoStartListening disabled - waiting for manual start.");
        }
    }

    void Update()
    {
        // Check if we have a hypothesis stuck in the "hearing" phase
        if (hasHypothesisWaiting && isListening)
        {
            timeSinceLastHypothesis += Time.deltaTime;

            // If 3 seconds passed without a final result, auto-submit the hypothesis
            if (timeSinceLastHypothesis >= hypothesisTimeout)
            {
                ForceSubmitHypothesis();
            }
        }
    }

    // Start the speech recognition
    public void StartListening()
    {
        if (!isListening)
        {
            // Recreate the dictation recognizer if it was disposed
            if (dictationRecognizer == null)
            {
                InitializeDictationRecognizer();
            }

            dictationRecognizer.Start();
            isListening = true;
            shouldIgnoreInput = false; // Accept input when we start listening

            // CRITICAL: Do NOT reset hasHypothesisTriggered here!
            // If we reset it, and the user is still speaking, we'll fire OnSpeechDetected multiple times
            // The flag should ONLY be reset when ConversationManager explicitly allows it via SetIgnoreRecognizedPhrases(true)
            // hasHypothesisTriggered = false; // REMOVED - causes duplicate interruption events

            lastHypothesis = ""; // Clear previous hypothesis
            receivedFinalResultThisSession = false; // Reset session tracking
            timeSinceLastHypothesis = 0f; // Reset timeout timer
            hasHypothesisWaiting = false; // Reset hypothesis waiting flag
            if (ShowDebugLogs) Debug.Log("[VoiceCapture] Started listening for speech...");
        }
    }

    // Stop the speech recognition
    public void StopListening()
    {
        if (isListening)
        {
            shouldIgnoreInput = true; // Ignore any buffered input

            // Completely stop and dispose the recognizer to prevent any buffered audio
            if (dictationRecognizer != null)
            {
                dictationRecognizer.DictationResult -= OnDictationResult;
                dictationRecognizer.DictationHypothesis -= OnDictationHypothesis;
                dictationRecognizer.DictationComplete -= OnDictationComplete;
                dictationRecognizer.DictationError -= OnDictationError;

                dictationRecognizer.Stop();
                dictationRecognizer.Dispose();
                dictationRecognizer = null;
            }

            isListening = false;
            if (ShowDebugLogs) Debug.Log("[VoiceCapture] Stopped listening and disposed recognizer.");
        }
    }

    // Initialize or reinitialize the dictation recognizer
    private void InitializeDictationRecognizer()
    {
        dictationRecognizer = new DictationRecognizer();

        // Subscribe to dictation events
        dictationRecognizer.DictationResult += OnDictationResult;
        dictationRecognizer.DictationHypothesis += OnDictationHypothesis;
        dictationRecognizer.DictationComplete += OnDictationComplete;
        dictationRecognizer.DictationError += OnDictationError;
    }

    // Called when a phrase is recognized
    private void OnDictationResult(string text, ConfidenceLevel confidence)
    {
        // Mark that we received a final result during this session
        receivedFinalResultThisSession = true;

        // Clear hypothesis timeout since we got a final result
        hasHypothesisWaiting = false;
        timeSinceLastHypothesis = 0f;

        // Check if we should ignore this (NPC is talking, likely echo)
        // BUT: If hasHypothesisTriggered is true, this means the player interrupted, so we MUST save this phrase
        if (ignoreRecognizedPhrases && !hasHypothesisTriggered)
        {
            if (ShowDebugLogs)
            {
                Debug.Log($"[VoiceCapture] Ignoring recognized phrase (NPC is speaking, likely echo): \"{text}\"");
            }
            return;
        }

        // Filter out common false positives from Windows Speech Recognition
        string lowerText = text.ToLower().Trim();
        string[] falsePositives = { "hey cortana", "cortana", "hey siri", "ok google", "alexa" };
        foreach (string falsePositive in falsePositives)
        {
            if (lowerText == falsePositive || lowerText.Contains(falsePositive))
            {
                if (ShowDebugLogs)
                {
                    Debug.Log($"[VoiceCapture] Ignoring false positive wake word in final result: \"{text}\"");
                }
                return; // Don't save wake words
            }
        }

        // Accept ALL speech regardless of confidence level
        Debug.Log($"[VoiceCapture] Recognized: \"{text}\" (Confidence: {confidence})");

        // Apply context-aware correction if needed
        string correctedText = ApplyContextCorrection(text);

        // Save to the phrase list (use corrected text)
        if (SaveRecognizedSpeech)
        {
            RecognizedPhrase phrase = new RecognizedPhrase(correctedText, confidence);
            recognizedPhrases.Add(phrase);

            if (ShowDebugLogs)
            {
                Debug.Log($"[VoiceCapture] Saved phrase #{recognizedPhrases.Count}: \"{correctedText}\"");
            }
        }
    }

    // Called while speech is being processed (partial results)
    private void OnDictationHypothesis(string text)
    {
        // CRITICAL: Ignore ALL buffered hypothesis events if we're not actively listening
        // This prevents race conditions where events fire after StopListening() was called
        if (!isListening)
        {
            if (ShowDebugLogs)
            {
                Debug.Log($"[VoiceCapture] Ignoring buffered hypothesis (not listening): \"{text}\"");
            }
            return;
        }

        if (ShowDebugLogs)
        {
            Debug.Log($"[VoiceCapture] Hearing: \"{text}\"");
        }

        // Store the hypothesis as a fallback in case session times out before final result
        if (!string.IsNullOrEmpty(text))
        {
            lastHypothesis = text;
            hasHypothesisWaiting = true; // Mark that we have a hypothesis waiting
            timeSinceLastHypothesis = 0f; // Reset timeout timer
        }

        // Check if we should ignore hypothesis events too (NPC is talking, likely echo)
        if (ignoreRecognizedPhrases)
        {
            if (ShowDebugLogs)
            {
                Debug.Log($"[VoiceCapture] Ignoring hypothesis (NPC is speaking, likely echo): \"{text}\"");
            }
            return;
        }

        // Filter out common false positives from Windows Speech Recognition
        string lowerText = text.ToLower().Trim();
        string[] falsePositives = { "hey cortana", "cortana", "hey siri", "ok google", "alexa" };
        foreach (string falsePositive in falsePositives)
        {
            if (lowerText == falsePositive || lowerText.Contains(falsePositive))
            {
                if (ShowDebugLogs)
                {
                    Debug.Log($"[VoiceCapture] Ignoring false positive wake word: \"{text}\"");
                }
                return; // Don't trigger interruption for wake words
            }
        }

        // IMMEDIATELY notify subscribers that speech was detected (for instant interruption)
        // Only trigger ONCE per listening session to avoid multiple interruptions
        // Require at least 2 characters to allow short interjections like "oh", "ah", "hi"
        if (!string.IsNullOrEmpty(text) && text.Length >= 2 && !hasHypothesisTriggered)
        {
            hasHypothesisTriggered = true; // Mark as triggered to prevent duplicates

            if (ShowDebugLogs)
            {
                Debug.Log($"[VoiceCapture] FIRING OnSpeechDetected event! (text: \"{text}\")");
            }

            // Fire event instantly - this happens IMMEDIATELY, no frame delay
            OnSpeechDetected?.Invoke();
        }
        else if (!string.IsNullOrEmpty(text) && text.Length < 2)
        {
            if (ShowDebugLogs)
            {
                Debug.Log($"[VoiceCapture] Ignoring single-character hypothesis (likely noise): \"{text}\"");
            }
        }

        // NOTE: We don't add hypothesis phrases to the list anymore
        // The event system handles interruption, and we'll use lastHypothesis as fallback for timeouts
    }

    // Called when dictation session completes
    private void OnDictationComplete(DictationCompletionCause cause)
    {
        if (ShowDebugLogs)
        {
            Debug.Log($"[VoiceCapture] Dictation completed: {cause}");
        }

        // Clear hypothesis timeout since session completed
        hasHypothesisWaiting = false;
        timeSinceLastHypothesis = 0f;

        // If we have a hypothesis but never got OnDictationResult, use the hypothesis as the final phrase
        // This happens when the session times out before full recognition
        // BUT: Check if interruption happened (hasHypothesisTriggered) - if so, save the hypothesis even if ignoreRecognizedPhrases is true
        if (!string.IsNullOrEmpty(lastHypothesis) && !receivedFinalResultThisSession && cause == DictationCompletionCause.Complete)
        {
            // Allow saving if either:
            // 1. We're not ignoring phrases (normal conversation)
            // 2. OR an interruption happened (hasHypothesisTriggered is true)
            if (!ignoreRecognizedPhrases || hasHypothesisTriggered)
            {
                // Filter out wake words even in hypothesis
                string lowerHypothesis = lastHypothesis.ToLower().Trim();
                string[] falsePositives = { "hey cortana", "cortana", "hey siri", "ok google", "alexa" };
                bool isWakeWord = false;
                foreach (string falsePositive in falsePositives)
                {
                    if (lowerHypothesis == falsePositive || lowerHypothesis.Contains(falsePositive))
                    {
                        isWakeWord = true;
                        if (ShowDebugLogs)
                        {
                            Debug.Log($"[VoiceCapture] Ignoring wake word in hypothesis: \"{lastHypothesis}\"");
                        }
                        break;
                    }
                }

                if (!isWakeWord)
                {
                    // Apply context correction to hypothesis too
                    string correctedText = ApplyContextCorrection(lastHypothesis);
                    RecognizedPhrase finalPhrase = new RecognizedPhrase(correctedText, ConfidenceLevel.Medium);
                    recognizedPhrases.Add(finalPhrase);

                    if (ShowDebugLogs)
                    {
                        Debug.Log($"[VoiceCapture] Session timed out - using hypothesis as final phrase: \"{correctedText}\"");
                    }
                }
            }
            else
            {
                if (ShowDebugLogs)
                {
                    Debug.Log($"[VoiceCapture] Ignoring hypothesis (NPC is speaking): \"{lastHypothesis}\"");
                }
            }
        }
        else if (ShowDebugLogs && receivedFinalResultThisSession)
        {
            Debug.Log($"[VoiceCapture] Session completed normally - received final result.");
        }

        // Mark as not listening since the session ended
        isListening = false;

        // Always restart the session automatically (unless we're intentionally muted)
        // This fixes the timeout issue by immediately starting a new listening session
        if (!shouldIgnoreInput)
        {
            if (ShowDebugLogs)
            {
                Debug.Log($"[VoiceCapture] Restarting dictation session (cause: {cause})...");
            }
            StartListening();
        }
    }

    // Called when an error occurs
    private void OnDictationError(string error, int hresult)
    {
        Debug.LogError($"[VoiceCapture] Error: {error} (HRESULT: {hresult})");
    }

    /// <summary>
    /// Force-submit the current hypothesis as a final phrase after timeout
    /// </summary>
    private void ForceSubmitHypothesis()
    {
        if (string.IsNullOrEmpty(lastHypothesis))
        {
            // No hypothesis to submit
            hasHypothesisWaiting = false;
            timeSinceLastHypothesis = 0f;
            return;
        }

        if (ShowDebugLogs)
        {
            Debug.Log($"[VoiceCapture] *** TIMEOUT - Auto-submitting hypothesis after {hypothesisTimeout}s: \"{lastHypothesis}\" ***");
        }

        // Filter out wake words
        string lowerHypothesis = lastHypothesis.ToLower().Trim();
        string[] falsePositives = { "hey cortana", "cortana", "hey siri", "ok google", "alexa" };
        bool isWakeWord = false;
        foreach (string falsePositive in falsePositives)
        {
            if (lowerHypothesis == falsePositive || lowerHypothesis.Contains(falsePositive))
            {
                isWakeWord = true;
                if (ShowDebugLogs)
                {
                    Debug.Log($"[VoiceCapture] Ignoring wake word in forced hypothesis: \"{lastHypothesis}\"");
                }
                break;
            }
        }

        // Only save if not a wake word and either not ignoring phrases OR we triggered an interruption
        if (!isWakeWord && (!ignoreRecognizedPhrases || hasHypothesisTriggered))
        {
            // Apply context correction
            string correctedText = ApplyContextCorrection(lastHypothesis);
            RecognizedPhrase finalPhrase = new RecognizedPhrase(correctedText, ConfidenceLevel.Medium);
            recognizedPhrases.Add(finalPhrase);

            if (ShowDebugLogs)
            {
                Debug.Log($"[VoiceCapture] Forced hypothesis saved as phrase #{recognizedPhrases.Count}: \"{correctedText}\"");
            }
        }
        else if (ShowDebugLogs)
        {
            Debug.Log($"[VoiceCapture] Forced hypothesis ignored (wake word or NPC speaking): \"{lastHypothesis}\"");
        }

        // Clear the hypothesis state
        hasHypothesisWaiting = false;
        timeSinceLastHypothesis = 0f;
        lastHypothesis = "";
    }


    // Get all recognized phrases
    public List<RecognizedPhrase> GetRecognizedPhrases()
    {
        return new List<RecognizedPhrase>(recognizedPhrases);
    }

    // Get the last recognized phrase
    public string GetLastPhrase()
    {
        if (recognizedPhrases.Count > 0)
        {
            return recognizedPhrases[recognizedPhrases.Count - 1].text;
        }
        return "";
    }

    // Save all recognized phrases to a text file
    public void SaveToFile(string filename = "conversation_log.txt")
    {
        string path = Application.persistentDataPath + "/" + filename;

        try
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine("=== Conversation Practice Log ===");
            sb.AppendLine($"Date: {System.DateTime.Now}");
            sb.AppendLine($"Total Phrases: {recognizedPhrases.Count}");
            sb.AppendLine("================================\n");

            foreach (var phrase in recognizedPhrases)
            {
                sb.AppendLine($"[{phrase.timestamp}] {phrase.text} (Confidence: {phrase.confidence})");
            }

            System.IO.File.WriteAllText(path, sb.ToString());
            Debug.Log($"[VoiceCapture] Saved conversation log to: {path}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[VoiceCapture] Error saving file: {e.Message}");
        }
    }

    // Clear all saved phrases
    public void ClearPhrases()
    {
        recognizedPhrases.Clear();
        // DO NOT reset hasHypothesisTriggered here - it should only be reset when NPC finishes speaking
        // If we reset it here, and the user is still speaking (or session is restarting), we'll get duplicate interruption events
        if (ShowDebugLogs) Debug.Log("[VoiceCapture] Cleared all recognized phrases.");
    }

    // Enable/disable ignoring recognized phrases (to prevent echo from NPC voice)
    public void SetIgnoreRecognizedPhrases(bool ignore)
    {
        ignoreRecognizedPhrases = ignore;

        // When re-enabling phrase recognition (NPC finished speaking), reset the hypothesis trigger flag
        // This allows the next interruption to work properly
        if (!ignore)
        {
            hasHypothesisTriggered = false;
            if (ShowDebugLogs) Debug.Log($"[VoiceCapture] Reset hasHypothesisTriggered for next interruption");
        }

        if (ShowDebugLogs) Debug.Log($"[VoiceCapture] IgnoreRecognizedPhrases = {ignore}");
    }

    // Set the last NPC message for context-aware correction
    public void SetLastNPCMessage(string npcMessage)
    {
        lastNPCMessage = npcMessage?.ToLower() ?? "";
        if (ShowDebugLogs) Debug.Log($"[VoiceCapture] Context set: \"{lastNPCMessage}\"");
    }

    // Apply context-aware corrections to incomplete phrases
    private string ApplyContextCorrection(string recognizedText)
    {
        if (string.IsNullOrEmpty(recognizedText) || string.IsNullOrEmpty(lastNPCMessage))
        {
            return recognizedText; // No correction possible
        }

        string lowerText = recognizedText.ToLower().Trim();

        // Pattern: "i like" or "i love" without the object
        if (lowerText.EndsWith(" like") || lowerText.EndsWith(" love") ||
            lowerText.EndsWith(" prefer") || lowerText.EndsWith(" want"))
        {
            // Extract options from NPC message (e.g., "dark or light", "coffee or tea")
            string[] options = ExtractOptionsFromQuestion(lastNPCMessage);

            if (options != null && options.Length > 0)
            {
                // Default to the first option mentioned (usually positive context)
                string suggestedOption = options[0];

                // Check if user's partial phrase sounds like any option
                foreach (string option in options)
                {
                    // Check phonetic similarity (first letter match is a good heuristic)
                    if (!string.IsNullOrEmpty(lowerText) && !string.IsNullOrEmpty(option) &&
                        lowerText.Length > 0 && option.Length > 0)
                    {
                        char lastChar = lowerText[lowerText.Length - 1];
                        char firstOptionChar = option[0];

                        // Simple phonetic matching - if the last word starts with similar sound
                        if (char.ToLower(lastChar) == char.ToLower(firstOptionChar) ||
                            lowerText.Contains(option.Substring(0, Math.Min(2, option.Length))))
                        {
                            suggestedOption = option;
                            break;
                        }
                    }
                }

                string correctedText = recognizedText + " " + suggestedOption;
                if (ShowDebugLogs)
                {
                    Debug.Log($"[VoiceCapture] Context correction: \"{recognizedText}\" → \"{correctedText}\"");
                }
                return correctedText;
            }
        }

        // Pattern: Single ambiguous word that might be an answer
        if (lowerText.Split(' ').Length == 1)
        {
            string[] options = ExtractOptionsFromQuestion(lastNPCMessage);
            if (options != null)
            {
                foreach (string option in options)
                {
                    // Check if the recognized word is similar to an option
                    if (option.StartsWith(lowerText, StringComparison.OrdinalIgnoreCase) ||
                        lowerText.StartsWith(option.Substring(0, Math.Min(2, option.Length)), StringComparison.OrdinalIgnoreCase))
                    {
                        string correctedText = option;
                        if (ShowDebugLogs)
                        {
                            Debug.Log($"[VoiceCapture] Context correction: \"{recognizedText}\" → \"{correctedText}\"");
                        }
                        return correctedText;
                    }
                }
            }
        }

        return recognizedText; // No correction applied
    }

    // Extract options from a question (e.g., "dark or light" → ["light", "dark"])
    private string[] ExtractOptionsFromQuestion(string question)
    {
        if (string.IsNullOrEmpty(question))
        {
            return null;
        }

        question = question.ToLower();

        // Look for "or" pattern
        if (question.Contains(" or "))
        {
            // Split by "or" and extract the options
            string[] parts = question.Split(new string[] { " or " }, StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length >= 2)
            {
                List<string> options = new List<string>();

                // Extract last word before "or"
                string firstPart = parts[0].Trim();
                string[] firstWords = firstPart.Split(' ');
                if (firstWords.Length > 0)
                {
                    options.Add(firstWords[firstWords.Length - 1].Trim('?', '.', ',', '!'));
                }

                // Extract first word after "or"
                string secondPart = parts[1].Trim();
                string[] secondWords = secondPart.Split(' ');
                if (secondWords.Length > 0)
                {
                    options.Add(secondWords[0].Trim('?', '.', ',', '!'));
                }

                return options.ToArray();
            }
        }

        return null;
    }

    // Print all phrases to console
    public void PrintAllPhrases()
    {
        Debug.Log("=== All Recognized Phrases ===");
        for (int i = 0; i < recognizedPhrases.Count; i++)
        {
            var phrase = recognizedPhrases[i];
            Debug.Log($"{i + 1}. [{phrase.timestamp}] \"{phrase.text}\" (Confidence: {phrase.confidence})");
        }
        Debug.Log($"Total: {recognizedPhrases.Count} phrases");
    }

    void OnDestroy()
    {
        // Clean up
        if (dictationRecognizer != null)
        {
            dictationRecognizer.DictationResult -= OnDictationResult;
            dictationRecognizer.DictationHypothesis -= OnDictationHypothesis;
            dictationRecognizer.DictationComplete -= OnDictationComplete;
            dictationRecognizer.DictationError -= OnDictationError;

            if (isListening)
            {
                dictationRecognizer.Stop();
            }

            dictationRecognizer.Dispose();
        }
    }

    void OnApplicationQuit()
    {
        // Optionally save on quit
        if (SaveRecognizedSpeech && recognizedPhrases.Count > 0)
        {
            SaveToFile($"conversation_log_{System.DateTime.Now:yyyy-MM-dd_HH-mm-ss}.txt");
        }
    }
}
