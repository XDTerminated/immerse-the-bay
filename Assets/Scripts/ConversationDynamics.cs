using UnityEngine;
using OpenBCI.Network.Streams;

// Monitors user's EDA (stress/arousal) levels and interruption behavior to dynamically
// adjust NPC conversation personality (supportive, challenging, or annoyed).
public class ConversationDynamics : MonoBehaviour
{
    [Header("Required Components")]
    [SerializeField] private GaleaAuxStream galeaAuxStream;
    [SerializeField] private NPCVoiceSystem npcVoiceSystem;
    [SerializeField] private ConversationManager conversationManager;

    [Header("EDA Monitoring Settings")]
    [Tooltip("Window size for calculating EDA baseline (in seconds)")]
    [SerializeField] private float edaBaselineWindow = 10f;

    [Tooltip("Spike threshold: How much above baseline to trigger supportive mode (multiplier)")]
    [SerializeField] private float edaSpikeThreshold = 1.5f;

    [Tooltip("How long EDA must stay consistent to trigger challenging mode (seconds)")]
    [SerializeField] private float edaConsistencyDuration = 15f;

    [Tooltip("Variance threshold for determining consistency (lower = more consistent)")]
    [SerializeField] private float edaConsistencyVariance = 0.1f;

    [Header("Personality Adjustment Settings")]
    [Tooltip("How much mood increases per EDA spike (toward nicer, 0-1)")]
    [SerializeField] private float moodIncreasePerSpike = 0.25f;

    [Tooltip("How much difficulty increases when EDA is consistent (0-1)")]
    [SerializeField] private float difficultyIncreasePerConsistency = 0.15f;

    [Tooltip("How much mood decreases per interruption (toward meaner, 0-1)")]
    [SerializeField] private float moodDecreasePerInterruption = 0.15f;

    [Tooltip("How much mood increases when player apologizes after interrupting (0-1)")]
    [SerializeField] private float moodIncreasePerApology = 0.35f;

    [Tooltip("Time window after interruption to detect apologies (seconds)")]
    [SerializeField] private float apologyDetectionWindow = 10f;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    // EDA tracking
    private float edaBaseline = 0f;
    private float lastEDAValue = 0f;
    private float consistencyTimer = 0f;
    private float baselineUpdateTimer = 0f;

    // Personality state
    private float currentMood = 0.5f;        // 0 = very mean/rude, 0.5 = neutral, 1 = very nice/friendly
    private float currentDifficulty = 0f;    // 0 = easy questions, 1 = challenging questions

    // Interruption tracking
    private int interruptionCount = 0;
    private float timeSinceLastInterruption = float.MaxValue;

    void Start()
    {
        // Auto-find components if not assigned
        if (galeaAuxStream == null)
        {
            galeaAuxStream = FindObjectOfType<GaleaAuxStream>();
            if (galeaAuxStream == null && showDebugLogs)
            {
                Debug.LogWarning("[ConversationDynamics] GaleaAuxStream not found - EDA monitoring disabled");
            }
        }

        if (npcVoiceSystem == null)
        {
            npcVoiceSystem = FindObjectOfType<NPCVoiceSystem>();
            if (npcVoiceSystem == null)
            {
                Debug.LogError("[ConversationDynamics] NPCVoiceSystem not found!");
            }
        }

        if (conversationManager == null)
        {
            conversationManager = FindObjectOfType<ConversationManager>();
        }

        // Initialize baseline
        if (galeaAuxStream != null)
        {
            var edaBuffer = galeaAuxStream.GetEDAData();
            if (edaBuffer != null && edaBuffer.Length > 0)
            {
                edaBaseline = edaBuffer[^1];
                lastEDAValue = edaBaseline;
            }
        }

        if (showDebugLogs)
        {
            Debug.Log($"[ConversationDynamics] Initialized with baseline EDA: {edaBaseline:F2}");
        }
    }

    void Update()
    {
        // Monitor EDA if available
        if (galeaAuxStream != null)
        {
            MonitorEDA();
        }

        // Gradually decay personality modifiers toward neutral
        DecayPersonality();

        // Update timers
        baselineUpdateTimer += Time.deltaTime;
        timeSinceLastInterruption += Time.deltaTime;
    }

