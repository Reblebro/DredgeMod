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
    private float next;
    internal void Bind(Func<DlcGate> check) => gate=check;
    private static Point Flat(Vector3 p) => new Point(p.x,p.z);
    private static bool StockPontoon(Dock d) => d != null && d.Data != null &&
        d.gameObject.activeInHierarchy && d.gameObject.scene.isLoaded &&
        d.Data.Id.StartsWith("dock.pontoon-",StringComparison.Ordinal);

    private void Update()
    {
        if (gate == null || busy || found || Time.unscaledTime < next) return;
        next=Time.unscaledTime+2;
        var game=GameManager.Instance;
        var player=game?.Player;
        if (player == null || !player.IsDocked || game.WaveController == null || !gate().Open) return;
        var boat=Flat(player.transform.position);
        var dock=DockUtil.GetAllDocks().Where(StockPontoon)
            .OrderBy(d=>boat.Distance(Flat(d.transform.position)))
            .FirstOrDefault();
        if (dock == null || boat.Distance(Flat(dock.transform.position)) > 14 ||
            !attempted.Add(dock.Data.Id)) return;
        busy=true;
        StartCoroutine(Search(game,dock,boat));
    }

    private IEnumerator Search(GameManager game, Dock dock, Point boat)
    {
        try
        {
            var fishBuyer=dock.destinations?.OfType<MarketDestination>().FirstOrDefault(m=>
                !(m is ShipyardDestination) && (m.ItemSubtypesBought & ItemSubtype.FISH) != 0);
            var speaker=fishBuyer?.SpeakerData;
            var yard=dock.destinations?.OfType<ShipyardDestination>().FirstOrDefault(m=>
                speaker != null && ReferenceEquals(m.SpeakerData,speaker));
            if (yard?.marketTabs == null || speaker == null || !SafeId.IsMatch(speaker.name ?? "") ||
                !SafeId.IsMatch(dock.Data.Id ?? "") || !ReferenceEquals(CharacterUtil.GetSpeakerData(speaker.name),speaker))
            { WinchCore.Log.Info("[Drowned Ledger] Auto berth: stock merchant not verified."); yield break; }
            var stock=yard.marketTabs.SelectMany(t => ShopUtil.GetShopDataGridConfig(t.gridKey)?.shopData?.alwaysInStock ??
                Enumerable.Empty<ShopData.ShopItemData>()).Where(s=>s?.itemData is EngineItemData || s?.itemData is RodItemData)
                .Select(s=>s.itemData.id).Where(id=>SafeId.IsMatch(id ?? "") && ItemUtil.GetModdedItemData(id)==null)
                .Distinct(StringComparer.Ordinal).OrderBy(id=>id,StringComparer.Ordinal).Take(4).ToArray();
            if(stock.Length==0) { WinchCore.Log.Info("[Drowned Ledger] Auto berth: stock equipment not verified."); yield break; }
            var pier=Flat(dock.transform.position);
            var scene=SceneManager.GetActiveScene().handle;
            var baseDocks=DockUtil.GetAllDocks().Where(d=>d != null && d.gameObject.scene.isLoaded)
                .Select(d=>Flat(d.transform.position)).Where(p=>p.Finite).ToArray();
            var fishSpots=LoadedHarvestSpots.Snapshot().Select(p=>Flat(p.transform.position))
                .Where(p=>p.Finite).ToArray();
            var counts=new int[4];
            foreach(var site in Near(pier,boat))
            {
                yield return null; // One candidate per frame, only while docked.
                if (dock == null || game.Player == null || !game.Player.IsDocked ||
                    boat.Distance(Flat(game.Player.transform.position)) > 1 ||
                    SceneManager.GetActiveScene().handle != scene || !gate().Open) yield break;
                float water=game.WaveController.WaterHeight;
                var verdict=Inspect(site,(point,radius)=>Measure(game,point,radius,water,baseDocks,fishSpots));
                counts[(int)verdict]++;
                if(verdict!=Reading.Clear) continue;
                found=true;
                WinchCore.Log.Info(FormattableString.Invariant(
                    $"[Drowned Ledger] Auto berth seed v3: pontoon={dock.Data.Id} pierX={pier.X:F2} pierZ={pier.Z:F2} boatX={boat.X:F2} boatZ={boat.Z:F2} dockX={site.Dock.X:F2} dockZ={site.Dock.Z:F2} berthX={site.Berth.X:F2} berthZ={site.Berth.Z:F2} fishX={site.Fish.X:F2} fishZ={site.Fish.Z:F2} waterY={water:F2} speaker={speaker.name} stock={string.Join(",",stock)}; copied-save trial only."));
                yield break;
            }
            WinchCore.Log.Info($"[Drowned Ledger] Auto berth: no candidate (depth={counts[1]}, obstruction={counts[2]}, existing dock or fishing spot={counts[3]}). No dock placed.");
        }
        finally { busy=false; }
    }

    private static Reading Measure(GameManager game, Point point, double radius, float water,
                                   Point[] docks, Point[] fish)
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
        return Physics.CheckBox(p3+Vector3.up*.4f,new Vector3((float)radius,.7f,(float)radius),
            Quaternion.identity,Physics.AllLayers,QueryTriggerInteraction.Ignore) ?
            Reading.Obstruction : Reading.Clear;
    }
}
#endif
