using UnityEngine;
using UnityEngine.Networking;
using System;
using System.Text;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;

// ── Request / Response DTOs ────────────────────────────────────────────────────
// These mirror the Pydantic models in main.py exactly.

[Serializable]
public class LorenzRequest
{
    public float[] initial_state;
    public float time_duration;
    public int num_points;
    public float sigma, rho, beta;
}

[Serializable]
public class DoublePendulumRequest
{
    public float[] initial_state;
    public float time_duration;
    public int num_points;
    public float m, l, g;
}

[Serializable]
public class NBodyRequest
{
    public float[] initial_state;
    public float[] masses;
    public float g_constant;
    public float time_duration;
    public int num_points;
}

/// <summary>
/// Simulation response shared by all three endpoints.
/// Jagged arrays (float[][]) cannot be deserialized by JsonUtility, so we
/// use our own lightweight parser (JaggedArrayParser below).
/// </summary>
public class SimulationResponse
{
    public string status;
    public float[] t;

    // Lorenz: 3 × num_points
    public float[][] coordinates;

    // Double Pendulum: 4 × num_points  (theta1, theta2, omega1, omega2)
    public float[][] state_vectors;

    // N-body: 6n × num_points  (3 pos + 3 vel per body)
    public float[][] trajectory_vectors;
}

[Serializable]
public class ApiError
{
    public string detail;
}

// ─────────────────────────────────────────────────────────────────────────────
/// <summary>
/// Zero-dependency jagged float array parser.
/// Handles JSON of the form: [[1.0,2.0],[3.0,4.0],...]
/// which JsonUtility cannot deserialise.
/// </summary>
public static class JaggedArrayParser
{
    public static float[][] Parse(string json)
    {
        if (string.IsNullOrEmpty(json)) return null;

        json = json.Trim();
        if (!json.StartsWith("[")) return null;

        var rows = new List<float[]>();
        // Strip outer brackets
        string inner = json.Substring(1, json.Length - 2).Trim();

        int depth = 0;
        int rowStart = -1;

        for (int i = 0; i < inner.Length; i++)
        {
            char c = inner[i];
            if (c == '[')
            {
                if (depth == 0) rowStart = i;
                depth++;
            }
            else if (c == ']')
            {
                depth--;
                if (depth == 0 && rowStart >= 0)
                {
                    string rowStr = inner.Substring(rowStart + 1, i - rowStart - 1);
                    rows.Add(ParseRow(rowStr));
                    rowStart = -1;
                }
            }
        }

        return rows.ToArray();
    }

    private static float[] ParseRow(string rowStr)
    {
        if (string.IsNullOrWhiteSpace(rowStr)) return Array.Empty<float>();

        string[] parts = rowStr.Split(',');
        var vals = new float[parts.Length];
        for (int i = 0; i < parts.Length; i++)
            vals[i] = float.TryParse(parts[i].Trim(),
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture,
                out float v) ? v : 0f;
        return vals;
    }

    /// <summary>
    /// Extracts the raw JSON value for a given key from a flat JSON object string.
    /// Works for both scalar strings and nested arrays.
    /// </summary>
    public static string ExtractRawValue(string json, string key)
    {
        // Find  "key":
        string search = $"\"{key}\":";
        int keyIdx = json.IndexOf(search, StringComparison.Ordinal);
        if (keyIdx < 0) return null;

        int valueStart = keyIdx + search.Length;
        while (valueStart < json.Length && json[valueStart] == ' ') valueStart++;
        if (valueStart >= json.Length) return null;

        char first = json[valueStart];

        if (first == '[')
        {
            // Bracket-match for arrays
            int depth = 0, end = valueStart;
            for (; end < json.Length; end++)
            {
                if (json[end] == '[') depth++;
                else if (json[end] == ']') { depth--; if (depth == 0) break; }
            }
            return json.Substring(valueStart, end - valueStart + 1);
        }

        if (first == '{')
        {
            // Bracket-match for objects (e.g. the "payload" wrapper)
            int depth = 0, end = valueStart;
            for (; end < json.Length; end++)
            {
                if (json[end] == '{') depth++;
                else if (json[end] == '}') { depth--; if (depth == 0) break; }
            }
            return json.Substring(valueStart, end - valueStart + 1);
        }

        if (first == '"')
        {
            // String value
            int end = json.IndexOf('"', valueStart + 1);
            return json.Substring(valueStart + 1, end - valueStart - 1);
        }

        // Number or bool: read until comma or }
        int numEnd = valueStart;
        while (numEnd < json.Length && json[numEnd] != ',' && json[numEnd] != '}') numEnd++;
        return json.Substring(valueStart, numEnd - valueStart).Trim();
    }

