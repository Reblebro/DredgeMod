#if LAST_LIGHT_TERRAIN_DEV
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DrownedLedger;

// An opt-in, reversible one-entry change to a live stock POI. All retained
// fish are original game items; POI ID, stock, timers, and restock stay native.
internal sealed class RankedFishingGround
{
    private HarvestPOIDataModel target;
    private List<HarvestableItemData> original, staged;
    public string UpgradeName { get; private set; }
    public Vector3 Position { get; private set; }

    private static bool PlainStock(HarvestPOI poi) => poi != null &&
        poi.gameObject.activeInHierarchy && poi.gameObject.scene.IsValid() &&
        poi.gameObject.scene.isLoaded && !poi.IsDredgePOI && !poi.IsCrabPotPOI &&
        !poi.IsBaitPOI && !poi.IsCurrentlySpecial && poi.Stock > 0 &&
        poi.Harvestable != null && int.TryParse(poi.Harvestable.GetId(), out int id) && id >= 0;

    private static bool RegularFish(FishItemData fish) => fish != null && fish.day &&
        !fish.isAberration && !fish.locationHiddenUntilCaught && fish.questCompleteRequired == null &&
        fish.minWorldPhaseRequired <= 0 && fish.value > 0 && fish.dimensions != null;

    private static bool Compatible(FishItemData a, FishItemData b) =>
        a.harvestableType == b.harvestableType && a.night == b.night &&
        a.harvestMinigameType == b.harvestMinigameType && a.dimensions.SequenceEqual(b.dimensions) &&
        ((a.entitlementsRequired == null || a.entitlementsRequired.Count == 0) &&
         (b.entitlementsRequired == null || b.entitlementsRequired.Count == 0) ||
         (a.entitlementsRequired != null && b.entitlementsRequired != null &&
          a.entitlementsRequired.SequenceEqual(b.entitlementsRequired)));

    internal bool TryStage(GameManager game, Vector2 port, Vector2 boat, int rank)
    {
        Restore();
        if (rank < 1 || game == null || game.HarvestPOIManager == null) return false;
        var all = game.HarvestPOIManager.allHarvestPOIs;
        if (all == null) return false;
        foreach (var poi in all.Where(PlainStock).OrderBy(p => Distance(p, port)))
        {
            if (Distance(poi, port) > 26 || Distance(poi, boat) < 9 ||
                !(poi.Harvestable is HarvestPOIDataModel data) ||
                !ReferenceEquals(data, poi.HarvestPOIData) || data.GetUsesTimeSpecificStock() ||
                data.nightItems == null || data.nightItems.Count != 0 ||
                data.items == null || data.items.Count < 2 || data.items.Count > 8 ||
                // Never edit a shared definition or a specially weighted pool.
                all.Count(p => p != null && ReferenceEquals(p.Harvestable, data)) != 1 ||
                (data.GetItemWeights()?.Distinct().Take(2).Count() ?? 0) > 1 ||
                data.items.Any(item => !(item is FishItemData stock) || !RegularFish(stock)))
                continue;

            var low = (FishItemData)data.items.OrderBy(item => item.value).First();
            var donor = all.Where(p => PlainStock(p) && !ReferenceEquals(p, poi) && Distance(p, port) <= 250)
                .Select(p => p.Harvestable.GetActiveFirstHarvestableItem() as FishItemData)
                .Where(f => RegularFish(f) && Compatible(low,f) &&
                    FishGroundRank.Accepts(rank, low.value, f.value) &&
                    data.items.All(existing => existing.id != f.id));
            var better = rank == 1 ? donor.OrderBy(f => f.value).ThenBy(f => f.id, StringComparer.Ordinal).FirstOrDefault() :
                donor.OrderByDescending(f => f.value).ThenBy(f => f.id, StringComparer.Ordinal).FirstOrDefault();
            if (better == null) continue;

            var replacement = new List<HarvestableItemData>(data.items);
            replacement[replacement.IndexOf(low)] = better;
            var label = better.id;
            try { label = better.itemNameKey?.GetLocalizedString() ?? label; }
            catch (Exception) { /* Localization must not stop safe placement. */ }
            original = data.items;
            staged = replacement;
            target = data;
            Position = poi.transform.position;
            UpgradeName = label;
            data.items = staged;
            return true;
        }
        return false;
    }

    private static float Distance(HarvestPOI poi, Vector2 place)
        => Vector2.Distance(new Vector2(poi.transform.position.x, poi.transform.position.z), place);

    internal void Restore()
    {
        // If another mod replaced this list since staging, leave its change alone.
        if (target != null && ReferenceEquals(target.items, staged)) target.items = original;
        target = null;
        original = staged = null;
        UpgradeName = null;
    }
}
#endif
