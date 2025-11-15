using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace OpenAI
{
    /// <summary>
    /// Integrates AI Vision Pointer with the existing RealtimeConversationManager.
    /// Registers vision pointer tools so users can ask "Where is X?" via voice.
    /// </summary>
    public class AIVisionBackendIntegration : MonoBehaviour
    {
        [Header("Vision System")]
        [Tooltip("AI Vision Pointer Controller")]
        public AIVisionPointerController visionController;
        
        [Header("Integration Settings")]
        [Tooltip("Enable automatic tool registration on start")]
        public bool registerOnStart = true;
        
        [Tooltip("Prefix for tool methods (leave empty for direct names)")]
        public string toolPrefix = "Vision_";
        
        [Header("Debug")]
        [Tooltip("Enable detailed logging")]
        public bool debugMode = false;
        
        private void Start()
        {
            if (visionController == null)
            {
                visionController = FindObjectOfType<AIVisionPointerController>();
            }
            
            if (visionController == null)
            {
                Debug.LogError("[AIVisionBackendIntegration] AIVisionPointerController not found!");
                enabled = false;
                return;
            }
            
            if (registerOnStart)
            {
                RegisterVisionTools();
            }
        }
        
        /// <summary>
        /// Registers vision pointer tools with the AgentToolRegistry
        /// </summary>
        public void RegisterVisionTools()
        {
            // Register "locate_object" tool
            var locateSpec = new JObject
            {
                ["type"] = "function",
                ["name"] = "locate_object",
                ["description"] = "Locates and identifies objects in the user's camera view. Use this when the user asks 'where is X?' or 'find the X' or 'point to X'. Places a visual marker in 3D space at the object's location.",
                ["parameters"] = new JObject
                {
                    ["type"] = "object",
                    ["properties"] = new JObject
                    {
                        ["object_name"] = new JObject
                        {
                            ["type"] = "string",
                            ["description"] = "The name or description of the object to locate (e.g., 'power button', 'pump', 'red lever')"
                        }
                    },
                    ["required"] = new JArray { "object_name" }
                }
            };
            
            AgentToolRegistry.Register("locate_object", Vision_LocateObject, locateSpec);
            
            // Register "clear_markers" tool
            var clearSpec = new JObject
            {
                ["type"] = "function",
                ["name"] = "clear_markers",
                ["description"] = "Clears all visual markers and labels from the scene. Use when user says 'clear markers', 'remove labels', or 'start fresh'.",
                ["parameters"] = new JObject
                {
                    ["type"] = "object",
                    ["properties"] = new JObject()
                }
            };
            
            AgentToolRegistry.Register("clear_markers", Vision_ClearMarkers, clearSpec);
            
            Debug.Log("[AIVisionBackendIntegration] Registered vision pointer tools with AI agent");
        }
        
        /// <summary>
        /// Tool handler: Locates an object in the camera view
        /// </summary>
        private async Task<JObject> Vision_LocateObject(JObject args)
        {
            try
            {
                string objectName = args?.Value<string>("object_name");
                
                if (string.IsNullOrWhiteSpace(objectName))
                {
                    return new JObject
                    {
                        ["success"] = false,
                        ["message"] = "No object name provided"
                    };
                }
                
                if (debugMode)
                {
                    Debug.Log($"[AIVisionBackendIntegration] Locating object: '{objectName}'");
                }
                
                // Format question for vision API
                string question = $"Locate the {objectName} in this image";
                
                // Request vision pointer
                await visionController.OnUserAskAsync(question);
                
                return new JObject
                {
                    ["success"] = true,
                    ["object"] = objectName,
                    ["message"] = $"Searching for {objectName} in camera view"
                };
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[AIVisionBackendIntegration] Error in Vision_LocateObject: {ex.Message}");
                return new JObject
                {
                    ["success"] = false,
                    ["error"] = ex.Message
                };
            }
        }
        
        /// <summary>
        /// Tool handler: Clears all markers
        /// </summary>
        private async Task<JObject> Vision_ClearMarkers(JObject args)
        {
            try
            {
                if (debugMode)
                {
                    Debug.Log("[AIVisionBackendIntegration] Clearing all markers");
                }
                
                visionController.ClearAllLabels();
                
                await Task.Yield();
                
                return new JObject
                {
                    ["success"] = true,
                    ["message"] = "All markers cleared"
                };
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[AIVisionBackendIntegration] Error in Vision_ClearMarkers: {ex.Message}");
                return new JObject
                {
                    ["success"] = false,
                    ["error"] = ex.Message
                };
            }
        }
        
        /// <summary>
        /// Manual trigger for locating objects (can be called from UI)
        /// </summary>
        public async void LocateObjectManual(string objectName)
        {
            if (string.IsNullOrWhiteSpace(objectName))
            {
                Debug.LogWarning("[AIVisionBackendIntegration] Empty object name");
                return;
            }
            
            await Vision_LocateObject(new JObject { ["object_name"] = objectName });
        }
        
        /// <summary>
        /// Manual trigger for clearing markers (can be called from UI)
        /// </summary>
        public void ClearMarkersManual()
        {
            visionController.ClearAllLabels();
        }
    }
}
