using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Renders an N-body gravitational simulation.
///
/// solve_ivp output layout (from n_body_orbits in physics_models.py):
///   positions.reshape((n,3)).flatten() → body-major:
///     row 3b+0 = x of body b
///     row 3b+1 = y of body b
///     row 3b+2 = z of body b
///   rows 3n..6n-1 = velocities in the same body-major order (ignored)
///
/// Accessor: Pos(traj, axis, body) = traj[3*body + axis][t]
/// </summary>
public class NBodyRenderer : MonoBehaviour
{
    // ── Inspector ──────────────────────────────────────────────────────────────
    [Header("Visual")]
    [SerializeField] private Material trailMaterial;
    [SerializeField] private Material bobMaterial;
    [SerializeField] private float trailWidth = 0.015f;
    [SerializeField] private float bobRadius = 0.08f;
    [SerializeField] private float playbackSpeed = 1f;

    [Header("Scale")]
    [Tooltip("Half-extent in Unity units the widest orbital swing maps to. Lower = more zoomed in.")]
    [SerializeField] private float displayHalfExtent = 1.5f;

    [SerializeField]
    private Color[] bodyColors = new Color[]
    {
        new Color(1.00f, 0.85f, 0.20f),   // gold
        new Color(0.15f, 0.80f, 1.00f),   // cyan
        new Color(1.00f, 0.30f, 0.55f),   // pink
        new Color(0.40f, 1.00f, 0.50f),   // green
        new Color(0.90f, 0.50f, 0.10f),   // orange
    };

    // ── Private state ──────────────────────────────────────────────────────────
    private readonly List<LineRenderer> _trails = new();
    private readonly List<Transform> _bobs = new();
    private Coroutine _animCoroutine;

    // ── Row accessor ───────────────────────────────────────────────────────────
    // positions.reshape((n,3)).flatten() is body-major: row = 3*body + axis
    private static float Pos(float[][] traj, int axis, int body, int t)
        => traj[3 * body + axis][t];

    // ── Public API ─────────────────────────────────────────────────────────────

    public void ResetRenderer()
    {
        if (_animCoroutine != null) { StopCoroutine(_animCoroutine); _animCoroutine = null; }
        foreach (var lr in _trails) if (lr) Destroy(lr.gameObject);
        foreach (var b in _bobs) if (b) Destroy(b.gameObject);
        _trails.Clear();
        _bobs.Clear();
    }

    public void RenderSimulation(SimulationResponse data)
    {
        if (data?.trajectory_vectors == null)
        {
            Debug.LogError("[NBodyRenderer] No trajectory data.");
            return;
        }

        int totalRows = data.trajectory_vectors.Length;
        if (totalRows % 6 != 0)
        {
            Debug.LogError($"[NBodyRenderer] Expected 6n rows, got {totalRows}.");
            return;
        }

        int nBodies = totalRows / 6;
        int nTimeSteps = data.trajectory_vectors[0].Length;

        // Verify layout: body0 at t=0 should match input initial_state
        Debug.Log($"[NBodyRenderer] {nBodies} bodies × {nTimeSteps} steps.");
        Debug.Log($"[NBodyRenderer] t=0 body0: " +
                  $"x={Pos(data.trajectory_vectors, 0, 0, 0):F4} " +
                  $"y={Pos(data.trajectory_vectors, 1, 0, 0):F4} " +
                  $"z={Pos(data.trajectory_vectors, 2, 0, 0):F4}");
        Debug.Log($"[NBodyRenderer] t=0 body1: " +
                  $"x={Pos(data.trajectory_vectors, 0, 1, 0):F4} " +
                  $"y={Pos(data.trajectory_vectors, 1, 1, 0):F4} " +
                  $"z={Pos(data.trajectory_vectors, 2, 1, 0):F4}");

        ComputeCentroidAndScale(data.trajectory_vectors, nBodies, nTimeSteps,
                                out Vector3 centroid, out float scale);

        Debug.Log($"[NBodyRenderer] centroid={centroid}  scale={scale:F4}");

        RebuildBodyObjects(nBodies);

        if (_animCoroutine != null) StopCoroutine(_animCoroutine);
        _animCoroutine = StartCoroutine(
            Animate(data.trajectory_vectors, nBodies, nTimeSteps, data.t, scale, centroid));
    }

