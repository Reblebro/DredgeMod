#if LAST_LIGHT_TERRAIN_DEV
using System;
using HarmonyLib;
using Winch.Core;

namespace DrownedLedger;

// Only the exact Basin POI is inexhaustible. Native catches, cargo and catch events still run.
internal static class PerennialShoal
{
    internal const int Stock = 8;
    private static HarvestPOI active;
    private static Func<DlcGate> ownership;
    private static bool installed;

    internal static bool IsAuthored(HarvestPOIDataModel data) => data!=null &&
        data.startStock==Stock && data.maxStock==Stock && !data.doesRestock;

    internal static bool Owns(HarvestPOI poi) => poi!=null && ReferenceEquals(poi,active);

    internal static bool Bind(HarvestPOI poi, HarvestPOIDataModel data, Func<DlcGate> gate)
    {
        if (poi==null || !ReferenceEquals(poi.Harvestable,data) || !IsAuthored(data)) return false;
        if (ReferenceEquals(poi,active)) return true;
        if (!installed)
        {
            var method=AccessTools.Method(typeof(HarvestPOI),nameof(HarvestPOI.OnHarvested),new[]{typeof(bool)});
            if (method==null) return false;
            var harmony=new Harmony("omnivareth.drownedledger.perennial-shoal");
            harmony.Patch(method,
                prefix: new HarmonyMethod(typeof(PerennialShoal),nameof(BeforeHarvest)));
            harmony.Patch(AccessTools.Method(typeof(POIDataModel),nameof(POIDataModel.AtrophyStock)),
                prefix: new HarmonyMethod(typeof(PerennialShoal),nameof(BeforeAtrophy)));
            installed=true;
        }
        // Copies migrated from the finite shoal can contain a depleted stock record.
        float oldStock=poi.Stock;
        if (float.IsNaN(oldStock) || oldStock<0 || oldStock>Stock) return false;
        if (oldStock<Stock) poi.AddStock(Stock-oldStock, countTowardsDepletionAchievement:false);
        if (poi.Stock<1) return false;
        active=poi;
        ownership=gate;
        LastLightWorkshopExit.Report($"Perennial shoal bound: stock={oldStock:0.0}->{poi.Stock:0.0}.");
        return true;
    }

    internal static void Unbind()
    {
        active=null;
        ownership=null;
    }

    private static void BeforeHarvest(HarvestPOI __instance, ref bool __0)
    {
        if (__0 && ReferenceEquals(__instance,active) && ownership!=null && ownership().Open)
        {
            __0=false;
            LastLightWorkshopExit.Report($"Perennial shoal kept native stock at {__instance.Stock:0.0}.");
        }
    }

    private static bool BeforeAtrophy(POIDataModel __instance) => active==null ||
        !ReferenceEquals(active.Harvestable,__instance) || ownership==null || !ownership().Open;
}
#endif
