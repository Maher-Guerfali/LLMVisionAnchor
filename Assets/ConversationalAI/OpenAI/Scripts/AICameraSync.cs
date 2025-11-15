using UnityEngine;

/// <summary>
/// Synchronizes a secondary AI capture camera with the main camera.
/// Copies position, rotation, and field of view each frame to ensure
/// the AI sees exactly what the user sees (plus the grid overlay).
/// </summary>
public class AICameraSync : MonoBehaviour
{
    [Header("Camera References")]
    [Tooltip("Main camera that the user sees through (player/AR camera)")]
    public Camera mainCamera;
    
    [Tooltip("AI capture camera that renders to a RenderTexture (this camera)")]
    public Camera aiCamera;
    
    [Header("Sync Settings")]
    [Tooltip("Sync position and rotation")]
    public bool syncTransform = true;
    
    [Tooltip("Sync field of view")]
    public bool syncFOV = true;
    
    [Tooltip("Sync near/far clip planes")]
    public bool syncClipPlanes = true;
    
    private void Start()
    {
        // Auto-assign if not set
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
            if (mainCamera == null)
            {
                Debug.LogError("[AICameraSync] No main camera found! Please assign manually.");
                enabled = false;
                return;
            }
        }
        
        if (aiCamera == null)
        {
            aiCamera = GetComponent<Camera>();
            if (aiCamera == null)
            {
                Debug.LogError("[AICameraSync] No Camera component found on this GameObject!");
                enabled = false;
                return;
            }
        }
        
        // Initial sync
        SyncCamera();
    }
    
    private void LateUpdate()
    {
        SyncCamera();
    }
    
    /// <summary>
    /// Synchronizes the AI camera with the main camera
    /// </summary>
    private void SyncCamera()
    {
        if (mainCamera == null || aiCamera == null) return;
        
        // Sync transform
        if (syncTransform)
        {
            aiCamera.transform.position = mainCamera.transform.position;
            aiCamera.transform.rotation = mainCamera.transform.rotation;
        }
        
        // Sync field of view
        if (syncFOV)
        {
            aiCamera.fieldOfView = mainCamera.fieldOfView;
        }
        
        // Sync clip planes
        if (syncClipPlanes)
        {
            aiCamera.nearClipPlane = mainCamera.nearClipPlane;
            aiCamera.farClipPlane = mainCamera.farClipPlane;
        }
    }
}
