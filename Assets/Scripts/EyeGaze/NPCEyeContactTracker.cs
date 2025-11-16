using UnityEngine;
using Varjo.XR;

/// <summary>
/// Tracks eye contact with NPC using Varjo eye tracking
/// Calculates percentage of time spent looking at the NPC
/// </summary>
public class NPCEyeContactTracker : MonoBehaviour
{
    [Header("NPC Reference")]
    [Tooltip("The NPC GameObject to track eye contact with (must have a collider)")]
    [SerializeField] private GameObject npcTarget;

    [Header("XR Camera")]
    [Tooltip("The XR/VR camera (usually Camera.main) - required to transform gaze data to world space")]
    [SerializeField] private Camera xrCamera;

    [Header("Tracking Settings")]
    [Tooltip("Maximum distance to detect eye contact (meters)")]
    [SerializeField] private float maxGazeDistance = 10f;

    [Tooltip("Layer mask for raycast (set to NPC's layer)")]
    [SerializeField] private LayerMask npcLayer = -1; // -1 means all layers

    [Header("Session Settings")]
    [Tooltip("Auto-start tracking when scene loads")]
    [SerializeField] private bool autoStartTracking = true;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;
    [SerializeField] private bool showDebugRay = true;
    [SerializeField] private bool showVerboseRaycastDebug = true; // Extra detailed raycast debugging

    // Tracking state
    private bool isTracking = false;
    private float totalTime = 0f;
    private float eyeContactTime = 0f;
    private bool isCurrentlyLookingAtNPC = false;

    // Gaze data
    private Vector3 gazeOrigin;
    private Vector3 gazeDirection;
    private bool hasValidGaze = false;

    // Events
    public event System.Action OnEyeContactStarted;
    public event System.Action OnEyeContactEnded;

