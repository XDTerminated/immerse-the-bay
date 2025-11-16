using UnityEngine;
using OpenBCI.Network.Streams;

/// <summary>
/// Monitors user's behavior during a date to dynamically adjust date's attitude
/// Tracks: stress levels, eye contact, conversation flow
/// Attitude: 0 = disinterested/bored, 0.5 = neutral, 1 = very interested/engaged
/// </summary>
public class DateDynamics : MonoBehaviour
{
    [Header("Required Components")]
    [SerializeField] private GaleaAuxStream galeaAuxStream;
    [SerializeField] private PPGMetricsStream ppgMetricsStream;
    [SerializeField] private NPCEyeContactTracker eyeContactTracker;

    [Header("Attitude Adjustment Settings")]
    [Tooltip("How much attitude improves when player is calm/relaxed (0-1)")]
    [SerializeField] private float attitudeIncreaseWhenCalm = 0.1f;

    [Tooltip("How much attitude decreases when player is very stressed (0-1)")]
    [SerializeField] private float attitudeDecreaseWhenStressed = 0.15f;

    [Tooltip("How much attitude improves with good eye contact (0-1)")]
    [SerializeField] private float attitudeIncreasePerGoodContact = 0.2f;

    [Tooltip("Stress threshold above which date becomes less interested (0-100%)")]
    [SerializeField] private float stressThreshold = 70f;

    [Header("Update Frequency")]
    [Tooltip("How often to update attitude based on metrics (seconds)")]
    [SerializeField] private float updateInterval = 5f;

    [Header("Niceness/Mood Settings")]
    [Tooltip("How much mood decreases per interruption (toward meaner, 0-1)")]
    [SerializeField] private float moodDecreasePerInterruption = 0.15f;

    [Tooltip("How much mood increases when player apologizes (0-1)")]
    [SerializeField] private float moodIncreasePerApology = 0.35f;

    [Tooltip("Time window after interruption to detect apologies (seconds)")]
    [SerializeField] private float apologyDetectionWindow = 10f;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    // Attitude state (romantic interest)
    private float currentAttitude = 0.7f;  // Start slightly positive (first date optimism)
    private float updateTimer = 0f;

    // Mood/Niceness state (how friendly/rude they are)
    private float currentMood = 0.7f;  // 0 = very mean/rude, 0.5 = neutral, 1 = very nice/friendly
    private int interruptionCount = 0;
    private float timeSinceLastInterruption = float.MaxValue;

    void Start()
    {
        // Auto-find components if not assigned
        if (galeaAuxStream == null)
        {
            galeaAuxStream = FindObjectOfType<GaleaAuxStream>();
        }

        if (ppgMetricsStream == null)
        {
            ppgMetricsStream = FindObjectOfType<PPGMetricsStream>();
        }

        if (eyeContactTracker == null)
        {
            eyeContactTracker = FindObjectOfType<NPCEyeContactTracker>();
        }

        if (showDebugLogs)
        {
            Debug.Log($"[DateDynamics] Initialized with starting attitude: {currentAttitude:F2} (70% interested)");
        }
    }

    void Update()
    {
        updateTimer += Time.deltaTime;
        timeSinceLastInterruption += Time.deltaTime;

        if (updateTimer >= updateInterval)
        {
            UpdateAttitude();
            updateTimer = 0f;
        }
    }

    /// <summary>
    /// Update date's attitude based on player's current state
    /// </summary>
    private void UpdateAttitude()
    {
        float stressLevel = GetCurrentStressLevel();
        float eyeContactQuality = GetEyeContactQuality();

        float attitudeChange = 0f;

        // Positive: Player is calm and comfortable
        if (stressLevel < 40f)
        {
            attitudeChange += attitudeIncreaseWhenCalm;
            if (showDebugLogs)
            {
                Debug.Log($"[DateDynamics] 😊 Player seems relaxed! Attitude ↑");
            }
        }

        // Negative: Player is very stressed
        if (stressLevel > stressThreshold)
        {
            attitudeChange -= attitudeDecreaseWhenStressed;
            if (showDebugLogs)
            {
                Debug.Log($"[DateDynamics] 😟 Player seems stressed... Attitude ↓");
            }
        }

        // Positive: Good eye contact
        if (eyeContactQuality > 60f)
        {
            attitudeChange += attitudeIncreasePerGoodContact;
            if (showDebugLogs)
            {
                Debug.Log($"[DateDynamics] 👁 Good eye contact! Attitude ↑");
            }
        }

        // Apply attitude change
        currentAttitude = Mathf.Clamp01(currentAttitude + attitudeChange);

        if (showDebugLogs && Mathf.Abs(attitudeChange) > 0.01f)
        {
            Debug.Log($"[DateDynamics] Attitude updated: {currentAttitude:F2} ({GetAttitudeDescription()})");
        }
    }

