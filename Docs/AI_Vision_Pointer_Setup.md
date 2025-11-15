# AI Vision Pointer System - Setup Guide

## Overview
The AI Vision Pointer System allows users to ask questions like "Where is the pump?" via voice or UI, and the AI will identify objects in the camera view and place 3D markers at their locations. Works in both AR (AR Foundation) and VR modes.

---

## 1. Unity Layer Setup

### Create AI_Grid Layer
1. Go to **Edit → Project Settings → Tags and Layers**
2. Find an empty **User Layer** slot (e.g., Layer 8)
3. Name it: `AI_Grid`

This layer ensures the grid overlay is only visible to the AI capture camera, not the user.

---

## 2. Scene Hierarchy Setup

### A. Main Camera Setup
Your existing AR/VR camera (user view):

```
Main Camera (or AR Camera)
├── Camera Component
│   └── Culling Mask: Everything EXCEPT AI_Grid
└── (Your existing AR/VR components)
```

### B. AI Capture Camera
Create a second camera for grid capture:

```
AI_CaptureCamera
├── Camera Component
│   ├── Target Texture: AI_CaptureRT (create new RenderTexture)
│   ├── Culling Mask: Everything INCLUDING AI_Grid
│   ├── Depth: -1 (renders before main camera)
│   └── Clear Flags: Skybox (or match main camera)
├── AICameraSync.cs
│   └── Main Camera: (assign Main Camera)
```

**Create RenderTexture:**
1. Right-click in Project → **Create → Render Texture**
2. Name: `AI_CaptureRT`
3. Size: 1920x1080 (or match capture settings)
4. Assign to AI_CaptureCamera's **Target Texture**

### C. Grid Canvas
Create the coordinate grid overlay:

```
GridCanvas
├── Canvas Component
│   ├── Render Mode: World Space
│   ├── Width: 1920, Height: 1080 (match capture resolution)
│   ├── Position: In front of AI_CaptureCamera (~2-5m)
│   └── Orientation: Face AI_CaptureCamera
├── Layer: AI_Grid (IMPORTANT!)
├── GridGenerator.cs
│   ├── Columns: 44
│   ├── Rows: 44
│   ├── Line Prefab: (1x1 white UI Image)
│   └── Label Prefab: (TextMeshPro text)
```

**Creating Line Prefab:**
1. Right-click GridCanvas → **UI → Image**
2. Name: `LinePrefab`
3. Set color to white (1,1,1,1)
4. Set size to 1x1
5. Drag to Project as prefab
6. Delete from scene

**Creating Label Prefab:**
1. Right-click GridCanvas → **UI → Text - TextMeshPro**
2. Name: `LabelPrefab`
3. Set font size: 14
4. Set alignment: Center
5. Drag to Project as prefab
6. Delete from scene

### D. Controller GameObject
Main orchestrator:

```
AIVisionSystem
├── AIVisionPointerClient.cs
│   ├── AI Camera: (assign AI_CaptureCamera)
│   ├── Capture Width: 1920
│   ├── Capture Height: 1080
│   ├── Grid Cols: 44
│   ├── Grid Rows: 44
│   └── Backend URL: http://your-backend-url/api/vision-pointer
├── AIVisionPointerController.cs
│   ├── Client: (auto-assigned)
│   ├── AR Placer: (auto-assigned)
│   └── VR Placer: (auto-assigned)
├── AIVisionARAnchorPlacer.cs (for AR mode)
│   ├── AR Camera: (assign Main Camera)
│   ├── Label Prefab: (assign world-space label prefab)
│   └── Fallback Distance: 2.0
├── AIVisionVRMarkerPlacer.cs (for VR mode)
│   ├── VR Camera: (assign Main Camera)
│   ├── Marker Prefab: (assign world-space marker prefab)
│   └── Max Raycast Distance: 100.0
└── AIVisionBackendIntegration.cs
    └── Vision Controller: (assign AIVisionPointerController)
```

### E. World-Space Label Prefab
Create a prefab for 3D markers:

```
LabelPrefab (3D World Space)
├── Canvas
│   ├── Render Mode: World Space
│   ├── Width: 0.5, Height: 0.2
│   └── Scale: 0.01, 0.01, 0.01
├── LabelBillboard.cs (makes it face camera)
└── Panel (child)
    └── Text - TextMeshPro
        ├── Text: "Label"
        ├── Font Size: 24
        ├── Alignment: Center
        └── Auto-size: Enabled
```

**Alternative Simple Marker:**
```
SimpleMarker
├── Sphere or Cube (MeshRenderer)
│   └── Scale: 0.1, 0.1, 0.1
├── TextMeshPro (3D Text)
│   ├── Text: "Label"
│   └── Font Size: 2
└── LabelBillboard.cs
```

