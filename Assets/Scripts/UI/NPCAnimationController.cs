using UnityEngine;

/// <summary>
/// Controls NPC animations based on whether the AI is currently speaking
/// </summary>
[RequireComponent(typeof(Animator))]
public class NPCAnimationController : MonoBehaviour
{
    [Header("Required Components")]
    [SerializeField] private NPCVoiceSystem npcVoiceSystem;
    [SerializeField] private Animator animator;

    [Header("Animation Parameters")]
    [Tooltip("Name of the bool parameter in the Animator that controls talking state")]
    [SerializeField] private string talkingParameterName = "IsTalking";

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    void Start()
    {
        // if (showDebugLogs)
        // {
        //     Debug.Log("╔════════════════════════════════════════╗");
        //     Debug.Log("║  NPCAnimationController Starting...   ║");
        //     Debug.Log("╚════════════════════════════════════════╝");
        // }

        // Auto-find components if not assigned
        if (animator == null)
        {
            animator = GetComponent<Animator>();
            if (animator == null)
            {
                Debug.LogError("[NPCAnimationController] ❌ No Animator component found!");
                enabled = false;
                return;
            }
        }

        if (showDebugLogs)
        {
            // Debug.Log($"[NPCAnimationController] ✓ Animator found: {animator.name}");

            // Check if animator has a controller assigned
            if (animator.runtimeAnimatorController == null)
            {
                Debug.LogError("[NPCAnimationController] ❌ No Animator Controller assigned to Animator component!");
                Debug.LogError("[NPCAnimationController] → Go to Inspector → Animator component → Assign Controller field");
            }
            else
            {
                // Debug.Log($"[NPCAnimationController] ✓ Animator Controller: {animator.runtimeAnimatorController.name}");

                // Check if the parameter exists
                bool hasParameter = false;
                foreach (var param in animator.parameters)
                {
                    if (param.name == talkingParameterName)
                    {
                        hasParameter = true;
                        // Debug.Log($"[NPCAnimationController] ✓ Found parameter '{talkingParameterName}' (type: {param.type})");
                        break;
                    }
                }

                if (!hasParameter)
                {
                    Debug.LogError($"[NPCAnimationController] ❌ Parameter '{talkingParameterName}' NOT FOUND in Animator!");
                    Debug.LogError("[NPCAnimationController] → Open Animator window → Parameters tab → Add Bool parameter named 'IsTalking'");
                }
            }
        }

        if (npcVoiceSystem == null)
        {
            npcVoiceSystem = FindObjectOfType<NPCVoiceSystem>();
            if (npcVoiceSystem == null)
            {
                Debug.LogError("[NPCAnimationController] ❌ NPCVoiceSystem not found in scene!");
                enabled = false;
                return;
            }
        }

        // if (showDebugLogs)
        // {
        //     Debug.Log($"[NPCAnimationController] ✓ NPCVoiceSystem found: {npcVoiceSystem.name}");
        // }

        // Subscribe to voice system events
        npcVoiceSystem.OnAudioStarted += HandleAudioStarted;
        npcVoiceSystem.OnAudioEnded += HandleAudioEnded;

        // Make sure we start in idle state
        SetTalkingState(false);

        // if (showDebugLogs)
        // {
        //     Debug.Log("╔════════════════════════════════════════╗");
        //     Debug.Log("║  ✓ NPCAnimationController Ready       ║");
        //     Debug.Log("║  Subscribed to voice system events    ║");
        //     Debug.Log("║  Waiting for AI to speak...           ║");
        //     Debug.Log("╚════════════════════════════════════════╝");
        // }
    }

    void OnDestroy()
    {
        // Unsubscribe from events to prevent memory leaks
        if (npcVoiceSystem != null)
        {
            npcVoiceSystem.OnAudioStarted -= HandleAudioStarted;
            npcVoiceSystem.OnAudioEnded -= HandleAudioEnded;
        }
    }

    /// <summary>
    /// Called when the NPC starts speaking
    /// </summary>
    private void HandleAudioStarted()
    {
        SetTalkingState(true);

        // if (showDebugLogs)
        // {
        //     Debug.Log("[NPCAnimationController] NPC started talking → Playing TALKING animation");
        // }
    }

    /// <summary>
    /// Called when the NPC stops speaking
    /// </summary>
    private void HandleAudioEnded()
    {
        SetTalkingState(false);

        // if (showDebugLogs)
        // {
        //     Debug.Log("[NPCAnimationController] NPC stopped talking → Playing IDLE animation");
        // }
    }

    /// <summary>
    /// Set the talking state in the animator
    /// </summary>
    private void SetTalkingState(bool isTalking)
    {
        if (animator != null)
        {
            animator.SetBool(talkingParameterName, isTalking);

            // if (showDebugLogs)
            // {
            //     Debug.Log($"[NPCAnimationController] SetBool('{talkingParameterName}', {isTalking})");

            //     // Log current animator state info
            //     if (animator.runtimeAnimatorController != null)
            //     {
            //         var currentState = animator.GetCurrentAnimatorStateInfo(0);
            //         Debug.Log($"[NPCAnimationController] Current state: {currentState.shortNameHash} (normalized time: {currentState.normalizedTime})");
            //     }
            // }
        }
        else
        {
            Debug.LogError("[NPCAnimationController] ❌ Animator is null! Cannot set talking state.");
        }
    }

    /// <summary>
    /// Public method to manually trigger talking animation (useful for testing)
    /// </summary>
    public void StartTalking()
    {
        SetTalkingState(true);
    }

    /// <summary>
    /// Public method to manually stop talking animation (useful for testing)
    /// </summary>
    public void StopTalking()
    {
        SetTalkingState(false);
    }
}
