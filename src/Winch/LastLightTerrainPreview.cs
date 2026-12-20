#if LAST_LIGHT_TERRAIN_DEV
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using Winch.Core;

namespace DrownedLedger;

// Developer-only native mesh proof. It never moves the player, modifies a
// scene asset, edits a save, or enables a stock-world boundary override.
internal sealed class LastLightTerrainPreview : MonoBehaviour
{
    private const string Asset = "DrownedLedger.LastLightTerrain.obj";
    private Mesh mesh;
    private Material material;
    private GameObject terrain;
    private int scene;

    internal void TryMount()
    {
        string request = Environment.GetEnvironmentVariable("DROWNED_LEDGER_TERRAIN_PREVIEW");
        if (string.IsNullOrWhiteSpace(request)) return;
        try
        {
            // Unity X, measured water Y, Z and yaw; optional known colliding
            // layer name. The default is strictly visual.
            var parts = request.Split(',');
            if (parts.Length != 4 && parts.Length != 5) throw new InvalidDataException("Expected X,Y,Z,yaw[,layer].");
            var origin = new Vector3(Parse(parts[0], 5000), Parse(parts[1], 50), Parse(parts[2], 5000));
            float yaw = Parse(parts[3], 360);
            int layer = parts.Length == 5 ? LayerMask.NameToLayer(parts[4].Trim()) : -1;
            if (parts.Length == 5 && layer < 0) throw new InvalidDataException("Unknown collision layer.");
            var game = GameManager.Instance;
            if (game == null || game.Player == null ||
                (game.Player.transform.position - origin).sqrMagnitude < 35f * 35f ||
                (game.Player.transform.position - origin).sqrMagnitude > 250f * 250f)
                throw new InvalidDataException("Start between 35 and 250 units from the terrain center.");
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (shader == null || !shader.isSupported) throw new InvalidDataException("No usable terrain shader.");

            mesh = ReadMesh();
            material = new Material(shader) { name = "Last Light | slate", color = new Color(.31f, .36f, .32f) };
            terrain = new GameObject("Drowned Ledger | Last Light terrain proof");
            terrain.SetActive(false);
            terrain.transform.SetParent(transform, false);
            terrain.transform.position = origin;
            terrain.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            terrain.AddComponent<MeshFilter>().sharedMesh = mesh;
            terrain.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (layer >= 0)
            {
                terrain.layer = layer;
                terrain.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
            scene = SceneManager.GetActiveScene().handle;
            terrain.SetActive(true);
            WinchCore.Log.Info(FormattableString.Invariant(
                $"[Drowned Ledger] Last Light terrain proof: x={origin.x:F2} waterY={origin.y:F2} z={origin.z:F2} collision={layer >= 0}. No dock or harvest."));
        }
        catch (Exception ex)
        {
            Stop();
            WinchCore.Log.Warn("[Drowned Ledger] Last Light terrain preview refused: " + ex.Message);
        }
    }

    private static float Parse(string value, float limit)
    {
        if (!float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float result) ||
            float.IsNaN(result) || float.IsInfinity(result) || Math.Abs(result) > limit)
            throw new InvalidDataException("Non-finite or out-of-range value.");
        return result;
    }

    internal static Mesh ReadMesh(string asset = Asset)
    {
        var positions = new List<Vector3>(162);
        var indices = new List<int>(960);
        using (var stream = typeof(LastLightTerrainPreview).Assembly.GetManifestResourceStream(asset))
        {
            if (stream == null) throw new InvalidDataException("Missing embedded terrain.");
            using (var reader = new StreamReader(stream))
                for (string line; (line = reader.ReadLine()) != null;)
                {
                    if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;
                    var row = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (row.Length != 4) throw new InvalidDataException("Unexpected mesh row.");
                    if (row[0] == "v" && positions.Count < 162)
                    {
                        positions.Add(new Vector3(Parse(row[1], 40), Parse(row[2], 20), Parse(row[3], 40)));
                    }
                    else if (row[0] == "f" && indices.Count < 960)
                    {
                        for (int i = 1; i < 4; i++)
                            indices.Add(int.Parse(row[i], CultureInfo.InvariantCulture) - 1);
                    }
                    else throw new InvalidDataException("Unexpected terrain geometry.");
                }
        }
        if (positions.Count != 162 || indices.Count != 960 ||
            indices.Exists(index => index < 0 || index >= positions.Count))
            throw new InvalidDataException("Unexpected terrain size or invalid triangle index.");
        // The generated OBJ already uses Unity's Y-up coordinate convention.
        var built = new Mesh { name = "Last Light terrain" };
        try
        {
            built.SetVertices(positions);
            built.SetTriangles(indices, 0);
            built.RecalculateNormals();
            built.RecalculateBounds();
            return built;
        }
        catch { Destroy(built); throw; }
    }

    private void Update()
    {
        if (terrain != null && SceneManager.GetActiveScene().handle != scene) Stop();
    }
    internal void Stop()
    {
        if (terrain != null) { terrain.SetActive(false); Destroy(terrain); terrain = null; }
        if (mesh != null) { Destroy(mesh); mesh = null; }
        if (material != null) { Destroy(material); material = null; }
    }
    private void OnDestroy() => Stop();
}
#endif