---

## 3. Backend API Setup

### API Endpoint Contract

**Endpoint:** `POST http://your-backend/api/vision-pointer`

**Request (multipart/form-data):**
```
question: "Where is the power button?"
gridCols: 44
gridRows: 44
image: <PNG binary data>
```

**Response (JSON):**
```json
{
  "x": 22,
  "y": 15,
  "label": "Power button",
  "reason": "Circular black button with power symbol in center-right"
}
```

### System Prompt for Vision Model

Use this prompt when sending to GPT-4 Vision or similar:

```
You are an AI vision assistant helping users locate objects in real-world scenes.

You are viewing an image with a coordinate grid overlay. The grid has:
- Origin (0,0) at TOP-LEFT corner
- X-axis increases LEFT to RIGHT (0 to {gridCols-1})
- Y-axis increases TOP to BOTTOM (0 to {gridRows-1})

User's question: "{question}"

Your task:
1. Analyze the image carefully
2. Locate the object or component the user is asking about
3. Identify the grid cell (x, y) that contains or points to that object
4. Return ONLY a JSON response with this exact format:

{
  "x": <integer 0 to {gridCols-1}>,
  "y": <integer 0 to {gridRows-1}>,
  "label": "<short object name, 2-4 words>",
  "reason": "<brief explanation of what you see, 1 sentence>"
}

IMPORTANT:
- If the object is NOT visible in the image, respond with:
  {
    "x": -1,
    "y": -1,
    "label": "",
    "reason": "Object not found. Try looking around or adjusting camera angle."
  }
- Choose the MOST ACCURATE grid cell center for the object
- Be precise with coordinates
- Return ONLY valid JSON, no additional text
```

### Example Python Backend (Flask)

```python
from flask import Flask, request, jsonify
from openai import OpenAI
import base64
import json

app = Flask(__name__)
client = OpenAI(api_key="your-openai-api-key")

@app.route('/api/vision-pointer', methods=['POST'])
def vision_pointer():
    question = request.form.get('question')
    grid_cols = int(request.form.get('gridCols', 44))
    grid_rows = int(request.form.get('gridRows', 44))
    image_file = request.files['image']
    
    # Encode image
    image_bytes = image_file.read()
    image_base64 = base64.b64encode(image_bytes).decode('utf-8')
    data_url = f"data:image/png;base64,{image_base64}"
    
    # Build prompt
    system_prompt = f"""You are an AI vision assistant...
    [Use the full prompt from above, with gridCols={grid_cols}, gridRows={grid_rows}]
    """
    
    # Call GPT-4 Vision
    response = client.chat.completions.create(
        model="gpt-4o",  # or gpt-4-turbo
        messages=[
            {"role": "system", "content": system_prompt},
            {
                "role": "user",
                "content": [
                    {"type": "text", "text": question},
                    {"type": "image_url", "image_url": {"url": data_url}}
                ]
            }
        ],
        max_tokens=300
    )
    
    # Parse response
    result_text = response.choices[0].message.content.strip()
    
    # Extract JSON (may have code block markers)
    if "```json" in result_text:
        result_text = result_text.split("```json")[1].split("```")[0].strip()
    elif "```" in result_text:
        result_text = result_text.split("```")[1].split("```")[0].strip()
    
    result_json = json.loads(result_text)
    
    return jsonify(result_json)

if __name__ == '__main__':
    app.run(host='0.0.0.0', port=5000)
```

---

## 4. Voice Integration

### With Existing RealtimeConversationManager

The `AIVisionBackendIntegration` script automatically registers these tools:

**1. locate_object**
- Triggered when user says: "Where is the pump?", "Find the power button", "Point to the lever"
- AI will call this tool automatically

**2. clear_markers**
- Triggered when user says: "Clear markers", "Remove labels", "Start fresh"

### Usage Example:
```
User: "Where is the engine pump?"
→ AI calls locate_object("engine pump")
→ System captures camera + grid
→ Backend identifies pump at grid (25, 18)
→ Unity raycasts to 3D position
→ Label spawned: "Engine Pump"

