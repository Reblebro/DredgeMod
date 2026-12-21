#if LAST_LIGHT_TERRAIN_DEV
using System;
using System.Linq;
using UnityEngine;
using Winch.Util;

namespace DrownedLedger;

// Optional read-only measurements of the installed world. No dock or fish is spawned here.
internal static class StellarBasinSurvey
{
    internal static void Record(GameManager game)
    {
        if (!LastLightWorkshopExit.Tracing || game?.WaveController==null || game.ItemManager==null) return;
        var research=DockUtil.GetDock("dock.research-pontoon");
        var fortress=DockUtil.GetDock("dock.old-fort");
        var pontoon=DockUtil.GetDock("dock.pontoon-sb");
        var clearance=NativeHullClearance.For(game.Player);
        if (research==null || fortress==null || pontoon==null || clearance==null) return;
        Vector2 anchor=Flat(research.transform.position);
        Vector2 center=(Flat(fortress.transform.position)+Flat(pontoon.transform.position)+anchor)/3;
        float water=game.WaveController.WaterHeight;
        LastLightWorkshopExit.Report(FormattableString.Invariant(
            $"Stellar Basin anchors: research={anchor:F2}, fortress={Flat(fortress.transform.position):F2}, starlight={Flat(pontoon.transform.position):F2}"));
        var ownedDock=DockUtil.GetModdedDock(IslandBerthCheck.LastLightDock);
        var docks=DockUtil.GetAllDocks().Where(d=>d!=null && d!=ownedDock && d.gameObject.scene.isLoaded)
            .Select(d=>Flat(d.transform.position)).ToArray();
        var loaded=LoadedHarvestSpots.Snapshot();
        RankedFishingGround.TryFindShoal(loaded,out var ownedShoal,out _);
        var fishing=loaded.Where(p=>p!=ownedShoal).Select(p=>Flat(p.transform.position)).ToArray();
        var away=(anchor-center).normalized;
        int found=0;
        var candidates=from radius in new[] { 55f, 70f, 85f }
                       from angle in new[] { 0f, -22.5f, 22.5f, -45f, 45f, -67.5f, 67.5f }
                       select (radius,angle);
        foreach (var (radius,degrees) in candidates)
        {
            float angle=degrees*Mathf.Deg2Rad;
            var outward=new Vector2(away.x*Mathf.Cos(angle)-away.y*Mathf.Sin(angle),
                away.x*Mathf.Sin(angle)+away.y*Mathf.Cos(angle));
            var dock=anchor+outward*radius;
            var berth=dock+outward*5;
            var shoal=berth+new Vector2(outward.y,-outward.x)*11;
            var samples=Enumerable.Range(0,17).Select(i => i==16 ? dock : dock+new Vector2(
                Mathf.Cos(i*Mathf.PI/8),Mathf.Sin(i*Mathf.PI/8))*25).Append(shoal).ToArray();
            float depth=samples.Select(p=>game.WaveController.SampleWaterDepthAtPosition(World(p,water))).Min();
            float dockGap=docks.Min(p=>Vector2.Distance(p,dock));
            float fishGap=fishing.Length==0 ? float.PositiveInfinity : fishing.Min(p=>Vector2.Distance(p,shoal));
            int clear=samples.Count(p=>clearance.Clear(World(p,water)+Vector3.up*.4f,new Vector3(2,.7f,2),
                Quaternion.identity,rearOfOwnedPier:ownedDock?.transform));
            LastLightWorkshopExit.Report(FormattableString.Invariant(
                $"Stellar Basin sample: center={dock:F2}, arc={degrees:F1}, radius={radius}, minDepth={depth:F4}, clear={clear}/{samples.Length}, dockGap={dockGap:F1}, fishGap={fishGap:F1}"));
            if (!(depth>0) || float.IsInfinity(depth) || clear!=samples.Length || dockGap<42 || fishGap<8) continue;
            float yaw=Mathf.Atan2(-outward.y,outward.x)*Mathf.Rad2Deg;
            LastLightWorkshopExit.Report(FormattableString.Invariant(
                $"Stellar Basin candidate: dock={dock:F2}, yaw={yaw:F2}, shoal={shoal:F2}, sampledDepth={depth:F2}, researchDistance={Vector2.Distance(anchor,dock):F1}"));
            if (++found==5) break;
        }
        var fish = game.ItemManager.allItems.OfType<FishItemData>().Where(f=>f!=null && f.canBeCaughtByRod &&
            ItemUtil.GetModdedItemData(f.id)==null && !NativeFishTraits.AberrantOrUnknown(f)).ToArray();
        var choices=fish.OrderByDescending(f=>f.value).Take(12).Concat(fish.Where(f=>
            f.id=="mackerel" || f.id=="red-snapper" || f.id=="coral-grouper" || f.id=="hammerhead-shark" ||
            f.id=="gulper-eel" || f.id=="mahi-mahi" || f.id=="black-grouper" || f.id=="firefly-squid" ||
            f.id=="glowing-octopus" || f.id=="barracuda")).Distinct();
        foreach (var f in choices)
            LastLightWorkshopExit.Report(FormattableString.Invariant($"Stellar Basin fish catalog: {f.id}=${f.value}; day={NativeFishTraits.Day(f)}, night={NativeFishTraits.Night(f)}, gear={f.harvestableType}, advanced={f.requiresAdvancedEquipment}"));
    }

    private static Vector2 Flat(Vector3 p) => new(p.x,p.z);
    private static Vector3 World(Vector2 p,float water) => new(p.x,water,p.y);
}
#endif
