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
        foreach (var item in items)
        {
            if (ReferenceEquals(item,null) || string.IsNullOrWhiteSpace(item.id) ||
                item.GetIsOnDamagedCell() || item.GetMissingDurabilityAmount()>0f) continue;
            var data=game.ItemManager.GetItemDataById<EngineItemData>(item.id);
            if (data==null || !data.GetCanBeMoved() || data.dimensions==null || data.dimensions.Count==0 ||
                !(data.speedBonus>0 && data.speedBonus<=1000000)) continue;
            string slot=FormattableString.Invariant($"{item.x}:{item.y}:{item.z}");
            if (names.ContainsKey(slot)) return "I can't tell those engines apart. Nothing was changed.";
            var model=string.Join(";",data.dimensions.OrderBy(v=>v.x).ThenBy(v=>v.y)
                .Select(v=>FormattableString.Invariant($"{v.x}:{v.y}")));
            var fit=FormattableString.Invariant($"{model}/{data.moveMode}/{data.damageMode}");
            int rank=HarborEngineFamily.Rank(item.id);
            if (rank>=0 && (!ReferenceEquals(data,NativeHarborEngineFamily.Resolve(game,rank)) ||
                NativeHarborEngineFamily.Resolve(game,rank+1)==null)) continue;
            var speed=rank>=0?HarborEngineFamily.Speed:new PartTrait("speed",(decimal)data.speedBonus,PartGrowth.HigherIsBetter);
            engines.Add(new MergePart(slot,"engine",item.id,fit,Math.Max(rank,0),false,new[]{speed}));
            var label=data.itemNameKey?.GetLocalizedString();
            originals.Add(slot,item);
            names[slot]=string.IsNullOrWhiteSpace(label) || label.StartsWith("No translation",StringComparison.OrdinalIgnoreCase)
                ? "Matching engines" : label;
        }
        var ordered=engines.OrderBy(x=>x.Model,StringComparer.Ordinal)
            .ThenBy(x=>x.Id,StringComparer.Ordinal).ToArray();
        var supported=EngineMergeQuote.Find(ordered.Where(x=>HarborEngineFamily.Rank(x.Model)>=0).ToArray());
        var quote=supported??EngineMergeQuote.Find(ordered);
        if (quote==null) return "Put two matching, undamaged engines in storage and I can quote the job.";
        if (supported!=null)
        {
            var result=NativeHarborEngineFamily.Resolve(game,supported.Primary.Rank+1);
            if (result!=null)
                offer=new Offer{Quote=supported,Primary=originals[supported.Primary.Id],
                    Donor=originals[supported.Donor.Id],Ranked=result,Storage=game.SaveData.Storage};
        }
        var culture=CultureInfo.CurrentCulture;
        return names[quote.Primary.Id]+": "+quote.SpeedBefore.ToString("0.##",culture)+" to "+
            quote.SpeedAfter.ToString("0.##",culture)+" kn, same footprint. Estimate: "+
            quote.Price.ToString(culture)+" report credits. No work charged.";
    }
}
#endif
