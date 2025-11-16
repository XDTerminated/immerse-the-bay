using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Text;
using System;

/// <summary>
/// Voice system for dating scenario - generates AI responses for casual date small talk
/// Topics: hobbies, interests, experiences, movies, music, travel, etc. (NO coffee shop talk!)
/// </summary>
public class DateVoiceSystem : MonoBehaviour
{
    [Header("API Keys")]
    [SerializeField] private string groqApiKey = "YOUR_GROQ_API_KEY";
    [SerializeField] private string elevenLabsApiKey = "YOUR_ELEVENLABS_API_KEY";

    [Header("Voice Settings")]
    [SerializeField] private string voiceId = "21m00Tcm4TlvDq8ikWAM"; // Rachel voice (female, default for date)
    // Popular voice IDs:
    // "21m00Tcm4TlvDq8ikWAM" - Rachel (friendly female)
    // "EXAVITQu4vr4xnSDxMaL" - Bella (warm female)
    // "JBFqnCBsd6RMkjVDRZzb" - George (conversational male)
    // "pNInz6obpgDQGcFmaJgB" - Adam (male)

    [Header("Model Settings")]
    [SerializeField] private string groqModel = "llama-3.3-70b-versatile";
    [SerializeField] private string elevenLabsModel = "eleven_multilingual_v2";

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;

    [Header("Debug Options")]
    [SerializeField] private bool skipTextToSpeech = false;
    [SerializeField] private bool showApiErrors = true;

    [Header("API Retry Settings")]
    [SerializeField] private int maxRetries = 10;
    [SerializeField] private float retryDelaySeconds = 2.0f;
    [SerializeField] private int requestTimeoutSeconds = 30;

    [Header("Date Personality")]
    [SerializeField] private string dateName = "Emma";
    [SerializeField] private string datePersonality = "friendly and engaging person who's interested in getting to know you";

    private string groqUrl = "https://api.groq.com/openai/v1/chat/completions";

    // Track if the current response was interrupted
    private bool wasInterrupted = false;

    // Track last AI response for conversation logging
    private string lastAiResponse = "";

    // Track last API error for debugging
    private string lastApiError = "";

