using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// Places world-anchored labels in AR using AR Foundation.
/// Converts grid coordinates to 3D world positions using depth/raycasts.
/// </summary>
[RequireComponent(typeof(AIVisionPointerClient))]
public class AIVisionARAnchorPlacer : MonoBehaviour
{
    [Header("AR Foundation")]
    [Tooltip("AR Raycast Manager for depth-based placement")]
    public ARRaycastManager arRaycastManager;
    
    [Tooltip("AR Anchor Manager for persistent anchors")]
    public ARAnchorManager arAnchorManager;
    
    [Tooltip("Main AR camera")]
    public Camera arCamera;
    
    [Header("Prefabs")]
    [Tooltip("World-space label prefab to spawn at identified locations")]
    public GameObject labelPrefab;
    
    [Header("Fallback Settings")]
    [Tooltip("If AR raycast fails, place label at this distance from camera")]
    public float fallbackDistance = 2f;
    
    [Tooltip("Use Physics raycast as fallback if AR raycast fails")]
    public bool usePhysicsFallback = true;
    
    [Header("Debug")]
    [Tooltip("Show debug visualizations")]
    public bool showDebug = false;
    
    private AIVisionPointerClient _client;
    private List<ARRaycastHit> _arHits = new List<ARRaycastHit>();
    private List<GameObject> _spawnedLabels = new List<GameObject>();
    
    private void Start()
    {
        _client = GetComponent<AIVisionPointerClient>();
        
        if (arCamera == null)
        {
            arCamera = Camera.main;
        }
        
        if (arRaycastManager == null)
        {
            arRaycastManager = FindObjectOfType<ARRaycastManager>();
        }
        
        if (arAnchorManager == null)
        {
            arAnchorManager = FindObjectOfType<ARAnchorManager>();
        }
        
        ValidateSetup();
    }
    
    private void ValidateSetup()
    {
        if (arCamera == null)
        {
            Debug.LogError("[AIVisionARAnchorPlacer] AR Camera not found!");
        }
        
        if (arRaycastManager == null)
        {
            Debug.LogWarning("[AIVisionARAnchorPlacer] ARRaycastManager not found. AR placement will fail.");
        }
        
        if (labelPrefab == null)
        {
            Debug.LogError("[AIVisionARAnchorPlacer] Label prefab not assigned!");
        }
    }
    
    /// <summary>
    /// Places a label based on AI vision result
    /// </summary>
    public void PlaceFromResult(AIVisionPointerResult result)
    {
        if (result == null || !result.IsValid())
        {
            Debug.LogWarning("[AIVisionARAnchorPlacer] Invalid result provided");
            return;
        }
        
        if (labelPrefab == null)
        {
            Debug.LogError("[AIVisionARAnchorPlacer] Label prefab is not assigned!");
            return;
        }
        
        // Convert grid coordinates to viewport
        Vector2 viewport = _client.GridToViewport(result.x, result.y);
        
        // Convert to screen point
        Vector3 screenPoint = arCamera.ViewportToScreenPoint(new Vector3(viewport.x, viewport.y, 0));
        
        if (showDebug)
        {
            Debug.Log($"[AIVisionARAnchorPlacer] Grid ({result.x}, {result.y}) -> Viewport ({viewport.x:F2}, {viewport.y:F2}) -> Screen ({screenPoint.x:F0}, {screenPoint.y:F0})");
        }
        
        // Try AR Foundation raycast first
        Vector3? worldPosition = TryARRaycast(screenPoint);
        
        // Fallback to Physics raycast
        if (!worldPosition.HasValue && usePhysicsFallback)
        {
            worldPosition = TryPhysicsRaycast(viewport);
        }
        
        // Final fallback: place at fixed distance
        if (!worldPosition.HasValue)
        {
            worldPosition = GetFallbackPosition(viewport);
            Debug.LogWarning($"[AIVisionARAnchorPlacer] No raycast hit. Using fallback position at {fallbackDistance}m");
        }
        
        // Spawn label at world position
        if (worldPosition.HasValue)
        {
            SpawnLabel(worldPosition.Value, result);
        }
    }
    
    /// <summary>
    /// Attempts to place using AR Foundation raycast with depth
    /// </summary>
    private Vector3? TryARRaycast(Vector3 screenPoint)
    {
        if (arRaycastManager == null) return null;
        
        // Perform AR raycast
        _arHits.Clear();
        bool hitDetected = arRaycastManager.Raycast(
            screenPoint,
            _arHits,
            TrackableType.PlaneWithinPolygon | TrackableType.FeaturePoint | TrackableType.Depth
        );
        
        if (hitDetected && _arHits.Count > 0)
        {
            // Use the closest hit
            ARRaycastHit hit = _arHits[0];
            
            if (showDebug)
            {
                Debug.Log($"[AIVisionARAnchorPlacer] AR Raycast hit at {hit.pose.position} (distance: {hit.distance:F2}m)");
            }
            
            return hit.pose.position;
        }
        
        return null;
    }
    
