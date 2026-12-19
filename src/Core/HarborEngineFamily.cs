using System;

namespace DrownedLedger;

internal static class HarborEngineFamily
{
    internal const int MaxRank=2;
    internal const string Prefix="omnivareth.drownedledger.engine.lantern-piston.";
    internal static readonly PartTrait Speed=new PartTrait("speed",18,PartGrowth.HigherIsBetter);
    internal static string Id(int rank) => rank>=0 && rank<=MaxRank ? Prefix+"r"+rank : null;
    internal static int Rank(string id)
    {
        for (int r=0;r<=MaxRank;r++)
            if (string.Equals(id,Id(r),StringComparison.Ordinal)) return r;
        return -1;
    }
}
