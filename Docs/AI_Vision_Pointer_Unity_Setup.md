# AI Vision Pointer - Unity Scene Setup Guide
## Step-by-Step Inspector Configuration

This guide walks you through setting up the AI Vision Pointer system in Unity from scratch, with detailed inspector settings.

---

## Prerequisites

- Unity 2022.3 or newer
- AR Foundation package installed (for AR mode)
- TextMeshPro package imported
- Your existing PCAConversationalAISample scene or new scene

---

## Part 1: Create Custom Layer

### Step 1.1: Add AI_Grid Layer

1. Go to **Edit → Project Settings → Tags and Layers**
2. Expand **Layers**
3. Find first empty slot (e.g., Layer 8)
4. Click and type: `AI_Grid`
5. Close Project Settings

**Why?** This layer makes the grid visible only to the AI camera, not to the user.

---

## Part 2: Create Prefabs First

We'll create reusable prefabs before setting up the scene.

### Step 2.1: Create Line Prefab (for Grid)

1. In Hierarchy: Right-click → **UI → Image**
2. Rename to `GridLinePrefab`
3. In Inspector:
   ```
   Rect Transform:
   - Width: 1
   - Height: 1
   
   Image Component:
   - Color: White (255, 255, 255, 255)
   - Raycast Target: ☐ (unchecked)
   ```
