using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using Newtonsoft.Json;

/// <summary>
/// Result from AI vision pointer query containing grid coordinates and label info
/// </summary>
[Serializable]
public class AIVisionPointerResult
{
    public int x;
    public int y;
    public string label;
    public string reason;
    
    /// <summary>
    /// Returns true if the result contains valid data
    /// </summary>
    public bool IsValid()
    {
        return !string.IsNullOrEmpty(label) || !string.IsNullOrEmpty(reason);
    }
}

/// <summary>
/// Captures camera view with grid overlay and sends to AI vision backend.
/// Receives grid coordinates identifying objects in the scene.
/// </summary>
public class AIVisionPointerClient : MonoBehaviour
{
    [Header("Camera Configuration")]
    [Tooltip("Camera that captures the scene with grid overlay")]
    public Camera aiCamera;
    
    [Tooltip("Width of captured image")]
    public int captureWidth = 1920;
    
    [Tooltip("Height of captured image")]
    public int captureHeight = 1080;
    
    [Header("Grid Configuration")]
    [Tooltip("Number of grid columns (must match GridGenerator)")]
    public int gridCols = 44;
    
    [Tooltip("Number of grid rows (must match GridGenerator)")]
    public int gridRows = 44;
    
    [Header("Backend Configuration")]
    [Tooltip("Backend API endpoint URL")]
    public string backendUrl = "http://localhost:5000/api/vision-pointer";
    
    [Tooltip("Timeout in seconds for API requests")]
    public float requestTimeout = 10f;
    
    [Header("Debug")]
    [Tooltip("Log detailed debug information")]
    public bool debugMode = false;
    
    [Tooltip("Save captured images to disk for debugging")]
    public bool saveCaptureToFile = false;
    
    private RenderTexture _captureRT;
    
    private void Start()
    {
        if (aiCamera == null)
        {
            Debug.LogError("[AIVisionPointerClient] AI Camera is not assigned!");
            enabled = false;
            return;
        }
        
        // Create RenderTexture for capturing
        _captureRT = new RenderTexture(captureWidth, captureHeight, 24);
        _captureRT.name = "AI_CaptureRT";
        aiCamera.targetTexture = _captureRT;
    }
    
    private void OnDestroy()
    {
        if (_captureRT != null)
        {
            aiCamera.targetTexture = null;
            _captureRT.Release();
            Destroy(_captureRT);
        }
    }
    
    /// <summary>
    /// Captures the current camera view as a Texture2D
    /// </summary>
    public Texture2D CaptureCamera()
    {
        if (aiCamera == null || _captureRT == null)
        {
            Debug.LogError("[AIVisionPointerClient] Camera or RenderTexture not initialized!");
            return null;
        }
        
        // Render camera to RenderTexture
        aiCamera.Render();
        
        // Read pixels from RenderTexture
        RenderTexture.active = _captureRT;
        
        Texture2D texture = new Texture2D(captureWidth, captureHeight, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0, 0, captureWidth, captureHeight), 0, 0);
        texture.Apply();
        
        RenderTexture.active = null;
        
        if (debugMode)
        {
            Debug.Log($"[AIVisionPointerClient] Captured {captureWidth}x{captureHeight} image");
        }
        
        // Optional: Save to file for debugging
        if (saveCaptureToFile)
        {
            byte[] bytes = texture.EncodeToPNG();
            string filename = $"AICapture_{DateTime.Now:yyyyMMdd_HHmmss}.png";
            string path = System.IO.Path.Combine(Application.persistentDataPath, filename);
            System.IO.File.WriteAllBytes(path, bytes);
            Debug.Log($"[AIVisionPointerClient] Saved capture to: {path}");
        }
        
