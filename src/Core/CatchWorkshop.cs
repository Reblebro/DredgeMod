using System;
using System.Numerics;

namespace DrownedLedger;

// Independent shipping ledger. It never consumes native fish or writes the
// base game's wallet, upgrades or inventory. Fresh for each loaded session.
public sealed class CatchWorkshop
{
    private static readonly PartTrait Yield = new PartTrait("report-yield", 1, PartGrowth.HigherIsBetter);
    private static readonly PartTrait Footprint = new PartTrait("footprint", 2, PartGrowth.Locked);
    public BigInteger Credits { get; private set; }
    public BigInteger Pending { get; private set; }
    public int Count { get; private set; }
    public int TrayRank { get; private set; }
    public int BoxRank { get; private set; }
    public bool OwnsSpare { get; private set; }
    public int Capacity => 6 + BoxRank * 3;
    public decimal YieldMultiplier => Yield.AtRank(TrayRank);
    public BigInteger BoxCost => 35 * (new BigInteger(BoxRank) + 1) * (new BigInteger(BoxRank) + 1);
    public BigInteger SpareCost => MergeWorkshop.Cost(TrayRank) * 2 / 3;
    public BigInteger MergeCost => MergeWorkshop.Cost(TrayRank);

    public bool RecordFish(decimal value)
    {
        if (value <= 0 || Count >= Capacity) return false;
        decimal baseCredit = 12 + Math.Floor(Math.Min(value, 400m) / 8m);
        Pending += new BigInteger(Math.Floor(baseCredit * YieldMultiplier));
        Count++;
        return true;
    }

    public bool TurnIn(bool docked)
    {
        if (!docked || Count == 0) return false;
        Credits += Pending;
        Pending = 0;
        Count = 0;
        return true;
    }

    public bool BuyBoxUpgrade(bool docked)
    {
        if (!docked || BoxRank >= (int.MaxValue - 6)/3 || Credits < BoxCost) return false;
        Credits -= BoxCost;
        BoxRank++;
        return true;
    }

    public bool BuySpare(bool docked)
    {
        if (!docked || OwnsSpare || Credits < SpareCost || TrayRank == int.MaxValue) return false;
        Credits -= SpareCost;
        OwnsSpare = true;
        return true;
    }

    public bool MergeTray(bool docked)
    {
        if (!docked || !OwnsSpare) return false;
        MergePart Tray(string id) => new MergePart(id, "workshop", "sorting-tray", "counter:2x1",
            TrayRank, false, new[] { Yield, Footprint });
        var yard = new MergeWorkshop(Credits, new[] { Tray("tray"), Tray("spare") });
        if (!yard.TryMerge("tray", "spare", out var result, out _)) return false;
        Credits = yard.Credits;
        TrayRank = result.Rank;
        OwnsSpare = false;
        return true;
    }
}
