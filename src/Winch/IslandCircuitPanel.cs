#if LAST_LIGHT_TERRAIN_DEV
using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Winch.Core;
using Winch.Core.API;

namespace DrownedLedger;

// Temporary native island course. No collider, item registration, teleport,
// save edit, threat change, or permanent chart change in this build.
internal sealed class IslandCircuitPanel : MonoBehaviour
{
    private static readonly string[] Islands = { "Last Light", "Gallows Keys", "Bellmouth" };
    private const float Scale = .30f;
    private const float ApproachRange = 40;
    // Fixed to the east/west strip in Axl's real sampled leg; island centers
    // are offset from that sailed corridor, not claimed as surveyed water.
    private static readonly Vector2[] Centers = {
        new Vector2(-930, -150), new Vector2(-955.5f, -142.2f), new Vector2(-983.4f, -134.4f)
    };
    private static readonly Vector2[] Marks = {
        new Vector2(-930, -180), new Vector2(-955.5f, -180), new Vector2(-983.4f, -180)
    };
    private static readonly Color[] Tints = {
        new Color(.33f,.45f,.32f), new Color(.48f,.42f,.31f), new Color(.28f,.30f,.36f)
    };
    private Func<DlcGate> gate;
    private Action<int> pay;
    private CatchWorkshop workshop;
    private readonly RankedFishingGround upgradedWater = new RankedFishingGround();
    private bool hooked;
    private bool rankedShoalEnabled, circuitOwnsRank;
    private int processedRank;
    private readonly IslandFishingContracts contracts = new IslandFishingContracts();
    private readonly Mesh[] meshes = new Mesh[3];
    private readonly Material[] materials = new Material[3];
    private GameObject root;
    private IslandRun run;
    private int scene;
    private float distance;
    private bool guideOpen;
    private float approachDistance;
    private string approachHeading = "";
    private string heading = "";
    private string note = "";
    private float noticeUntil;

    internal void Bind(Func<DlcGate> check, Action<int> stageBonus, CatchWorkshop catchWorkshop, bool ownsRank)
    {
        circuitOwnsRank = ownsRank;
        if (hooked) return;
        gate = check;
        pay = stageBonus;
        workshop = catchWorkshop;
        DredgeEvent.OnFishCaught += FishCaught;
        hooked = true;
    }

    private int NearestPort(Vector2 position)
    {
        int port = -1;
        double distance = IslandFishingContracts.Radius;
        for (int i=0; i<Marks.Length; i++)
        {
            double candidate = Vector2.Distance(position, Marks[i]);
            if (candidate > distance || (port >= 0 && candidate == distance)) continue;
            port = i;
            distance = candidate;
        }
        return port;
    }

    private void FishCaught(SpatialItemInstance item)
    {
        if (run == null || item == null || gate == null || !gate().Open ||
            string.IsNullOrWhiteSpace(item.id)) return;
        var g = GameManager.Instance;
        if (g == null || g.Player == null || g.Player.IsDocked || g.ItemManager == null) return;
        var boat = g.Player.transform.position;
        var at = new Vector2(boat.x, boat.z);
        int port = NearestPort(at);
        if (port < 0 || !contracts.Visited(port) || contracts.Complete(port)) return;
        var fish = g.ItemManager.GetItemDataById<FishItemData>(item.id);
        if (fish == null) return;
        var before = contracts.Count(port);
        int bonus = contracts.Record(port, Vector2.Distance(at, Marks[port]), item.id, fish.value);
        if (bonus > 0)
        {
            pay?.Invoke(port);
            Notice(Islands[port] + " catch contract complete: " + bonus + " pending workshop credits. Dock and open F4.");
        }
        else if (contracts.Count(port) != before)
            Notice(Islands[port] + " catch logged. Try a different fish for the next slot.");
    }

    private static bool FindWater(GameManager game, Vector3 boat, out float water)
    {
        var waves = game.WaveController;
        water = waves == null ? float.NaN : waves.WaterHeight;
        return !float.IsNaN(water) && !float.IsInfinity(water) &&
            Math.Abs(water) <= 50 && Math.Abs(boat.y - water) <= 2.5f;
    }

    private static bool BoxClear(Vector3 center, Vector3 halfExtents) =>
        !Physics.CheckBox(center, halfExtents, Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Ignore);

