using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Text;
using System;

public class NPCVoiceSystem : MonoBehaviour
{
    [Header("API Keys")]
    [SerializeField] private string groqApiKey = "YOUR_GROQ_API_KEY";
    [SerializeField] private string elevenLabsApiKey = "YOUR_ELEVENLABS_API_KEY";

    [Header("Voice Settings")]
    [SerializeField] private string voiceId = "JBFqnCBsd6RMkjVDRZzb"; // George voice (default)
    // Popular voice IDs:
    // "JBFqnCBsd6RMkjVDRZzb" - George (conversational male)
    // "21m00Tcm4TlvDq8ikWAM" - Rachel (female)
    // "pNInz6obpgDQGcFmaJgB" - Adam (male)
    // "EXAVITQu4vr4xnSDxMaL" - Bella (female)

    [Header("Model Settings")]
    [SerializeField] private string groqModel = "llama-3.3-70b-versatile";
    [SerializeField] private string elevenLabsModel = "eleven_multilingual_v2";

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;

    [Header("Debug Options")]
    [SerializeField] private bool skipTextToSpeech = false; // Set to true to skip TTS and just log text
    [SerializeField] private bool showApiErrors = true; // Set to true to see detailed API error messages

    [Header("API Retry Settings")]
    [Tooltip("Maximum number of retries for failed API calls")]
    [SerializeField] private int maxRetries = 10;
    [Tooltip("Base delay in seconds between retries (increases exponentially)")]
    [SerializeField] private float retryDelaySeconds = 2.0f;
    [Tooltip("Request timeout in seconds")]
    [SerializeField] private int requestTimeoutSeconds = 30;

    [Header("NPC Personality")]
    [SerializeField] private string npcName = "Alex";
    [SerializeField] private string npcPersonality = "relaxed person who goes with the flow of conversation";

    private string groqUrl = "https://api.groq.com/openai/v1/chat/completions";

    // Track if the current response was interrupted
    private bool wasInterrupted = false;

    // Track last AI response for conversation logging
    private string lastAiResponse = "";

    // Track last API error for debugging
    private string lastApiError = "";

    // Dynamic personality modifiers (set by ConversationDynamics)
    private float personalityMood = 0.5f;      // 0 = very mean/rude, 0.5 = neutral, 1 = very nice/friendly
    private float personalityDifficulty = 0f;  // 0 = easy questions, 1 = challenging questions

    // Events to notify when audio playback starts and ends
    public event System.Action OnAudioStarted;
    public event System.Action OnAudioEnded;

    void Start()
    {
        // Make sure we have an AudioSource
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        // Note: ConversationManager will call NPCRespond() to start the conversation
        // This prevents duplicate opening lines
    }

    /// <summary>
    /// Main function: NPC generates response and speaks it
    /// </summary>
    public IEnumerator NPCRespond(string playerMessage)
    {
        // Reset interruption flag at the start of each response
        wasInterrupted = false;

        Debug.Log($"Player: {playerMessage}");

        // Step 1: Get AI response from Groq (Llama 3.3 70B)
        string aiResponse = null;
        yield return StartCoroutine(GetGroqResponse(playerMessage, (response) => {
            aiResponse = response;
        }));

        // Check if we were interrupted during AI processing
        if (wasInterrupted)
        {
            Debug.Log("[NPCVoiceSystem] Interrupted during AI processing - aborting response");
            yield break;
        }

        if (string.IsNullOrEmpty(aiResponse))
        {
            // Log the error that caused the fallback
            if (!string.IsNullOrEmpty(lastApiError))
            {
                Debug.LogWarning($"[NPCVoiceSystem] Using fallback response due to error: {lastApiError}");
            }
            else
            {
                Debug.LogWarning("[NPCVoiceSystem] Using fallback response - Groq returned empty response");
            }

            // Use a natural fallback response that stays in character
            string[] fallbackResponses = {
                "Sorry, I lost my train of thought for a second there. What were you saying?",
                "Hmm, give me a sec... brain freeze! What did you just say?",
                "Oh wow, totally spaced out there. Can you repeat that?",
                "Sorry about that, got distracted for a moment. What was that again?"
            };
            aiResponse = fallbackResponses[UnityEngine.Random.Range(0, fallbackResponses.Length)];
        }

        // Store the response for conversation logging
        lastAiResponse = aiResponse;

        Debug.Log($"{npcName}: {aiResponse}");

        // Step 2: Convert text to speech with ElevenLabs
        if (!skipTextToSpeech)
        {
            yield return StartCoroutine(TextToSpeech(aiResponse));

            // Check if we were interrupted during TTS
            if (wasInterrupted)
            {
                Debug.Log("[NPCVoiceSystem] Interrupted during TTS - response incomplete");
                yield break;
            }
        }
        else
        {
            Debug.Log("[TTS Skipped] NPC would say: " + aiResponse);
        }
    }

