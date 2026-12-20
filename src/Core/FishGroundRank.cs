namespace DrownedLedger;

internal sealed class BasinChartTier
{
    internal const int MaxRank = 5;
    internal const string ModFishPrefix = "omnivareth.drownedledger.";
    private static readonly BasinChartTier[] Tiers =
    {
        new(0, 0, "red-snapper", "firefly-squid", "Red Snapper ($13) by day or Firefly Squid ($15) by night. Coastal rod."),
        new(1, 40, "coral-grouper", "glowing-octopus", "Coral Grouper by day or Glowing Octopus by night. $40 base value. Shallow rod."),
        new(2, 110, "mahi-mahi", "mahi-mahi", "Mahi Mahi ($60), day or night. Advanced oceanic rod."),
        new(3, 280, "hammerhead-shark", "hammerhead-shark", "Hammerhead Shark ($175), day or night. Oceanic rod. Leave room for nine cargo cells."),
        new(4, 620, ModFishPrefix+"parallax-eel", ModFishPrefix+"parallax-eel", "Parallax Eel ($900), day or night. Oceanic rod."),
        new(5, 1400, ModFishPrefix+"eventide-ray", ModFishPrefix+"eventide-ray", "Eventide Ray ($1,600), day or night. Oceanic rod.")
    };

    private BasinChartTier(int rank, decimal price, string day, string night, string preview)
    { Rank=rank; Price=price; Day=day; Night=night; Preview=preview; }

    internal int Rank { get; }
    internal decimal Price { get; }
    internal string Day { get; }
    internal string Night { get; }
    internal string Preview { get; }
    internal bool Custom => Rank>3;
    internal string PurchaseAction => "basin-"+Rank;
    internal static BasinChartTier Get(int rank) => rank>=0 && rank<Tiers.Length ? Tiers[rank] : null;
}

public static class FishGroundRank
{
    public static bool Accepts(int rank, decimal original, decimal upgrade)
    {
        if (original <= 0 || upgrade <= original) return false;
        // Stage 1 is a modest habitat improvement. Stage 2 opens premium
        // stock, retaining an upper bound on the size of a single step.
        return rank == 1 ? upgrade <= 90 && upgrade <= original * 2 :
               rank == 2 && upgrade <= 180 && upgrade <= original * 3;
    }
}

// Give an already purchased chart a fresh, bounded chance to reattach
// on each native Last Light visit, not at arbitrary stock docks.
internal sealed class RankedShoalRestoreWindow
{
    private const int Limit = 8;
    private int rank, attempts;

    internal bool ShouldAttempt(bool atLastLight, int savedRank, int appliedRank, int maxRank=2)
    {
        if (!atLastLight || savedRank < 1 || savedRank > maxRank)
        {
            rank = attempts = 0;
            return false;
        }
        if (rank != savedRank)
        {
            rank = savedRank;
            attempts = 0;
        }
        if (savedRank == appliedRank || attempts >= Limit) return false;
        attempts++;
        return true;
    }
}
