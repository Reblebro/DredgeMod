using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Numerics;

namespace DrownedLedger;

public enum PartGrowth { Locked, HigherIsBetter, LowerIsBetter }

public readonly struct PartTrait
{
    public string Key { get; }
    public decimal Base { get; }
    public PartGrowth Growth { get; }
    public PartTrait(string key, decimal basis, PartGrowth growth)
    {
        if (string.IsNullOrWhiteSpace(key) || basis < -1000000m || basis > 1000000m ||
            !Enum.IsDefined(typeof(PartGrowth), growth) || (growth != PartGrowth.Locked && basis <= 0))
            throw new ArgumentException("Invalid trait. Only positive, explicitly ranked stats can grow.");
        Key = key; Base = basis; Growth = growth;
    }
    public decimal AtRank(int rank)
    {
        if (rank < 0) throw new ArgumentOutOfRangeException(nameof(rank));
        decimal scale = 1m + .6m * rank / (rank + 6m);
        return Growth == PartGrowth.HigherIsBetter ? Base * scale :
            Growth == PartGrowth.LowerIsBetter ? Base / scale : Base;
    }
}

public sealed class MergePart
{
    public string Id { get; }
    public string Slot { get; }
    public string Model { get; }
    public string Fit { get; } // Canonical adapter signature: shape, tier, permitted zones/slot and special behavior.
    public int Rank { get; }
    public bool Fitted { get; }
    public IReadOnlyList<PartTrait> Traits { get; }
    public MergePart(string id, string slot, string model, string fit, int rank, bool fitted, IEnumerable<PartTrait> traits)
    {
        if (new[]{id,slot,model,fit}.Any(string.IsNullOrWhiteSpace) || rank < 0)
            throw new ArgumentException("A part needs its identity, compatibility and rank.");
        var ordered = traits.OrderBy(t => t.Key, StringComparer.Ordinal).ToArray();
        if (ordered.Length == 0 || ordered.Any(t => string.IsNullOrWhiteSpace(t.Key)) ||
            ordered.Select(t => t.Key).Distinct(StringComparer.Ordinal).Count() != ordered.Length)
            throw new ArgumentException("Each trait needs one distinct key.");
        Id = id; Slot = slot; Model = model; Fit = fit; Rank = rank; Fitted = fitted;
        Traits = new ReadOnlyCollection<PartTrait>(ordered);
    }
    public bool Compatible(MergePart donor) =>
        donor != null && Slot == donor.Slot && Model == donor.Model && Fit == donor.Fit &&
        Rank == donor.Rank && Traits.Count == donor.Traits.Count &&
        Traits.Zip(donor.Traits, (a,b) => a.Key == b.Key && a.Base == b.Base && a.Growth == b.Growth).All(same => same);
    internal MergePart NextRank() => new MergePart(Id, Slot, Model, Fit, checked(Rank + 1), false, Traits);
}

// Owns an isolated workshop ledger. Runtime callers must adapt the actual
// shipyard inventory and transact separately; this code never writes a save.
public sealed class MergeWorkshop
{
    private readonly Dictionary<string, MergePart> parts;
    public BigInteger Credits { get; private set; }
    public int SpareCount => parts.Count;
    public MergeWorkshop(BigInteger credits, IEnumerable<MergePart> inventory)
    {
        if (credits < 0) throw new ArgumentOutOfRangeException(nameof(credits));
        Credits = credits;
        parts = inventory.ToDictionary(part => part.Id, StringComparer.Ordinal);
    }
    public static BigInteger Cost(int rank)
    {
        if (rank < 0) throw new ArgumentOutOfRangeException(nameof(rank));
        BigInteger t = new BigInteger(rank) + 1;
        return 60 * t * t;
    }
    public bool TryMerge(string primary, string donor, out MergePart result, out string reason)
    {
        result = null;
        if (string.IsNullOrWhiteSpace(primary) || string.IsNullOrWhiteSpace(donor) || primary == donor ||
            !parts.TryGetValue(primary, out var p) || !parts.TryGetValue(donor, out var d))
        { reason = "Choose two distinct parts you own."; return false; }
        if (p.Fitted || d.Fitted) { reason = "Unfit both parts before merging."; return false; }
        if (!p.Compatible(d)) { reason = "Use matching models, fit, traits and ranks."; return false; }
        if (p.Rank == int.MaxValue) { reason = "Rank cannot be represented safely."; return false; }
        if (!p.Traits.Any(t => t.Growth != PartGrowth.Locked))
        { reason = "This model has no upgradeable traits yet."; return false; }
        var price = Cost(p.Rank);
        if (Credits < price) { reason = $"Need {price} credits."; return false; }

        var upgraded = p.NextRank();
        var remaining = Credits - price;
        parts[primary] = upgraded;
        parts.Remove(donor);
        Credits = remaining;
        reason = "";
        result = upgraded;
        return true;
    }
}
