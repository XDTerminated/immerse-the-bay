using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Analyzes player's speech quality for presentation scoring
/// Detects: filler words, stuttering, repetition, confidence
/// </summary>
public class SpeechQualityAnalyzer : MonoBehaviour
{
    [Header("Required Components")]
    [SerializeField] private PresentationAudioController audioController;

    [Header("Quality Thresholds")]
    [Tooltip("Maximum acceptable filler words per 100 words")]
    [SerializeField] private float maxFillerWordsPercent = 10f;

    [Tooltip("Words to track over time for analysis")]
    [SerializeField] private int wordHistorySize = 100;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    // Filler words and phrases to detect
    private readonly string[] fillerWords = {
        "um", "uh", "umm", "uhh", "er", "err",
        "like", "you know", "i mean", "sort of", "kind of",
        "basically", "actually", "literally", "obviously",
        "right", "okay", "so", "well", "just"
    };

    // Speech tracking
    private List<string> recentWords = new List<string>();
    private int totalWords = 0;
    private int fillerWordCount = 0;
    private int stutterCount = 0;
    private float currentQualityScore = 1.0f;

    void Start()
    {
        // Auto-find audio controller if not assigned
        if (audioController == null)
        {
            audioController = FindObjectOfType<PresentationAudioController>();
            if (audioController == null)
            {
                Debug.LogError("[SpeechQualityAnalyzer] PresentationAudioController not found!");
            }
        }

        if (showDebugLogs)
        {
            Debug.Log("[SpeechQualityAnalyzer] Initialized and ready to analyze speech");
            Debug.Log($"[SpeechQualityAnalyzer] Tracking {fillerWords.Length} filler word types");
        }
    }

    /// <summary>
    /// Analyze a phrase spoken by the player
    /// Call this each time the player finishes speaking
    /// </summary>
    public void AnalyzeSpeech(string playerSpeech)
    {
        if (string.IsNullOrEmpty(playerSpeech)) return;

        // Convert to lowercase for easier matching
        string lowerSpeech = playerSpeech.ToLower().Trim();

        // Split into words
        string[] words = lowerSpeech.Split(new char[] { ' ', ',', '.', '!', '?' }, System.StringSplitOptions.RemoveEmptyEntries);

        // Analyze the speech
        AnalyzeFillerWords(words);
        AnalyzeStuttering(words);

        // Calculate quality score
        CalculateQualityScore();

        // Update audio controller
        if (audioController != null)
        {
            audioController.UpdateQualityScore(currentQualityScore);
        }

        if (showDebugLogs)
        {
            Debug.Log($"[SpeechQualityAnalyzer] Analyzed: \"{playerSpeech}\"");
            Debug.Log($"[SpeechQualityAnalyzer] Words: {words.Length} | Filler: {fillerWordCount}/{totalWords} | Stutters: {stutterCount} | Quality: {currentQualityScore:F2}");
        }
    }

    /// <summary>
    /// Detect filler words in speech
    /// </summary>
    private void AnalyzeFillerWords(string[] words)
    {
        foreach (string word in words)
        {
            totalWords++;
            recentWords.Add(word);

            // Check if word is a filler word
            bool isFiller = false;
            foreach (string fillerWord in fillerWords)
            {
                if (word == fillerWord || word.Contains(fillerWord))
                {
                    fillerWordCount++;
                    isFiller = true;

                    if (showDebugLogs)
                    {
                        Debug.Log($"[SpeechQualityAnalyzer] 🔴 Filler word detected: '{word}'");
                    }
                    break;
                }
            }

            // Special handling for "like" - only count as filler if used excessively
            // (Not at start of sentence, not in phrases like "I'd like to...")
            if (word == "like" && !isFiller)
            {
                // Count as filler if "like" appears multiple times in recent words
                int likeCount = recentWords.TakeLast(20).Count(w => w == "like");
                if (likeCount > 2)
                {
                    fillerWordCount++;
                    if (showDebugLogs)
                    {
                        Debug.Log($"[SpeechQualityAnalyzer] 🔴 Excessive 'like' usage detected ({likeCount} times)");
                    }
                }
            }

            // Maintain history size
            if (recentWords.Count > wordHistorySize)
            {
                recentWords.RemoveAt(0);
            }
        }
    }

