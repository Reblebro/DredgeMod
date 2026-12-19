namespace DrownedLedger;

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

    internal bool ShouldAttempt(bool atLastLight, int savedRank, int appliedRank)
    {
        if (!atLastLight || savedRank < 1 || savedRank > 2)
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
