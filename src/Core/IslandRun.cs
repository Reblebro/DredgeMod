using System;

namespace DrownedLedger;

// One session-only circuit. Milestones are visited by the real boat,
// not by moving it, choosing a menu entry, or opening a different scene.
public sealed class IslandRun
{
    private static readonly int[] Payouts = { 20, 45, 90 };
    public int Next { get; private set; }
    public bool Complete => Next == Payouts.Length;
    public int LogbookScore { get; private set; }

    public bool Visit(int marker, double distance)
    {
        if (Complete || marker != Next || double.IsNaN(distance) ||
            double.IsInfinity(distance) || distance < 0 || distance > 5)
            return false;
        LogbookScore += Payouts[Next++];
        return true;
    }
}