    void Start()
    {
        if (showDebugLogs)
        {
            Debug.Log("╔════════════════════════════════════════╗");
            Debug.Log("║  NPCEyeContactTracker Starting...     ║");
            Debug.Log("╚════════════════════════════════════════╝");
        }

        // Check if Varjo XR is available at all - prevent crashes
        try
        {
            bool testGaze = VarjoEyeTracking.IsGazeAllowed();
        }
        catch (System.Exception e)
        {
            Debug.LogError("[NPCEyeContactTracker] ❌ Varjo XR not available! Make sure Varjo headset is connected and Varjo Base is running.");
            Debug.LogError($"[NPCEyeContactTracker] Error: {e.Message}");
            enabled = false;
            return;
        }

        // Auto-find XR camera if not assigned
        if (xrCamera == null)
        {
            xrCamera = Camera.main;
            if (xrCamera == null)
            {
                Debug.LogError("[NPCEyeContactTracker] ❌ No XR camera found! Please assign a camera in Inspector or tag main camera.");
                enabled = false;
                return;
            }
            if (showDebugLogs)
            {
                Debug.Log($"[NPCEyeContactTracker] ✓ Auto-found XR camera: '{xrCamera.name}'");
            }
        }
        else if (showDebugLogs)
        {
            Debug.Log($"[NPCEyeContactTracker] ✓ XR camera assigned: '{xrCamera.name}'");
        }

        // Validate NPC target
        if (npcTarget == null)
        {
            Debug.LogError("[NPCEyeContactTracker] ❌ No NPC target assigned! Please assign the NPC GameObject in Inspector.");
            enabled = false;
            return;
        }

        if (showDebugLogs)
        {
            Debug.Log($"[NPCEyeContactTracker] ✓ NPC target assigned: '{npcTarget.name}'");
        }

        // Check if NPC has a collider
        Collider[] colliders = npcTarget.GetComponents<Collider>();
        if (colliders.Length == 0)
        {
            Debug.LogWarning($"[NPCEyeContactTracker] ⚠ NPC '{npcTarget.name}' has no collider! Adding BoxCollider automatically.");
            BoxCollider newCollider = npcTarget.AddComponent<BoxCollider>();

            if (showDebugLogs)
            {
                Debug.Log($"[NPCEyeContactTracker] ✓ BoxCollider added to '{npcTarget.name}'");
                Debug.Log($"[NPCEyeContactTracker] → Collider bounds: {newCollider.bounds.size}");
                Debug.Log($"[NPCEyeContactTracker] → Collider center: {newCollider.bounds.center}");
                Debug.Log($"[NPCEyeContactTracker] NOTE: You may want to manually adjust the collider size to fit the NPC's head/body");
            }
        }
        else
        {
            if (showDebugLogs)
            {
                Debug.Log($"[NPCEyeContactTracker] ✓ Found {colliders.Length} collider(s) on '{npcTarget.name}':");
                foreach (var col in colliders)
                {
                    Debug.Log($"[NPCEyeContactTracker]   - {col.GetType().Name} (Enabled: {col.enabled}, Bounds: {col.bounds.size})");
                }
            }
        }

        // Check eye tracking availability
        bool gazeAllowed = VarjoEyeTracking.IsGazeAllowed();
        bool gazeCalibrated = VarjoEyeTracking.IsGazeCalibrated();

        if (showDebugLogs)
        {
            Debug.Log($"[NPCEyeContactTracker] Eye Tracking Status:");
            Debug.Log($"[NPCEyeContactTracker]   - Gaze Allowed: {gazeAllowed}");
            Debug.Log($"[NPCEyeContactTracker]   - Gaze Calibrated: {gazeCalibrated}");
        }

        // Request calibration if not calibrated
        if (gazeAllowed && !gazeCalibrated)
        {
            Debug.Log("[NPCEyeContactTracker] Requesting eye tracking calibration...");
            VarjoEyeTracking.RequestGazeCalibration(VarjoEyeTracking.GazeCalibrationMode.Fast);

            if (showDebugLogs)
            {
                Debug.Log("[NPCEyeContactTracker] → Follow the on-screen calibration dots");
            }
        }

        if (gazeAllowed && gazeCalibrated)
        {
            if (showDebugLogs)
            {
                Debug.Log($"[NPCEyeContactTracker] ✓ Varjo eye tracking is available and calibrated");
            }
        }
        else
        {
            if (!gazeAllowed)
            {
                Debug.LogWarning($"[NPCEyeContactTracker] ⚠ Eye tracking NOT ALLOWED - please grant permission in Varjo Base");
            }
            if (!gazeCalibrated)
            {
                Debug.LogWarning($"[NPCEyeContactTracker] ⚠ Eye tracking NOT CALIBRATED - calibration requested");
            }
        }

        if (autoStartTracking)
        {
            StartTracking();
        }

        if (showDebugLogs)
        {
            Debug.Log($"[NPCEyeContactTracker] Max Gaze Distance: {maxGazeDistance}m");
            Debug.Log($"[NPCEyeContactTracker] Layer Mask: {npcLayer.value}");
            Debug.Log("╔════════════════════════════════════════╗");
            Debug.Log("║  ✓ NPCEyeContactTracker Ready         ║");
            Debug.Log("║  Watch the debug UI and Scene view    ║");
            Debug.Log("║  Green ray = Looking at NPC           ║");
            Debug.Log("║  Yellow ray = Looking at other object ║");
            Debug.Log("║  Red ray = Not looking at anything    ║");
            Debug.Log("╚════════════════════════════════════════╝");
        }
    }

