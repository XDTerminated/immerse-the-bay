using UnityEngine;

/// <summary>
/// Controls NPC animations during a date scenario
/// Handles different emotional states: talking, listening, interested, nervous, laughing
/// Appropriate for casual dating small talk - nothing sexual or suggestive
/// </summary>
[RequireComponent(typeof(Animator))]
public class DateAnimationController : MonoBehaviour
{
    [Header("Required Components")]
    [SerializeField] private NPCVoiceSystem npcVoiceSystem;
    [SerializeField] private Animator animator;

    [Header("Animation Parameters")]
    [Tooltip("Bool: Is the date currently talking")]
    [SerializeField] private string talkingParameterName = "IsTalking";

    [Tooltip("Bool: Is the date actively listening and engaged")]
    [SerializeField] private string listeningParameterName = "IsListening";

    [Tooltip("Bool: Is the date showing romantic interest (smiling, eye contact)")]
    [SerializeField] private string interestedParameterName = "IsInterested";

    [Tooltip("Bool: Is the date nervous/shy (fidgeting, looking away)")]
    [SerializeField] private string nervousParameterName = "IsNervous";

    [Tooltip("Trigger: Date laughs at something funny")]
    [SerializeField] private string laughTriggerName = "Laugh";

    [Tooltip("Trigger: Date nods in agreement")]
    [SerializeField] private string nodTriggerName = "Nod";

    [Header("Behavior Settings")]
    [Tooltip("Chance (0-1) that the date will show interest during conversation")]
    [Range(0f, 1f)]
    [SerializeField] private float interestChance = 0.7f;

    [Tooltip("Chance (0-1) that the date will appear nervous at the start")]
    [Range(0f, 1f)]
    [SerializeField] private float initialNervousness = 0.5f;

    [Tooltip("Chance (0-1) that the date will laugh at appropriate moments")]
    [Range(0f, 1f)]
    [SerializeField] private float laughChance = 0.3f;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    // Internal state
    private bool isCurrentlyTalking = false;
    private bool isShowingInterest = false;
    private bool isNervous = false;

    void Start()
    {
        if (showDebugLogs)
        {
            Debug.Log("╔════════════════════════════════════════╗");
            Debug.Log("║  DateAnimationController Starting...  ║");
            Debug.Log("╚════════════════════════════════════════╝");
        }

        // Auto-find components if not assigned
        if (animator == null)
        {
            animator = GetComponent<Animator>();
            if (animator == null)
            {
                Debug.LogError("[DateAnimationController] ❌ No Animator component found!");
                enabled = false;
                return;
            }
        }

        if (showDebugLogs)
        {
            Debug.Log($"[DateAnimationController] ✓ Animator found: {animator.name}");

            // Check if animator has a controller assigned
            if (animator.runtimeAnimatorController == null)
            {
                Debug.LogError("[DateAnimationController] ❌ No Animator Controller assigned!");
                Debug.LogError("[DateAnimationController] → Assign an Animator Controller in Inspector");
            }
            else
            {
                Debug.Log($"[DateAnimationController] ✓ Animator Controller: {animator.runtimeAnimatorController.name}");
                VerifyAnimatorParameters();
            }
        }

        if (npcVoiceSystem == null)
        {
            npcVoiceSystem = FindObjectOfType<NPCVoiceSystem>();
            if (npcVoiceSystem == null)
            {
                Debug.LogError("[DateAnimationController] ❌ NPCVoiceSystem not found in scene!");
                enabled = false;
                return;
            }
        }

        if (showDebugLogs)
        {
            Debug.Log($"[DateAnimationController] ✓ NPCVoiceSystem found: {npcVoiceSystem.name}");
        }

        // Subscribe to voice system events
        npcVoiceSystem.OnAudioStarted += HandleDateStartedTalking;
        npcVoiceSystem.OnAudioEnded += HandleDateStoppedTalking;

        // Set initial date state
        InitializeDateState();

        if (showDebugLogs)
        {
            Debug.Log("╔════════════════════════════════════════╗");
            Debug.Log("║  ✓ DateAnimationController Ready      ║");
            Debug.Log($"║  Initial Interest: {(isShowingInterest ? "YES" : "NO")}");
            Debug.Log($"║  Initial Nervousness: {(isNervous ? "YES" : "NO")}");
            Debug.Log("╚════════════════════════════════════════╝");
        }
    }

    void OnDestroy()
    {
        // Unsubscribe from events to prevent memory leaks
        if (npcVoiceSystem != null)
        {
            npcVoiceSystem.OnAudioStarted -= HandleDateStartedTalking;
            npcVoiceSystem.OnAudioEnded -= HandleDateStoppedTalking;
        }
    }

    /// <summary>
    /// Verify that the animator has all required parameters
    /// </summary>
    private void VerifyAnimatorParameters()
    {
        string[] requiredParams = { talkingParameterName, listeningParameterName,
                                   interestedParameterName, nervousParameterName };
        string[] requiredTriggers = { laughTriggerName, nodTriggerName };

        foreach (var paramName in requiredParams)
        {
            bool found = false;
            foreach (var param in animator.parameters)
            {
                if (param.name == paramName)
                {
                    found = true;
                    if (showDebugLogs)
                    {
                        Debug.Log($"[DateAnimationController] ✓ Found parameter '{paramName}' (type: {param.type})");
                    }
                    break;
                }
            }

            if (!found)
            {
                Debug.LogWarning($"[DateAnimationController] ⚠ Parameter '{paramName}' NOT FOUND in Animator!");
            }
        }

        foreach (var triggerName in requiredTriggers)
        {
            bool found = false;
            foreach (var param in animator.parameters)
            {
                if (param.name == triggerName)
                {
                    found = true;
                    if (showDebugLogs)
                    {
                        Debug.Log($"[DateAnimationController] ✓ Found trigger '{triggerName}'");
                    }
                    break;
                }
            }

            if (!found)
            {
                Debug.LogWarning($"[DateAnimationController] ⚠ Trigger '{triggerName}' NOT FOUND in Animator!");
            }
        }
    }

