using System;
using System.Numerics;
using System.Globalization;

namespace DrownedLedger;

// Independent shipping ledger. It never consumes native fish or writes the
// base game's wallet, upgrades or inventory. Winch may store this ledger separately.
public sealed class CatchWorkshop
{
    private static readonly PartTrait Yield = new PartTrait("report-yield", 1, PartGrowth.HigherIsBetter);
    private static readonly PartTrait Footprint = new PartTrait("footprint", 2, PartGrowth.Locked);
    public BigInteger Credits { get; private set; }
    public BigInteger Pending { get; private set; }
    public int Count { get; private set; }
    public bool HasTurnIn => Pending > 0;
    private int portBonuses;
    public int TrayRank { get; private set; }
    public int BoxRank { get; private set; }
    public int ChartRank { get; private set; }
    public BigInteger ChartCost => ChartRank == 0 ? 55 : 160;
    public int SoundingRange => ChartRank == 0 ? 85 : ChartRank == 1 ? 150 : 250;
    public decimal SoundingValueCeiling => ChartRank == 0 ? 30 : ChartRank == 1 ? 100 : decimal.MaxValue;
    public bool BuyChartUpgrade(bool docked)
    {
        if (!docked || ChartRank >= 2 || Credits < ChartCost) return false;
        Credits -= ChartCost;
        ChartRank++;
        return true;
    }
    internal void SetPurchasedChartRank(int rank) => ChartRank = rank;
    // Versioned, locale-invariant and small enough for a Winch sidecar value.
    internal string Export() => FormattableString.Invariant(
        $"1|{Credits}|{Pending}|{Count}|{TrayRank}|{BoxRank}|{ChartRank}|{(OwnsSpare ? 1 : 0)}|{portBonuses}");

    internal bool TryRestore(string value)
    {
        if (string.IsNullOrEmpty(value) || value.Length > 220) return false;
        var f = value.Split('|');
        if (f.Length != 9 || f[0] != "1" ||
            !TryBalance(f[1], out var credits) || !TryBalance(f[2], out var pending) ||
            !TryCount(f[3], out int count) || !TryCount(f[4], out int trays) ||
            !TryCount(f[5], out int boxes) || boxes > (int.MaxValue-6)/3 ||
            !TryCount(f[6], out int chart) || chart > BasinChartTier.MaxRank ||
            (f[7] != "0" && f[7] != "1") ||
            !TryCount(f[8], out int bonuses) || bonuses > 7 ||
            count > 6 + boxes*3 || (count > 0 && pending == 0))
            return false;

        Credits = credits;
        Pending = pending;
        Count = count;
        TrayRank = trays;
        BoxRank = boxes;
        ChartRank = chart;
        OwnsSpare = f[7] == "1";
        portBonuses = bonuses;
        return true;
    }

    private static bool TryBalance(string raw, out BigInteger value)
        => BigInteger.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out value) &&
           raw.Length <= 80 && value >= 0 && raw == value.ToString(CultureInfo.InvariantCulture);

    private static bool TryCount(string raw, out int value)
        => int.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out value) && value >= 0 &&
           raw == value.ToString(CultureInfo.InvariantCulture);

    // Called once, after native storage verifies both inputs were replaced.
    // The closed synchronous transaction checks the same balance before acting.
    internal void DebitConfirmedEngineMerge(BigInteger cost) => Credits -= cost;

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

    public bool StagePortBonus(int port)
    {
        if (port < 0 || port >= 3 || (portBonuses & (1 << port)) != 0) return false;
        portBonuses |= 1 << port;
        Pending += IslandFishingContracts.Reward(port);
        return true;
    }

    public bool TurnIn(bool docked)
    {
        if (!docked || !HasTurnIn) return false;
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

// Reports and workbench supplies use workshop credits. Shoal charts use the
// same wallet as the Fishmonger, so a catch sale funds the next tier directly.
internal static class NativeChartActions
{
    internal const decimal BrassfinPrice = 60m;
    internal const decimal WakeEelPrice = 140m;

    internal static int Apply(CatchWorkshop ledger, bool provedBerth, string action, decimal funds,
        Func<int,decimal,bool> purchaseTier, bool basin=false)
    {
        if (!provedBerth || ledger == null) return 0;
        if (action == "file") return ledger.TurnIn(true) ? 1 : 0;
        if (action == "log-box") return ledger.BuyBoxUpgrade(true) ? 4 : 0;
        if (action == "spare-tray") return ledger.BuySpare(true) ? 5 : 0;
        if (action == "merge-trays") return ledger.MergeTray(true) ? 6 : 0;
        if (basin)
        {
            var next=BasinChartTier.Get(ledger.ChartRank+1);
            if (next==null || action!=next.PurchaseAction) return 0;
            return Purchase(ledger,funds,purchaseTier,next.Rank,next.Price,9);
        }
        int requested = action == "brassfin" ? 1 : action == "wake-eel" ? 2 : 0;
        if (requested != ledger.ChartRank + 1 || requested > 2)
            return 0;
        decimal price = requested == 1 ? BrassfinPrice : WakeEelPrice;
        return Purchase(ledger,funds,purchaseTier,requested,price,requested+1);
    }

    private static int Purchase(CatchWorkshop ledger, decimal funds, Func<int,decimal,bool> purchaseTier,
        int requested, decimal price, int success)
    {
        if (funds < price) return -2;
        if (purchaseTier == null || !purchaseTier(requested, price)) return -1;
        ledger.SetPurchasedChartRank(requested);
        return success;
    }
}
