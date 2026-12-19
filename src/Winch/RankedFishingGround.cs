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
    private HarvestPOIDataModel target;
    private List<HarvestableItemData> originalDay, originalNight, activeDay, activeNight;
    private bool originalTimed, activeTimed;
    internal static bool IsOwnCatch(HarvestPOI poi, SpatialItemInstance item)
    {
        if (poi == null || item == null || poi.IsDredgePOI || poi.IsCrabPotPOI || poi.IsBaitPOI ||
            !string.Equals(poi.Harvestable?.GetId(), Shoal, StringComparison.Ordinal)) return false;
        return item.id == Starter || item.id == Prefix+"brassfin" || item.id == Prefix+"wake-eel";
    }
    public string UpgradeName { get; private set; }
    public Vector3 Position { get; private set; }

    internal bool TryStage(GameManager game, Vector2 boat, int rank)
    {
        Restore();
        if (rank < 1 || rank > 2 || game == null || game.ItemManager == null) return false;
        if (!TryFindShoal(LoadedHarvestSpots.Snapshot(), out var poi, out var data)) return false;
        var pos = poi.transform.position;
        if (poi.IsCurrentlySpecial || Vector2.Distance(boat, new Vector2(pos.x,pos.z)) < 9 ||
            !IsStarter(data.items) || !IsStarter(data.nightItems))
            return false;

        var brass = Find(game, "brassfin", 58, true);
        var night = rank == 1 ? brass : Find(game, "wake-eel", 72, false);
        if (brass == null || night == null) return false;

        originalDay = data.items;
        originalNight = data.nightItems;
        originalTimed = data.usesTimeSpecificStock;
        activeDay = new List<HarvestableItemData> { brass };
        activeNight = new List<HarvestableItemData> { night };
        activeTimed = rank == 2 || originalTimed;
        target = data;
        data.items = activeDay;
        data.nightItems = activeNight;
        data.usesTimeSpecificStock = activeTimed;
        try
        {
            // Reject cached or incompatible native pools instead of displaying a
            // premium fish that this POI's own resolver does not recognize.
            var current = data.GetActiveFirstHarvestableItem();
            if (!ReferenceEquals(current, game.Time.IsDaytime ? brass : night))
            { Restore(); return false; }
        }
        catch
        {
            Restore();
            throw;
        }
        Position = pos;
        UpgradeName = rank == 1 ? "Brassfin (58 listed; day or night)" :
            "Brassfin (58 daytime) / Wake Eel (72 at night)";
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
            !(day ? f.day : f.night) || !f.id.StartsWith(Prefix, StringComparison.Ordinal)) return null;
        var label = f.itemNameKey?.GetLocalizedString() ?? f.id;
        if (string.IsNullOrWhiteSpace(label)) label = f.id;
        var offset = at - boat;
        return FormattableString.Invariant($"Last Light: {label} · value {f.value:0.##} · {distance:F0} units · X {offset.x:+0;-0;0}, Z {offset.z:+0;-0;0}");
    }

    private static bool IsStarter(List<HarvestableItemData> items) =>
        items != null && items.Count == 1 && items[0] is FishItemData f &&
        f.id == Starter && f.value == 45 && f.day && f.night;

    private static FishItemData Find(GameManager game, string id, decimal price, bool daytime)
    {
        id = Prefix + id;
        var item = game.ItemManager.GetItemDataById<FishItemData>(id);
        return item != null && ReferenceEquals(item, ItemUtil.GetModdedItemData(id)) &&
            item.value == price && !item.isAberration && item.day == daytime && item.night &&
            item.canBeCaughtByRod && !item.canAppearInBaitBalls ? item : null;
    }

    internal void Restore()
    {
        // All three fields share one owner. If another component took over the
        // pool, leave its configuration intact rather than rolling it back.
        if (target != null && ReferenceEquals(target.items, activeDay) &&
            ReferenceEquals(target.nightItems, activeNight) && target.usesTimeSpecificStock == activeTimed)
        {
            target.items = originalDay;
            target.nightItems = originalNight;
            target.usesTimeSpecificStock = originalTimed;
        }
        target = null;
        originalDay = originalNight = activeDay = activeNight = null;
        UpgradeName = null;
    }
}
#endif