    void Update()
    {
        if (!isTracking) return;

        // Check if eye tracking is available and calibrated
        bool gazeAllowed = VarjoEyeTracking.IsGazeAllowed();
        bool gazeCalibrated = VarjoEyeTracking.IsGazeCalibrated();

        if (!gazeAllowed || !gazeCalibrated)
        {
            if (showDebugLogs && Time.frameCount % 120 == 0)
            {
                if (!gazeAllowed)
                {
                    Debug.LogWarning("[NPCEyeContactTracker] Eye tracking not allowed - please grant permission in Varjo Base");
                }
                if (!gazeCalibrated)
                {
                    Debug.LogWarning("[NPCEyeContactTracker] Eye tracking not calibrated - please calibrate in Varjo Base (press Space in VR)");
                }
            }
            hasValidGaze = false;
            return;
        }

        // Get gaze data from Varjo using GetGazeList (more reliable than GetGaze)
        System.Collections.Generic.List<VarjoEyeTracking.GazeData> gazeList;
        System.Collections.Generic.List<VarjoEyeTracking.EyeMeasurements> eyeMeasurementsList;
        int dataCount = VarjoEyeTracking.GetGazeList(out gazeList, out eyeMeasurementsList);

        // If no data available, skip this frame
        if (dataCount == 0 || gazeList.Count == 0)
        {
            hasValidGaze = false;
            if (showDebugLogs && Time.frameCount % 120 == 0)
            {
                Debug.LogWarning("[NPCEyeContactTracker] No gaze data available this frame");
            }
            return;
        }

        // Get the most recent gaze data
        VarjoEyeTracking.GazeData gazeData = gazeList[gazeList.Count - 1];

        if (gazeData.status != VarjoEyeTracking.GazeStatus.Invalid)
        {
            // CRITICAL: GazeRay vectors are relative to the HMD pose so they need to be transformed to world space
            // This is the fix from Varjo's example code - without this, gaze data appears "valid" but points in wrong direction
            gazeOrigin = xrCamera.transform.TransformPoint(gazeData.gaze.origin);
            gazeDirection = xrCamera.transform.TransformDirection(gazeData.gaze.forward);
            hasValidGaze = true;

            // Perform raycast to see if looking at NPC
            CheckEyeContact();

            // Update time tracking
            totalTime += Time.deltaTime;
            if (isCurrentlyLookingAtNPC)
            {
                eyeContactTime += Time.deltaTime;
            }
        }
        else
        {
            hasValidGaze = false;
            if (showDebugLogs && Time.frameCount % 120 == 0)
            {
                Debug.LogWarning("[NPCEyeContactTracker] Invalid gaze data");
            }
        }
    }

    /// <summary>
    /// Check if the gaze ray hits the NPC
    /// </summary>
    private void CheckEyeContact()
    {
        RaycastHit hit;
        bool hitNPC = false;
        bool raycastHitSomething = false;

        // Raycast from gaze origin in gaze direction
        if (Physics.Raycast(gazeOrigin, gazeDirection, out hit, maxGazeDistance, npcLayer))
        {
            raycastHitSomething = true;

            // Verbose debugging - show what we hit
            if (showVerboseRaycastDebug && Time.frameCount % 60 == 0) // Log every 60 frames (once per second at 60fps)
            {
                Debug.Log($"[NPCEyeContactTracker] RAYCAST HIT: '{hit.collider.gameObject.name}' at distance {hit.distance:F2}m");
                Debug.Log($"[NPCEyeContactTracker] Hit object layer: {LayerMask.LayerToName(hit.collider.gameObject.layer)}");
                Debug.Log($"[NPCEyeContactTracker] NPC target name: '{npcTarget.name}'");
                Debug.Log($"[NPCEyeContactTracker] Is hit object the NPC? {hit.collider.gameObject == npcTarget}");
                Debug.Log($"[NPCEyeContactTracker] Is hit object child of NPC? {hit.collider.transform.IsChildOf(npcTarget.transform)}");
            }

            // Check if we hit the NPC or any of its children
            if (hit.collider.gameObject == npcTarget || hit.collider.transform.IsChildOf(npcTarget.transform))
            {
                hitNPC = true;
            }
        }
        else
        {
            // Raycast didn't hit anything
            if (showVerboseRaycastDebug && Time.frameCount % 60 == 0)
            {
                float distanceToNPC = Vector3.Distance(gazeOrigin, npcTarget.transform.position);
                Debug.Log($"[NPCEyeContactTracker] RAYCAST MISS - No hit detected");
                Debug.Log($"[NPCEyeContactTracker] Distance to NPC: {distanceToNPC:F2}m (max detection: {maxGazeDistance}m)");
                Debug.Log($"[NPCEyeContactTracker] Gaze origin: {gazeOrigin}");
                Debug.Log($"[NPCEyeContactTracker] Gaze direction: {gazeDirection}");
                Debug.Log($"[NPCEyeContactTracker] NPC position: {npcTarget.transform.position}");

                // Check if NPC has collider
                Collider npcCollider = npcTarget.GetComponent<Collider>();
                if (npcCollider == null)
                {
                    Debug.LogWarning($"[NPCEyeContactTracker] ❌ NPC '{npcTarget.name}' has NO COLLIDER!");
                }
                else
                {
                    Debug.Log($"[NPCEyeContactTracker] NPC collider type: {npcCollider.GetType().Name}");
                    Debug.Log($"[NPCEyeContactTracker] NPC collider enabled: {npcCollider.enabled}");
                }
            }
        }

        // Debug ray visualization
        if (showDebugRay)
        {
            if (hitNPC)
            {
                Debug.DrawRay(gazeOrigin, gazeDirection * hit.distance, Color.green);
                Debug.DrawLine(hit.point, hit.point + Vector3.up * 0.1f, Color.green);
            }
            else if (raycastHitSomething)
            {
                // Hit something but not the NPC - show yellow
                Debug.DrawRay(gazeOrigin, gazeDirection * hit.distance, Color.yellow);
                Debug.DrawLine(hit.point, hit.point + Vector3.up * 0.1f, Color.yellow);
            }
            else
            {
                // Didn't hit anything - show red
                Debug.DrawRay(gazeOrigin, gazeDirection * maxGazeDistance, Color.red);
            }
        }

        // Update eye contact state
        if (hitNPC && !isCurrentlyLookingAtNPC)
        {
            // Started looking at NPC
            isCurrentlyLookingAtNPC = true;
            OnEyeContactStarted?.Invoke();

            if (showDebugLogs)
            {
                Debug.Log("[NPCEyeContactTracker] ✓ Eye contact started");
            }
        }
        else if (!hitNPC && isCurrentlyLookingAtNPC)
        {
            // Stopped looking at NPC
            isCurrentlyLookingAtNPC = false;
            OnEyeContactEnded?.Invoke();

            if (showDebugLogs)
            {
                Debug.Log($"[NPCEyeContactTracker] Eye contact ended (Total: {GetEyeContactPercentage():F1}% so far)");
            }
        }
    }

