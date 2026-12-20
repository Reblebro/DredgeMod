#if LAST_LIGHT_TERRAIN_DEV
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Winch.Util;

namespace DrownedLedger;

// Changes only our authored, opt-in Last Light shoal. Stock and restocking
// stay exactly as loaded by Winch. No native game pools or save data change.
internal sealed class RankedFishingGround
{
    private const string Prefix = "omnivareth.drownedledger.";
    private const string Shoal = Prefix + "lastlight.wicksprat-pilot";
    private const string Starter = Prefix + "wicksprat";
    private HarvestPOI targetPoi;
    private HarvestPOIDataModel target;
    private List<HarvestableItemData> originalDay, originalNight, activeDay, activeNight;
    private bool originalTimed, activeTimed;
    internal static bool IsOwnCatch(HarvestPOI poi, SpatialItemInstance item)
    {
        if (poi == null || item == null || poi.IsDredgePOI || poi.IsCrabPotPOI || poi.IsBaitPOI ||
            !string.Equals(poi.Harvestable?.GetId(), Shoal, StringComparison.Ordinal)) return false;
        return item.id == Starter || item.id == Prefix+"brassfin" || item.id == Prefix+"lamplight-eel" || item.id == Prefix+"wake-eel";
    }
    public string UpgradeName { get; private set; }
    public Vector3 Position { get; private set; }
    internal bool IsApplied => targetPoi != null && targetPoi.isActiveAndEnabled && OwnsFields();

    internal bool TryStage(GameManager game, Vector2 boat, int rank)
    {
        if (rank < 1 || rank > 2 || game == null || game.ItemManager == null) return false;
        if (!TryFindShoal(LoadedHarvestSpots.Snapshot(), out var poi, out var data)) return false;
        var pos = poi.transform.position;
        if (target != null && !ReferenceEquals(data, target)) Restore();
        bool alreadyOwned = target != null;
        if (poi.IsCurrentlySpecial || Vector2.Distance(boat, new Vector2(pos.x,pos.z)) < 9 ||
            (alreadyOwned ? !ReferenceEquals(data,target) || !OwnsFields() :
             !IsStarter(data.items) || !IsStarter(data.nightItems)))
            return false;

        var day = rank == 1 ? Find(game, "brassfin", 58, true, true) : Find(game, "lamplight-eel", 70, true, false);
        var night = rank == 1 ? day : Find(game, "wake-eel", 72, false, true);
        if (day == null || night == null) return false;

        var priorDay = data.items;
        var priorNight = data.nightItems;
        bool priorTimed = data.usesTimeSpecificStock;
        var newDay = new List<HarvestableItemData> { day };
        var newNight = new List<HarvestableItemData> { night };
        bool timed = rank == 2 || (alreadyOwned ? originalTimed : priorTimed);
        data.items = newDay;
        data.nightItems = newNight;
        data.usesTimeSpecificStock = timed;
        bool matched = false;
        try
        {
            matched = ReferenceEquals(data.GetActiveFirstHarvestableItem(), game.Time.IsDaytime ? day : night);
        }
        finally
        {
            // Roll back to the last working tier, not to the starter fish.
            if (!matched && ReferenceEquals(data.items, newDay) &&
                ReferenceEquals(data.nightItems, newNight) && data.usesTimeSpecificStock == timed)
            {
                data.items = priorDay;
                data.nightItems = priorNight;
                data.usesTimeSpecificStock = priorTimed;
            }
        }
        if (!matched) return false;
        if (!alreadyOwned)
        {
            originalDay = priorDay;
            originalNight = priorNight;
            originalTimed = priorTimed;
        }
        target = data;
        targetPoi = poi;
        activeDay = newDay;
        activeNight = newNight;
        activeTimed = timed;
        Position = pos;
        UpgradeName = rank == 1 ? "Brassfin (58 listed; day or night)" : "Lamplight Eel (70 daytime) / Wake Eel (72 at night)";
        return true;
    }

    internal static bool TryFindShoal(List<HarvestPOI> spots, out HarvestPOI poi, out HarvestPOIDataModel data)
    {
        var matches = spots.Where(p => string.Equals(p.Harvestable?.GetId(), Shoal,
            StringComparison.Ordinal)).Take(2).ToArray();
        poi = matches.Length == 1 ? matches[0] : null;
        data = poi?.Harvestable as HarvestPOIDataModel;
        return poi != null && data != null && ReferenceEquals(data, poi.HarvestPOIData) &&
            !poi.IsDredgePOI && !poi.IsCrabPotPOI && !poi.IsBaitPOI &&
            data.startStock == 2 && data.maxStock == 2;
    }

    internal static string ChartLine(List<HarvestPOI> spots, Vector3 boat, double range, bool day)
    {
        if (!TryFindShoal(spots, out var poi, out var data)) return null;
        var at = poi.transform.position;
        float distance = Vector2.Distance(new Vector2(boat.x,boat.z), new Vector2(at.x,at.z));
        if (float.IsNaN(distance) || distance > range) return null;
        if (poi.Stock <= 0)
            return data.doesRestock ? "Last Light shoal: depleted. Check back after it recovers." :
                "Last Light shoal: depleted. This pilot stock does not recover.";
        if (poi.IsCurrentlySpecial || !(data.GetActiveFirstHarvestableItem() is FishItemData f) ||
            !(day ? NativeFishTraits.Day(f) : NativeFishTraits.Night(f)) || !f.id.StartsWith(Prefix, StringComparison.Ordinal)) return null;
        var label = f.itemNameKey?.GetLocalizedString() ?? f.id;
        if (string.IsNullOrWhiteSpace(label)) label = f.id;
        var offset = at - boat;
        return FormattableString.Invariant($"Last Light: {label} · value {f.value:0.##} · {distance:F0} units · X {offset.x:+0;-0;0}, Z {offset.z:+0;-0;0}");
    }

    private static bool IsStarter(List<HarvestableItemData> items) =>
        items != null && items.Count == 1 && items[0] is FishItemData f &&
        f.id == Starter && f.value == 45 && NativeFishTraits.Day(f) && NativeFishTraits.Night(f);

    private static FishItemData Find(GameManager game, string id, decimal price, bool daytime, bool nighttime)
    {
        id = Prefix + id;
        var item = game.ItemManager.GetItemDataById<FishItemData>(id);
        return item != null && ReferenceEquals(item, ItemUtil.GetModdedItemData(id)) &&
            item.value == price && !NativeFishTraits.AberrantOrUnknown(item) &&
            NativeFishTraits.HasDaySetting(item,daytime) && NativeFishTraits.HasNightSetting(item,nighttime) &&
            item.canBeCaughtByRod && !NativeFishTraits.BaitOrUnknown(item) ? item : null;
    }

    private bool OwnsFields() => target != null && ReferenceEquals(target.items, activeDay) &&
        ReferenceEquals(target.nightItems, activeNight) && target.usesTimeSpecificStock == activeTimed;

    internal void Restore()
    {
        // All three fields share one owner. If another component took over the
        // pool, leave its configuration intact rather than rolling it back.
        if (OwnsFields())
        {
            target.items = originalDay;
            target.nightItems = originalNight;
            target.usesTimeSpecificStock = originalTimed;
        }
        target = null;
        targetPoi = null;
        originalDay = originalNight = activeDay = activeNight = null;
        UpgradeName = null;
    }
}
#endif