    /// <summary>
    /// Monitor EDA data and adjust NPC personality
    /// </summary>
    private void MonitorEDA()
    {
        var edaBuffer = galeaAuxStream.GetEDAData();
        if (edaBuffer == null || edaBuffer.Length == 0) return;

        float currentEDA = edaBuffer[^1];

        // Update baseline periodically (rolling average)
        if (baselineUpdateTimer >= edaBaselineWindow)
        {
            edaBaseline = Mathf.Lerp(edaBaseline, currentEDA, 0.1f);
            baselineUpdateTimer = 0f;
        }

        // Check for EDA spike (stress/arousal increase)
        if (currentEDA > edaBaseline * edaSpikeThreshold)
        {
            OnEDASpike(currentEDA);
        }

        // Check for EDA consistency (low variance)
        float edaDelta = Mathf.Abs(currentEDA - lastEDAValue);
        if (edaDelta < edaConsistencyVariance)
        {
            consistencyTimer += Time.deltaTime;
            if (consistencyTimer >= edaConsistencyDuration)
            {
                OnEDAConsistency();
                consistencyTimer = 0f; // Reset after triggering
            }
        }
        else
        {
            consistencyTimer = 0f; // Reset if variance detected
        }

        lastEDAValue = currentEDA;
    }

    /// <summary>
    /// Called when EDA spikes (user is stressed/aroused)
    /// </summary>
    private void OnEDASpike(float edaValue)
    {
        currentMood = Mathf.Clamp01(currentMood + moodIncreasePerSpike);
        currentDifficulty = Mathf.Max(0f, currentDifficulty - moodIncreasePerSpike * 0.5f); // Reduce difficulty when stressed

        if (showDebugLogs)
        {
            Debug.Log($"[ConversationDynamics] EDA SPIKE detected ({edaValue:F2} vs baseline {edaBaseline:F2}) - NPC becomes MORE SUPPORTIVE (mood: {currentMood:F2})");
        }

        UpdateNPCPersonality();
    }

    /// <summary>
    /// Called when EDA stays consistent (user is calm/comfortable)
    /// </summary>
    private void OnEDAConsistency()
    {
        currentDifficulty = Mathf.Clamp01(currentDifficulty + difficultyIncreasePerConsistency);
        currentMood = Mathf.Max(0f, currentMood - difficultyIncreasePerConsistency * 0.3f); // Slightly reduce mood when comfortable (more challenging)

        if (showDebugLogs)
        {
            Debug.Log($"[ConversationDynamics] EDA CONSISTENCY detected - NPC asks HARDER QUESTIONS (difficulty: {currentDifficulty:F2})");
        }

        UpdateNPCPersonality();
    }

    /// <summary>
    /// Call this when the player interrupts the NPC
    /// </summary>
    public void OnPlayerInterruption()
    {
        interruptionCount++;
        timeSinceLastInterruption = 0f; // Reset timer for apology detection

        currentMood = Mathf.Max(0f, currentMood - moodDecreasePerInterruption); // Decrease mood (toward meaner)

        if (showDebugLogs)
        {
            Debug.Log($"[ConversationDynamics] Player INTERRUPTED NPC (count: {interruptionCount}) - NPC becomes MORE ANNOYED (mood: {currentMood:F2})");
        }

        UpdateNPCPersonality();
    }