    /// <summary>
    /// Call this when the NPC is interrupted to cleanly abort the current response
    /// </summary>
    public void MarkAsInterrupted()
    {
        wasInterrupted = true;

        // Stop audio if playing
        if (audioSource != null && audioSource.isPlaying)
        {
            audioSource.Stop();
            Debug.Log("[NPCVoiceSystem] Audio stopped due to interruption");

            // Fire OnAudioEnded event so animation controller knows to return to idle
            OnAudioEnded?.Invoke();
            Debug.Log("[NPCVoiceSystem] OnAudioEnded fired (interruption)");
        }

        Debug.Log("[NPCVoiceSystem] Marked as interrupted");
    }

    /// <summary>
    /// Reset the interrupted flag (used before greeting to ensure it plays fully)
    /// </summary>
    public void ResetInterruptedFlag()
    {
        wasInterrupted = false;
        Debug.Log("[NPCVoiceSystem] Reset interrupted flag");
    }

    /// <summary>
    /// Get the last AI response for conversation logging
    /// </summary>
    public string GetLastResponse()
    {
        return lastAiResponse;
    }

    /// <summary>
    /// Check if NPC is currently playing audio
    /// </summary>
    public bool IsPlayingAudio()
    {
        return audioSource != null && audioSource.isPlaying;
    }

    /// <summary>
    /// Set personality modifiers (called by ConversationDynamics)
    /// </summary>
    public void SetPersonalityModifiers(float mood, float difficulty)
    {
        personalityMood = Mathf.Clamp01(mood);
        personalityDifficulty = Mathf.Clamp01(difficulty);
    }

    /// <summary>
    /// Build personality context string based on current modifiers
    /// </summary>
    private string BuildPersonalityContext()
    {
        string context = "";

        // Mood scale: 0.0 = very mean/rude, 0.5 = neutral, 1.0 = very nice/friendly
        if (personalityMood >= 0.75f)
        {
            context += "You're being VERY supportive, encouraging, and kind. The person seems stressed or they've been polite, so be extra understanding and reassuring. ";
        }
        else if (personalityMood >= 0.6f)
        {
            context += "You're being somewhat friendly and supportive. ";
        }
        else if (personalityMood >= 0.4f)
        {
            context += "You're being neutral and conversational. ";
        }
        else if (personalityMood >= 0.25f)
        {
            context += "You're somewhat annoyed or irritated. Be a bit less friendly, maybe slightly sarcastic or impatient. ";
        }
        else
        {
            context += "You're VERY ANNOYED or IRRITATED. Be short, curt, passive-aggressive, or even a bit rude. Show your frustration clearly. ";
        }

        // Add difficulty/challenging questions
        if (personalityDifficulty > 0.6f)
        {
            context += "The person seems comfortable, so ask them CHALLENGING or thought-provoking questions to keep them engaged. Push them to think deeper or get them out of their comfort zone. ";
        }
        else if (personalityDifficulty > 0.3f)
        {
            context += "Ask moderately interesting questions to keep the conversation engaging. ";
        }

        return context;
    }

    /// <summary>
    /// Escape special characters for JSON
    /// </summary>
    private string EscapeJson(string text)
    {
        return text.Replace("\\", "\\\\")
                   .Replace("\"", "\\\"")
                   .Replace("\n", "\\n")
                   .Replace("\r", "\\r")
                   .Replace("\t", "\\t");
    }

