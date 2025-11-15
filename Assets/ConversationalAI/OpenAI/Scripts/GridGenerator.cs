using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Generates a procedural coordinate grid overlay for AI vision capture.
/// Creates grid lines, central axes, and numeric labels dynamically.
/// Designed to render only on the AI_Grid layer for camera capture.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class GridGenerator : MonoBehaviour
{
    [Header("Grid Configuration")]
    [Tooltip("Number of columns in the grid (horizontal divisions)")]
    public int columns = 44;
    
    [Tooltip("Number of rows in the grid (vertical divisions)")]
    public int rows = 44;
    
    [Header("Visual Settings")]
    [Tooltip("Color for regular grid lines")]
    public Color lineColor = new Color(1f, 1f, 1f, 0.3f);
    
    [Tooltip("Color for center axes (stronger/bolder)")]
    public Color axisColor = new Color(1f, 1f, 0f, 0.8f);
    
    [Tooltip("Thickness of grid lines in pixels")]
    public float lineThickness = 1f;
    
    [Tooltip("Thickness of center axes in pixels")]
    public float axisThickness = 2f;
    
    [Header("Label Settings")]
    [Tooltip("Show numeric labels on axes")]
    public bool showLabels = true;
    
    [Tooltip("Font size for axis labels")]
    public int labelFontSize = 14;
    
    [Tooltip("Color for axis labels")]
    public Color labelColor = Color.white;
    
    [Tooltip("Label spacing (show every Nth label)")]
    public int labelSpacing = 5;
    
    [Header("Prefab References")]
    [Tooltip("1x1 white Image prefab for creating lines")]
    public Image linePrefab;
    
    [Tooltip("TextMeshPro text prefab for axis labels")]
    public TMP_Text labelPrefab;
    
    private RectTransform _rectTransform;
    
    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
        
        // Validate prefabs
        if (linePrefab == null)
        {
            Debug.LogError("[GridGenerator] Line prefab is not assigned!");
            return;
        }
        
        GenerateGrid();
    }
    
    /// <summary>
    /// Generates the complete grid with lines, axes, and labels
    /// </summary>
    private void GenerateGrid()
    {
        ClearExistingGrid();
        
        var width = _rectTransform.rect.width;
        var height = _rectTransform.rect.height;
        
        // Calculate cell dimensions
        var cellWidth = width / columns;
        var cellHeight = height / rows;
        
        // Create vertical lines
        for (int x = 0; x <= columns; x++)
        {
            var isAxis = (x == columns / 2);
            CreateVerticalLine(x, cellWidth, height, isAxis);
        }
        
        // Create horizontal lines
        for (int y = 0; y <= rows; y++)
        {
            var isAxis = (y == rows / 2);
            CreateHorizontalLine(y, cellHeight, width, isAxis);
        }
        
        // Create labels if enabled
        if (showLabels && labelPrefab != null)
        {
            CreateAxisLabels(cellWidth, cellHeight, width, height);
        }
    }
    
    /// <summary>
    /// Creates a vertical grid line
    /// </summary>
    private void CreateVerticalLine(int index, float cellWidth, float height, bool isAxis)
    {
        var line = Instantiate(linePrefab, transform);
        var lineRect = line.GetComponent<RectTransform>();
        
        // Position at x coordinate
        var xPos = (index * cellWidth) - (_rectTransform.rect.width / 2f);
        
        // Configure as vertical line
        lineRect.anchorMin = new Vector2(0.5f, 0.5f);
        lineRect.anchorMax = new Vector2(0.5f, 0.5f);
        lineRect.pivot = new Vector2(0.5f, 0.5f);
        lineRect.sizeDelta = new Vector2(isAxis ? axisThickness : lineThickness, height);
        lineRect.anchoredPosition = new Vector2(xPos, 0);
        
        // Set color
        line.color = isAxis ? axisColor : lineColor;
        line.raycastTarget = false;
        
        line.name = isAxis ? "Axis_Vertical" : $"Line_Vertical_{index}";
    }
    
    /// <summary>
    /// Creates a horizontal grid line
    /// </summary>
    private void CreateHorizontalLine(int index, float cellHeight, float width, bool isAxis)
    {
        var line = Instantiate(linePrefab, transform);
        var lineRect = line.GetComponent<RectTransform>();
        
        // Position at y coordinate
        var yPos = (index * cellHeight) - (_rectTransform.rect.height / 2f);
        
        // Configure as horizontal line
        lineRect.anchorMin = new Vector2(0.5f, 0.5f);
        lineRect.anchorMax = new Vector2(0.5f, 0.5f);
        lineRect.pivot = new Vector2(0.5f, 0.5f);
        lineRect.sizeDelta = new Vector2(width, isAxis ? axisThickness : lineThickness);
        lineRect.anchoredPosition = new Vector2(0, yPos);
        
        // Set color
        line.color = isAxis ? axisColor : lineColor;
        line.raycastTarget = false;
        
        line.name = isAxis ? "Axis_Horizontal" : $"Line_Horizontal_{index}";
    }
    
    /// <summary>
    /// Creates numeric labels along the axes
    /// </summary>
    private void CreateAxisLabels(float cellWidth, float cellHeight, float width, float height)
    {
        var centerX = columns / 2;
        var centerY = rows / 2;
        
        // X-axis labels (horizontal)
        for (int x = 0; x <= columns; x++)
        {
            if (x % labelSpacing != 0 && x != 0 && x != columns) continue;
            
            var gridValue = x - centerX;
            var xPos = (x * cellWidth) - (width / 2f);
            var yPos = -(height / 2f) - 20f; // Below the grid
            
            CreateLabel($"{gridValue}", new Vector2(xPos, yPos));
        }
        
        // Y-axis labels (vertical) - Grid Y coordinates (top-left origin)
        for (int y = 0; y <= rows; y++)
        {
            if (y % labelSpacing != 0 && y != 0 && y != rows) continue;
            
            var gridValue = y; // Keep as-is for top-left origin (0 at top)
            var xPos = -(width / 2f) - 30f; // Left of the grid
            var yPos = (y * cellHeight) - (height / 2f);
            
            CreateLabel($"{gridValue}", new Vector2(xPos, yPos));
        }
        
        // Origin label at center
        CreateLabel("(0,0)", new Vector2(15f, -15f));
    }
    
    /// <summary>
    /// Creates a single text label
    /// </summary>
    private void CreateLabel(string text, Vector2 position)
    {
        var label = Instantiate(labelPrefab, transform);
        var labelRect = label.GetComponent<RectTransform>();
        
        labelRect.anchorMin = new Vector2(0.5f, 0.5f);
        labelRect.anchorMax = new Vector2(0.5f, 0.5f);
        labelRect.pivot = new Vector2(0.5f, 0.5f);
        labelRect.anchoredPosition = position;
        labelRect.sizeDelta = new Vector2(50f, 30f);
        
        label.text = text;
        label.fontSize = labelFontSize;
        label.color = labelColor;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        
        label.name = $"Label_{text}";
    }
    
    /// <summary>
    /// Clears any existing grid children
    /// </summary>
    private void ClearExistingGrid()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(transform.GetChild(i).gameObject);
        }
    }
    
    /// <summary>
    /// Regenerates the grid (useful for runtime adjustments)
    /// </summary>
    public void RegenerateGrid()
    {
        GenerateGrid();
    }
    
#if UNITY_EDITOR
    [ContextMenu("Regenerate Grid")]
    private void RegenerateGridMenuItem()
    {
        if (!Application.isPlaying)
        {
            _rectTransform = GetComponent<RectTransform>();
        }
        GenerateGrid();
    }
#endif
}