    /// <summary>
    /// Start tracking eye contact
    /// </summary>
    public void StartTracking()
    {
        isTracking = true;
        totalTime = 0f;
        eyeContactTime = 0f;
        isCurrentlyLookingAtNPC = false;

        if (showDebugLogs)
        {
            Debug.Log("[NPCEyeContactTracker] Started tracking eye contact");
        }
    }

    /// <summary>
    /// Stop tracking eye contact
    /// </summary>
    public void StopTracking()
    {
        isTracking = false;

        if (showDebugLogs)
        {
            Debug.Log($"[NPCEyeContactTracker] Stopped tracking. Final percentage: {GetEyeContactPercentage():F1}%");
        }
    }

    /// <summary>
    /// Reset all tracking data
    /// </summary>
    public void ResetTracking()
    {
        totalTime = 0f;
        eyeContactTime = 0f;
        isCurrentlyLookingAtNPC = false;

        if (showDebugLogs)
        {
            Debug.Log("[NPCEyeContactTracker] Tracking data reset");
        }
    }

    /// <summary>
    /// Get the percentage of time spent looking at NPC (0-100)
    /// </summary>
    public float GetEyeContactPercentage()
    {
        if (totalTime <= 0f) return 0f;
        return (eyeContactTime / totalTime) * 100f;
    }

    /// <summary>
    /// Get total time tracked (seconds)
    /// </summary>
    public float GetTotalTime()
    {
        return totalTime;
    }

    /// <summary>
    /// Get time spent looking at NPC (seconds)
    /// </summary>
    public float GetEyeContactTime()
    {
        return eyeContactTime;
    }

    /// <summary>
    /// Check if currently looking at NPC
    /// </summary>
    public bool IsLookingAtNPC()
    {
        return isCurrentlyLookingAtNPC;
    }

    /// <summary>
    /// Get formatted summary of eye contact stats
    /// </summary>
    public string GetSummary()
    {
        return $"Eye Contact: {GetEyeContactPercentage():F1}% ({eyeContactTime:F1}s / {totalTime:F1}s)";
    }

    // Debug GUI removed to prevent overlap with metrics graphs in VR
    // All debug info is still available in Console logs when showDebugLogs = true

    /// <summary>
    /// Gizmos for visualizing gaze in Scene view
    /// </summary>
    void OnDrawGizmos()
    {
        if (!Application.isPlaying || !hasValidGaze) return;

        // Draw gaze ray
        Gizmos.color = isCurrentlyLookingAtNPC ? Color.green : Color.red;
        Gizmos.DrawRay(gazeOrigin, gazeDirection * maxGazeDistance);

        // Draw sphere at gaze origin
        Gizmos.DrawWireSphere(gazeOrigin, 0.05f);
    }
}