    /// <summary>
    /// Extract text from Groq/OpenAI JSON response manually
    /// </summary>
    private string ExtractTextFromGroqResponse(string jsonResponse)
    {
        try
        {
            // OpenAI/Groq response format: {"choices":[{"message":{"content":"response here"}}]}

            // First check if there's a "choices" field
            if (!jsonResponse.Contains("\"choices\""))
            {
                return null;
            }

            // Look for "content": "..." in the message
            int contentIndex = jsonResponse.IndexOf("\"content\"");
            if (contentIndex == -1)
            {
                return null;
            }

            // Find the opening quote after "content":
            int startQuote = jsonResponse.IndexOf("\"", contentIndex + 9);
            if (startQuote == -1) return null;

            // Find the closing quote (accounting for escaped quotes)
            int endQuote = startQuote + 1;
            while (endQuote < jsonResponse.Length)
            {
                if (jsonResponse[endQuote] == '"' && jsonResponse[endQuote - 1] != '\\')
                {
                    break;
                }
                endQuote++;
            }

            if (endQuote >= jsonResponse.Length) return null;

            // Extract the text between quotes
            string extractedText = jsonResponse.Substring(startQuote + 1, endQuote - startQuote - 1);

            // Unescape JSON characters
            extractedText = extractedText.Replace("\\n", "\n")
                                        .Replace("\\r", "\r")
                                        .Replace("\\t", "\t")
                                        .Replace("\\\"", "\"")
                                        .Replace("\\\\", "\\");

            return extractedText;
        }
        catch (Exception e)
        {
            return null;
        }
    }

