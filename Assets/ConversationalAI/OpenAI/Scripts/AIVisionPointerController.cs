using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// Main orchestrator for AI Vision Pointer system.
/// Coordinates between client, AR placer, and VR placer based on mode.
/// </summary>
public class AIVisionPointerController : MonoBehaviour
{
    [Header("Components")]
    [Tooltip("AI Vision client for capturing and querying")]
    public AIVisionPointerClient client;
    
    [Tooltip("AR placer for AR Foundation mode")]
    public AIVisionARAnchorPlacer arPlacer;
    
    [Tooltip("VR placer for fallback/VR mode")]
    public AIVisionVRMarkerPlacer vrPlacer;
    
    [Header("Mode Settings")]
    [Tooltip("Current operating mode")]
    public OperatingMode mode = OperatingMode.Auto;
    
    [Tooltip("Enable auto-mode detection (tries AR first, falls back to VR)")]
    public bool autoDetectMode = true;
    
    [Header("Behavior")]
    [Tooltip("Clear previous labels before placing new ones")]
    public bool clearBeforePlacing = false;
    
    [Tooltip("Maximum concurrent requests (prevents spam)")]
    public int maxConcurrentRequests = 1;
    
    [Header("Debug")]
    [Tooltip("Enable detailed logging")]
    public bool debugMode = false;
    
    private int _activeRequests = 0;
    private bool _isARAvailable = false;
    
    public enum OperatingMode
    {
        Auto,      // Auto-detect AR/VR
        AR,        // Force AR mode
        VR         // Force VR mode
    }
    
    private void Start()
    {
        ValidateSetup();
        DetectARAvailability();
    }
    
    private void ValidateSetup()
    {
        if (client == null)
        {
            client = GetComponent<AIVisionPointerClient>();
            if (client == null)
            {
                Debug.LogError("[AIVisionPointerController] AIVisionPointerClient not found!");
            }
        }
        
        if (arPlacer == null)
        {
            arPlacer = GetComponent<AIVisionARAnchorPlacer>();
        }
        
        if (vrPlacer == null)
        {
            vrPlacer = GetComponent<AIVisionVRMarkerPlacer>();
        }
        
        if (arPlacer == null && vrPlacer == null)
        {
            Debug.LogError("[AIVisionPointerController] No placer components found! Add AIVisionARAnchorPlacer or AIVisionVRMarkerPlacer.");
        }
    }
    
    private void DetectARAvailability()
    {
        // Check if AR Foundation components are available
        var arRaycastManager = FindObjectOfType<UnityEngine.XR.ARFoundation.ARRaycastManager>();
        _isARAvailable = (arRaycastManager != null);
        
        if (debugMode)
        {
            Debug.Log($"[AIVisionPointerController] AR Available: {_isARAvailable}");
        }
    }
    
    /// <summary>
    /// Main entry point for user queries (from UI or voice input)
    /// </summary>
    public async void OnUserAsk(string question)
    {
        await OnUserAskAsync(question);
    }
    
    /// <summary>
    /// Async version of OnUserAsk
    /// </summary>
    public async Task OnUserAskAsync(string question)
    {
        if (string.IsNullOrWhiteSpace(question))
        {
            Debug.LogWarning("[AIVisionPointerController] Empty question provided");
            return;
        }
        
        // Rate limiting
        if (_activeRequests >= maxConcurrentRequests)
        {
            Debug.LogWarning("[AIVisionPointerController] Too many concurrent requests. Please wait.");
            return;
        }
        
        _activeRequests++;
        
        try
        {
            if (debugMode)
            {
                Debug.Log($"[AIVisionPointerController] Processing question: '{question}'");
            }
            
            // Clear previous labels if configured
            if (clearBeforePlacing)
            {
                ClearAllLabels();
            }
            
            // Request AI vision pointer
            AIVisionPointerResult result = await client.RequestPointerAsync(question);
            
            if (result == null || !result.IsValid())
            {
                Debug.LogWarning($"[AIVisionPointerController] No valid result for question: '{question}'");
                return;
            }
            
            // Determine operating mode
            bool useARMode = ShouldUseARMode();
            
            if (debugMode)
            {
                Debug.Log($"[AIVisionPointerController] Using {(useARMode ? "AR" : "VR")} mode");
            }
            
            // Place marker/label
            if (useARMode && arPlacer != null)
            {
                arPlacer.PlaceFromResult(result);
            }
            else if (!useARMode && vrPlacer != null)
            {
                vrPlacer.PlaceFromResult(result);
            }
            else
            {
                Debug.LogError("[AIVisionPointerController] No suitable placer available for current mode!");
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[AIVisionPointerController] Exception: {ex.Message}\n{ex.StackTrace}");
        }
        finally
        {
            _activeRequests--;
        }
    }
    
    /// <summary>
    /// Determines whether to use AR or VR mode
    /// </summary>
    private bool ShouldUseARMode()
    {
        switch (mode)
        {
            case OperatingMode.AR:
                return true;
            
            case OperatingMode.VR:
                return false;
            
            case OperatingMode.Auto:
            default:
                return _isARAvailable && arPlacer != null;
        }
    }
    
    /// <summary>
    /// Clears all placed labels/markers
    /// </summary>
    public void ClearAllLabels()
    {
        if (arPlacer != null)
        {
            arPlacer.ClearAllLabels();
        }
        
        if (vrPlacer != null)
        {
            vrPlacer.ClearAllMarkers();
        }
    }
    
    /// <summary>
    /// Removes the last placed label/marker
    /// </summary>
    public void RemoveLastLabel()
    {
        bool useARMode = ShouldUseARMode();
        
        if (useARMode && arPlacer != null)
        {
            arPlacer.RemoveLastLabel();
        }
        else if (!useARMode && vrPlacer != null)
        {
            vrPlacer.RemoveLastMarker();
        }
    }
    
    /// <summary>
    /// Forces AR mode
    /// </summary>
    public void SetARMode()
    {
        mode = OperatingMode.AR;
        if (debugMode)
        {
            Debug.Log("[AIVisionPointerController] Mode set to AR");
        }
    }
    
    /// <summary>
    /// Forces VR mode
    /// </summary>
    public void SetVRMode()
    {
        mode = OperatingMode.VR;
        if (debugMode)
        {
            Debug.Log("[AIVisionPointerController] Mode set to VR");
        }
    }
    
    /// <summary>
    /// Enables auto-detection mode
    /// </summary>
    public void SetAutoMode()
    {
        mode = OperatingMode.Auto;
        DetectARAvailability();
        if (debugMode)
        {
            Debug.Log("[AIVisionPointerController] Mode set to Auto");
        }
    }
}