4. Drag `GridLinePrefab` from Hierarchy to Project folder → **Create prefab**
5. Delete `GridLinePrefab` from Hierarchy (we'll use the prefab)

---

### Step 2.2: Create Label Prefab (for Grid Numbers)

1. In Hierarchy: Right-click → **UI → Text - TextMeshPro**
   - If prompted to import TMP essentials, click **Import TMP Essentials**
2. Rename to `GridLabelPrefab`
3. In Inspector:
   ```
   Rect Transform:
   - Width: 50
   - Height: 30
   
   TextMeshPro - Text:
   - Text: "0"
   - Font Size: 14
   - Alignment: Center (middle center)
   - Color: White (255, 255, 255, 255)
   - Raycast Target: ☐ (unchecked)
   ```
4. Drag `GridLabelPrefab` to Project folder → **Create prefab**
5. Delete from Hierarchy

---

### Step 2.3: Create World-Space Label Prefab (3D Marker)

This is what appears in 3D space when AI finds an object.

#### Option A: Simple 3D Text Label (Recommended)

1. In Hierarchy: Right-click → **3D Object → Text - TextMeshPro**
2. Rename to `AILabel_WorldSpace`
3. In Inspector:
   ```
   Transform:
   - Position: (0, 0, 0)
   - Rotation: (0, 0, 0)
   - Scale: (0.1, 0.1, 0.1)
   
   TextMeshPro - Text:
   - Text: "AI Label"
   - Font Size: 2
   - Alignment: Center (middle center)
   - Color: Yellow (255, 255, 0, 255)
   - Font Style: Bold
   - Wrapping: Enabled
   - Auto Size: Enabled
   ```
4. Add Component → **Search "LabelBillboard"** → Add `LabelBillboard.cs`
   ```
   LabelBillboard Component:
   - Target Camera: (leave empty, auto-detects)
   - Lock X: ☐
   - Lock Y: ☐
   - Lock Z: ☐
   - Update Mode: LateUpdate
   - Invert Forward: ☐
   ```
5. Drag to Project folder → **Create prefab**
6. Delete from Hierarchy

#### Option B: Canvas-Based Label (More Customizable)

1. In Hierarchy: Right-click → **Create Empty**
2. Rename to `AILabel_Canvas`
3. Right-click `AILabel_Canvas` → **UI → Canvas**
4. Configure Canvas:
   ```
   Canvas Component:
   - Render Mode: World Space
   - Dynamic Pixels Per Unit: 10
   
   Rect Transform:
   - Width: 500
   - Height: 200
   - Scale: (0.001, 0.001, 0.001)
   ```
5. Right-click Canvas → **UI → Panel** (background)
   ```
   Panel Image:
   - Color: Semi-transparent black (0, 0, 0, 180)
   - Raycast Target: ☐
   ```
6. Right-click Panel → **UI → Text - TextMeshPro**
   ```
   TextMeshPro:
   - Anchors: Stretch (all sides)
   - Margins: 10 on all sides
   - Text: "AI Label"
   - Font Size: 48
   - Alignment: Center
   - Color: White
   - Auto Size: Enabled
   ```
7. Add Component to `AILabel_Canvas` (root) → **LabelBillboard.cs**
   ```
   LabelBillboard:
   - Target Camera: (empty)
   - Update Mode: LateUpdate
   ```
8. Drag `AILabel_Canvas` to Project → **Create prefab**
9. Delete from Hierarchy

---

## Part 3: Setup Main Scene

### Step 3.1: Verify Main Camera

Locate your main AR/VR camera (usually named "Main Camera" or "AR Camera").

**Inspector Settings:**
```
Camera Component:
- Clear Flags: Skybox (or Solid Color)
- Culling Mask: Everything EXCEPT AI_Grid ⚠️ IMPORTANT
- Depth: 0

Your existing AR/VR components:
- ARCameraManager (if AR mode)
- TrackedPoseDriver (if VR mode)
- (keep all existing components)
```

**How to exclude AI_Grid layer:**
1. Click **Culling Mask** dropdown
2. Find **AI_Grid** in the list
3. **Uncheck it** (should show "Mixed..." if other layers selected)

---

### Step 3.2: Create AI Capture Camera

This camera captures what the AI sees (including the grid).

1. In Hierarchy: Right-click → **Camera**
2. Rename to `AI_CaptureCamera`
3. Position: Same as Main Camera (we'll sync it automatically)
4. In Inspector:
   ```
   Transform:
   - Position: (0, 1.5, 0) - will be synced by script
   - Rotation: (0, 0, 0) - will be synced by script
   
   Camera Component:
   - Clear Flags: Skybox (match main camera)
   - Culling Mask: Everything (INCLUDING AI_Grid) ✓
   - Depth: -1 (renders before main camera)
   - Target Texture: (create next step)
   ```

---

### Step 3.3: Create Render Texture

1. In Project window: Right-click → **Create → Render Texture**
2. Rename to `AI_CaptureRT`
3. In Inspector:
   ```
   Render Texture:
   - Size: 1920 x 1080
   - Depth Buffer: 24 bit
   - Color Format: Default (ARGB32)
   - Anti-aliasing: None
   ```
4. Go back to `AI_CaptureCamera` Inspector
5. Drag `AI_CaptureRT` into **Target Texture** field

---

### Step 3.4: Add AICameraSync Script

On `AI_CaptureCamera`:

1. Click **Add Component**
2. Search: `AICameraSync`
3. Add it
4. Configure:
   ```
   AICameraSync:
   - Main Camera: (drag your Main Camera here)
   - AI Camera: (auto-filled with this camera)
   - Sync Transform: ☑
   - Sync FOV: ☑
   - Sync Clip Planes: ☑
   ```

---

### Step 3.5: Create Grid Canvas

This creates the coordinate overlay.

1. In Hierarchy: Right-click → **UI → Canvas**
2. Rename to `GridCanvas`
3. **IMPORTANT:** Set layer to `AI_Grid`
   - At top of Inspector, click **Layer** dropdown
   - Select **AI_Grid**
   - When prompted "Also change children?", click **Yes, change children**

4. Configure Canvas:
   ```
   Canvas Component:
   - Render Mode: World Space ⚠️ IMPORTANT
   - Event Camera: (leave None)
   - Sorting Layer: Default
   
   Rect Transform:
   - Position: (0, 1.5, 5) - in front of AI_CaptureCamera
   - Rotation: (0, 0, 0) - facing camera
   - Scale: (1, 1, 1)
   - Width: 1920
   - Height: 1080
   ```

**Positioning the Grid:**
- Stand the canvas **5 meters in front** of `AI_CaptureCamera`
- It should fill the camera's view
- Use Scene view to verify it's centered in AI_CaptureCamera frustum

---

### Step 3.6: Add GridGenerator Script

On `GridCanvas`:

1. Click **Add Component**
2. Search: `GridGenerator`
3. Add it
4. Configure:
   ```
   GridGenerator:
   
   Grid Configuration:
   - Columns: 44
   - Rows: 44
   
   Visual Settings:
   - Line Color: White with alpha (255, 255, 255, 75)
   - Axis Color: Yellow (255, 255, 0, 200)
   - Line Thickness: 1
   - Axis Thickness: 2
   
   Label Settings:
   - Show Labels: ☑
   - Label Font Size: 14
   - Label Color: White (255, 255, 255, 255)
   - Label Spacing: 5 (shows every 5th label)
   
   Prefab References:
   - Line Prefab: (drag GridLinePrefab here)
   - Label Prefab: (drag GridLabelPrefab here)
   ```

5. **Test the Grid:**
   - Right-click on `GridGenerator` component
   - Click **Regenerate Grid**
   - You should see grid lines appear as children

---

## Part 4: Setup AI Vision System

### Step 4.1: Create Controller GameObject

1. In Hierarchy: Right-click → **Create Empty**
2. Rename to `AIVisionSystem`
3. Position: (0, 0, 0)

---

### Step 4.2: Add AIVisionPointerClient

On `AIVisionSystem`:

1. **Add Component** → `AIVisionPointerClient`
2. Configure:
   ```
   AIVisionPointerClient:
   
   Camera Configuration:
   - AI Camera: (drag AI_CaptureCamera here)
   - Capture Width: 1920
   - Capture Height: 1080
   
   Grid Configuration:
   - Grid Cols: 44 (must match GridGenerator!)
   - Grid Rows: 44 (must match GridGenerator!)
   
   Backend Configuration:
   - Backend URL: http://localhost:5000/api/vision-pointer
     (change to your backend URL)
   - Request Timeout: 10
   
   Debug:
   - Debug Mode: ☑ (enable for testing)
   - Save Capture To File: ☐ (enable to debug captures)
   ```

---

### Step 4.3: Add AIVisionPointerController

On `AIVisionSystem`:

1. **Add Component** → `AIVisionPointerController`
2. Configure:
   ```
   AIVisionPointerController:
   
   Components:
   - Client: (auto-filled from this GameObject)
   - AR Placer: (will auto-fill when we add it)
   - VR Placer: (will auto-fill when we add it)
   
   Mode Settings:
   - Mode: Auto (tries AR first, falls back to VR)
   - Auto Detect Mode: ☑
   
   Behavior:
   - Clear Before Placing: ☐ (keep previous labels visible)
   - Max Concurrent Requests: 1
   
   Debug:
   - Debug Mode: ☑ (for testing)
   ```

---

### Step 4.4: Add AR Placer (for AR Mode)

On `AIVisionSystem`:

1. **Add Component** → `AIVisionARAnchorPlacer`
2. Configure:
   ```
   AIVisionARAnchorPlacer:
   
   AR Foundation:
   - AR Raycast Manager: (drag from scene - auto-finds if exists)
   - AR Anchor Manager: (drag from scene - auto-finds if exists)
   - AR Camera: (drag your Main Camera here)
   
   Prefabs:
   - Label Prefab: (drag AILabel_WorldSpace prefab here)
   
   Fallback Settings:
   - Fallback Distance: 2.0
   - Use Physics Fallback: ☑
   
   Debug:
   - Show Debug: ☑ (for testing)
   ```

**Note:** If you don't have AR Foundation in your scene, the AR Managers can be left empty. System will use fallback mode.

---

### Step 4.5: Add VR Placer (for VR Mode / Fallback)

On `AIVisionSystem`:

1. **Add Component** → `AIVisionVRMarkerPlacer`
2. Configure:
   ```
   AIVisionVRMarkerPlacer:
   
   Camera:
   - VR Camera: (drag your Main Camera here)
   
   Prefabs:
   - Marker Prefab: (drag AILabel_WorldSpace prefab here)
   
   Raycast Settings:
   - Max Raycast Distance: 100
   - Raycast Layer Mask: Everything (or select specific layers)
   - Fallback Distance: 2.0
   
   Debug:
   - Show Debug: ☑
   - Draw Debug Rays: ☑ (shows raycast visualization)
   ```

---

### Step 4.6: Add Voice Integration

On `AIVisionSystem`:

1. **Add Component** → `AIVisionBackendIntegration`
2. Configure:
   ```
   AIVisionBackendIntegration:
   
   Vision System:
   - Vision Controller: (auto-filled from this GameObject)
   
   Integration Settings:
   - Register On Start: ☑ (auto-registers voice tools)
   - Tool Prefix: Vision_ (leave default)
   
   Debug:
   - Debug Mode: ☑
   ```

**This automatically registers voice commands:**
- "Where is the pump?" → calls `locate_object` tool
- "Clear markers" → calls `clear_markers` tool

---

## Part 5: Verify Setup

### Step 5.1: Check Layer Visibility

1. Select `AI_CaptureCamera`
2. In Scene view, click camera gizmo or press `Ctrl+Shift+C` to see through it
3. **You should see:**
   - Your scene objects
   - The grid overlay with coordinates
4. Select `Main Camera` (user camera)
5. Look through it in Scene view
6. **You should see:**
   - Your scene objects
   - NO GRID (grid should be invisible)

**If grid is visible in Main Camera:** Check that Main Camera's Culling Mask excludes `AI_Grid` layer.

---

### Step 5.2: Inspector Checklist

Go through each GameObject and verify:

**✓ AI_CaptureCamera:**
- Has Camera component with Target Texture = AI_CaptureRT
- Has AICameraSync script with Main Camera assigned
- Culling Mask includes AI_Grid

**✓ GridCanvas:**
- Layer = AI_Grid
- Render Mode = World Space
- Has GridGenerator script with both prefabs assigned
- Grid appears as children after Regenerate Grid

**✓ AIVisionSystem:**
- Has AIVisionPointerClient with AI Camera assigned
- Has AIVisionPointerController with all components auto-filled
- Has AIVisionARAnchorPlacer with AR Camera + Label Prefab assigned
- Has AIVisionVRMarkerPlacer with VR Camera + Marker Prefab assigned
- Has AIVisionBackendIntegration with Vision Controller assigned

**✓ Main Camera:**
- Culling Mask EXCLUDES AI_Grid layer

---

## Part 6: Testing

### Step 6.1: Test in Play Mode

1. Press **Play**
2. Open Console (Ctrl+Shift+C)
3. Look for initialization messages:
   ```
   [AICameraSync] Syncing...
   [AIVisionBackendIntegration] Registered vision pointer tools with AI agent
   ```

### Step 6.2: Test Manual Query (Without Voice)

Create a test button:

1. In Hierarchy: Right-click → **UI → Button - TextMeshPro**
2. Position in screen corner
3. Change button text to "Test Vision"
4. Add OnClick event:
   - Click **+** under On Click()
   - Drag `AIVisionSystem` to object field
   - Select **AIVisionPointerController → OnUserAsk**
   - In text field below, type: `Locate the cube`

Press Play → Click button → Should capture and send to backend.

### Step 6.3: Test Voice Commands

If your RealtimeConversationManager is running:

1. Press Play
2. Start voice conversation
3. Say: **"Where is the [object]?"**
4. Check console for:
   ```
   [AIVisionBackendIntegration] Locating object: '[object]'
   [AIVisionPointerClient] Sending request...
   [AIVisionPointerClient] AI identified: '[object]' at grid (x, y)
   [AIVisionARAnchorPlacer] Spawned label at [position]
   ```

---

## Part 7: Advanced Configuration

### Adjust Grid Resolution

For better accuracy but larger images:
```
GridGenerator: Columns = 64, Rows = 64
AIVisionPointerClient: Grid Cols = 64, Grid Rows = 64
```

For faster processing but less accurate:
```
GridGenerator: Columns = 32, Rows = 32
AIVisionPointerClient: Grid Cols = 32, Grid Rows = 32
```

### Adjust Capture Quality

For faster network but lower quality:
```
AIVisionPointerClient:
- Capture Width: 1280
- Capture Height: 720
```

### Custom Label Appearance

Edit your `AILabel_WorldSpace` prefab:
- Change text color, size, font
- Add background panel
- Add icon/image
- Add animation (scale pulse, etc.)

---

## Part 8: Common Issues & Fixes

### Issue: Grid visible to user
**Fix:** Main Camera's Culling Mask must exclude AI_Grid layer

### Issue: No grid visible in AI camera
**Fix:** 
- GridCanvas layer must be AI_Grid
- AI_CaptureCamera Culling Mask must include AI_Grid
- GridCanvas must be in front of AI_CaptureCamera (use Scene view)

### Issue: Labels not spawning
**Fix:**
- Check Console for errors
- Enable Debug Mode in all components
- Verify Backend URL is correct and reachable
- Check that scene has colliders (for VR mode)

### Issue: Labels spawn at wrong position
**Fix:**
- Verify Grid Cols/Rows match in GridGenerator AND AIVisionPointerClient
- Check that coordinate system in backend matches (top-left origin)
- Enable Draw Debug Rays to visualize raycasts

### Issue: Camera sync not working
**Fix:**
- Verify Main Camera is assigned in AICameraSync
- Check that AICameraSync is enabled

---

## Part 9: Scene Hierarchy Summary

Final hierarchy should look like:

```
Scene Root
├── Main Camera (your AR/VR camera)
│   ├── Camera (Culling Mask: Everything EXCEPT AI_Grid)
│   └── [Your existing AR/VR components]
│
├── AI_CaptureCamera
│   ├── Camera (Target Texture: AI_CaptureRT)
│   │   └── Culling Mask: Everything INCLUDING AI_Grid
│   └── AICameraSync (Main Camera assigned)
│
├── GridCanvas (Layer: AI_Grid)
│   ├── Canvas (World Space, 1920x1080)
│   ├── GridGenerator
│   │   ├── Line Prefab assigned
│   │   └── Label Prefab assigned
│   └── [Generated grid children appear here]
│
├── AIVisionSystem
│   ├── AIVisionPointerClient
│   ├── AIVisionPointerController
│   ├── AIVisionARAnchorPlacer
│   ├── AIVisionVRMarkerPlacer
│   └── AIVisionBackendIntegration
│
└── [Your scene objects with colliders]
```

---

## Part 10: Next Steps

1. **Setup Backend:** Use the Python Flask example from `AI_Vision_Pointer_Setup.md`
2. **Test with simple scene:** Start with basic shapes (cube, sphere)
3. **Fine-tune prompts:** Adjust backend system prompt for your use case
4. **Create custom labels:** Design prefabs matching your app style
5. **Add feedback:** Audio cues, loading indicators, etc.

---

## Quick Start Checklist

- [ ] Created AI_Grid layer
- [ ] Created GridLinePrefab and GridLabelPrefab
- [ ] Created AILabel_WorldSpace prefab with LabelBillboard
- [ ] Created AI_CaptureCamera with AICameraSync
- [ ] Created AI_CaptureRT RenderTexture (1920x1080)
- [ ] Created GridCanvas (Layer: AI_Grid, World Space)
- [ ] Added GridGenerator to GridCanvas with prefabs assigned
- [ ] Created AIVisionSystem GameObject
- [ ] Added all 5 scripts to AIVisionSystem with references assigned
- [ ] Verified Main Camera excludes AI_Grid layer
- [ ] Tested in Play mode
- [ ] Backend is running and URL is set

---

**You're ready to go!** Say "Where is X?" and watch the magic happen. 🎯