    /// <summary>
    /// Calculate current stress level (0-100%)
    /// </summary>
    private float GetCurrentStressLevel()
    {
        float heartRate = GetCurrentHeartRate();
        float edaValue = GetCurrentEDAValue();

        // Normalize heart rate (60-120 BPM → 0-100%)
        float normalizedHR = Mathf.Clamp01((heartRate - 60f) / 60f) * 100f;

        // Normalize EDA (1.0-5.0 μS → 0-100%)
        float normalizedEDA = Mathf.Clamp01((edaValue - 1f) / 4f) * 100f;

        // Combine: 60% heart rate, 40% EDA
        float stressPercent = (normalizedHR * 0.6f) + (normalizedEDA * 0.4f);

        return Mathf.Clamp(stressPercent, 0f, 100f);
    }

    /// <summary>
    /// Get current heart rate
    /// </summary>
    private float GetCurrentHeartRate()
    {
        if (ppgMetricsStream == null) return 75f;

        try
        {
            var hrData = ppgMetricsStream.GetHeartRateData();
            if (hrData != null && hrData.Length > 0)
            {
                return hrData[^1];
            }
        }
        catch
        {
            // Stream not available
        }

        return 75f;
    }

    /// <summary>
    /// Get current EDA value
    /// </summary>
    private float GetCurrentEDAValue()
    {
        if (galeaAuxStream == null) return 2.0f;

        try
        {
            var edaData = galeaAuxStream.GetEDAData();
            if (edaData != null && edaData.Length > 0)
            {
                return edaData[^1];
            }
        }
        catch
        {
            // Stream not available
        }

        return 2.0f;
    }

    /// <summary>
    /// Get eye contact quality (0-100%)
    /// </summary>
    private float GetEyeContactQuality()
    {
        // Placeholder - return random for now
        // In real implementation, would integrate with eye tracking
        return Random.Range(60f, 85f);
    }

    /// <summary>
    /// Get current attitude (0-1 scale)
    /// 0 = disinterested/bored, 0.5 = neutral, 1 = very interested
    /// </summary>
    public float GetCurrentAttitude()
    {
        return currentAttitude;
    }

    /// <summary>
    /// Manually adjust attitude (for special events)
    /// </summary>
    public void AdjustAttitude(float delta)
    {
        currentAttitude = Mathf.Clamp01(currentAttitude + delta);

        if (showDebugLogs)
        {
            Debug.Log($"[DateDynamics] Attitude manually adjusted: {currentAttitude:F2} ({GetAttitudeDescription()})");
        }
    }

    /// <summary>
    /// Set attitude directly
    /// </summary>
    public void SetAttitude(float attitude)
    {
        currentAttitude = Mathf.Clamp01(attitude);

        if (showDebugLogs)
        {
            Debug.Log($"[DateDynamics] Attitude set to: {currentAttitude:F2} ({GetAttitudeDescription()})");
        }
    }

    /// <summary>
    /// Get attitude as percentage (0-100%)
    /// </summary>
    public float GetAttitudePercentage()
    {
        return currentAttitude * 100f;
    }

    /// <summary>
    /// Get text description of current attitude
    /// </summary>
    public string GetAttitudeDescription()
    {
        if (currentAttitude < 0.2f) return "Very Bored";
        if (currentAttitude < 0.4f) return "Losing Interest";
        if (currentAttitude < 0.6f) return "Neutral";
        if (currentAttitude < 0.8f) return "Interested";
        return "Very Engaged";
    }

    /// <summary>
    /// Reset attitude to default
    /// </summary>
    public void ResetAttitude()
    {
        currentAttitude = 0.7f; // Optimistic start

        if (showDebugLogs)
        {
            Debug.Log("[DateDynamics] Attitude reset to default (70% - optimistic)");
        }
    }

    /// <summary>
    /// Call this when the player interrupts the date
    /// </summary>
    public void OnPlayerInterruption()
    {
        interruptionCount++;
        timeSinceLastInterruption = 0f;

        currentMood = Mathf.Max(0f, currentMood - moodDecreasePerInterruption);

        if (showDebugLogs)
        {
            Debug.Log($"[DateDynamics] Player INTERRUPTED date (count: {interruptionCount}) - Date becomes LESS FRIENDLY (mood: {currentMood:F2})");
        }
    }