    // ── Scale / centroid ───────────────────────────────────────────────────────

    private void ComputeCentroidAndScale(float[][] traj, int nBodies, int nT,
                                         out Vector3 centroid, out float scale)
    {
        double cx = 0, cy = 0, cz = 0;
        long count = (long)nBodies * nT;

        for (int b = 0; b < nBodies; b++)
            for (int t = 0; t < nT; t++)
            {
                cx += Pos(traj, 0, b, t);
                cy += Pos(traj, 1, b, t);
                cz += Pos(traj, 2, b, t);
            }

        centroid = new Vector3((float)(cx / count),
                               (float)(cy / count),
                               (float)(cz / count));

        float maxDev = 0f;
        for (int b = 0; b < nBodies; b++)
            for (int t = 0; t < nT; t++)
            {
                float dx = Mathf.Abs(Pos(traj, 0, b, t) - centroid.x);
                float dy = Mathf.Abs(Pos(traj, 1, b, t) - centroid.y);
                float dz = Mathf.Abs(Pos(traj, 2, b, t) - centroid.z);
                if (dx > maxDev) maxDev = dx;
                if (dy > maxDev) maxDev = dy;
                if (dz > maxDev) maxDev = dz;
            }

        scale = maxDev > 1e-10f ? displayHalfExtent / maxDev : 1f;
    }

    // ── Animation ──────────────────────────────────────────────────────────────

    private IEnumerator Animate(float[][] traj, int nBodies, int nT, float[] times,
                                float scale, Vector3 centroid)
    {
        for (int b = 0; b < nBodies; b++)
            _trails[b].positionCount = 0;

        int[] heads = new int[nBodies];

        for (int step = 0; step < nT; step++)
        {
            for (int b = 0; b < nBodies; b++)
            {
                float wx = (Pos(traj, 0, b, step) - centroid.x) * scale;
                float wy = (Pos(traj, 1, b, step) - centroid.y) * scale;
                float wz = (Pos(traj, 2, b, step) - centroid.z) * scale;

                var pos = new Vector3(wx, wy, wz);
                _bobs[b].localPosition = pos;

                _trails[b].positionCount = heads[b] + 1;
                _trails[b].SetPosition(heads[b], pos);
                heads[b]++;
            }

            float dt = (step + 1 < nT)
                ? (times[step + 1] - times[step]) / playbackSpeed
                : 0f;
            yield return new WaitForSeconds(dt);
        }
    }

    // ── Scene object management ────────────────────────────────────────────────

    private void RebuildBodyObjects(int nBodies)
    {
        foreach (var lr in _trails) if (lr) Destroy(lr.gameObject);
        foreach (var b in _bobs) if (b) Destroy(b.gameObject);
        _trails.Clear();
        _bobs.Clear();

        for (int i = 0; i < nBodies; i++)
        {
            Color col = bodyColors[i % bodyColors.Length];

            // ── Trail ──
            var trailGO = new GameObject($"Body_{i}_Trail");
            trailGO.transform.SetParent(transform, false);
            var lr = trailGO.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.widthMultiplier = trailWidth;
            lr.material = trailMaterial != null
                ? trailMaterial
                : new Material(Shader.Find("Universal Render Pipeline/Unlit")
                               ?? Shader.Find("Unlit/Color"));

            var g = new Gradient();
            var fadeCol = new Color(col.r, col.g, col.b, 0f);
            g.SetKeys(
                new[] { new GradientColorKey(fadeCol, 0f), new GradientColorKey(col, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 1f) }
            );
            lr.colorGradient = g;
            _trails.Add(lr);

            // ── Bob sphere ──
            var bobGO = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bobGO.name = $"Body_{i}_Bob";
            bobGO.transform.SetParent(transform, false);
            bobGO.transform.localScale = Vector3.one * bobRadius;
            Destroy(bobGO.GetComponent<Collider>());

            var rend = bobGO.GetComponent<Renderer>();
            if (bobMaterial)
            {
                rend.material = bobMaterial;
            }
            else
            {
                var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")
                                       ?? Shader.Find("Standard"));
                mat.color = col;
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", col * 2f);
                rend.material = mat;
            }

            _bobs.Add(bobGO.transform);
        }
    }
}