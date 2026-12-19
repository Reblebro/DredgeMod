#if LAST_LIGHT_TERRAIN_DEV
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace DrownedLedger;

internal static class NativeEngineBench
{
    // Inspection deliberately uses the storage tray only. Never treat an
    // installed engine, cursor, shop item or overflow item as a donor.
    internal sealed class Offer
    {
        internal EngineMergeQuote Quote;
        internal SpatialItemInstance Primary, Donor;
        internal EngineItemData Ranked;
        internal SerializableGrid Storage;
    }

    internal static string Inspect(GameManager game,out Offer offer)
    {
        offer=null;
        var items=game?.SaveData?.Storage?.spatialItems;
        if (items==null || items.Count>256 || game.ItemManager==null) return "I can't inspect your storage just now.";
        var engines=new List<MergePart>();
        var names=new Dictionary<string,string>(StringComparer.Ordinal);
        var originals=new Dictionary<string,SpatialItemInstance>(StringComparer.Ordinal);
        bool worn=false, unavailable=false, atMax=false;
        var storage=game.SaveData.Storage;
        var resolved=new EngineItemData[HarborEngineFamily.MaxRank+1];
        for(int rank=0;rank<resolved.Length;rank++) resolved[rank]=NativeHarborEngineFamily.Resolve(game,rank);
        foreach (var item in items)
        {
            if (ReferenceEquals(item,null)) continue;
            int rank=HarborEngineFamily.Rank(item.id);
            if (rank<0) continue;
            if (rank==HarborEngineFamily.MaxRank) { atMax=true; continue; }
            if (item.GetIsOnDamagedCell() || !(item.GetMissingDurabilityAmount()<=0f)) { worn=true; continue; }
            var data=resolved[rank];
            if (data==null || resolved[rank+1]==null || !data.GetCanBeMoved())
                { unavailable=true; continue; }
            var pos=item.GetPosition();
            var cells=storage.GetCellsAffectedByObjectAtPosition(data.dimensions,pos);
            if (cells==null || cells.Count!=1 || !ReferenceEquals(cells[0]?.spatialItemInstance,item))
                continue;
            string slot=FormattableString.Invariant($"{pos.x}:{pos.y}:{pos.z}");
            if (names.ContainsKey(slot)) return "I can't tell those engines apart. Nothing was changed.";
            var fit=FormattableString.Invariant($"0:0/{data.moveMode}/{data.damageMode}");
            engines.Add(new MergePart(slot,"engine",item.id,fit,rank,false,new[]{HarborEngineFamily.Speed}));
            var label=data.itemNameKey?.GetLocalizedString();
            originals.Add(slot,item);
            names[slot]=string.IsNullOrWhiteSpace(label) || label.StartsWith("No translation",StringComparison.OrdinalIgnoreCase)
                ? "Lantern Piston" : label;
        }
        var ordered=engines.OrderBy(x=>x.Model,StringComparer.Ordinal)
            .ThenBy(x=>x.Id,StringComparer.Ordinal).ToArray();
        var quote=EngineMergeQuote.Find(ordered);
        if (quote==null)
        {
            if (unavailable) return "I don't have the right upgrade part on the bench. Nothing was moved or charged.";
            if (worn) return "Repair your Lantern Pistons first, then put two of the same rank in storage.";
            if (atMax && ordered.Length==0) return "A Lantern Piston +2 is as far as this bench can take it.";
            return "Put two undamaged Lantern Pistons of the same rank in storage. The Shipyard sells starters.";
        }
        var result=resolved[quote.Primary.Rank+1];
        offer=new Offer{Quote=quote,Primary=originals[quote.Primary.Id],
            Donor=originals[quote.Donor.Id],Ranked=result,Storage=game.SaveData.Storage};
        var culture=CultureInfo.CurrentCulture;
        return names[quote.Primary.Id]+": "+quote.SpeedBefore.ToString("0.##",culture)+" to "+
            quote.SpeedAfter.ToString("0.##",culture)+" kn, same footprint. Estimate: "+
            quote.Price.ToString(culture)+" report credits. No work charged.";
    }
}
#endif
