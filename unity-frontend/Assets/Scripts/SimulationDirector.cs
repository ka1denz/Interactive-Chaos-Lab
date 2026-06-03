using UnityEngine;
using UnityEngine.Networking;
using System.Collections;

// Outer envelope — JsonUtility handles only the flat top-level fields.
// "payload" is intentionally omitted here; DeserializeResponse handles it.
[System.Serializable]
public class JobEnvelope
{
    public string simulation_type;
    public string job_id;
}

/// <summary>
/// Option B headless director.
/// Polls GET /current_job every <pollInterval> seconds.
/// When a new job_id appears it passes the raw JSON directly to
/// ChaosApiClient.DeserializeResponse, which unwraps the "payload" scope
/// internally — no fragile string-chopping needed here.
/// </summary>
public class SimulationDirector : MonoBehaviour
{
    [Header("Backend Settings")]
    [SerializeField] private string backendUrl = "http://127.0.0.1:8000/current_job";
    [SerializeField] private float pollInterval = 1.0f;

    [Header("Renderers")]
    [SerializeField] private LorenzRenderer lorenzRenderer;
    [SerializeField] private DoublePendulumRenderer pendulumRenderer;
    [SerializeField] private NBodyRenderer nBodyRenderer;

    private string _lastProcessedId = "";

    // ── Lifecycle ──────────────────────────────────────────────────────────────

    void Start() => StartCoroutine(PollBackendLoop());

    // ── Polling loop ───────────────────────────────────────────────────────────

    private IEnumerator PollBackendLoop()
    {
        while (true)
        {
            using (var req = UnityWebRequest.Get(backendUrl))
            {
                yield return req.SendWebRequest();

                if (req.result == UnityWebRequest.Result.Success)
                    HandleResponse(req.downloadHandler.text);
                else
                    Debug.LogWarning($"[SimulationDirector] Poll failed: {req.error}");
            }
            yield return new WaitForSeconds(pollInterval);
        }
    }

    // ── Response handler ───────────────────────────────────────────────────────

    private void HandleResponse(string rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson)) return;

        // Step 1: Parse the flat outer envelope with JsonUtility
        JobEnvelope envelope = JsonUtility.FromJson<JobEnvelope>(rawJson);
        if (envelope == null || string.IsNullOrEmpty(envelope.simulation_type)) return;
        if (envelope.simulation_type == "none") return;

        // Step 2: De-duplicate by job_id
        // Fall back to simulation_type if backend doesn't emit job_id yet
        string incomingId = string.IsNullOrEmpty(envelope.job_id)
            ? envelope.simulation_type
            : envelope.job_id;
        if (incomingId == _lastProcessedId) return;

        // Step 3: Parse the full response.
        // DeserializeResponse automatically detects the "payload" wrapper and
        // searches for data keys (t, coordinates, state_vectors, etc.) inside
        // the correct nested scope — no manual string chopping needed.
        SimulationResponse data = ChaosApiClient.DeserializeResponse(rawJson);
        if (data == null) return;

        // Commit only after valid data so a failed parse doesn't swallow the job
        _lastProcessedId = incomingId;

        // Step 4: Normalize type string.
        // Python uses snake_case ("double_pendulum"); strip underscores and
        // lowercase so the match is whitespace/case insensitive.
        string simType = envelope.simulation_type.ToLower().Replace("_", "");

        ResetAllRenderers();
        RouteToRenderer(simType, data);
    }

    // ── Routing ────────────────────────────────────────────────────────────────

    private void RouteToRenderer(string simType, SimulationResponse data)
    {
        // simType is already lowercased + underscore-stripped by HandleResponse.
        // Export keys use the normalised form too so ExportManager switch-cases match.
        if (simType == "lorenz" && lorenzRenderer != null)
        {
            lorenzRenderer.RenderSimulation(data);
            ExportManager.Instance?.StoreResult(data, "lorenz");
        }
        else if (simType == "doublependulum" && pendulumRenderer != null)
        {
            pendulumRenderer.RenderSimulation(data);
            ExportManager.Instance?.StoreResult(data, "doublependulum");
        }
        else if (simType == "nbody" && nBodyRenderer != null)
        {
            nBodyRenderer.RenderSimulation(data);
            ExportManager.Instance?.StoreResult(data, "nbody");
        }
        else
        {
            Debug.LogWarning($"[SimulationDirector] No renderer for type '{simType}'");
        }
    }

    // ── Renderer reset ─────────────────────────────────────────────────────────

    private void ResetAllRenderers()
    {
        // LorenzRenderer and DoublePendulumRenderer only run simple coroutines —
        // StopAllCoroutines() is enough for them.
        // NBodyRenderer spawns GameObjects at runtime, so it needs its own cleanup.
        lorenzRenderer?.StopAllCoroutines();
        pendulumRenderer?.StopAllCoroutines();
        nBodyRenderer?.ResetRenderer();
    }
}