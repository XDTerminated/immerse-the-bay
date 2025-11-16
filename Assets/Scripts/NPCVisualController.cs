using UnityEngine;

// Controls the visual appearance of the NPC character based on conversation dynamics.
// Changes color (maintains original material color), scale, and face texture to reflect emotional state in real-time.
// Happy faces when player is polite, sad/angry faces when interrupted or rude.
// Spawns at fixed position (x: -0.381, y: 4.049, z: 7.255) with 0.5 scale.
public class NPCVisualController : MonoBehaviour
{
    [Header("Required Components")]
    [SerializeField] private ConversationDynamics conversationDynamics;

    [Tooltip("The NPC model's Renderer (MeshRenderer or SkinnedMeshRenderer). Leave empty to auto-find.")]
    [SerializeField] private Renderer npcRenderer; // Main renderer for the NPC model

    [Tooltip("Optional: Assign a specific material to use for the NPC. Leave empty to use the existing material.")]
    [SerializeField] private Material customMaterial;

    [Header("Position Settings")]
    [Tooltip("Use fixed position instead of positioning relative to player")]
    [SerializeField] private bool useFixedPosition = true;

    [Tooltip("Fixed position for NPC (only used if useFixedPosition is true)")]
    [SerializeField] private Vector3 fixedPosition = new Vector3(-0.381f, 4.049f, 7.255f);

    [Tooltip("Distance from player (forward direction) - only used if useFixedPosition is false")]
    [SerializeField] private float distanceFromPlayer = 2.0f;

    [Tooltip("Height offset from player - only used if useFixedPosition is false")]
    [SerializeField] private float heightOffset = 0.0f;

    [Header("Color Settings - Emotional States")]
    [Tooltip("Enable color changes based on emotion (disable to keep original material color)")]
    [SerializeField] private bool enableColorChanges = false;

    [Tooltip("Color when NPC is very happy/supportive (low rudeness, high niceness)")]
    [SerializeField] private Color happyColor = new Color(0.3f, 1.0f, 0.3f); // Bright green

    [Tooltip("Color when NPC is neutral")]
    [SerializeField] private Color neutralColor = new Color(1.0f, 1.0f, 1.0f); // White (no tint)

    [Tooltip("Color when NPC is annoyed (medium rudeness)")]
    [SerializeField] private Color annoyedColor = new Color(1.0f, 0.7f, 0.3f); // Orange

    [Tooltip("Color when NPC is very angry (high rudeness)")]
    [SerializeField] private Color angryColor = new Color(1.0f, 0.2f, 0.2f); // Red

    [Header("Scale Settings - Emotional Intensity")]
    [Tooltip("Base scale of the NPC")]
    [SerializeField] private Vector3 baseScale = new Vector3(0.5f, 0.5f, 0.5f);

    [Tooltip("How much to scale up when happy (multiplier)")]
    [SerializeField] private float happyScaleMultiplier = 1.2f;

    [Tooltip("How much to scale down when angry (multiplier)")]
    [SerializeField] private float angryScaleMultiplier = 0.9f;

    [Header("Face Textures - Emotional States")]
    [Tooltip("Face texture when NPC is very happy")]
    [SerializeField] private Texture2D reallyHappyFace;

    [Tooltip("Face texture when NPC is happy")]
    [SerializeField] private Texture2D happyFace;

    [Tooltip("Face texture when NPC is neutral")]
    [SerializeField] private Texture2D neutralFace;

    [Tooltip("Face texture when NPC is unsure/slightly annoyed")]
    [SerializeField] private Texture2D unsureFace;

    [Tooltip("Face texture when NPC is sad/annoyed")]
    [SerializeField] private Texture2D sadFace;

    [Tooltip("Face texture when NPC is very sad/angry")]
    [SerializeField] private Texture2D reallySadFace;

    [Tooltip("Face texture when NPC is surprised (used during interruptions)")]
    [SerializeField] private Texture2D surprisedFace;

    [Header("Animation Settings")]
    [Tooltip("Speed of color/scale transitions")]
    [SerializeField] private float transitionSpeed = 2.0f;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    private Material npcMaterial;
    private Color currentColor;
    private Vector3 currentScale;
    private Transform playerCamera;
    private Texture2D currentFaceTexture;