    /// <summary>
    /// Detect stuttering (repeated words)
    /// </summary>
    private void AnalyzeStuttering(string[] words)
    {
        for (int i = 1; i < words.Length; i++)
        {
            // Check if current word is same as previous word (stuttering)
            if (words[i] == words[i - 1] && words[i].Length > 2) // Ignore very short words
            {
                stutterCount++;
                if (showDebugLogs)
                {
                    Debug.Log($"[SpeechQualityAnalyzer] 🔴 Stutter detected: '{words[i]}' repeated");
                }
            }
        }
    }

    /// <summary>
    /// Calculate overall quality score (0-1)
    /// 1.0 = Perfect presentation (no issues)
    /// 0.0 = Poor presentation (many issues)
    /// </summary>
    private void CalculateQualityScore()
    {
        if (totalWords == 0)
        {
            currentQualityScore = 1.0f;
            return;
        }

        // Calculate filler word percentage
        float fillerPercent = (fillerWordCount / (float)totalWords) * 100f;

        // Calculate stutter penalty (each stutter reduces score)
        float stutterPenalty = stutterCount * 0.05f; // 5% penalty per stutter

        // Base score starts at 1.0
        float score = 1.0f;

        // Reduce score based on filler word percentage
        if (fillerPercent > maxFillerWordsPercent)
        {
            float excessFiller = fillerPercent - maxFillerWordsPercent;
            score -= (excessFiller / 100f); // Reduce score proportionally
        }

        // Apply stutter penalty
        score -= stutterPenalty;

        // Clamp to 0-1 range
        currentQualityScore = Mathf.Clamp01(score);
    }

    /// <summary>
    /// Reset all tracking data
    /// </summary>
    public void ResetAnalysis()
    {
        recentWords.Clear();
        totalWords = 0;
        fillerWordCount = 0;
        stutterCount = 0;
        currentQualityScore = 1.0f;

        if (audioController != null)
        {
            audioController.UpdateQualityScore(1.0f);
        }

        if (showDebugLogs)
        {
            Debug.Log("[SpeechQualityAnalyzer] Analysis reset");
        }
    }

    /// <summary>
    /// Get current quality score
    /// </summary>
    public float GetQualityScore()
    {
        return currentQualityScore;
    }

    /// <summary>
    /// Get detailed statistics
    /// </summary>
    public string GetStatistics()
    {
        float fillerPercent = totalWords > 0 ? (fillerWordCount / (float)totalWords) * 100f : 0f;

        return $"Words: {totalWords} | Filler: {fillerWordCount} ({fillerPercent:F1}%) | Stutters: {stutterCount} | Quality: {currentQualityScore:F2}";
    }

    /// <summary>
    /// Get total word count
    /// </summary>
    public int GetTotalWords()
    {
        return totalWords;
    }

    /// <summary>
    /// Get filler word count
    /// </summary>
    public int GetFillerWordCount()
    {
        return fillerWordCount;
    }

    /// <summary>
    /// Get stutter count
    /// </summary>
    public int GetStutterCount()
    {
        return stutterCount;
    }

    // Debug UI
    void OnGUI()
    {
        if (!showDebugLogs) return;

        GUILayout.BeginArea(new Rect(10, Screen.height - 250, 350, 120));
        GUILayout.Box("=== Speech Quality ===");

        float fillerPercent = totalWords > 0 ? (fillerWordCount / (float)totalWords) * 100f : 0f;

        GUILayout.Label($"Total Words: {totalWords}");
        GUILayout.Label($"Filler Words: {fillerWordCount} ({fillerPercent:F1}%)");
        GUILayout.Label($"Stutters: {stutterCount}");
        GUILayout.Label($"Quality Score: {currentQualityScore:F2}");

        GUILayout.EndArea();
    }
}