User: "Clear all markers"
→ AI calls clear_markers()
→ All labels removed
```

---

## 5. Testing & Debugging

### Test Steps:
1. **Test Grid Visibility**
   - Look through AI_CaptureCamera in Scene view
   - Grid should be visible with coordinate labels
   - Main Camera should NOT see grid

2. **Test Camera Sync**
   - Move Main Camera in Play mode
   - AI_CaptureCamera should follow exactly
   - Check RenderTexture preview

3. **Test Capture**
   - Enable `saveCaptureToFile` in AIVisionPointerClient
   - Trigger a query
   - Check saved PNG in Application.persistentDataPath

4. **Test Raycasts**
   - Enable `showDebug` in placers
   - Enable `drawDebugRays` in VRMarkerPlacer
   - Check console logs for hit detection

5. **Test Voice Commands**
   - Say: "Where is the [object]?"
   - Check console for tool execution
   - Verify label placement

### Common Issues:

**Grid not visible to AI camera:**
- Ensure GridCanvas layer is `AI_Grid`
- Check AI_CaptureCamera culling mask includes `AI_Grid`

**Grid visible to user:**
- Main Camera culling mask must EXCLUDE `AI_Grid`

**No raycast hits:**
- Ensure scene objects have colliders (for VR mode)
- For AR: ensure AR Foundation is initialized
- Check fallback distance settings

**Backend errors:**
- Verify backend URL is correct and reachable
- Check API logs for errors
- Test with Postman/curl first

**Labels face wrong direction:**
- Adjust LabelBillboard settings
- Try enabling `invertForward`

---

## 6. Optimization Tips

### Performance:
- **Reduce grid resolution** for better performance (e.g., 32x32 instead of 44x44)
- **Lower capture resolution** (e.g., 1280x720 instead of 1920x1080)
- **Use JPEG encoding** instead of PNG (faster, smaller)
- **Limit concurrent requests** (already limited to 1 in controller)

### Accuracy:
- **Higher grid resolution** = more precise placement (but larger image)
- **Higher JPEG quality** = better AI recognition
- **Better lighting** in scene improves AI accuracy
- **Clear grid contrast** helps AI understand coordinates

### Network:
- **Local backend** = fastest response (~200-500ms)
- **Cloud backend** = slower but more scalable (~1-3s)
- **Compress images** before sending (already using PNG/JPEG)

---

## 7. Example Scene Workflow

### For Car Engine Inspection:

1. **Setup Scene:**
   - Place car model with engine
   - Add colliders to engine parts
   - Position Main Camera facing engine

2. **Configure System:**
   - Set grid to 44x44
   - Capture resolution: 1920x1080
   - Backend URL: Your vision API

3. **Runtime Usage:**
   ```
   User: "Where is the oil pump?"
   AI: [Calls locate_object tool]
   System: [Captures view, sends to AI]
   Backend: [Returns grid coordinates]
   Unity: [Places 3D label on pump]
   Result: Label appears on oil pump in 3D space
   ```

4. **If Object Not Found:**
   ```
   User: "Where is the carburetor?"
   AI: [Calls locate_object tool]
   Backend: [Returns x:-1, y:-1, reason:"Not visible"]
   AI: "I can't see the carburetor right now. Try moving 
        around the engine or looking from a different angle."
   ```

---

## 8. Advanced Features

### Multiple Objects:
Modify backend to return array of results:
```json
{
  "objects": [
    {"x": 20, "y": 15, "label": "Oil pump"},
    {"x": 30, "y": 10, "label": "Air filter"},
    {"x": 25, "y": 20, "label": "Battery"}
  ]
}
```

### Persistent Anchors (AR):
Labels automatically use AR anchors for stability. They persist as you move around.

### Custom Label Styling:
Edit the Label Prefab to add:
- Icons/images
- Color coding by category
- Distance indicators
- Interaction buttons

---

## 9. Troubleshooting Commands

### Console Commands (add to controller):
```csharp
[ContextMenu("Test Capture")]
void TestCapture() {
    var tex = client.CaptureCamera();
    // Save to file for inspection
}

[ContextMenu("Test Center Raycast")]
void TestRaycast() {
    // Test raycast at screen center
}

[ContextMenu("Clear All Labels")]
void ClearLabels() {
    controller.ClearAllLabels();
}
```

---

## 10. Next Steps

1. **Test with simple objects first** (cube, sphere with clear labels)
2. **Fine-tune backend prompt** for your specific use case
3. **Create custom label prefabs** matching your app's design
4. **Add voice feedback** ("Looking for pump...", "Found it!")
5. **Implement gestures** for manual marker placement
6. **Add persistence** save/load marker positions

---

## Support

For issues or questions:
- Check console logs with `debugMode` enabled
- Verify all component references are assigned
- Test backend independently first
- Ensure AR Foundation is properly initialized (for AR mode)

**Key Files:**
- `GridGenerator.cs` - Grid overlay generation
- `AIVisionPointerClient.cs` - Capture and API communication
- `AIVisionPointerController.cs` - Main orchestrator
- `AIVisionBackendIntegration.cs` - Voice/tool integration