    void Start()
    {
        Debug.Log($"[NPCVisualController] Starting setup on GameObject: {gameObject.name}");
        Debug.Log($"[NPCVisualController] Current position: {transform.position}");
        Debug.Log($"[NPCVisualController] Current localPosition: {transform.localPosition}");
        Debug.Log($"[NPCVisualController] Current scale: {transform.localScale}");

        // Find ConversationDynamics if not assigned
        if (conversationDynamics == null)
        {
            conversationDynamics = FindObjectOfType<ConversationDynamics>();
            if (conversationDynamics == null && showDebugLogs)
            {
                Debug.LogWarning("[NPCVisualController] ConversationDynamics not found - emotional display disabled");
            }
        }

        // Find player camera
        playerCamera = Camera.main?.transform;
        if (playerCamera == null)
        {
            Debug.LogError("[NPCVisualController] Main camera not found!");
        }

        // Auto-find renderer if not assigned - search more thoroughly
        if (npcRenderer == null)
        {
            // First try to get renderer on this object
            npcRenderer = GetComponent<Renderer>();

            // If not found, try children
            if (npcRenderer == null)
            {
                npcRenderer = GetComponentInChildren<Renderer>();
            }

            // If still not found, search for MeshRenderer specifically
            if (npcRenderer == null)
            {
                MeshRenderer meshRenderer = GetComponentInChildren<MeshRenderer>();
                if (meshRenderer != null)
                {
                    npcRenderer = meshRenderer;
                }
            }

            // If still not found, search for SkinnedMeshRenderer
            if (npcRenderer == null)
            {
                SkinnedMeshRenderer skinnedRenderer = GetComponentInChildren<SkinnedMeshRenderer>();
                if (skinnedRenderer != null)
                {
                    npcRenderer = skinnedRenderer;
                }
            }

            if (npcRenderer == null)
            {
                Debug.LogError("[NPCVisualController] No Renderer found! Make sure this script is attached to the NPC model or its parent.");
                Debug.LogError("[NPCVisualController] Looked in: " + gameObject.name + " and all children.");
                return;
            }
            else
            {
                Debug.Log($"[NPCVisualController] Auto-found Renderer on: {npcRenderer.gameObject.name}");
            }
        }
        else
        {
            Debug.Log($"[NPCVisualController] Using assigned Renderer from: {npcRenderer.gameObject.name}");
        }

        // Create a material instance (so we don't modify the shared material)
        if (npcRenderer != null)
        {
            // Use custom material if provided, otherwise use the existing material
            if (customMaterial != null)
            {
                npcMaterial = new Material(customMaterial);
                npcRenderer.material = npcMaterial;
            }
            else
            {
                npcMaterial = npcRenderer.material; // This creates an instance automatically
            }

            // Initialize with neutral face texture if available
            if (neutralFace != null)
            {
                currentFaceTexture = neutralFace;
                if (showDebugLogs)
                {
                    Debug.Log($"[NPCVisualController] Will use neutral face texture: {neutralFace.name}");
                }
            }
            else if (npcMaterial != null && npcMaterial.mainTexture != null)
            {
                // Use existing texture from the model if no face texture is assigned
                currentFaceTexture = npcMaterial.mainTexture as Texture2D;
                if (showDebugLogs)
                {
                    Debug.Log($"[NPCVisualController] Using model's existing texture: {npcMaterial.mainTexture.name}");
                }
            }
            else
            {
                currentFaceTexture = null;
                if (showDebugLogs)
                {
                    Debug.Log("[NPCVisualController] No texture found - character may appear white");
                }
            }

            // Only set color if color changes are enabled
            if (enableColorChanges)
            {
                currentColor = neutralColor;
                npcMaterial.color = currentColor;
            }
            else
            {
                // Set to BRIGHT GREEN so it's visible!
                currentColor = new Color(0.3f, 1.0f, 0.3f, 1.0f); // BRIGHT GREEN!
                npcMaterial.color = currentColor;

                if (showDebugLogs)
                {
                    Debug.Log("[NPCVisualController] Color changes disabled - using BRIGHT GREEN color!");
                }
            }

            // CRITICAL DEBUG INFO for material troubleshooting
            Debug.Log("========== NPC MATERIAL DEBUG INFO ==========");
            Debug.Log($"[NPCVisualController] Material name: {npcMaterial.name}");
            Debug.Log($"[NPCVisualController] Material shader: {npcMaterial.shader.name}");
            Debug.Log($"[NPCVisualController] Material color: {npcMaterial.color}");
            Debug.Log($"[NPCVisualController] Material mainTexture: {(npcMaterial.mainTexture != null ? npcMaterial.mainTexture.name : "NULL")}");
            Debug.Log($"[NPCVisualController] Material renderQueue: {npcMaterial.renderQueue}");

            // Check if shader supports textures
            if (!npcMaterial.shader.name.Contains("Standard") &&
                !npcMaterial.shader.name.Contains("Lit") &&
                !npcMaterial.shader.name.Contains("Universal") &&
                !npcMaterial.shader.name.Contains("glTF"))
            {
                Debug.LogWarning($"[NPCVisualController] ⚠️ Material shader '{npcMaterial.shader.name}' may not support textures properly!");
                Debug.LogWarning("[NPCVisualController] Consider changing material shader to 'Standard', 'Universal Render Pipeline/Lit', or 'glTF/Unlit'");
            }

            // Check texture properties for different shader types
            bool hasTextureSupport = false;

            // Check if material has the _MainTex property (Standard shader)
            if (npcMaterial.HasProperty("_MainTex"))
            {
                Debug.Log("[NPCVisualController] ✓ Material has _MainTex property (Standard shader)");
                hasTextureSupport = true;
            }

            // Check if material has _BaseMap property (URP)
            if (npcMaterial.HasProperty("_BaseMap"))
            {
                Debug.Log("[NPCVisualController] ✓ Material has _BaseMap property (URP shader)");
                hasTextureSupport = true;
            }

            // Check if material has _BaseColorTexture property (glTF)
            if (npcMaterial.HasProperty("_BaseColorTexture"))
            {
                Debug.Log("[NPCVisualController] ✓ Material has _BaseColorTexture property (glTF shader)");
                hasTextureSupport = true;
            }

            if (!hasTextureSupport && showDebugLogs)
            {
                Debug.Log("[NPCVisualController] Original shader doesn't support textures - will change to Unlit/Transparent...");
            }

            // CHANGE SHADER TO SUPPORT BOTH COLOR AND FACE TEXTURE
            Debug.Log("========== SETTING UP SHADER FOR COLOR + TEXTURE ==========");

            // Use Unlit/Texture - supports textures + color
            Shader targetShader = Shader.Find("Unlit/Texture");

            if (targetShader == null)
            {
                Debug.LogError("[NPCVisualController] Unlit/Texture shader not found!");
            }

            if (targetShader != null)
            {
                npcMaterial.shader = targetShader;
                Debug.Log($"[NPCVisualController] ✓ Changed shader to: {targetShader.name}");

                // Configure shader properties for opaque rendering
                if (npcMaterial.HasProperty("_Surface"))
                {
                    npcMaterial.SetFloat("_Surface", 0); // 0 = Opaque
                }

                if (npcMaterial.HasProperty("_AlphaClip"))
                {
                    npcMaterial.SetFloat("_AlphaClip", 0); // No alpha clipping
                }

                // Disable emission if present
                if (npcMaterial.HasProperty("_EmissionEnabled"))
                {
                    npcMaterial.SetFloat("_EmissionEnabled", 0);
                }

                // For Unlit/Texture shader, set rendering mode to Opaque
                if (targetShader.name == "Unlit/Texture")
                {
                    npcMaterial.SetInt("_Mode", 0); // 0 = Opaque
                    npcMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    npcMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
                    npcMaterial.SetInt("_ZWrite", 1);
                    npcMaterial.renderQueue = 2000; // Opaque
                }
            }
            else
            {
                Debug.LogError("[NPCVisualController] Could not find suitable shader! Character may not render correctly.");
            }

            // Set WHITE color so textures show properly!
            Color baseColor = Color.white;

            // Apply WHITE to ALL color properties
            npcMaterial.color = baseColor;

            if (npcMaterial.HasProperty("_Color"))
                npcMaterial.SetColor("_Color", baseColor);

            if (npcMaterial.HasProperty("_BaseColor"))
                npcMaterial.SetColor("_BaseColor", baseColor);

            // For URP Unlit, also set these
            if (targetShader.name.Contains("Unlit"))
            {
                // Force opaque rendering
                if (npcMaterial.HasProperty("_SurfaceType"))
                    npcMaterial.SetFloat("_SurfaceType", 0); // Opaque

                if (npcMaterial.HasProperty("_BlendMode"))
                    npcMaterial.SetFloat("_BlendMode", 0); // Alpha
            }

            Debug.Log($"[NPCVisualController] ✓ Set WHITE color for texture display: {baseColor}");

            // Apply face texture directly (no white texture fallback)
            if (currentFaceTexture != null)
            {
                npcMaterial.mainTexture = currentFaceTexture;

                if (npcMaterial.HasProperty("_MainTex"))
                    npcMaterial.SetTexture("_MainTex", currentFaceTexture);

                Debug.Log($"[NPCVisualController] ✓ Applied face texture: {currentFaceTexture.name}");
            }
            else
            {
                Debug.Log("[NPCVisualController] No face texture assigned - will show green only");
            }

            // Make sure render queue is correct for opaque rendering
            npcMaterial.renderQueue = 2000; // Geometry queue (opaque)

            Debug.Log("[NPCVisualController] ✓✓✓ SETUP COMPLETE - Model should be BRIGHT GREEN and VISIBLE!");
            Debug.Log("====================================================");

            Debug.Log("============================================");
        }

        // Initialize scale
        currentScale = baseScale;
        transform.localScale = currentScale;

        // Position NPC
        if (useFixedPosition)
        {
            transform.position = fixedPosition;

            // CRITICAL DEBUG INFO for position troubleshooting
            Debug.Log("========== NPC POSITION DEBUG INFO ==========");
            Debug.Log($"[NPCVisualController] INTENDED position: {fixedPosition}");
            Debug.Log($"[NPCVisualController] ACTUAL transform.position: {transform.position}");
            Debug.Log($"[NPCVisualController] ACTUAL transform.localPosition: {transform.localPosition}");
            Debug.Log($"[NPCVisualController] Parent: {(transform.parent != null ? transform.parent.name : "NO PARENT (ROOT)")}");

            if (transform.parent != null)
            {
                Debug.Log($"[NPCVisualController] Parent position: {transform.parent.position}");
                Debug.Log($"[NPCVisualController] Parent localScale: {transform.parent.localScale}");
                Debug.LogWarning("[NPCVisualController] ⚠️ NPC has a parent! This affects world position. Consider moving to root level.");
            }

            Debug.Log($"[NPCVisualController] NPC localScale: {transform.localScale}");
            Debug.Log($"[NPCVisualController] NPC rotation: {transform.rotation.eulerAngles}");
            Debug.Log("============================================");
        }
        else
        {
            PositionAcrossFromPlayer();
        }

        if (showDebugLogs)
        {
            Debug.Log("[NPCVisualController] ✓ Initialization complete!");
        }
    }