        return texture;
    }
    
    /// <summary>
    /// Sends a vision pointer query to the backend AI
    /// </summary>
    /// <param name="question">User's question (e.g., "Where is the power button?")</param>
    /// <param name="onResult">Callback invoked with the result</param>
    public async Task<AIVisionPointerResult> RequestPointerAsync(string question)
    {
        if (string.IsNullOrWhiteSpace(question))
        {
            Debug.LogWarning("[AIVisionPointerClient] Question is empty!");
            return null;
        }
        
        // Capture image
        Texture2D capture = CaptureCamera();
        if (capture == null)
        {
            Debug.LogError("[AIVisionPointerClient] Failed to capture camera!");
            return null;
        }
        
        try
        {
            // Encode image as PNG
            byte[] imageBytes = capture.EncodeToPNG();
            Destroy(capture); // Clean up texture
            
            if (debugMode)
            {
                Debug.Log($"[AIVisionPointerClient] Sending request: '{question}' with {imageBytes.Length} byte image");
            }
            
            // Create multipart form data
            WWWForm form = new WWWForm();
            form.AddField("question", question);
            form.AddField("gridCols", gridCols);
            form.AddField("gridRows", gridRows);
            form.AddBinaryData("image", imageBytes, "capture.png", "image/png");
            
            // Send request
            using (UnityWebRequest request = UnityWebRequest.Post(backendUrl, form))
            {
                request.timeout = (int)requestTimeout;
                
                var operation = request.SendWebRequest();
                
                // Wait for completion
                while (!operation.isDone)
                {
                    await Task.Yield();
                }
                
                // Check for errors
                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogError($"[AIVisionPointerClient] Request failed: {request.error}\n{request.downloadHandler.text}");
                    return null;
                }
                
                // Parse response
                string jsonResponse = request.downloadHandler.text;
                
                if (debugMode)
                {
                    Debug.Log($"[AIVisionPointerClient] Response: {jsonResponse}");
                }
                
                AIVisionPointerResult result = ParseResponse(jsonResponse);
                
                if (result != null && result.IsValid())
                {
                    Debug.Log($"[AIVisionPointerClient] AI identified: '{result.label}' at grid ({result.x}, {result.y})");
                }
                else
                {
                    Debug.LogWarning("[AIVisionPointerClient] AI did not find the requested object");
                }
                
                return result;
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[AIVisionPointerClient] Exception: {ex.Message}\n{ex.StackTrace}");
            return null;
        }
    }
    
    /// <summary>
    /// Parses JSON response from backend with robust error handling
    /// </summary>
    private AIVisionPointerResult ParseResponse(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            Debug.LogWarning("[AIVisionPointerClient] Empty response from backend");
            return null;
        }
        
        try
        {
            AIVisionPointerResult result = JsonConvert.DeserializeObject<AIVisionPointerResult>(json);
            
            if (result == null)
            {
                Debug.LogWarning("[AIVisionPointerClient] Failed to deserialize response");
                return null;
            }
            
            // Clamp coordinates to valid grid range
            result.x = Mathf.Clamp(result.x, 0, gridCols - 1);
            result.y = Mathf.Clamp(result.y, 0, gridRows - 1);
            
            // Validate result
            if (!result.IsValid())
            {
                Debug.LogWarning("[AIVisionPointerClient] Result has no label or reason");
                return null;
            }
            
            return result;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[AIVisionPointerClient] JSON parse error: {ex.Message}\nJSON: {json}");
            return null;
        }
    }
    
    /// <summary>
    /// Converts grid coordinates to normalized viewport coordinates (0-1 range)
    /// </summary>
    public Vector2 GridToViewport(int gridX, int gridY)
    {
        // Grid origin is top-left (0,0)
        // Viewport origin is bottom-left (0,0)
        float u = (gridX + 0.5f) / gridCols;
        float v = 1f - (gridY + 0.5f) / gridRows; // Flip Y
        
        return new Vector2(u, v);
    }
    
    /// <summary>
    /// Converts grid coordinates to screen point
    /// </summary>
    public Vector3 GridToScreenPoint(int gridX, int gridY, Camera camera)
    {
        Vector2 viewport = GridToViewport(gridX, gridY);
        return camera.ViewportToScreenPoint(new Vector3(viewport.x, viewport.y, 0));
    }
}
