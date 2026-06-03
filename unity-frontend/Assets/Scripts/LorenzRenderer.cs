using UnityEngine;

/// <summary>
/// Renders the Lorenz attractor as a continuous 3D LineRenderer.
/// Attach to an empty GameObject in the scene.
///
/// The attractor's coordinates live in a very different scale
/// than Unity world-space, so we normalise and centre them.
/// A colour gradient runs from cold (beginning) to hot (end)
/// to make the trajectory direction readable at a glance.
/// </summary>
[RequireComponent(typeof(LineRenderer))]
public class LorenzRenderer : MonoBehaviour
{
    [Header("Visual Settings")]
    [SerializeField] private float worldScale = 0.15f;   // shrink attractor to fit scene
    [SerializeField] private float lineWidth = 0.012f;
    [SerializeField] private Color colorStart = new Color(0.10f, 0.50f, 1.00f); // cool blue
    [SerializeField] private Color colorEnd = new Color(1.00f, 0.22f, 0.40f); // hot red
    [SerializeField] private Material lineMaterial;                                   // assign Sprites/Default

    private LineRenderer _lr;

    void Awake()
    {
        // The LineRenderer uses local space (useWorldSpace = false).
        // If this GameObject was accidentally moved in the editor the whole
        // attractor shifts with it — reset to origin so centred coordinates
        // always land in the middle of the scene.
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;

        _lr = GetComponent<LineRenderer>();
        _lr.useWorldSpace = false;         // positions are local → parent can rotate freely
        _lr.widthMultiplier = lineWidth;
        _lr.material = lineMaterial != null ? lineMaterial
                               : new Material(Shader.Find("Sprites/Default"));
        _lr.colorGradient = MakeGradient(colorStart, colorEnd);
        _lr.numCornerVertices = 4;            // smooth bends
        _lr.numCapVertices = 2;
    }

    /// <summary>
    /// Called by SimulationUIController after a successful /simulate/lorenz response.
    /// </summary>
    public void RenderSimulation(SimulationResponse data)
    {
        if (data?.coordinates == null || data.coordinates.Length < 3)
        {
            Debug.LogError("[LorenzRenderer] Data payload is missing tracking matrix or incomplete.");
            return;
        }

        float[] xs = data.coordinates[0];
        float[] ys = data.coordinates[1];
        float[] zs = data.coordinates[2];

        if (xs == null || ys == null || zs == null) return;

        int n = xs.Length;

        // Find bounding box centre so we can re-centre the attractor in world space
        Vector3 centre = Centroid(xs, ys, zs, n);

        _lr.positionCount = n;
        for (int i = 0; i < n; i++)
        {
            _lr.SetPosition(i, new Vector3(
                (xs[i] - centre.x) * worldScale,
                (ys[i] - centre.y) * worldScale,
                (zs[i] - centre.z) * worldScale
            ));
        }

        // Refresh gradient so it spans the actual number of key frames
        _lr.colorGradient = MakeGradient(colorStart, colorEnd);
    }

    // ── Helpers ────────────────────────────────────────────────────────────────

    private static Vector3 Centroid(float[] xs, float[] ys, float[] zs, int n)
    {
        double sx = 0, sy = 0, sz = 0;
        for (int i = 0; i < n; i++) { sx += xs[i]; sy += ys[i]; sz += zs[i]; }
        return new Vector3((float)(sx / n), (float)(sy / n), (float)(sz / n));
    }

    private static Gradient MakeGradient(Color a, Color b)
    {
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) }
        );
        return g;
    }
}