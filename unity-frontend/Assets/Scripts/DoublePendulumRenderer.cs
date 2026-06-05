using UnityEngine;
using System.Collections;

// Handles real-time rendering of a double pendulum:
// 1. Two LineRenderers representing the rods.
// 2. A trail LineRenderer tracking the bottom bob's chaotic path.
public class DoublePendulumRenderer : MonoBehaviour
{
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
    [SerializeField] private float lengthScale = 1.5f;  // meters to Unity units
    [SerializeField] private float playbackSpeed = 1.0f;

    [SerializeField] private Material lineMaterial;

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

    public void RenderSimulation(SimulationResponse data)
    {
        if (data?.state_vectors == null || data.state_vectors.Length < 2)
        {
            Debug.LogError("[DoublePendulumRenderer] Invalid state vector data.");
            return;
        }

        _stateVectors = data.state_vectors;
        _times = data.t;
        _rodLength = 1f; // 'l' is baked into ODE solver; scaling is strictly visual via lengthScale

        trailLine.positionCount = 0;

        if (_animCoroutine != null) StopCoroutine(_animCoroutine);
        _animCoroutine = StartCoroutine(PlaybackAnimation());
    }

    private IEnumerator PlaybackAnimation()
    {
        float[] theta1Arr = _stateVectors[0];
        float[] theta2Arr = _stateVectors[1];
        int n = theta1Arr.Length;

        // Reset trail. Note: Do NOT pre-allocate to 'n' here.
        // Expanding size dynamically per frame avoids an out-of-bounds error on SetPosition.
        trailLine.positionCount = 0;

        for (int i = 0; i < n; i++)
        {
            float t1 = theta1Arr[i];
            float t2 = theta2Arr[i];

            // Local space layout
            Vector3 pivot = Vector3.zero;
            Vector3 joint = pivot + new Vector3(
                 Mathf.Sin(t1) * lengthScale,
                -Mathf.Cos(t1) * lengthScale,
                 0f);
            Vector3 tip = joint + new Vector3(
                 Mathf.Sin(t2) * lengthScale,
                -Mathf.Cos(t2) * lengthScale,
                 0f);

            rod1Line.SetPosition(0, pivot);
            rod1Line.SetPosition(1, joint);

            rod2Line.SetPosition(0, joint);
            rod2Line.SetPosition(1, tip);

            if (bob1Transform) bob1Transform.localPosition = joint;
            if (bob2Transform) bob2Transform.localPosition = tip;

            // Expand line array before writing to avoid index issues
            trailLine.positionCount = i + 1;
            trailLine.SetPosition(i, tip);

            // Calculate delta time for next frame
            float dt = (i + 1 < n) ? (_times[i + 1] - _times[i]) / playbackSpeed : 0f;
            yield return new WaitForSeconds(dt);
        }
    }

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
