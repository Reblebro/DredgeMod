#if LAST_LIGHT_TERRAIN_DEV
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;
using Winch.Core;
using Winch.Util;
using static DrownedLedger.PontoonBerthSearch;

namespace DrownedLedger;

// Opt-in development scout. Normal docking supplies a live anchor. Nothing
// spawns, moves, opens menus, sends data, or writes a game save.
public sealed class AutomaticBerthSearch : MonoBehaviour
{
    private static readonly Regex SafeId = new Regex(@"\A[A-Za-z0-9_.-]{1,80}\z");
    private readonly HashSet<string> attempted = new HashSet<string>(StringComparer.Ordinal);
    private Func<DlcGate> gate;
    private bool busy, found;
    private string lastState;
    private float next;
    internal void Bind(Func<DlcGate> check) => gate=check;
    private static Point Flat(Vector3 p) => new Point(p.x,p.z);
    private static Vector3 World(Point p, float water) => new Vector3((float)p.X,water,(float)p.Z);
    private static bool StockPontoon(Dock d) => d != null && d.Data != null &&
        d.gameObject.activeInHierarchy && d.gameObject.scene.isLoaded &&
        d.Data.Id.StartsWith("dock.pontoon-",StringComparison.Ordinal);

    private void State(string value)
    {
        if (lastState==value) return;
        lastState=value;
        WinchCore.Log.Info("[Drowned Ledger] Auto berth state: "+value);
    }

    private void Update()
    {
        if (gate == null || busy || found || Time.unscaledTime < next) return;
        next=Time.unscaledTime+2;
        var game=GameManager.Instance;
        var player=game?.Player;
        if (player == null || game.WaveController == null || !gate().Open) return;
        if (!player.IsDocked) { State("waiting for native docking"); return; }
        var boat=Flat(player.transform.position);
        var savedId=game.SaveData?.dockId ?? string.Empty;
        var reported=DockUtil.GetDock(savedId);
        var dock=StockPontoon(reported) ? reported : DockUtil.GetAllDocks().Where(StockPontoon)
            .OrderBy(d=>boat.Distance(Flat(d.transform.position)))
            .FirstOrDefault();
        if (dock == null) { State("no active merchant pontoon exposed by the native dock registry"); return; }
        var gap=boat.Distance(Flat(dock.transform.position));
        if (gap > 14) { State(FormattableString.Invariant($"nearby dock not a valid anchor (distance {gap:F1})")); return; }
        if (!attempted.Add(dock.Data.Id)) return;
        State("measuring the active merchant pontoon");
        busy=true;
        StartCoroutine(Search(game,dock,boat));
    }