    void Update()
    {
        if (conversationDynamics == null || npcMaterial == null) return;

        // Get current personality state from ConversationDynamics
        float niceness = GetNiceness();
        float rudeness = GetRudeness();
        float difficulty = GetDifficulty();

        // Calculate target color based on emotional state
        Color targetColor = CalculateEmotionalColor(niceness, rudeness, difficulty);

        // Calculate target scale based on emotional intensity
        Vector3 targetScale = CalculateEmotionalScale(niceness, rudeness);

        // Calculate target face texture based on emotional state
        Texture2D targetFaceTexture = CalculateEmotionalFaceTexture(niceness, rudeness, difficulty);

        // Smoothly transition to target scale
        currentScale = Vector3.Lerp(currentScale, targetScale, Time.deltaTime * transitionSpeed);

        // Apply scale
        transform.localScale = currentScale;

        // Only apply color changes if enabled
        if (enableColorChanges)
        {
            currentColor = Color.Lerp(currentColor, targetColor, Time.deltaTime * transitionSpeed);
            npcMaterial.color = currentColor;
        }

        // Swap face texture if it changed
        if (targetFaceTexture != null && currentFaceTexture != targetFaceTexture)
        {
            currentFaceTexture = targetFaceTexture;
            ApplyTexture(currentFaceTexture);

            if (showDebugLogs)
            {
                Debug.Log($"[NPCVisualController] Face changed to: {currentFaceTexture.name} (Niceness: {niceness:F2}, Rudeness: {rudeness:F2})");
            }
        }

        // Optional: Make NPC face the player (only if not using fixed position)
        if (!useFixedPosition)
        {
            FacePlayer();
        }
    }

