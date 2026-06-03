using UnityEngine;
using System;
using System.IO;
using System.Text;
using System.Collections;

/// <summary>
/// Handles CSV and screenshot export.
/// Attach to any persistent GameObject; access via ExportManager.Instance.
/// </summary>
public class ExportManager : MonoBehaviour
{
    public static ExportManager Instance { get; private set; }

    // Holds the most recent raw response for export
    private SimulationResponse _lastResponse;
    private string _lastSimType;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    /// <summary>Called by SimulationUIController after a successful render.</summary>
    public void StoreResult(SimulationResponse data, string simType)
    {
        _lastResponse = data;
        _lastSimType = simType;
    }

    /// <summary>Export whatever was last simulated.</summary>
    public void ExportCurrent(string simType)
    {
        if (_lastResponse == null)
        {
            Debug.LogWarning("[ExportManager] Nothing to export yet — run a simulation first.");
            return;
        }
        StartCoroutine(DoExport());
    }

    private IEnumerator DoExport()
    {
        // 1. Screenshot (end of frame so the render is complete)
        yield return new WaitForEndOfFrame();
        string imgPath = BuildPath(_lastSimType, "png");
        ScreenCapture.CaptureScreenshot(imgPath);

        // 2. CSV
        string csvPath = BuildPath(_lastSimType, "csv");
        WriteCSV(csvPath, _lastResponse, _lastSimType);

        Debug.Log($"[Export] Screenshot → {imgPath}");
        Debug.Log($"[Export] CSV        → {csvPath}");
    }

    private void WriteCSV(string path, SimulationResponse data, string simType)
    {
        var sb = new StringBuilder();

        // simType comes in normalised (lowercase, underscores stripped) from SimulationDirector
        switch (simType)
        {
            case "lorenz":
                sb.AppendLine("t,x,y,z");
                for (int i = 0; i < data.t.Length; i++)
                    sb.AppendLine($"{data.t[i]},{data.coordinates[0][i]},{data.coordinates[1][i]},{data.coordinates[2][i]}");
                break;

            case "doublependulum":
                sb.AppendLine("t,theta1,theta2,omega1,omega2");
                for (int i = 0; i < data.t.Length; i++)
                    sb.AppendLine($"{data.t[i]},{data.state_vectors[0][i]},{data.state_vectors[1][i]},{data.state_vectors[2][i]},{data.state_vectors[3][i]}");
                break;

            case "nbody":
                // Write one column per trajectory row
                int rows = data.trajectory_vectors.Length;
                var header = new StringBuilder("t");
                for (int r = 0; r < rows; r++) header.Append($",row{r}");
                sb.AppendLine(header.ToString());
                for (int i = 0; i < data.t.Length; i++)
                {
                    var line = new StringBuilder(data.t[i].ToString());
                    for (int r = 0; r < rows; r++) line.Append($",{data.trajectory_vectors[r][i]}");
                    sb.AppendLine(line.ToString());
                }
                break;
        }

        File.WriteAllText(path, sb.ToString());
    }

    private static string BuildPath(string simType, string ext)
    {
        string folder = Application.persistentDataPath;
        string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        return Path.Combine(folder, $"{simType}_{stamp}.{ext}");
    }
}