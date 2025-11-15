using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// VR fallback marker placer using Unity Physics raycasts.
/// Used when AR Foundation is not available or in pure VR mode.
/// </summary>
[RequireComponent(typeof(AIVisionPointerClient))]
public class AIVisionVRMarkerPlacer : MonoBehaviour
{
    [Header("Camera")]
    [Tooltip("Main VR camera")]
    public Camera vrCamera;
    
    [Header("Prefabs")]
    [Tooltip("World-space marker prefab to spawn at identified locations")]
    public GameObject markerPrefab;
    
    [Header("Raycast Settings")]
    [Tooltip("Maximum raycast distance")]
    public float maxRaycastDistance = 100f;
    
    [Tooltip("Layer mask for raycast (what can be hit)")]
    public LayerMask raycastLayerMask = ~0; // Everything
    
    [Tooltip("If raycast fails, place marker at this distance")]
    public float fallbackDistance = 2f;
    
    [Header("Debug")]
    [Tooltip("Show debug visualizations")]
    public bool showDebug = false;
    
    [Tooltip("Draw debug rays")]
    public bool drawDebugRays = false;
    
    private AIVisionPointerClient _client;
    private List<GameObject> _spawnedMarkers = new List<GameObject>();
    
    private void Start()
    {
        _client = GetComponent<AIVisionPointerClient>();
        
        if (vrCamera == null)
        {
            vrCamera = Camera.main;
        }
        
        ValidateSetup();
    }
    
    private void ValidateSetup()
    {
        if (vrCamera == null)
        {
            Debug.LogError("[AIVisionVRMarkerPlacer] VR Camera not found!");
        }
        
        if (markerPrefab == null)
        {
            Debug.LogError("[AIVisionVRMarkerPlacer] Marker prefab not assigned!");
        }
    }
    
    /// <summary>
    /// Places a marker based on AI vision result
    /// </summary>
    public void PlaceFromResult(AIVisionPointerResult result)
    {
        if (result == null || !result.IsValid())
        {
            Debug.LogWarning("[AIVisionVRMarkerPlacer] Invalid result provided");
            return;
        }
        
        if (markerPrefab == null)
        {
            Debug.LogError("[AIVisionVRMarkerPlacer] Marker prefab is not assigned!");
            return;
        }
        
        // Convert grid coordinates to viewport
        Vector2 viewport = _client.GridToViewport(result.x, result.y);
        
        if (showDebug)
        {
            Debug.Log($"[AIVisionVRMarkerPlacer] Grid ({result.x}, {result.y}) -> Viewport ({viewport.x:F2}, {viewport.y:F2})");
        }
        
        // Perform raycast
        Ray ray = vrCamera.ViewportPointToRay(new Vector3(viewport.x, viewport.y, 0));
        Vector3 worldPosition;
        bool hitDetected = false;
        
        if (Physics.Raycast(ray, out RaycastHit hit, maxRaycastDistance, raycastLayerMask))
        {
            worldPosition = hit.point;
            hitDetected = true;
            
            if (showDebug)
            {
                Debug.Log($"[AIVisionVRMarkerPlacer] Raycast hit {hit.collider.name} at {hit.point} (distance: {hit.distance:F2}m)");
            }
        }
        else
        {
            // Fallback: place at fixed distance
            worldPosition = ray.origin + ray.direction * fallbackDistance;
            
            if (showDebug)
            {
                Debug.LogWarning($"[AIVisionVRMarkerPlacer] No raycast hit. Using fallback position at {fallbackDistance}m");
            }
        }
        
        // Debug visualization
        if (drawDebugRays)
        {
            Debug.DrawRay(ray.origin, ray.direction * (hitDetected ? hit.distance : fallbackDistance), 
                hitDetected ? Color.green : Color.red, 5f);
        }
        
        // Spawn marker
        SpawnMarker(worldPosition, result);
    }
    
    /// <summary>
    /// Spawns the marker prefab at the world position
    /// </summary>
    private void SpawnMarker(Vector3 worldPosition, AIVisionPointerResult result)
    {
        // Instantiate marker
        GameObject marker = Instantiate(markerPrefab, worldPosition, Quaternion.identity);
        
        // Orient marker to face camera
        marker.transform.LookAt(vrCamera.transform);
        marker.transform.Rotate(0, 180f, 0); // Flip to face away from camera
        
        // Set marker text
        SetMarkerText(marker, result.label, result.reason);
        
        // Track spawned markers
        _spawnedMarkers.Add(marker);
        
        Debug.Log($"[AIVisionVRMarkerPlacer] Spawned marker '{result.label}' at {worldPosition}");
    }
    
    /// <summary>
    /// Sets the text on the marker prefab (supports various text components)
    /// </summary>
    private void SetMarkerText(GameObject marker, string primaryText, string secondaryText)
    {
        string displayText = !string.IsNullOrEmpty(primaryText) ? primaryText : secondaryText;
        
        // Try TextMeshPro
        var tmpText = marker.GetComponentInChildren<TMPro.TextMeshPro>();
        if (tmpText != null)
        {
            tmpText.text = displayText;
            return;
        }
        
        var tmpUI = marker.GetComponentInChildren<TMPro.TextMeshProUGUI>();
        if (tmpUI != null)
        {
            tmpUI.text = displayText;
            return;
        }
        
        // Try legacy Text
        var text = marker.GetComponentInChildren<UnityEngine.UI.Text>();
        if (text != null)
        {
            text.text = displayText;
            return;
        }
        
        Debug.LogWarning($"[AIVisionVRMarkerPlacer] No text component found on marker prefab!");
    }
    
    /// <summary>
    /// Clears all spawned markers
    /// </summary>
    public void ClearAllMarkers()
    {
        foreach (var marker in _spawnedMarkers)
        {
            if (marker != null)
            {
                Destroy(marker);
            }
        }
        
        _spawnedMarkers.Clear();
        Debug.Log("[AIVisionVRMarkerPlacer] Cleared all markers");
    }
    
    /// <summary>
    /// Removes the most recently placed marker
    /// </summary>
    public void RemoveLastMarker()
    {
        if (_spawnedMarkers.Count > 0)
        {
            var lastMarker = _spawnedMarkers[_spawnedMarkers.Count - 1];
            _spawnedMarkers.RemoveAt(_spawnedMarkers.Count - 1);
            
            if (lastMarker != null)
            {
                Destroy(lastMarker);
            }
        }
    }
    
    /// <summary>
    /// Tests raycast at viewport position (for debugging)
    /// </summary>
    [ContextMenu("Test Center Raycast")]
    private void TestCenterRaycast()
    {
        if (vrCamera == null) return;
        
        Ray ray = vrCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        
        if (Physics.Raycast(ray, out RaycastHit hit, maxRaycastDistance, raycastLayerMask))
        {
            Debug.Log($"Center raycast hit: {hit.collider.name} at {hit.point} (distance: {hit.distance:F2}m)");
            Debug.DrawRay(ray.origin, ray.direction * hit.distance, Color.green, 5f);
        }
        else
        {
            Debug.Log($"Center raycast missed. Using fallback at {fallbackDistance}m");
            Debug.DrawRay(ray.origin, ray.direction * fallbackDistance, Color.red, 5f);
        }
    }
}