    /// <summary>
    /// Fallback: Physics raycast into the scene
    /// </summary>
    private Vector3? TryPhysicsRaycast(Vector2 viewport)
    {
        Ray ray = arCamera.ViewportPointToRay(new Vector3(viewport.x, viewport.y, 0));
        
        if (Physics.Raycast(ray, out RaycastHit hit, 100f))
        {
            if (showDebug)
            {
                Debug.Log($"[AIVisionARAnchorPlacer] Physics Raycast hit {hit.collider.name} at {hit.point}");
            }
            
            return hit.point;
        }
        
        return null;
    }
    
    /// <summary>
    /// Final fallback: place at fixed distance along viewport ray
    /// </summary>
    private Vector3 GetFallbackPosition(Vector2 viewport)
    {
        Ray ray = arCamera.ViewportPointToRay(new Vector3(viewport.x, viewport.y, 0));
        return ray.origin + ray.direction * fallbackDistance;
    }
    
    /// <summary>
    /// Spawns the label prefab at the world position
    /// </summary>
    private void SpawnLabel(Vector3 worldPosition, AIVisionPointerResult result)
    {
        // Instantiate label
        GameObject label = Instantiate(labelPrefab, worldPosition, Quaternion.identity);
        
        // Set label text
        SetLabelText(label, result.label, result.reason);
        
        // Optional: Create AR anchor for persistence
        if (arAnchorManager != null)
        {
            AttachARAnchor(label, worldPosition);
        }
        
        // Track spawned labels
        _spawnedLabels.Add(label);
        
        Debug.Log($"[AIVisionARAnchorPlacer] Spawned label '{result.label}' at {worldPosition}");
    }
    
    /// <summary>
    /// Sets the text on the label prefab (supports various text components)
    /// </summary>
    private void SetLabelText(GameObject label, string primaryText, string secondaryText)
    {
        string displayText = !string.IsNullOrEmpty(primaryText) ? primaryText : secondaryText;
        
        // Try TextMeshPro
        var tmpText = label.GetComponentInChildren<TMPro.TextMeshPro>();
        if (tmpText != null)
        {
            tmpText.text = displayText;
            return;
        }
        
        var tmpUI = label.GetComponentInChildren<TMPro.TextMeshProUGUI>();
        if (tmpUI != null)
        {
            tmpUI.text = displayText;
            return;
        }
        
        // Try legacy Text
        var text = label.GetComponentInChildren<UnityEngine.UI.Text>();
        if (text != null)
        {
            text.text = displayText;
            return;
        }
        
        Debug.LogWarning($"[AIVisionARAnchorPlacer] No text component found on label prefab!");
    }
    
    /// <summary>
    /// Attaches an AR anchor to the label for persistence
    /// </summary>
    private void AttachARAnchor(GameObject label, Vector3 position)
    {
        try
        {
            // Create anchor GameObject
            GameObject anchorGO = new GameObject("AI_LabelAnchor");
            anchorGO.transform.position = position;
            
            // Add ARAnchor component
            var anchor = anchorGO.AddComponent<ARAnchor>();
            
            // Parent label to anchor
            label.transform.SetParent(anchorGO.transform, true);
            
            if (showDebug)
            {
                Debug.Log($"[AIVisionARAnchorPlacer] Attached AR anchor at {position}");
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[AIVisionARAnchorPlacer] Failed to create AR anchor: {ex.Message}");
        }
    }
    
    /// <summary>
    /// Clears all spawned labels
    /// </summary>
    public void ClearAllLabels()
    {
        foreach (var label in _spawnedLabels)
        {
            if (label != null)
            {
                // Destroy parent if it's an anchor
                var parent = label.transform.parent;
                if (parent != null && parent.GetComponent<ARAnchor>() != null)
                {
                    Destroy(parent.gameObject);
                }
                else
                {
                    Destroy(label);
                }
            }
        }
        
        _spawnedLabels.Clear();
        Debug.Log("[AIVisionARAnchorPlacer] Cleared all labels");
    }
    
    /// <summary>
    /// Removes the most recently placed label
    /// </summary>
    public void RemoveLastLabel()
    {
        if (_spawnedLabels.Count > 0)
        {
            var lastLabel = _spawnedLabels[_spawnedLabels.Count - 1];
            _spawnedLabels.RemoveAt(_spawnedLabels.Count - 1);
            
            if (lastLabel != null)
            {
                var parent = lastLabel.transform.parent;
                if (parent != null && parent.GetComponent<ARAnchor>() != null)
                {
                    Destroy(parent.gameObject);
                }
                else
                {
                    Destroy(lastLabel);
                }
            }
        }
    }
}