    /// <summary>
    /// Position the NPC across from the player
    /// </summary>
    private void PositionAcrossFromPlayer()
    {
        if (playerCamera == null) return;

        // Position in front of player
        Vector3 forward = playerCamera.forward;
        forward.y = 0; // Keep on horizontal plane
        forward.Normalize();

        Vector3 targetPosition = playerCamera.position + forward * distanceFromPlayer;
        targetPosition.y = playerCamera.position.y + heightOffset;

        transform.position = targetPosition;

        // Face the player
        Vector3 lookDirection = playerCamera.position - transform.position;
        lookDirection.y = 0; // Keep rotation horizontal
        if (lookDirection != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(lookDirection);
        }
    }

    /// <summary>
    /// Make NPC continuously face the player
    /// </summary>
    private void FacePlayer()
    {
        if (playerCamera == null) return;

        Vector3 lookDirection = playerCamera.position - transform.position;
        lookDirection.y = 0; // Keep rotation horizontal

        if (lookDirection != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(lookDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * transitionSpeed);
        }
    }

    /// <summary>
    /// Calculate color based on emotional state
    /// </summary>
    private Color CalculateEmotionalColor(float niceness, float rudeness, float difficulty)
    {
        // Priority: Rudeness > Niceness
        // If rude, show angry colors
        // If not rude but nice, show happy colors
        // Otherwise, neutral

        if (rudeness > 0.7f)
        {
            // Very angry - full red
            return angryColor;
        }
        else if (rudeness > 0.4f)
        {
            // Annoyed - lerp from neutral to orange
            float t = (rudeness - 0.4f) / 0.3f; // Map 0.4-0.7 to 0-1
            return Color.Lerp(neutralColor, annoyedColor, t);
        }
        else if (rudeness > 0.2f)
        {
            // Slightly annoyed - lerp from neutral to slightly annoyed
            float t = (rudeness - 0.2f) / 0.2f; // Map 0.2-0.4 to 0-1
            return Color.Lerp(neutralColor, annoyedColor, t * 0.5f);
        }
        else if (niceness > 0.6f)
        {
            // Very happy/supportive - bright green
            return happyColor;
        }
        else if (niceness > 0.3f)
        {
            // Somewhat happy - lerp from neutral to happy
            float t = (niceness - 0.3f) / 0.3f; // Map 0.3-0.6 to 0-1
            return Color.Lerp(neutralColor, happyColor, t);
        }
        else
        {
            // Neutral
            return neutralColor;
        }
    }

