using System;
using System.Linq;
using System.Numerics;
using DrownedLedger;

internal static class PartMergeTrial
{
    private static MergePart Engine(string id, string model = "quiet-motor", string fit = "2x1;basic-hull",
                                    int rank = 0, bool fitted = false, decimal noise = 8) =>
        new MergePart(id, "engine", model, fit, rank, fitted,
            new[] { new PartTrait("noise", noise, PartGrowth.LowerIsBetter),
                    new PartTrait("thrust", 12m, PartGrowth.HigherIsBetter),
                    new PartTrait("fuel-draw", 2m, PartGrowth.Locked),
                    new PartTrait("stall-penalty", -1m, PartGrowth.Locked) });

    public static void Verify(Action<bool, string> check)
    {
        var yard = new MergeWorkshop(600, new[] {Engine("a"), Engine("b"), Engine("c", rank:1),
            Engine("d", model:"speed-motor"), Engine("e", fit:"1x1"), Engine("f", fitted:true),
            Engine("g", noise: 1), Engine("h", rank:2)});
        foreach (var id in new[] {"a", "missing", "c", "d", "e", "f", "g", "h"})
            check(!yard.TryMerge("a",id,out _,out _) && yard.SpareCount == 8 && yard.Credits == 600, "Invalid pairing is non-destructive");
        check(yard.TryMerge("a","b",out var first,out _) && first.Id == "a" && first.Rank == 1 &&
              yard.SpareCount == 7 && yard.Credits == 540, "Equal-rank merge charges and consumes just the spare");
        check(!yard.TryMerge("a","b",out _,out _), "A spent donor can never be reused");
        check(yard.TryMerge("a","c",out var second,out _) && second.Rank == 2 &&
              yard.Credits == 300, "Higher rank follows the same incremental rules");
        check(second.Traits.Single(x=>x.Key=="noise").AtRank(2) < 8 &&
              second.Traits.Single(x=>x.Key=="thrust").AtRank(2) > 12, "Engine thrust and quietness improve in their own directions");
        check(second.Traits.Single(x=>x.Key=="fuel-draw").AtRank(2) == 2 &&
              second.Traits.Single(x=>x.Key=="stall-penalty").AtRank(2) == -1, "Fixed traits and drawbacks stay intact");
        check(!yard.TryMerge("a","h",out _,out _) && yard.Credits == 300 && yard.SpareCount == 6,
              "Cannot spend more than the workshop balance");
        foreach (var slot in new[] {"rod", "net", "pot", "light", "winch", "hull", "other"})
        {
            MergePart Make(string id) => new MergePart(id, slot, "model", "shape;zones", 0, false,
                new[] {new PartTrait("yield", 12, PartGrowth.HigherIsBetter)});
            var any = new MergeWorkshop(60, new[] {Make("a"),Make("b")});
            check(any.TryMerge("a","b",out var upgraded,out _) && upgraded.Slot == slot &&
                  upgraded.Fit == "shape;zones" && any.Credits == 0, "No equipment category hardcoded");
        }
        var limit = new MergeWorkshop(BigInteger.Pow(10, 40), new[] {Engine("a", rank:int.MaxValue),Engine("b", rank:int.MaxValue)});
        check(!limit.TryMerge("a","b",out _,out _) && limit.SpareCount == 2 &&
              MergeWorkshop.Cost(int.MaxValue) > long.MaxValue, "Rank and cost cannot wrap");
        check(new PartTrait("thrust",12,PartGrowth.HigherIsBetter).AtRank(int.MaxValue) < 19.2m, "Diminishing returns cap raw scaling");
    }

    public static int Play()
    {
        var yard = new MergeWorkshop(60, new[] { Engine("primary"), Engine("spare") });
        Console.WriteLine("LAST LIGHT SHIPYARD · offline test only");
        Console.WriteLine("2 matching quiet motors; 60 workshop credits. Type merge or leave.");
        if (!string.Equals(Console.ReadLine()?.Trim(), "merge", StringComparison.OrdinalIgnoreCase)) return 0;
        if (!yard.TryMerge("primary", "spare", out var result, out var reason))
        { Console.WriteLine(reason); return 1; }
        Console.WriteLine($"Quiet motor +{result.Rank}; {yard.SpareCount} part left; {yard.Credits} credits.");
        foreach (var t in result.Traits) Console.WriteLine($"{t.Key}: {t.Base:0.00} -> {t.AtRank(result.Rank):0.00}");
        return 0;
    }
}