    /// <summary>Parses a flat JSON float array  [1.0, 2.0, ...]</summary>
    public static float[] ParseFlatArray(string json)
    {
        if (string.IsNullOrEmpty(json)) return null;
        json = json.Trim().TrimStart('[').TrimEnd(']');
        return ParseRow(json);
    }
}

// ─────────────────────────────────────────────────────────────────────────────
/// <summary>
/// Thin HTTP wrapper. Attach to the same GameObject as SimulationUIController.
/// Requires NO third-party JSON library — uses JsonUtility for outgoing
/// serialization and JaggedArrayParser for incoming deserialization.
/// </summary>
public class ChaosApiClient : MonoBehaviour
{
    [Header("Backend URL (no trailing slash)")]
    [SerializeField] private string baseUrl = "http://127.0.0.1:8000";

    private const int TIMEOUT_SECONDS = 120;

    // ── Public coroutines matched to SimulationUIController naming ─────────────

    public IEnumerator SimulateLorenz(LorenzRequest req,
        Action<SimulationResponse> onSuccess, Action<string> onError)
        => Post("/simulate/lorenz", req, onSuccess, onError);

    public IEnumerator SimulateDoublePendulum(DoublePendulumRequest req,
        Action<SimulationResponse> onSuccess, Action<string> onError)
        => Post("/simulate/double_pendulum", req, onSuccess, onError);

    public IEnumerator SimulateNBody(NBodyRequest req,
        Action<SimulationResponse> onSuccess, Action<string> onError)
        => Post("/simulate/n_body", req, onSuccess, onError);

    // ── Core POST helper ───────────────────────────────────────────────────────

    private IEnumerator Post<T>(string endpoint, T body,
        Action<SimulationResponse> onSuccess, Action<string> onError)
    {
        // JsonUtility handles outgoing flat-struct serialization perfectly
        string json = JsonUtility.ToJson(body);
        byte[] payload = Encoding.UTF8.GetBytes(json);

        using var req = new UnityWebRequest(baseUrl + endpoint, "POST");
        req.uploadHandler = new UploadHandlerRaw(payload);
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");
        req.timeout = TIMEOUT_SECONDS;

        yield return req.SendWebRequest();

        if (req.result == UnityWebRequest.Result.Success)
        {
            try
            {
                var response = DeserializeResponse(req.downloadHandler.text);
                if (response?.status == "success")
                    onSuccess?.Invoke(response);
                else
                    onError?.Invoke("Backend returned an unexpected response format.");
            }
            catch (Exception ex)
            {
                onError?.Invoke($"Response parse failed: {ex.Message}");
            }
        }
        else
        {
            string detail = TryParseApiError(req.downloadHandler?.text);
            string msg = string.IsNullOrEmpty(detail)
                ? $"Network error ({req.responseCode}): {req.error}"
                : $"Simulation error: {detail}";
            onError?.Invoke(msg);
        }
    }

    // ── Response deserializer (no Newtonsoft required) ─────────────────────────
    // Public so SimulationDirector can call it directly on the raw poll response.
    // Handles two JSON shapes:
    //   Shape A (direct endpoint response): {"status":"success","t":[...],...}
    //   Shape B (poll envelope):            {"simulation_type":"lorenz","payload":{"status":"success",...}}
    // In Shape B we unwrap "payload" first so all subsequent key searches run
    // inside the correct scope — avoiding false matches on outer keys like
    // "simulation_type" when searching for short keys like "t".
    public static SimulationResponse DeserializeResponse(string json)
    {
        if (string.IsNullOrEmpty(json)) return null;

        // Unwrap Shape B: if a "payload" key exists, parse inside it
        string payloadRaw = JaggedArrayParser.ExtractRawValue(json, "payload");
        string scope = (!string.IsNullOrEmpty(payloadRaw) && payloadRaw.StartsWith("{"))
            ? payloadRaw
            : json;

        var r = new SimulationResponse();

        r.status = JaggedArrayParser.ExtractRawValue(scope, "status");

        string tRaw = JaggedArrayParser.ExtractRawValue(scope, "t");
        if (tRaw != null) r.t = JaggedArrayParser.ParseFlatArray(tRaw);

        string coordRaw = JaggedArrayParser.ExtractRawValue(scope, "coordinates");
        if (coordRaw != null) r.coordinates = JaggedArrayParser.Parse(coordRaw);

        string svRaw = JaggedArrayParser.ExtractRawValue(scope, "state_vectors");
        if (svRaw != null) r.state_vectors = JaggedArrayParser.Parse(svRaw);

        string tvRaw = JaggedArrayParser.ExtractRawValue(scope, "trajectory_vectors");
        if (tvRaw != null) r.trajectory_vectors = JaggedArrayParser.Parse(tvRaw);

        return r;
    }

    private static string TryParseApiError(string body)
    {
        if (string.IsNullOrEmpty(body)) return null;
        try { return JsonUtility.FromJson<ApiError>(body)?.detail; }
        catch { return null; }
    }
}