    /// <summary>
    /// Analyze player dialogue for nice/mean content and adjust mood
    /// </summary>
    public void AnalyzePlayerDialogue(string playerMessage)
    {
        if (string.IsNullOrEmpty(playerMessage)) return;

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

        if (foundApology)
        {
            currentMood = Mathf.Clamp01(currentMood + moodIncreasePerApology);

            if (showDebugLogs)
            {
                Debug.Log($"[DateDynamics] Player APOLOGIZED - Date becomes FRIENDLIER (mood: {currentMood:F2})");
            }
            return;
        }

        // Check for rude phrases
        bool foundRudeness = false;
        float moodDecreaseAmount = 0f;

        string[] strongRudePhrases = {
            "shut up", "stupid", "idiot", "dumb", "hate you", "ugly", "annoying",
            "worthless", "loser", "pathetic", "useless", "disgusting", "gross"
        };

        string[] mildRudePhrases = {
            "whatever", "don't care", "boring", "lame", "who cares", "not interested",
            "stop talking", "be quiet", "yeah right"
        };

        // Check for nice phrases
        bool foundNiceness = false;
        float moodIncreaseAmount = 0f;

        string[] strongNicePhrases = {
            "thank you", "thanks", "appreciate", "you're amazing", "love", "wonderful",
            "fantastic", "excellent", "beautiful", "brilliant", "you're right", "i agree"
        };

        string[] mildNicePhrases = {
            "nice", "good", "okay", "sure", "interesting", "cool", "neat",
            "i see", "makes sense", "fair enough"
        };

        // Check for strong rude phrases
        foreach (string phrase in strongRudePhrases)
        {
            if (lowerMessage.Contains(phrase))
            {
                foundRudeness = true;
                moodDecreaseAmount = 0.2f;
                break;
            }
        }

        // Check for mild rude phrases
        if (!foundRudeness)
        {
            foreach (string phrase in mildRudePhrases)
            {
                if (lowerMessage.Contains(phrase))
                {
                    foundRudeness = true;
                    moodDecreaseAmount = 0.11f;
                    break;
                }
            }
        }

        // Check for strong nice phrases
        foreach (string phrase in strongNicePhrases)
        {
            if (lowerMessage.Contains(phrase))
            {
                foundNiceness = true;
                moodIncreaseAmount = 0.3f;
                break;
            }
        }

        // Check for mild nice phrases
        if (!foundNiceness)
        {
            foreach (string phrase in mildNicePhrases)
            {
                if (lowerMessage.Contains(phrase))
                {
                    foundNiceness = true;
                    moodIncreaseAmount = 0.15f;
                    break;
                }
            }
        }

        // Apply changes
        if (foundRudeness)
        {
            currentMood = Mathf.Max(0f, currentMood - moodDecreaseAmount);

            if (showDebugLogs)
            {
                Debug.Log($"[DateDynamics] Player said something RUDE: \"{playerMessage}\"");
                Debug.Log($"[DateDynamics] Mood decreased by {moodDecreaseAmount:F2} (now: {currentMood:F2})");
            }
        }

        if (foundNiceness)
        {
            currentMood = Mathf.Clamp01(currentMood + moodIncreaseAmount);

            if (showDebugLogs)
            {
                Debug.Log($"[DateDynamics] Player said something NICE: \"{playerMessage}\"");
                Debug.Log($"[DateDynamics] Mood increased by {moodIncreaseAmount:F2} (now: {currentMood:F2})");
            }
        }

        // Neutral dialogue slightly increases mood
        if (!foundRudeness && !foundNiceness)
        {
            float moodIncrease = 0.05f;
            currentMood = Mathf.Clamp01(currentMood + moodIncrease);

            if (showDebugLogs)
            {
                Debug.Log($"[DateDynamics] Neutral dialogue - mood increased slightly (now: {currentMood:F2})");
            }
        }
    }

    /// <summary>
    /// Get current mood (0-1 scale)
    /// 0 = very mean/rude, 0.5 = neutral, 1 = very nice/friendly
    /// </summary>
    public float GetCurrentMood()
    {
        return currentMood;
    }

    /// <summary>
    /// Get mood as percentage (0-100%)
    /// </summary>
    public float GetMoodPercentage()
    {
        return currentMood * 100f;
    }

    /// <summary>
    /// Get text description of current mood
    /// </summary>
    public string GetMoodDescription()
    {
        if (currentMood < 0.2f) return "Very Rude";
        if (currentMood < 0.4f) return "Annoyed";
        if (currentMood < 0.6f) return "Neutral";
        if (currentMood < 0.8f) return "Friendly";
        return "Very Sweet";
    }
}