    /// <summary>
    /// Set initial emotional state for the date
    /// </summary>
    private void InitializeDateState()
    {
        // Randomly determine if date shows initial interest
        isShowingInterest = Random.value < interestChance;
        SetAnimatorBool(interestedParameterName, isShowingInterest);

        // Randomly determine if date is initially nervous
        isNervous = Random.value < initialNervousness;
        SetAnimatorBool(nervousParameterName, isNervous);

        // Start in listening mode (player speaks first)
        SetAnimatorBool(talkingParameterName, false);
        SetAnimatorBool(listeningParameterName, true);
    }

    /// <summary>
    /// Called when the date starts talking
    /// </summary>
    private void HandleDateStartedTalking()
    {
        isCurrentlyTalking = true;

        SetAnimatorBool(talkingParameterName, true);
        SetAnimatorBool(listeningParameterName, false);

        // Reduce nervousness slightly as conversation continues
        if (isNervous && Random.value < 0.3f)
        {
            isNervous = false;
            SetAnimatorBool(nervousParameterName, false);

            if (showDebugLogs)
            {
                Debug.Log("[DateAnimationController] 💗 Date is getting more comfortable!");
            }
        }

        // Increase interest if conversation is going well
        if (!isShowingInterest && Random.value < 0.4f)
        {
            isShowingInterest = true;
            SetAnimatorBool(interestedParameterName, true);

            if (showDebugLogs)
            {
                Debug.Log("[DateAnimationController] 😊 Date is showing more interest!");
            }
        }

        if (showDebugLogs)
        {
            Debug.Log("[DateAnimationController] 💬 Date started talking");
        }
    }

    /// <summary>
    /// Called when the date stops talking
    /// </summary>
    private void HandleDateStoppedTalking()
    {
        isCurrentlyTalking = false;

        SetAnimatorBool(talkingParameterName, false);
        SetAnimatorBool(listeningParameterName, true);

        // Occasional laugh after talking
        if (Random.value < laughChance)
        {
            TriggerLaugh();
        }

        // Occasional nod
        if (Random.value < 0.5f)
        {
            TriggerNod();
        }

        if (showDebugLogs)
        {
            Debug.Log("[DateAnimationController] 👂 Date is now listening");
        }
    }

    /// <summary>
    /// Trigger laugh animation (appropriate, friendly laugh)
    /// </summary>
    public void TriggerLaugh()
    {
        SetAnimatorTrigger(laughTriggerName);

        if (showDebugLogs)
        {
            Debug.Log("[DateAnimationController] 😄 Date laughs");
        }
    }

    /// <summary>
    /// Trigger nod animation (agreement/acknowledgment)
    /// </summary>
    public void TriggerNod()
    {
        SetAnimatorTrigger(nodTriggerName);

        if (showDebugLogs)
        {
            Debug.Log("[DateAnimationController] 👍 Date nods in agreement");
        }
    }

    /// <summary>
    /// Manually set if date is showing interest
    /// </summary>
    public void SetInterested(bool interested)
    {
        isShowingInterest = interested;
        SetAnimatorBool(interestedParameterName, interested);

        if (showDebugLogs)
        {
            Debug.Log($"[DateAnimationController] Interest level changed: {(interested ? "INTERESTED" : "NEUTRAL")}");
        }
    }

    /// <summary>
    /// Manually set if date is nervous
    /// </summary>
    public void SetNervous(bool nervous)
    {
        isNervous = nervous;
        SetAnimatorBool(nervousParameterName, nervous);

        if (showDebugLogs)
        {
            Debug.Log($"[DateAnimationController] Nervousness changed: {(nervous ? "NERVOUS" : "RELAXED")}");
        }
    }

    /// <summary>
    /// Helper method to set animator bool parameter
    /// </summary>
    private void SetAnimatorBool(string paramName, bool value)
    {
        if (animator != null && HasParameter(paramName))
        {
            animator.SetBool(paramName, value);
        }
    }

    /// <summary>
    /// Helper method to set animator trigger
    /// </summary>
    private void SetAnimatorTrigger(string triggerName)
    {
        if (animator != null && HasParameter(triggerName))
        {
            animator.SetTrigger(triggerName);
        }
    }

    /// <summary>
    /// Check if animator has a specific parameter
    /// </summary>
    private bool HasParameter(string paramName)
    {
        if (animator == null) return false;

        foreach (var param in animator.parameters)
        {
            if (param.name == paramName)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Get current emotional state info
    /// </summary>
    public string GetCurrentState()
    {
        string state = "";

        if (isCurrentlyTalking)
            state += "Talking | ";
        else
            state += "Listening | ";

        if (isShowingInterest)
            state += "Interested | ";

        if (isNervous)
            state += "Nervous | ";

        return state.TrimEnd(' ', '|');
    }

    /// <summary>
    /// Public getters for current state
    /// </summary>
    public bool IsTalking() { return isCurrentlyTalking; }
    public bool IsShowingInterest() { return isShowingInterest; }
    public bool IsNervous() { return isNervous; }
}
