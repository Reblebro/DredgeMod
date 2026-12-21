#if LAST_LIGHT_TERRAIN_DEV
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Winch.Util;

namespace DrownedLedger;

// Changes only our authored Last Light shoal. Native FishItemData assets stay untouched.
internal sealed class RankedFishingGround
{
    private const string Prefix = "omnivareth.drownedledger.";
    private const string Shoal = Prefix + "lastlight.wicksprat-pilot";
    private const string Starter = Prefix + "wicksprat";
    private HarvestPOI targetPoi;
    private HarvestPOIDataModel target;
    private List<HarvestableItemData> originalDay, originalNight, activeDay, activeNight;
    private bool originalTimed, activeTimed;
    internal static bool IsOwnCatch(HarvestPOI poi, FishItemData fish)
    {
        if (poi == null || fish == null || poi.IsDredgePOI || poi.IsCrabPotPOI || poi.IsBaitPOI ||
            !string.Equals(poi.Harvestable?.GetId(), Shoal, StringComparison.Ordinal)) return false;
        var stock=poi.Harvestable as HarvestPOIDataModel;
        if (stock==null) return false;
        if (PerennialShoal.IsAuthored(stock) && !PerennialShoal.Owns(poi)) return false;
        var species=fish.IsAberration ? fish.NonAberrationParent : fish;
        return species!=null && stock.ContainsItem(species);
    }
    public string UpgradeName { get; private set; }
    public Vector3 Position { get; private set; }
    internal bool IsApplied => targetPoi != null && targetPoi.isActiveAndEnabled && OwnsFields();

    internal bool TryStage(GameManager game, Vector2 boat, int rank)
    {
        if (rank < 1 || game == null || game.ItemManager == null) return false;
        if (!TryFindShoal(LoadedHarvestSpots.Snapshot(), out var poi, out var data)) return false;
        bool basin=PerennialShoal.IsAuthored(data);
        if (rank>(basin ? BasinChartTier.MaxRank : 2)) return false;
        var pos = poi.transform.position;
        if (target != null && !ReferenceEquals(data, target)) Restore();
        bool alreadyOwned = target != null;
        if (poi.IsCurrentlySpecial || Vector2.Distance(boat, new Vector2(pos.x,pos.z)) < 9 ||
            (alreadyOwned ? !ReferenceEquals(data,target) || !OwnsFields() :
             !IsStarter(game,data,basin)))
            return false;

        var tier=basin ? BasinChartTier.Get(rank) : null;
        var day = basin ? FindBasin(game,tier.Day,true,tier.Custom) :
            rank == 1 ? Find(game,"brassfin",58,true,true) : Find(game,"lamplight-eel",70,true,false);
        var night = basin ? FindBasin(game,tier.Night,false,tier.Custom) :
            rank == 1 ? day : Find(game,"wake-eel",72,false,true);
        if (day == null || night == null) return false;
        if (basin && (day.harvestableType!=night.harvestableType || day.requiresAdvancedEquipment!=night.requiresAdvancedEquipment)) return false;

        var priorDay = data.items;
        var priorNight = data.nightItems;
        bool priorTimed = data.usesTimeSpecificStock;
        var newDay = new List<HarvestableItemData> { day };
        var newNight = new List<HarvestableItemData> { night };
        bool timed = basin ? !ReferenceEquals(day,night) : rank == 2 || (alreadyOwned ? originalTimed : priorTimed);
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
        UpgradeName = basin ? tier.Preview : rank == 1 ? "Brassfin (58 listed; day or night)" : "Lamplight Eel (70 daytime) / Wake Eel (72 at night)";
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
            (PerennialShoal.IsAuthored(data) || (data.startStock == 2 && data.maxStock == 2));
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
            !(day ? NativeFishTraits.Day(f) : NativeFishTraits.Night(f))) return null;
        var label = f.itemNameKey?.GetLocalizedString() ?? f.id;
        if (string.IsNullOrWhiteSpace(label)) label = f.id;
        var offset = at - boat;
        return FormattableString.Invariant($"Last Light: {label} · value {f.value:0.##} · {distance:F0} units · X {offset.x:+0;-0;0}, Z {offset.z:+0;-0;0}");
    }

    private static bool IsStarter(GameManager game, HarvestPOIDataModel data, bool basin)
    {
        if (!basin) return IsLegacyStarter(data.items) && IsLegacyStarter(data.nightItems);
        var tier=BasinChartTier.Get(0);
        var day=FindBasin(game,tier.Day,true,false);
        var night=FindBasin(game,tier.Night,false,false);
        return day!=null && night!=null && data.usesTimeSpecificStock &&
            data.items?.Count==1 && ReferenceEquals(data.items[0],day) &&
            data.nightItems?.Count==1 && ReferenceEquals(data.nightItems[0],night) &&
            day.harvestableType==night.harvestableType && day.requiresAdvancedEquipment==night.requiresAdvancedEquipment;
    }

    internal static bool IsBasinStarter(GameManager game, HarvestPOIDataModel data) =>
        PerennialShoal.IsAuthored(data) && IsStarter(game,data,true);

    private static bool IsLegacyStarter(List<HarvestableItemData> items) =>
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

    private static FishItemData FindBasin(GameManager game, string id, bool day, bool custom)
    {
        var fish=game.ItemManager.GetItemDataById<FishItemData>(id);
        if (fish==null || fish.value<=0 || !fish.canBeCaughtByRod || fish.IsAberration || !(day ? fish.Day : fish.Night)) return null;
        var modded=ItemUtil.GetModdedItemData(id);
        return (custom ? ReferenceEquals(modded,fish) && !fish.CanAppearInBaitBalls : modded==null) ? fish : null;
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
