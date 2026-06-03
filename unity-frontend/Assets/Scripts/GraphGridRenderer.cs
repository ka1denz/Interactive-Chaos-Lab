using UnityEngine;
using TMPro;

/// <summary>
/// Draws a lightweight 3D reference grid (XZ plane) and three axis arrows
/// so the graph always has spatial context.
///
/// Attach to an empty GameObject in the scene at the world origin.
/// </summary>
public class GraphGridRenderer : MonoBehaviour
{
    [Header("Grid")]
    [SerializeField] private int   gridLines   = 10;      // lines per axis (total = 2 * gridLines + 1)
    [SerializeField] private float gridSpacing = 0.5f;
    [SerializeField] private float gridAlpha   = 0.18f;
    [SerializeField] private Color gridColor   = Color.white;

    [Header("Axes")]
    [SerializeField] private float axisLength = 3.0f;
    [SerializeField] private float axisWidth  = 0.015f;

    [Header("Labels (optional)")]
    [SerializeField] private TMP_Text labelX;
    [SerializeField] private TMP_Text labelY;
    [SerializeField] private TMP_Text labelZ;

    [SerializeField] private Material lineMaterial;

    void Start()
    {
        DrawGrid();
        DrawAxes();
        PositionLabels();
    }

    // ── Grid ───────────────────────────────────────────────────────────────────

    private void DrawGrid()
    {
        float half = gridLines * gridSpacing;
        var col = new Color(gridColor.r, gridColor.g, gridColor.b, gridAlpha);

        // Lines parallel to X axis
        for (int i = -gridLines; i <= gridLines; i++)
        {
            float z = i * gridSpacing;
            DrawLine(new Vector3(-half, 0, z), new Vector3(half, 0, z), col, $"GridX_{i}");
        }

        // Lines parallel to Z axis
        for (int i = -gridLines; i <= gridLines; i++)
        {
            float x = i * gridSpacing;
            DrawLine(new Vector3(x, 0, -half), new Vector3(x, 0, half), col, $"GridZ_{i}");
        }
    }

    // ── Axes ───────────────────────────────────────────────────────────────────

    private void DrawAxes()
    {
        DrawLine(Vector3.zero, Vector3.right   * axisLength, new Color(1f, 0.25f, 0.25f, 0.9f), "AxisX", axisWidth);
        DrawLine(Vector3.zero, Vector3.up      * axisLength, new Color(0.25f, 1f, 0.35f, 0.9f), "AxisY", axisWidth);
        DrawLine(Vector3.zero, Vector3.forward * axisLength, new Color(0.25f, 0.55f, 1f, 0.9f), "AxisZ", axisWidth);
    }

    // ── Label positioning ──────────────────────────────────────────────────────

    private void PositionLabels()
    {
        if (labelX) labelX.transform.position = Vector3.right   * (axisLength + 0.2f);
        if (labelY) labelY.transform.position = Vector3.up      * (axisLength + 0.2f);
        if (labelZ) labelZ.transform.position = Vector3.forward * (axisLength + 0.2f);
    }

    // ── Utility ────────────────────────────────────────────────────────────────

    private void DrawLine(Vector3 a, Vector3 b, Color col, string goName, float width = -1f)
    {
        var go = new GameObject(goName);
        go.transform.SetParent(transform, false);
        var lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace   = true;
        lr.positionCount   = 2;
        lr.widthMultiplier = width > 0 ? width : axisWidth * 0.4f;
        lr.material        = lineMaterial != null ? lineMaterial
                             : new Material(Shader.Find("Sprites/Default"));

        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(col, 0f), new GradientColorKey(col, 1f) },
            new[] { new GradientAlphaKey(col.a, 0f), new GradientAlphaKey(col.a, 1f) }
        );
        lr.colorGradient = g;
        lr.SetPosition(0, a);
        lr.SetPosition(1, b);
    }
}
