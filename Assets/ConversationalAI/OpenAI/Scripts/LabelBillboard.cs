using UnityEngine;

/// <summary>
/// Makes a GameObject always face the camera (billboard effect).
/// Useful for world-space labels and markers.
/// </summary>
public class LabelBillboard : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("Camera to face towards (auto-detects if null)")]
    public Camera targetCamera;
    
    [Tooltip("Lock rotation on specific axes")]
    public bool lockX = false;
    public bool lockY = false;
    public bool lockZ = false;
    
    [Tooltip("Update method")]
    public UpdateMode updateMode = UpdateMode.LateUpdate;
    
    [Tooltip("Invert forward direction (face away from camera)")]
    public bool invertForward = false;
    
    public enum UpdateMode
    {
        Update,
        LateUpdate,
        FixedUpdate
    }
    
    private void Start()
    {
        // Auto-detect main camera if not assigned
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
            
            if (targetCamera == null)
            {
                Debug.LogWarning("[LabelBillboard] No camera found! Billboard will not work.");
                enabled = false;
            }
        }
    }
    
    private void Update()
    {
        if (updateMode == UpdateMode.Update)
        {
            FaceCamera();
        }
    }
    
    private void LateUpdate()
    {
        if (updateMode == UpdateMode.LateUpdate)
        {
            FaceCamera();
        }
    }
    
    private void FixedUpdate()
    {
        if (updateMode == UpdateMode.FixedUpdate)
        {
            FaceCamera();
        }
    }
    
    /// <summary>
    /// Rotates this object to face the camera
    /// </summary>
    private void FaceCamera()
    {
        if (targetCamera == null) return;
        
        // Calculate direction to camera
        Vector3 directionToCamera = targetCamera.transform.position - transform.position;
        
        // Invert if needed
        if (invertForward)
        {
            directionToCamera = -directionToCamera;
        }
        
        // Apply axis locks
        if (lockX) directionToCamera.x = 0;
        if (lockY) directionToCamera.y = 0;
        if (lockZ) directionToCamera.z = 0;
        
        // Avoid zero-length vector
        if (directionToCamera.sqrMagnitude < 0.001f)
        {
            return;
        }
        
        // Look at camera
        transform.rotation = Quaternion.LookRotation(directionToCamera);
    }
    
    /// <summary>
    /// Alternative: Simple billboard that always faces camera without rotation constraints
    /// </summary>
    private void SimpleFaceCamera()
    {
        if (targetCamera == null) return;
        
        // Match camera rotation exactly
        transform.rotation = targetCamera.transform.rotation;
        
        if (invertForward)
        {
            transform.Rotate(0, 180f, 0);
        }
    }
    
    /// <summary>
    /// Sets a new target camera at runtime
    /// </summary>
    public void SetTargetCamera(Camera newCamera)
    {
        targetCamera = newCamera;
    }
}
