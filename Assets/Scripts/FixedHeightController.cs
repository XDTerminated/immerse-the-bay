using UnityEngine;

// Locks the camera rig to a fixed height while still allowing rotation and horizontal movement.
// Attach this to the XR Origin or Camera Offset GameObject to keep the player at a consistent eye level.
public class FixedHeightController : MonoBehaviour
{
    [Header("Height Settings")]
    [Tooltip("Fixed Y position (height) for the camera rig")]
    [SerializeField] private float fixedHeight = 0.6381f;

    [Tooltip("Lock only Y position, or lock entire position")]
    [SerializeField] private bool lockOnlyY = true;

    [Header("Optional: Allow Manual Movement")]
    [Tooltip("If true, allows horizontal movement with WASD keys (useful for testing)")]
    [SerializeField] private bool allowKeyboardMovement = false;

    [Tooltip("Movement speed when using keyboard")]
    [SerializeField] private float movementSpeed = 2.0f;

    private Vector3 lockedPosition;

    void Start()
    {
        // Store the initial position with the fixed height
        lockedPosition = transform.position;

        if (lockOnlyY)
        {
            // Only lock the Y position to the fixed height
            lockedPosition.y = fixedHeight;
        }
        else
        {
            // Lock entire position
            lockedPosition = new Vector3(lockedPosition.x, fixedHeight, lockedPosition.z);
        }

        // Apply the locked position immediately
        ApplyFixedHeight();
    }

    void LateUpdate()
    {
        // Handle keyboard movement if enabled
        if (allowKeyboardMovement)
        {
            HandleKeyboardMovement();
        }

        // Always enforce the height lock
        ApplyFixedHeight();
    }

    private void ApplyFixedHeight()
    {
        if (lockOnlyY)
        {
            // Only lock Y, allow X and Z to change (useful if moving around)
            Vector3 currentPos = transform.position;
            currentPos.y = fixedHeight;
            transform.position = currentPos;
        }
        else
        {
            // Lock the entire position
            transform.position = lockedPosition;
        }
    }

    private void HandleKeyboardMovement()
    {
        // Get input
        float horizontal = Input.GetAxis("Horizontal"); // A/D or Left/Right arrows
        float vertical = Input.GetAxis("Vertical");     // W/S or Up/Down arrows

        if (horizontal != 0 || vertical != 0)
        {
            // Get the forward and right directions based on current rotation
            Vector3 forward = transform.forward;
            Vector3 right = transform.right;

            // Flatten the directions (ignore Y component for horizontal movement)
            forward.y = 0;
            right.y = 0;
            forward.Normalize();
            right.Normalize();

            // Calculate movement direction
            Vector3 movement = (forward * vertical + right * horizontal) * movementSpeed * Time.deltaTime;

            // Update locked position (but keep Y locked)
            Vector3 newPos = transform.position + movement;
            newPos.y = fixedHeight;
            transform.position = newPos;

            // Update the locked position for non-Y lock mode
            if (!lockOnlyY)
            {
                lockedPosition = newPos;
            }
        }
    }

    /// <summary>
    /// Change the fixed height at runtime
    /// </summary>
    public void SetFixedHeight(float newHeight)
    {
        fixedHeight = newHeight;
        lockedPosition.y = fixedHeight;
    }

    /// <summary>
    /// Get the current fixed height
    /// </summary>
    public float GetFixedHeight()
    {
        return fixedHeight;
    }

    // Draw gizmo in scene view to show the fixed height
    void OnDrawGizmos()
    {
        if (Application.isPlaying)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, 0.1f);

            // Draw a horizontal line to indicate the fixed height plane
            Gizmos.color = Color.yellow;
            Vector3 center = transform.position;
            Gizmos.DrawLine(center + Vector3.left * 0.5f, center + Vector3.right * 0.5f);
            Gizmos.DrawLine(center + Vector3.back * 0.5f, center + Vector3.forward * 0.5f);
        }
    }
}
