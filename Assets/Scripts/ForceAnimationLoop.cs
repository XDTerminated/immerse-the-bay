using UnityEngine;

/// <summary>
/// Forces a specific animation to loop continuously
/// Use this to debug animation looping issues
/// </summary>
public class ForceAnimationLoop : MonoBehaviour
{
    [Header("Animation Settings")]
    [Tooltip("Name of the animation state to force loop (e.g., 'walking (1)')")]
    [SerializeField] private string animationStateName = "walking (1)";

    [Tooltip("Speed multiplier for the animation")]
    [SerializeField] private float animationSpeed = 1f;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    private Animator animator;

    void Start()
    {
        animator = GetComponent<Animator>();

        if (animator == null)
        {
            Debug.LogError("[ForceAnimationLoop] No Animator component found!");
            enabled = false;
            return;
        }

        if (showDebugLogs)
        {
            Debug.Log($"[ForceAnimationLoop] Starting animation: {animationStateName}");
        }

        // Force play the animation
        animator.speed = animationSpeed;
        animator.Play(animationStateName, 0, 0f);
    }

    void Update()
    {
        // Check if animation is still playing
        AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);

        // If animation ended or changed, force it to play again
        if (!stateInfo.IsName(animationStateName) || stateInfo.normalizedTime >= 1f)
        {
            if (showDebugLogs)
            {
                Debug.Log($"[ForceAnimationLoop] Animation ended or changed - restarting (normalizedTime: {stateInfo.normalizedTime:F2})");
            }

            animator.Play(animationStateName, 0, 0f);
        }
    }

    /// <summary>
    /// Manually restart the animation
    /// </summary>
    public void RestartAnimation()
    {
        if (animator != null)
        {
            animator.Play(animationStateName, 0, 0f);
            Debug.Log($"[ForceAnimationLoop] Animation manually restarted");
        }
    }

    /// <summary>
    /// Change the animation being looped
    /// </summary>
    public void SetAnimation(string newAnimationName)
    {
        animationStateName = newAnimationName;
        if (animator != null)
        {
            animator.Play(animationStateName, 0, 0f);
            Debug.Log($"[ForceAnimationLoop] Now playing: {newAnimationName}");
        }
    }

    /// <summary>
    /// Adjust animation speed
    /// </summary>
    public void SetSpeed(float speed)
    {
        animationSpeed = speed;
        if (animator != null)
        {
            animator.speed = speed;
            Debug.Log($"[ForceAnimationLoop] Speed set to: {speed}");
        }
    }
}