    /// <summary>
    /// Get response from Groq (Llama 3.3 70B) with retry logic
    /// </summary>
    private IEnumerator GetGroqResponse(string prompt, Action<string> callback)
    {
        // Clear previous error
        lastApiError = "";

        // Check if API key is set
        if (string.IsNullOrEmpty(groqApiKey) || groqApiKey == "YOUR_GROQ_API_KEY")
        {
            lastApiError = "API key not set";
            Debug.LogError("[Groq] API key not set! Please add your Groq API key in the Inspector.");
            callback?.Invoke(null);
            yield break;
        }

        // Build dynamic personality context
        string personalityContext = BuildPersonalityContext();

        // Create system message with NPC context + dynamic personality
        string systemPrompt = $"You are {npcName}, a {npcPersonality}. " +
                             personalityContext +
                             $"You're just talking casually. Follow what they're saying and respond naturally to it. " +
                             $"Don't ask questions unless it flows naturally from what they just said. " +
                             $"Respond in 1-2 short sentences. Be conversational and genuine, like texting a friend.";

        // Build OpenAI-compatible JSON request
        string jsonData = $@"{{
            ""model"": ""{groqModel}"",
            ""messages"": [
                {{""role"": ""system"", ""content"": ""{EscapeJson(systemPrompt)}""}},
                {{""role"": ""user"", ""content"": ""{EscapeJson(prompt)}""}}
            ],
            ""temperature"": 1,
            ""max_completion_tokens"": 1024,
            ""top_p"": 1,
            ""stream"": false
        }}";

        // Retry loop with exponential backoff
        int retryCount = 0;
        bool success = false;
        string extractedText = null;

        while (retryCount <= maxRetries && !success && !wasInterrupted)
        {
            using (UnityWebRequest request = new UnityWebRequest(groqUrl, "POST"))
            {
                byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
                request.uploadHandler = new UploadHandlerRaw(bodyRaw);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("Authorization", $"Bearer {groqApiKey}");
                request.timeout = requestTimeoutSeconds;

                yield return request.SendWebRequest();

                // Check if interrupted during API call
                if (wasInterrupted)
                {
                    Debug.Log("[Groq] Request interrupted - aborting");
                    yield break;
                }

                if (request.result == UnityWebRequest.Result.Success)
                {
                    try
                    {
                        // Parse response
                        string responseText = request.downloadHandler.text;
                        extractedText = ExtractTextFromGroqResponse(responseText);

                        if (!string.IsNullOrEmpty(extractedText))
                        {
                            success = true;
                        }
                        else
                        {
                            lastApiError = $"Empty response from Groq";
                            if (showApiErrors)
                            {
                                Debug.LogWarning($"[Groq] Empty response. Raw: {responseText}");
                            }
                        }
                    }
                    catch (Exception e)
                    {
                        lastApiError = $"Parse error: {e.Message}";
                        if (showApiErrors)
                        {
                            Debug.LogError($"[Groq] Parse error: {e.Message}");
                        }
                    }
                }
                else
                {
                    // Store the error for fallback logging
                    lastApiError = $"HTTP {request.responseCode}: {request.error}";

                    if (showApiErrors)
                    {
                        Debug.LogWarning($"[Groq] Failed (attempt {retryCount + 1}): {request.error} | Response Code: {request.responseCode}");
                        if (!string.IsNullOrEmpty(request.downloadHandler.text))
                        {
                            Debug.LogWarning($"[Groq] Response: {request.downloadHandler.text}");
                        }
                    }

                    // Always log critical errors with more specific messages
                    if (request.responseCode == 401)
                    {
                        lastApiError = "401 Unauthorized - Check API key";
                        Debug.LogError("[Groq] 401 Unauthorized - Check your API key is valid!");
                    }
                    else if (request.responseCode == 429)
                    {
                        lastApiError = "429 Rate Limited - Quota exceeded";
                        Debug.LogError("[Groq] 429 Rate Limited - You've exceeded the API quota. Wait a few minutes.");
                    }
                    else if (request.responseCode == 0)
                    {
                        lastApiError = "No response - Check internet connection";
                        Debug.LogError("[Groq] No response - Check your internet connection or firewall settings.");
                    }
                }
            }

            // If not successful and we have retries left, wait before trying again
            if (!success && !wasInterrupted)
            {
                retryCount++;
                if (retryCount <= maxRetries)
                {
                    // Exponential backoff: 2s, 4s, 8s, 16s, etc.
                    float delay = retryDelaySeconds * Mathf.Pow(2, retryCount - 1);
                    Debug.Log($"[Groq] Retry {retryCount}/{maxRetries} in {delay}s...");
                    yield return new WaitForSeconds(delay);
                }
            }
        }

        // Final callback
        if (success && !string.IsNullOrEmpty(extractedText))
        {
            callback?.Invoke(extractedText);
        }
        else
        {
            // Failed after all retries - fallback will handle this
            Debug.LogError($"[Groq] FAILED after {retryCount} retries. Last error: {lastApiError}");
            callback?.Invoke(null);
        }
    }

    /// <summary>
    /// Convert text to speech using ElevenLabs (2025 API) with retry logic
    /// </summary>
    public IEnumerator TextToSpeech(string text)
    {
        // Check if API key is set
        if (string.IsNullOrEmpty(elevenLabsApiKey) || elevenLabsApiKey == "YOUR_ELEVENLABS_API_KEY")
        {
            Debug.LogError("[ElevenLabs] API key not set! Please add your ElevenLabs API key in the Inspector.");
            yield break;
        }

        string url = $"https://api.elevenlabs.io/v1/text-to-speech/{voiceId}";

        // Create request body with current API format
        ElevenLabsRequest requestData = new ElevenLabsRequest
        {
            text = text,
            model_id = elevenLabsModel,
            voice_settings = new VoiceSettings
            {
                stability = 0.5f,
                similarity_boost = 0.75f,
                style = 0.0f,
                use_speaker_boost = true
            }
        };

        string jsonData = JsonUtility.ToJson(requestData);

        // Retry loop with exponential backoff
        int retryCount = 0;
        bool success = false;
        byte[] audioData = null;

        while (retryCount <= maxRetries && !success && !wasInterrupted)
        {
            using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
            {
                byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
                request.uploadHandler = new UploadHandlerRaw(bodyRaw);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("xi-api-key", elevenLabsApiKey);
                request.timeout = requestTimeoutSeconds;

                yield return request.SendWebRequest();

                // Check if interrupted during TTS request
                if (wasInterrupted)
                {
                    Debug.Log("[ElevenLabs] Request interrupted - aborting");
                    yield break;
                }

                if (request.result == UnityWebRequest.Result.Success)
                {
                    // Get audio data
                    audioData = request.downloadHandler.data;
                    success = true;
                }
                else if (showApiErrors)
                {
                    Debug.LogWarning($"[ElevenLabs] Failed (attempt {retryCount + 1}): {request.error} | Response Code: {request.responseCode}");
                    if (!string.IsNullOrEmpty(request.downloadHandler.text))
                    {
                        Debug.LogWarning($"[ElevenLabs] Response: {request.downloadHandler.text}");
                    }
                }
            }

            // If not successful and we have retries left, wait before trying again
            if (!success && !wasInterrupted)
            {
                retryCount++;
                if (retryCount <= maxRetries)
                {
                    // Exponential backoff: 2s, 4s, 8s, 16s, etc.
                    float delay = retryDelaySeconds * Mathf.Pow(2, retryCount - 1);
                    Debug.Log($"[ElevenLabs] Retry {retryCount}/{maxRetries} in {delay}s...");
                    yield return new WaitForSeconds(delay);
                }
            }
        }

        // If successful, load and play audio (but only if not interrupted)
        if (success && audioData != null && !wasInterrupted)
        {
            yield return StartCoroutine(LoadAudioClip(audioData));
        }
        else if (!success)
        {
            Debug.LogError($"[ElevenLabs] FAILED after {retryCount} retries - audio will not play");
        }
    }

    /// <summary>
    /// Load audio data as AudioClip and play it
    /// </summary>
    private IEnumerator LoadAudioClip(byte[] audioData)
    {
        // Save to temporary file
        string tempPath = System.IO.Path.Combine(Application.temporaryCachePath, "npc_voice.mp3");
        System.IO.File.WriteAllBytes(tempPath, audioData);

        // Load as AudioClip
        using (UnityWebRequest www = UnityWebRequestMultimedia.GetAudioClip("file://" + tempPath, AudioType.MPEG))
        {
            yield return www.SendWebRequest();

            if (www.result == UnityWebRequest.Result.Success)
            {
                AudioClip clip = DownloadHandlerAudioClip.GetContent(www);
                audioSource.clip = clip;
                audioSource.Play();

                // Fire event when audio ACTUALLY starts playing
                OnAudioStarted?.Invoke();
                Debug.Log("Playing NPC voice... (OnAudioStarted event fired)");

                // Start coroutine to detect when audio finishes
                StartCoroutine(WaitForAudioToFinish(clip.length));
            }
            else
            {
                Debug.LogError($"Failed to load audio: {www.error}");
            }
        }
    }

    /// <summary>
    /// Wait for audio to finish playing, then fire OnAudioEnded event
    /// </summary>
    private IEnumerator WaitForAudioToFinish(float audioLength)
    {
        // Wait for the audio clip duration
        yield return new WaitForSeconds(audioLength);

        // Fire event when audio finishes
        OnAudioEnded?.Invoke();
        Debug.Log("NPC audio finished playing (OnAudioEnded event fired)");
    }

    // ===== DATA STRUCTURES FOR GROQ/OPENAI API =====
    // Note: We use manual JSON parsing, but these are here for reference

    [Serializable]
    public class GroqRequest
    {
        public string model;
        public Message[] messages;
        public float temperature;
        public int max_completion_tokens;
        public float top_p;
        public bool stream;
    }

    [Serializable]
    public class Message
    {
        public string role;  // "system", "user", or "assistant"
        public string content;
    }

    [Serializable]
    public class GroqResponse
    {
        public Choice[] choices;
        public Usage usage;
    }

    [Serializable]
    public class Choice
    {
        public Message message;
        public string finish_reason;
        public int index;
    }

    [Serializable]
    public class Usage
    {
        public int prompt_tokens;
        public int completion_tokens;
        public int total_tokens;
    }

    // ===== DATA STRUCTURES FOR ELEVENLABS (2025) =====

    [Serializable]
    public class ElevenLabsRequest
    {
        public string text;
        public string model_id;
        public VoiceSettings voice_settings;
    }

    [Serializable]
    public class VoiceSettings
    {
        public float stability;
        public float similarity_boost;
        public float style;
        public bool use_speaker_boost;
    }
}
