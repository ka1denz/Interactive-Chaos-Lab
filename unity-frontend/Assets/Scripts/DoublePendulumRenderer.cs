using UnityEngine;
using System.Collections;

/// <summary>
/// Renders the double pendulum in two modes simultaneously:
///   1. Animated rods  — two LineRenderers showing the pendulum sticks in real-time.
///   2. Tip trail      — a fading LineRenderer that accumulates the position of the
///                       second bob, painting its chaotic trajectory over time.
///
/// Attach to an empty GameObject.  Wire the three LineRenderer children in the Inspector.
/// </summary>
public class DoublePendulumRenderer : MonoBehaviour
{
    // ── Inspector ──────────────────────────────────────────────────────────────
    [Header("Rod appearance")]
    [SerializeField] private LineRenderer rod1Line;
    [SerializeField] private LineRenderer rod2Line;
    [SerializeField] private float rodWidth = 0.04f;
    [SerializeField] private Color rod1Color = new Color(0.90f, 0.80f, 0.20f);
    [SerializeField] private Color rod2Color = new Color(0.95f, 0.40f, 0.10f);

    [Header("Bob visuals (optional sphere prefabs)")]
    [SerializeField] private Transform bob1Transform;
    [SerializeField] private Transform bob2Transform;

    [Header("Tip trail")]
    [SerializeField] private LineRenderer trailLine;
    [SerializeField] private float trailWidth = 0.008f;
    [SerializeField] private Color trailStart = new Color(0.20f, 1.00f, 0.70f, 0.9f);
    [SerializeField] private Color trailEnd = new Color(0.20f, 1.00f, 0.70f, 0.0f);

    [Header("Physics scale")]
    [SerializeField] private float lengthScale = 1.5f;  // metres → Unity units
    [SerializeField] private float playbackSpeed = 1.0f;

    [SerializeField] private Material lineMaterial;

    // ── Private state ──────────────────────────────────────────────────────────
    private float[][] _stateVectors;   // [theta1[], theta2[], omega1[], omega2[]]
    private float[] _times;
    private float _rodLength;
    private Coroutine _animCoroutine;

    void Awake()
    {
        ConfigureLine(rod1Line, rodWidth, rod1Color, rod1Color);
        ConfigureLine(rod2Line, rodWidth, rod2Color, rod2Color);
        ConfigureLine(trailLine, trailWidth, trailStart, trailEnd);
        rod1Line.positionCount = 2;
        rod2Line.positionCount = 2;
    }

    // ── Public API ─────────────────────────────────────────────────────────────

    public void RenderSimulation(SimulationResponse data)
    {
        if (data?.state_vectors == null || data.state_vectors.Length < 2)
        {
            Debug.LogError("[DoublePendulumRenderer] Invalid state vector data.");
            return;
        }

        _stateVectors = data.state_vectors;
        _times = data.t;
        _rodLength = 1f; // l is baked into the ODE; we scale visually via lengthScale

        // Clear old trail
        trailLine.positionCount = 0;

        if (_animCoroutine != null) StopCoroutine(_animCoroutine);
        _animCoroutine = StartCoroutine(PlaybackAnimation());
    }

    // ── Animation coroutine ────────────────────────────────────────────────────

    private IEnumerator PlaybackAnimation()
    {
        float[] theta1Arr = _stateVectors[0];
        float[] theta2Arr = _stateVectors[1];
        int n = theta1Arr.Length;

        // Do NOT pre-allocate trailLine.positionCount here.
        // The correct pattern is: expand positionCount by 1 BEFORE calling
        // SetPosition, so the index always exists when we write to it.
        // Pre-allocating to n and then shrinking back each frame caused
        // SetPosition to write beyond the live positionCount → index out of bounds.
        trailLine.positionCount = 0;

        for (int i = 0; i < n; i++)
        {
            float t1 = theta1Arr[i];
            float t2 = theta2Arr[i];

            // Pivot at local origin (0,0,0)
            Vector3 pivot = Vector3.zero;
            Vector3 joint = pivot + new Vector3(
                 Mathf.Sin(t1) * lengthScale,
                -Mathf.Cos(t1) * lengthScale,
                 0f);
            Vector3 tip = joint + new Vector3(
                 Mathf.Sin(t2) * lengthScale,
                -Mathf.Cos(t2) * lengthScale,
                 0f);

            // Update rods
            rod1Line.SetPosition(0, pivot);
            rod1Line.SetPosition(1, joint);

            rod2Line.SetPosition(0, joint);
            rod2Line.SetPosition(1, tip);

            // Move bob spheres if wired up
            if (bob1Transform) bob1Transform.localPosition = joint;
            if (bob2Transform) bob2Transform.localPosition = tip;

            // Grow trail: expand FIRST, then write — index is always valid
            trailLine.positionCount = i + 1;
            trailLine.SetPosition(i, tip);

            // Wait until next frame, respecting playback speed
            float dt = (i + 1 < n) ? (_times[i + 1] - _times[i]) / playbackSpeed : 0f;
            yield return new WaitForSeconds(dt);
        }
    }

    // ── Helpers ────────────────────────────────────────────────────────────────

    private void ConfigureLine(LineRenderer lr, float width, Color a, Color b)
    {
        if (!lr) return;
        lr.useWorldSpace = false;
        lr.widthMultiplier = width;
        lr.material = lineMaterial != null ? lineMaterial
                             : new Material(Shader.Find("Sprites/Default"));

        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 1f) },
            new[] { new GradientAlphaKey(a.a, 0f), new GradientAlphaKey(b.a, 1f) }
        );
        lr.colorGradient = g;
    }
}