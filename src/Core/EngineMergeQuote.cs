using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace DrownedLedger;

internal sealed class EngineMergeQuote
{
    internal MergePart Primary { get; }
    internal MergePart Donor { get; }
    internal decimal SpeedBefore { get; }
    internal decimal SpeedAfter { get; }
    internal BigInteger Price => MergeWorkshop.Cost(Primary.Rank);

    private EngineMergeQuote(MergePart primary, MergePart donor, PartTrait speed)
    {
        Primary=primary; Donor=donor;
        SpeedBefore=speed.AtRank(primary.Rank);
        SpeedAfter=speed.AtRank(primary.Rank+1);
    }

    internal static EngineMergeQuote Find(IReadOnlyList<MergePart> items)
    {
        if (items == null || items.Count > 256 || items.Any(i=>i==null) ||
            items.Select(i=>i.Id).Distinct(System.StringComparer.Ordinal).Count()!=items.Count)
            return null;
        for (int i=0;i<items.Count;i++)
        {
            var primary=items[i];
            if (primary.Fitted || primary.Slot!="engine" || primary.Rank==int.MaxValue) continue;
            var speed=primary.Traits.FirstOrDefault(t=>t.Key=="speed" && t.Growth==PartGrowth.HigherIsBetter);
            if (speed.Key==null || speed.Base<=0) continue;
            for (int j=i+1;j<items.Count;j++)
                if (!items[j].Fitted && primary.Compatible(items[j]))
                    return new EngineMergeQuote(primary,items[j],speed);
        }
        return null;
    }
}
