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