    /// <summary>
    /// Calculate scale based on emotional intensity
    /// </summary>
    private Vector3 CalculateEmotionalScale(float niceness, float rudeness)
    {
        float scaleMultiplier = 1.0f;

        if (rudeness > 0.5f)
        {
            // Angry - shrink/tense up
            scaleMultiplier = Mathf.Lerp(1.0f, angryScaleMultiplier, rudeness);
        }
        else if (niceness > 0.5f)
        {
            // Happy - grow/expand
            scaleMultiplier = Mathf.Lerp(1.0f, happyScaleMultiplier, niceness);
        }

        return baseScale * scaleMultiplier;
    }

    /// <summary>
    /// Calculate which face texture to use based on emotional state
    /// </summary>
    private Texture2D CalculateEmotionalFaceTexture(float niceness, float rudeness, float difficulty)
    {
        // Priority: Rudeness > Niceness
        // Similar logic to color calculation, but with discrete texture swaps

        if (rudeness > 0.7f)
        {
            // Very angry/rude - really sad face
            return reallySadFace != null ? reallySadFace : sadFace;
        }
        else if (rudeness > 0.4f)
        {
            // Annoyed - sad face
            return sadFace != null ? sadFace : neutralFace;
        }
        else if (rudeness > 0.2f)
        {
            // Slightly annoyed - unsure face
            return unsureFace != null ? unsureFace : neutralFace;
        }
        else if (niceness > 0.6f)
        {
            // Very happy/supportive - really happy face
            return reallyHappyFace != null ? reallyHappyFace : happyFace;
        }
        else if (niceness > 0.3f)
        {
            // Somewhat happy - happy face
            return happyFace != null ? happyFace : neutralFace;
        }
        else
        {
            // Neutral
            return neutralFace;
        }
    }