    // Dynamic personality modifiers (set by DateDynamics)
    private float dateAttitude = 0.7f;  // 0 = very bored/disinterested, 0.5 = neutral, 1 = very interested/engaged
    private float dateMood = 0.7f;      // 0 = very mean/rude, 0.5 = neutral, 1 = very nice/friendly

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
    }

    /// <summary>
    /// Main function: Date generates response and speaks it
    /// </summary>
    public IEnumerator DateRespond(string playerMessage)
    {
        // Reset interruption flag at the start of each response
        wasInterrupted = false;

        Debug.Log($"[Date] Player: {playerMessage}");

        // Step 1: Get AI response from Groq (Llama 3.3 70B)
        string aiResponse = null;
        yield return StartCoroutine(GetGroqResponse(playerMessage, (response) => {
            aiResponse = response;
        }));

        // Check if we were interrupted during AI processing
        if (wasInterrupted)
        {
            Debug.Log("[DateVoiceSystem] Interrupted during AI processing - aborting response");
            yield break;
        }

        if (string.IsNullOrEmpty(aiResponse))
        {
            // Use date-appropriate fallback responses
            string[] fallbackResponses = {
                "Sorry, what was that? I got a bit distracted for a second.",
                "Oh my gosh, totally spaced out there! Can you say that again?",
                "Hmm, brain freeze moment... what did you just say?",
                "Sorry! I was thinking about something else. Could you repeat that?"
            };
            aiResponse = fallbackResponses[UnityEngine.Random.Range(0, fallbackResponses.Length)];
        }

        // Store the response for conversation logging
        lastAiResponse = aiResponse;

        Debug.Log($"[Date] {dateName}: {aiResponse}");

        // Step 2: Convert text to speech with ElevenLabs
        if (!skipTextToSpeech)
        {
            yield return StartCoroutine(TextToSpeech(aiResponse));

            if (wasInterrupted)
            {
                Debug.Log("[DateVoiceSystem] Interrupted during TTS - response incomplete");
                yield break;
            }
        }
        else
        {
            Debug.Log("[TTS Skipped] Date would say: " + aiResponse);
        }
    }

    /// <summary>
    /// Call this when the date is interrupted to cleanly abort the current response
    /// </summary>
    public void MarkAsInterrupted()
    {
        wasInterrupted = true;

        // Stop audio if playing
        if (audioSource != null && audioSource.isPlaying)
        {
            audioSource.Stop();
            Debug.Log("[DateVoiceSystem] Audio stopped due to interruption");

            OnAudioEnded?.Invoke();
            Debug.Log("[DateVoiceSystem] OnAudioEnded fired (interruption)");
        }

        Debug.Log("[DateVoiceSystem] Marked as interrupted");
    }

    /// <summary>
    /// Reset the interrupted flag
    /// </summary>
    public void ResetInterruptedFlag()
    {
        wasInterrupted = false;
        Debug.Log("[DateVoiceSystem] Reset interrupted flag");
    }

    /// <summary>
    /// Get the last AI response for conversation logging
    /// </summary>
    public string GetLastResponse()
    {
        return lastAiResponse;
    }

    /// <summary>
    /// Check if date is currently playing audio
    /// </summary>
    public bool IsPlayingAudio()
    {
        return audioSource != null && audioSource.isPlaying;
    }

    /// <summary>
    /// Set date personality modifiers (called by DateDynamics)
    /// </summary>
    public void SetPersonalityModifiers(float attitude, float mood)
    {
        dateAttitude = Mathf.Clamp01(attitude);
        dateMood = Mathf.Clamp01(mood);
    }

    /// <summary>
    /// Set date attitude only (legacy method - prefer SetPersonalityModifiers)
    /// </summary>
    public void SetDateAttitude(float attitude)
    {
        dateAttitude = Mathf.Clamp01(attitude);
    }

    /// <summary>
    /// Build personality context string based on current date attitude and mood
    /// </summary>
    private string BuildAttitudeContext()
    {
        string context = "";

        // ATTITUDE (romantic interest): 0.0 = very bored/disinterested, 0.5 = neutral, 1.0 = very interested/engaged
        if (dateAttitude >= 0.8f)
        {
            context += "You're VERY interested and engaged in this date. Show genuine excitement, laugh at their jokes, lean in emotionally, and ask follow-up questions because you're really enjoying getting to know them. Be warm, flirty (appropriate), and enthusiastic. ";
        }
        else if (dateAttitude >= 0.6f)
        {
            context += "You're definitely interested in this date. Be friendly, engaged, and show you're having a good time. Ask questions to keep the conversation flowing. ";
        }
        else if (dateAttitude >= 0.4f)
        {
            context += "You're neutral - the date is going okay. Be polite and conversational, but not overly enthusiastic. ";
        }
        else if (dateAttitude >= 0.25f)
        {
            context += "You're starting to lose interest. Be polite but give shorter responses. Maybe check your phone mentally or seem a bit distracted. Show subtle signs of disengagement. ";
        }
        else
        {
            context += "You're BORED and not interested in this date. Give short, unenthusiastic responses. Be polite but clearly disengaged - maybe looking around the room, giving one-word answers, or not asking follow-up questions. ";
        }

        // MOOD (niceness/friendliness): 0.0 = very mean/rude, 0.5 = neutral, 1.0 = very nice/friendly
        if (dateMood >= 0.75f)
        {
            context += "You're being VERY sweet and friendly. Be warm, supportive, and kind. They've been nice to you, so show genuine warmth and appreciation. ";
        }
        else if (dateMood >= 0.6f)
        {
            context += "You're being friendly and pleasant. ";
        }
        else if (dateMood >= 0.4f)
        {
            context += "You're being neutral in tone - polite but not overly warm. ";
        }
        else if (dateMood >= 0.25f)
        {
            context += "You're being a bit snippy or short. They've been rude or interrupted you, so show some subtle irritation - maybe slightly sarcastic or impatient responses. ";
        }
        else
        {
            context += "You're being COLD and a bit rude. They've been very disrespectful, so be short, curt, and passive-aggressive. Show clear frustration. ";
        }

        // Add dating context - NO coffee shop talk!
        context += "This is a casual first date. Talk about: your interests, hobbies, favorite movies/shows, music, travel experiences, funny stories, what you do for fun, your job/studies, or anything else people discuss on dates. ";
        context += "DO NOT mention coffee shops, cafes, or baristas. This is NOT a coffee shop conversation. ";
        context += "Keep it appropriate - friendly and maybe slightly flirty if interested, but nothing sexual or overly suggestive. ";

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

            if (!jsonResponse.Contains("\"choices\""))
            {
                return null;
            }

            int contentIndex = jsonResponse.IndexOf("\"content\"");
            if (contentIndex == -1)
            {
                return null;
            }

            int startQuote = jsonResponse.IndexOf("\"", contentIndex + 9);
            if (startQuote == -1) return null;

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
            Debug.LogError("[DateVoiceSystem] Groq API key not set! Please add your Groq API key in the Inspector.");
            callback?.Invoke(null);
            yield break;
        }

        // Build dynamic attitude context
        string attitudeContext = BuildAttitudeContext();

        // Create system message for DATE conversation (NOT coffee shop!)
        string systemPrompt = $"You are {dateName}, a {datePersonality}. " +
                             attitudeContext +
                             $"You're on a casual date having small talk. Follow what they're saying and respond naturally to it. " +
                             $"Don't ask questions unless it flows naturally from what they just said. " +
                             $"Respond in 1-2 short sentences. Be conversational and genuine, like you're texting someone you're interested in getting to know.";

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

                if (wasInterrupted)
                {
                    Debug.Log("[DateVoiceSystem] Request interrupted - aborting");
                    yield break;
                }

                if (request.result == UnityWebRequest.Result.Success)
                {
                    try
                    {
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
                                Debug.LogWarning($"[DateVoiceSystem] Empty response. Raw: {responseText}");
                            }
                        }
                    }
                    catch (Exception e)
                    {
                        lastApiError = $"Parse error: {e.Message}";
                        if (showApiErrors)
                        {
                            Debug.LogError($"[DateVoiceSystem] Parse error: {e.Message}");
                        }
                    }
                }
                else
                {
                    lastApiError = $"HTTP {request.responseCode}: {request.error}";

                    if (showApiErrors)
                    {
                        Debug.LogWarning($"[DateVoiceSystem] Failed (attempt {retryCount + 1}): {request.error}");
                    }

                    if (request.responseCode == 401)
                    {
                        Debug.LogError("[DateVoiceSystem] 401 Unauthorized - Check your API key!");
                    }
                    else if (request.responseCode == 429)
                    {
                        Debug.LogError("[DateVoiceSystem] 429 Rate Limited - API quota exceeded.");
                    }
                }
            }

            if (!success && !wasInterrupted)
            {
                retryCount++;
                if (retryCount <= maxRetries)
                {
                    float delay = retryDelaySeconds * Mathf.Pow(2, retryCount - 1);
                    Debug.Log($"[DateVoiceSystem] Retry {retryCount}/{maxRetries} in {delay}s...");
                    yield return new WaitForSeconds(delay);
                }
            }
        }

        if (success && !string.IsNullOrEmpty(extractedText))
        {
            callback?.Invoke(extractedText);
        }
        else
        {
            Debug.LogError($"[DateVoiceSystem] FAILED after {retryCount} retries. Last error: {lastApiError}");
            callback?.Invoke(null);
        }
    }

    /// <summary>
    /// Convert text to speech using ElevenLabs (2025 API) with retry logic
    /// </summary>
    public IEnumerator TextToSpeech(string text)
    {
        if (string.IsNullOrEmpty(elevenLabsApiKey) || elevenLabsApiKey == "YOUR_ELEVENLABS_API_KEY")
        {
            Debug.LogError("[DateVoiceSystem] ElevenLabs API key not set!");
            yield break;
        }

        string url = $"https://api.elevenlabs.io/v1/text-to-speech/{voiceId}";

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

                if (wasInterrupted)
                {
                    Debug.Log("[DateVoiceSystem] TTS request interrupted - aborting");
                    yield break;
                }

                if (request.result == UnityWebRequest.Result.Success)
                {
                    audioData = request.downloadHandler.data;
                    success = true;
                }
                else if (showApiErrors)
                {
                    Debug.LogWarning($"[DateVoiceSystem] TTS Failed (attempt {retryCount + 1}): {request.error}");
                }
            }

            if (!success && !wasInterrupted)
            {
                retryCount++;
                if (retryCount <= maxRetries)
                {
                    float delay = retryDelaySeconds * Mathf.Pow(2, retryCount - 1);
                    Debug.Log($"[DateVoiceSystem] TTS Retry {retryCount}/{maxRetries} in {delay}s...");
                    yield return new WaitForSeconds(delay);
                }
            }
        }

        if (success && audioData != null && !wasInterrupted)
        {
            yield return StartCoroutine(LoadAudioClip(audioData));
        }
        else if (!success)
        {
            Debug.LogError($"[DateVoiceSystem] TTS FAILED after {retryCount} retries");
        }
    }

    /// <summary>
    /// Load audio data as AudioClip and play it
    /// </summary>
    private IEnumerator LoadAudioClip(byte[] audioData)
    {
        string tempPath = System.IO.Path.Combine(Application.temporaryCachePath, "date_voice.mp3");
        System.IO.File.WriteAllBytes(tempPath, audioData);

        using (UnityWebRequest www = UnityWebRequestMultimedia.GetAudioClip("file://" + tempPath, AudioType.MPEG))
        {
            yield return www.SendWebRequest();

            if (www.result == UnityWebRequest.Result.Success)
            {
                AudioClip clip = DownloadHandlerAudioClip.GetContent(www);
                audioSource.clip = clip;
                audioSource.Play();

                OnAudioStarted?.Invoke();
                Debug.Log("[DateVoiceSystem] Playing date voice... (OnAudioStarted event fired)");

                StartCoroutine(WaitForAudioToFinish(clip.length));
            }
            else
            {
                Debug.LogError($"[DateVoiceSystem] Failed to load audio: {www.error}");
            }
        }
    }

    /// <summary>
    /// Wait for audio to finish playing, then fire OnAudioEnded event
    /// </summary>
    private IEnumerator WaitForAudioToFinish(float audioLength)
    {
        yield return new WaitForSeconds(audioLength);

        OnAudioEnded?.Invoke();
        Debug.Log("[DateVoiceSystem] Date audio finished playing (OnAudioEnded event fired)");
    }

    // Data structures for APIs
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