    private IEnumerator Search(GameManager game, Dock dock, Point boat)
    {
        Mesh island=null;
        try
        {
            var fishBuyer=dock.GetDestinations()?.OfType<MarketDestination>().FirstOrDefault(m=>
                !(m is ShipyardDestination) && (m.ItemSubtypesBought & ItemSubtype.FISH) != 0);
            var speaker=fishBuyer?.SpeakerData;
            var yard=dock.GetDestinations()?.OfType<ShipyardDestination>().FirstOrDefault(m=>
                speaker != null && ReferenceEquals(m.SpeakerData,speaker));
            if (yard?.marketTabs == null || speaker == null || !SafeId.IsMatch(speaker.name ?? "") ||
                !SafeId.IsMatch(dock.Data.Id ?? "") || !ReferenceEquals(CharacterUtil.GetSpeakerData(speaker.name),speaker))
            { WinchCore.Log.Info("[Drowned Ledger] Auto berth: stock merchant not verified."); yield break; }
            var stock=yard.marketTabs.SelectMany(t => NativeMerchantStock.AlwaysStock(ShopUtil.GetShopDataGridConfig(t.gridKey))).Where(s=>s?.itemData is EngineItemData || s?.itemData is RodItemData)
                .Select(s=>s.itemData.id).Where(id=>SafeId.IsMatch(id ?? "") && ItemUtil.GetModdedItemData(id)==null)
                .Distinct(StringComparer.Ordinal).OrderBy(id=>id,StringComparer.Ordinal).Take(4).ToArray();
            if(stock.Length==0) { WinchCore.Log.Info("[Drowned Ledger] Auto berth: stock equipment not verified."); yield break; }
            var pier=Flat(dock.transform.position);
            var scene=SceneManager.GetActiveScene().handle;
            var baseDocks=DockUtil.GetAllDocks().Where(d=>d != null && d.gameObject.scene.isLoaded)
                .Select(d=>Flat(d.transform.position)).Where(p=>p.Finite).ToArray();
            var otherDocks=baseDocks.Where(p=>p.Distance(pier)>.01).ToArray();
            var fishSpots=LoadedHarvestSpots.Snapshot().Select(p=>Flat(p.transform.position))
                .Where(p=>p.Finite).ToArray();
            var clearance=NativeHullClearance.For(game.Player);
            if (clearance==null)
            {
                WinchCore.Log.Info("[Drowned Ledger] Auto berth: could not verify the active native hull collision matrix.");
                yield break;
            }
            var blockedLayers=new SortedSet<int>();
            island=LastLightTerrainPreview.ReadMesh();
            int shorelineRejected=0, passageRejected=0;
            var counts=new int[4];
            foreach(var site in Near(pier,boat))
            {
                yield return null; // One candidate per frame, only while docked.
                if (dock == null || game.Player == null || !game.Player.IsDocked ||
                    boat.Distance(Flat(game.Player.transform.position)) > 1 ||
                    SceneManager.GetActiveScene().handle != scene || !gate().Open) yield break;
                float water=game.WaveController.WaterHeight;
                var verdict=Inspect(site,(point,radius)=>Measure(game,point,radius,water,baseDocks,fishSpots,clearance,blockedLayers));
                counts[(int)verdict]++;
                if(verdict!=Reading.Clear) continue;
                // Reject a berth if its actual island would be withheld after
                // loading. Dock and shoal alone are not a visitable island.
                var slot=World(site.Berth,water);
                if (!LastLightHeadlandPose.TryCreate(World(site.Dock,water),slot,water,island.bounds,out var shore) ||
                    !shore.ClearOfSolids(clearance) || !shore.ClearOfFish(World(site.Fish,water)) ||
                    fishSpots.Any(p=>!shore.ClearOfFish(World(p,water))) ||
                    !shore.HasNativeCollisionRoom(game,slot,out _))
                {
                    shorelineRejected++;
                    continue;
                }
                if (!TryOpenPassage(site,boat,(point,radius)=>
                    shore.Gap(World(point,water))<radius+1 ? Reading.Obstruction :
                    Measure(game,point,radius,water,otherDocks,Array.Empty<Point>(),clearance,blockedLayers),out int bend))
                {
                    passageRejected++;
                    continue;
                }
                found=true;
                WinchCore.Log.Info(FormattableString.Invariant(
                    $"[Drowned Ledger] Auto berth seed v3: pontoon={dock.Data.Id} pierX={pier.X:F2} pierZ={pier.Z:F2} boatX={boat.X:F2} boatZ={boat.Z:F2} dockX={site.Dock.X:F2} dockZ={site.Dock.Z:F2} berthX={site.Berth.X:F2} berthZ={site.Berth.Z:F2} fishX={site.Fish.X:F2} fishZ={site.Fish.Z:F2} waterY={water:F2} speaker={speaker.name} stock={string.Join(",",stock)} bend={bend}; copied-save trial only."));
                yield break;
            }
            if (blockedLayers.Count>0)
                WinchCore.Log.Info("[Drowned Ledger] Auto berth native blocking layers: "+
                    string.Join(",",blockedLayers.Select(i=>$"{i}:{LayerMask.LayerToName(i)}")));
            WinchCore.Log.Info($"[Drowned Ledger] Auto berth: no candidate (depth={counts[1]}, obstruction={counts[2]}, existing dock or fishing spot={counts[3]}, island footprint={shorelineRejected}, pontoon passage={passageRejected}). No dock placed.");
        }
        finally
        {
            if (island!=null) Destroy(island);
            busy=false;
        }
    }

    private static Reading Measure(GameManager game, Point point, double radius, float water,
                                   Point[] docks, Point[] fish, NativeHullClearance clearance, ISet<int> blockedLayers)
    {
        if (float.IsNaN(water) || float.IsInfinity(water)) return Reading.NoDepth;
        if (docks.Any(p=>p.Distance(point)<12+radius) ||
            fish.Any(p=>p.Distance(point)<4+radius)) return Reading.ExistingSite;
        var p3=new Vector3((float)point.X,water,(float)point.Z);
        foreach (var offset in new[] { Vector3.zero, Vector3.right*(float)radius,
                    Vector3.left*(float)radius, Vector3.forward*(float)radius, Vector3.back*(float)radius })
        {
            var depth=game.WaveController.SampleWaterDepthAtPosition(p3+offset);
            if(float.IsNaN(depth) || float.IsInfinity(depth) || depth<=0) return Reading.NoDepth;
        }
        return clearance.Clear(p3+Vector3.up*.4f,new Vector3((float)radius,.7f,(float)radius),
            Quaternion.identity,blockedLayers) ? Reading.Clear : Reading.Obstruction;
    }
}
#endif