    /// <summary>
    /// Analyze player dialogue for nice/mean content and adjust personality meters
    /// </summary>
    public void AnalyzePlayerDialogue(string playerMessage)
    {
        if (string.IsNullOrEmpty(playerMessage)) return;

        // Convert to lowercase for easier matching
        string lowerMessage = playerMessage.ToLower();

        // Check for apologies after interruptions
        bool foundApology = false;
        if (timeSinceLastInterruption <= apologyDetectionWindow)
        {
            string[] apologyPhrases = {
                "sorry", "my bad", "apologies", "apologize", "excuse me", "pardon",
                "didn't mean to", "my fault", "forgive me", "oops", "woops"
            };

            foreach (string phrase in apologyPhrases)
            {
                if (lowerMessage.Contains(phrase))
                {
                    foundApology = true;
                    break;
                }
            }
        }

        // If apology detected, boost mood significantly and reset interruption penalty
        if (foundApology)
        {
            currentMood = Mathf.Clamp01(currentMood + moodIncreasePerApology);

            if (showDebugLogs)
            {
                Debug.Log($"[ConversationDynamics] Player APOLOGIZED after interruption - NPC becomes NICER (mood: {currentMood:F2})");
            }

            UpdateNPCPersonality();
            return; // Don't process other sentiment if apology was detected
        }

        // Check for mean/rude/distasteful phrases
        bool foundRudeness = false;
        float moodDecreaseAmount = 0f;

        // Strong rude phrases (0.2 mood decrease - REBALANCED)
        string[] strongRudePhrases = {
            "shut up", "stupid", "idiot", "dumb", "hate you", "ugly", "annoying",
            "worthless", "loser", "pathetic", "useless", "disgusting", "gross",
            "moron", "fool", "jerk", "you suck", "go away", "leave me alone"
        };

        // Mild rude phrases (0.11 mood decrease - REBALANCED)
        string[] mildRudePhrases = {
            "whatever", "don't care", "boring", "lame", "who cares", "not interested",
            "stop talking", "be quiet", "enough", "yeah right", "as if"
        };

        // Check for nice/polite phrases
        bool foundNiceness = false;
        float moodIncreaseAmount = 0f;

        // Strong nice phrases (0.3 mood increase - REBALANCED)
        string[] strongNicePhrases = {
            "thank you", "thanks", "appreciate", "you're great", "love", "wonderful",
            "amazing", "awesome", "fantastic", "excellent", "beautiful", "brilliant",
            "you're right", "good point", "i agree", "please", "kind of you"
        };

        // Mild nice phrases (0.15 mood increase - REBALANCED)
        string[] mildNicePhrases = {
            "nice", "good", "okay", "sure", "interesting", "cool", "neat",
            "i see", "i understand", "makes sense", "fair enough", "alright"
        };

        // Check for strong rude phrases (0.2 mood decrease - REBALANCED)
        foreach (string phrase in strongRudePhrases)
        {
            if (lowerMessage.Contains(phrase))
            {
                foundRudeness = true;
                moodDecreaseAmount = Mathf.Max(moodDecreaseAmount, 0.2f);
                break;
            }
        }

        // Check for mild rude phrases if no strong ones found (0.11 mood decrease - REBALANCED)
        if (!foundRudeness)
        {
            foreach (string phrase in mildRudePhrases)
            {
                if (lowerMessage.Contains(phrase))
                {
                    foundRudeness = true;
                    moodDecreaseAmount = Mathf.Max(moodDecreaseAmount, 0.11f);
                    break;
                }
            }
        }

        // Check for strong nice phrases (0.3 mood increase - REBALANCED)
        foreach (string phrase in strongNicePhrases)
        {
            if (lowerMessage.Contains(phrase))
            {
                foundNiceness = true;
                moodIncreaseAmount = Mathf.Max(moodIncreaseAmount, 0.3f);
                break;
            }
        }

        // Check for mild nice phrases if no strong ones found (0.15 mood increase - REBALANCED)
        if (!foundNiceness)
        {
            foreach (string phrase in mildNicePhrases)
            {
                if (lowerMessage.Contains(phrase))
                {
                    foundNiceness = true;
                    moodIncreaseAmount = Mathf.Max(moodIncreaseAmount, 0.15f);
                    break;
                }
            }
        }

        // Apply the changes to personality meters
        bool personalityChanged = false;

        if (foundRudeness)
        {
            currentMood = Mathf.Max(0f, currentMood - moodDecreaseAmount); // Decrease mood (toward meaner)

            if (showDebugLogs)
            {
                Debug.Log($"[ConversationDynamics] Player said something RUDE/MEAN: \"{playerMessage}\"");
                Debug.Log($"[ConversationDynamics] Mood decreased by {moodDecreaseAmount:F2} (now: {currentMood:F2})");
            }
            personalityChanged = true;
        }

        if (foundNiceness)
        {
            currentMood = Mathf.Clamp01(currentMood + moodIncreaseAmount); // Increase mood (toward nicer)

            if (showDebugLogs)
            {
                Debug.Log($"[ConversationDynamics] Player said something NICE/POLITE: \"{playerMessage}\"");
                Debug.Log($"[ConversationDynamics] Mood increased by {moodIncreaseAmount:F2} (now: {currentMood:F2})");
            }
            personalityChanged = true;
        }

        // If neither rude nor nice, increase mood slightly (normal conversation makes AI nicer)
        if (!foundRudeness && !foundNiceness)
        {
            float moodIncrease = 0.05f; // Increased from 0.02 and now always goes up
            currentMood = Mathf.Clamp01(currentMood + moodIncrease); // Always increase mood

            if (showDebugLogs)
            {
                Debug.Log($"[ConversationDynamics] Neutral dialogue - mood increased by {moodIncrease:F2} (now: {currentMood:F2})");
            }
            personalityChanged = true;
        }

        // Update NPC personality if something changed
        if (personalityChanged)
        {
            UpdateNPCPersonality();
        }
    }