    /// <summary>
    /// Apply texture to material (optimized for URP/Unlit shader)
    /// </summary>
    private void ApplyTexture(Texture2D texture)
    {
        if (npcMaterial == null || texture == null) return;

        // Apply texture to mainTexture (works for most shaders)
        npcMaterial.mainTexture = texture;

        // Apply to URP shader property if available
        if (npcMaterial.HasProperty("_BaseMap"))
        {
            npcMaterial.SetTexture("_BaseMap", texture);
            if (showDebugLogs)
                Debug.Log($"[NPCVisualController] ✓ Applied texture '{texture.name}' to _BaseMap (URP)");
        }

        // Apply to Standard shader property if available
        if (npcMaterial.HasProperty("_MainTex"))
        {
            npcMaterial.SetTexture("_MainTex", texture);
            if (showDebugLogs)
                Debug.Log($"[NPCVisualController] ✓ Applied texture '{texture.name}' to _MainTex");
        }

        // Keep WHITE color so textures show properly! (unless color changes are enabled)
        if (!enableColorChanges)
        {
            Color whiteColor = Color.white;
            npcMaterial.color = whiteColor;

            // Apply to all color properties
            if (npcMaterial.HasProperty("_Color"))
                npcMaterial.SetColor("_Color", whiteColor);
            if (npcMaterial.HasProperty("_BaseColor"))
                npcMaterial.SetColor("_BaseColor", whiteColor);

            if (showDebugLogs)
            {
                Debug.Log($"[NPCVisualController] ✓ Face texture applied with WHITE color!");
            }
        }
        else if (showDebugLogs)
        {
            Debug.Log($"[NPCVisualController] ✓ Face texture applied (color changes enabled)");
        }
    }

    /// <summary>
    /// Get niceness value from ConversationDynamics using reflection (since it's private)
    /// </summary>
    private float GetNiceness()
    {
        if (conversationDynamics == null) return 0f;

        // Parse from personality state string
        string state = conversationDynamics.GetPersonalityState();
        return ParseValueFromState(state, "Niceness:");
    }

    /// <summary>
    /// Get rudeness value from ConversationDynamics
    /// </summary>
    private float GetRudeness()
    {
        if (conversationDynamics == null) return 0f;

        string state = conversationDynamics.GetPersonalityState();
        return ParseValueFromState(state, "Rudeness:");
    }

    /// <summary>
    /// Get difficulty value from ConversationDynamics
    /// </summary>
    private float GetDifficulty()
    {
        if (conversationDynamics == null) return 0f;

        string state = conversationDynamics.GetPersonalityState();
        return ParseValueFromState(state, "Difficulty:");
    }

    /// <summary>
    /// Parse a float value from the personality state string
    /// </summary>
    private float ParseValueFromState(string state, string key)
    {
        try
        {
            int startIndex = state.IndexOf(key);
            if (startIndex == -1) return 0f;

            startIndex += key.Length;
            int endIndex = state.IndexOf("|", startIndex);
            if (endIndex == -1) endIndex = state.Length;

            string valueStr = state.Substring(startIndex, endIndex - startIndex).Trim();

            if (float.TryParse(valueStr, out float value))
            {
                return value;
            }
        }
        catch (System.Exception e)
        {
            if (showDebugLogs)
            {
                Debug.LogWarning($"[NPCVisualController] Error parsing {key}: {e.Message}");
            }
        }

        return 0f;
    }

    /// <summary>
    /// Manually set NPC position (for testing)
    /// </summary>
    public void SetPosition(Vector3 position)
    {
        transform.position = position;

        if (showDebugLogs)
        {
            Debug.Log($"[NPCVisualController] Position manually set to: {position}");
        }
    }

    /// <summary>
    /// Force reposition to fixed position
    /// </summary>
    public void ForceReposition()
    {
        if (useFixedPosition)
        {
            transform.position = fixedPosition;
            transform.localScale = baseScale;

            if (showDebugLogs)
            {
                Debug.Log($"[NPCVisualController] Force repositioned to: {fixedPosition} with scale: {baseScale}");
            }
        }
    }

    /// <summary>
    /// Get current emotional color
    /// </summary>
    public Color GetCurrentColor()
    {
        return currentColor;
    }

    // Debug gizmo
    void OnDrawGizmos()
    {
        if (playerCamera != null)
        {
            // Draw line to player
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(transform.position, playerCamera.position);
        }

        // Draw emotional state indicator
        Gizmos.color = currentColor;
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 2f, 0.2f);
    }
}