    private void Notice(string text)
    {
        note = text;
        noticeUntil = Time.unscaledTime + 7;
        WinchCore.Log.Info("[Drowned Ledger] Island circuit: " + text);
    }

    private void Mount(GameManager game, Vector3 player)
    {
        try
        {
            if (!FindWater(game, player, out float water))
                throw new InvalidOperationException("The native water surface is unavailable here; no island was placed.");
            // Survey Last Light independently. Later islands and their rendering
            // must not suppress the dock and fishing-lane measurements.
            BerthSounding.TryRecord(game, Centers[0], water);
            // Reject a competing object even though the new rocks are visual
            // only. This is not a terrain/boundary or swept-hull verification.
            for (int i=0; i<3; i++)
            {
                var p = Centers[i];
                float extent = (i == 2 ? 32.01f : i == 1 ? 24.85f : 21.87f)*Scale + .5f;
                if (!BoxClear(new Vector3(p.x,water+2,p.y),new Vector3(extent,3,extent)))
                    throw new InvalidOperationException("Existing geometry occupies a proposed island footprint.");
            }

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null || !shader.isSupported) shader = Shader.Find("Standard");
            if (shader == null || !shader.isSupported) throw new InvalidOperationException("No supported terrain shader.");
            root = new GameObject("Drowned Ledger | three-island circuit");
            root.SetActive(false);
            root.transform.SetParent(transform, false);
            string[] assets = { "LastLightTerrain", "GallowsKeysTerrain", "BellmouthTerrain" };
            for (int i=0; i<3; i++)
            {
                var rock = new GameObject(Islands[i]);
                rock.transform.SetParent(root.transform, false);
                rock.transform.position = new Vector3(Centers[i].x, water, Centers[i].y);
                rock.transform.localScale = Vector3.one * Scale;
                meshes[i] = LastLightTerrainPreview.ReadMesh("DrownedLedger."+assets[i]+".obj");
                materials[i] = new Material(shader) { color = Tints[i] };
                rock.AddComponent<MeshFilter>().sharedMesh = meshes[i];
                rock.AddComponent<MeshRenderer>().sharedMaterial = materials[i];

                var buoy = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                buoy.name = Islands[i] + " approach marker";
                buoy.transform.SetParent(root.transform, false);
                buoy.transform.position = new Vector3(Marks[i].x, water + .45f, Marks[i].y);
                buoy.transform.localScale = new Vector3(.58f,1.05f,.58f);
                var collider = buoy.GetComponent<Collider>();
                if (collider != null) collider.enabled = false;
                buoy.GetComponent<Renderer>().sharedMaterial = materials[i];
            }
            run = new IslandRun();
            scene = SceneManager.GetActiveScene().handle;
            root.SetActive(true);
            rankedShoalEnabled = circuitOwnsRank && Environment.GetEnvironmentVariable("DROWNED_LEDGER_RANKED_SHOAL") == "1";
            Notice("Circuit ready. Sail past all three approach buoys.");
        }
        catch (Exception ex) { Stop(); Notice(ex.Message); }
    }

    private void Update()
    {
        if (root != null && SceneManager.GetActiveScene().handle != scene) Stop();
        if (gate == null) return;
        var game = GameManager.Instance;
        var boat = game == null ? null : game.Player;
        if (boat == null) return;
        var p = boat.transform.position;
        var horizontal = new Vector2(p.x,p.z);
        if (guideOpen || Input.GetKeyDown(KeyCode.F3))
        {
            approachDistance = Vector2.Distance(horizontal, Marks[0]);
            approachHeading = Heading(boat.transform, horizontal, Marks[0]);
        }
        if (Input.GetKeyDown(KeyCode.F3))
        {
            if (root != null) { Stop(); Notice("Circuit cleared."); return; }
            if (!gate().Open) return;
            if (boat.IsDocked) { guideOpen = false; Notice("Undock before opening the circuit."); return; }
            if (approachDistance > ApproachRange) { guideOpen = !guideOpen; return; }
            if (Time.timeScale <= 0) { Notice("Return to the helm before opening the circuit."); return; }
            guideOpen = false;
            Mount(game,p);
        }
        if (run == null || boat.IsDocked || Time.timeScale <= 0) return;
        if (rankedShoalEnabled && workshop.ChartRank > processedRank &&
            Vector2.Distance(horizontal, Marks[0]) <= ApproachRange && gate().Open)
        {
            // Apply on the next approach after buying the chart at a dock.
            // One attempt per rank; never repeatedly scan the scene each frame.
            processedRank = workshop.ChartRank;
            try
            {
                if (upgradedWater.TryStage(game, horizontal, processedRank))
                    Notice("New catch at the Last Light shoal: " + upgradedWater.UpgradeName + ".");
                else Notice("No ready Last Light shoal to upgrade. F3 can reopen the circuit for another check.");
            }
            catch (Exception ex)
            {
                Notice("Last Light shoal unchanged: " + ex.GetType().Name);
            }
        }
        if (run.Complete) return;
        distance = Vector2.Distance(horizontal,Marks[run.Next]);
        heading = distance < 5 ? "at the buoy" : Heading(boat.transform, horizontal, Marks[run.Next]);
        if (distance <= 5 && gate().Open && run.Visit(run.Next,distance))
        {
            int arrived = run.Next-1;
            contracts.Arrive(arrived);
            Notice(Islands[arrived] + " logged. You can fish here or keep sailing.");
        }
    }

    private static string Heading(Transform boat, Vector2 from, Vector2 to)
    {
        var delta = to-from;
        var dir = boat.InverseTransformDirection(new Vector3(delta.x, 0, delta.y));
        return Math.Abs(dir.x) > Math.Abs(dir.z)
            ? (dir.x > 0 ? "starboard" : "port") : (dir.z > 0 ? "ahead" : "astern");
    }

    private void OnGUI()
    {
        if (run == null && !guideOpen && Time.unscaledTime >= noticeUntil) return;
        Rect slot = HarborLedgerSkin.RightSlot(535, 148, false);
        if (slot.width < 245) return;
        HarborLedgerSkin.Begin(slot,
            "LAST LIGHT  /  F3 TO CLOSE", "Island logbook");
        if (guideOpen)
        {
            HarborLedgerSkin.Text(approachDistance <= ApproachRange ? "You’re in range. Press F3 to open the circuit." :
                 FormattableString.Invariant($"Start {approachDistance:F0} units {approachHeading}."));
            HarborLedgerSkin.Note(approachDistance > ApproachRange ? "Sail within 40 units. F3 hides this guide." : "The game still checks water and obstacles before placing scenery.");
        }
        if (run != null)
        {
            HarborLedgerSkin.Text(run.Complete ? $"3/3 landfalls · logbook score {run.LogbookScore}" :
                FormattableString.Invariant($"{run.Next}/3 · Next: {Islands[run.Next]} · {distance:F0} units {heading} · X {Marks[run.Next].x:F0} Z {Marks[run.Next].y:F0}"));
            var game = GameManager.Instance;
            if (game != null && game.Player != null)
            {
                var at = game.Player.transform.position;
                int port = NearestPort(new Vector2(at.x, at.z));
                if (contracts.Visited(port))
                    HarborLedgerSkin.Text($"{Islands[port]} fishing: {contracts.Count(port)}/{IslandFishingContracts.Target(port)} types · native value ≥ {IslandFishingContracts.MinValue(port):0.##}");
                else HarborLedgerSkin.Note("Pass a buoy to open its local fishing contract. Stock fishing unchanged.");
            }
        }
        if (upgradedWater.UpgradeName != null)
        {
            var target = upgradedWater.Position;
            HarborLedgerSkin.Note(FormattableString.Invariant(
                $"Ranked shoal: {upgradedWater.UpgradeName} · X {target.x:F0} Z {target.z:F0}"));
        }
        else if (Time.unscaledTime < noticeUntil) HarborLedgerSkin.Note(note);
        HarborLedgerSkin.End();
    }

    internal void Stop()
    {
        guideOpen = false;
        rankedShoalEnabled = false;
        processedRank = 0;
        upgradedWater.Restore();
        run = null;
        if (root != null) { root.SetActive(false); Destroy(root); root = null; }
        for (int i=0; i<3; i++)
        {
            if (meshes[i] != null) { Destroy(meshes[i]); meshes[i] = null; }
            if (materials[i] != null) { Destroy(materials[i]); materials[i] = null; }
        }
    }
    private void OnDestroy()
    {
        if (hooked) DredgeEvent.OnFishCaught -= FishCaught;
        hooked = false;
        Stop();
    }
}
#endif