    /// <summary>
    /// Personality modifiers stay CONSTANT - they only change based on player behavior
    /// - Mood: Changes based on EDA spikes (increases), interruptions (decreases), and player sentiment
    /// - Difficulty: Only changes when EDA is consistent (increases) or player struggles (decreases)
    /// - Apologies: If player apologizes after interruption, mood increases significantly
    /// </summary>
    private void DecayPersonality()
    {
        // NO automatic decay - all personality traits persist until changed by player actions
        // This creates a more dynamic system where the NPC's mood is based on how well you're doing
    }

    /// <summary>
    /// Update NPC personality based on current modifiers
    /// </summary>
    private void UpdateNPCPersonality()
    {
        if (npcVoiceSystem != null)
        {
            npcVoiceSystem.SetPersonalityModifiers(currentMood, currentDifficulty);
        }
    }

    /// <summary>
    /// Get current personality state as a formatted string
    /// </summary>
    public string GetPersonalityState()
    {
        return $"Mood: {currentMood:F2} (0=mean, 0.5=neutral, 1=nice) | Difficulty: {currentDifficulty:F2} | Interruptions: {interruptionCount}";
    }

    /// <summary>
    /// Get current mood value (0-1 scale)
    /// 0 = very mean/rude, 0.5 = neutral, 1 = very nice/friendly
    /// </summary>
    public float GetCurrentMood()
    {
        return currentMood;
    }

    /// <summary>
    /// Reset all personality modifiers to neutral
    /// </summary>
    public void ResetPersonality()
    {
        currentMood = 0.5f; // Reset to neutral
        currentDifficulty = 0f;
        interruptionCount = 0;
        timeSinceLastInterruption = float.MaxValue;
        UpdateNPCPersonality();

        if (showDebugLogs)
        {
            Debug.Log("[ConversationDynamics] Personality reset to neutral");
        }
    }

    // Debug UI
    void OnGUI()
    {
        if (!showDebugLogs) return;

        GUILayout.BeginArea(new Rect(10, 220, 350, 180));
        GUILayout.Box("=== Conversation Dynamics ===");
        GUILayout.Label($"EDA: {lastEDAValue:F2} (Baseline: {edaBaseline:F2})");

        // Show mood with color indicator
        string moodText = $"Mood: {currentMood:F2} ";
        if (currentMood >= 0.75f) moodText += "(Very Nice)";
        else if (currentMood >= 0.6f) moodText += "(Friendly)";
        else if (currentMood >= 0.4f) moodText += "(Neutral)";
        else if (currentMood >= 0.25f) moodText += "(Annoyed)";
        else moodText += "(Very Rude)";
        GUILayout.Label(moodText);

        GUILayout.Label($"Difficulty: {currentDifficulty:F2}");
        GUILayout.Label($"Interruptions: {interruptionCount}");
        GUILayout.Label($"Time since interrupt: {timeSinceLastInterruption:F1}s");

        if (GUILayout.Button("Reset Personality"))
        {
            ResetPersonality();
        }

        GUILayout.EndArea();
    }
}
