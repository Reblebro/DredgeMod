using System;
using System.Globalization;
using System.Linq;
using System.Numerics;

namespace DrownedLedger;

public enum ShipPart { Hold, Tackle }
public enum DeepCatch { LanternSkate, GlassbackCod }
public enum MarketBuyer { QuayKitchen, BellmouthCollector }

public readonly struct DockOrder
{
    public string Catch { get; }
    public int Count { get; }
    public BigInteger Payout { get; }
    public bool Ready { get; }
    internal DockOrder(string fish, int count, BigInteger payout, bool ready)
    { Catch = fish; Count = count; Payout = payout; Ready = ready; }
}

public sealed partial class LastLight
{
    private static readonly int[] HoldTiers = { HoldSlots, 10, 13, 18 };
    private static readonly int[] HoldPrices = { 180, 620, 1800 };
    private static readonly int[] TacklePrices = { 310, 980 };
    private static readonly int[] DeepSizes = { 3, 4 };
    private static readonly int[] DeepValues = { 270, 620 };
    private readonly int[] deepCargo = new int[2];
    private readonly int[] deepCaught = new int[2];
    private long deepDay = -1;
    private int holdTier, tackleTier;
    private BigInteger ordersCompleted;
    public int HoldCapacity => HoldTiers[holdTier];
    public int HoldTier => holdTier;
    public int TackleTier => tackleTier;
    public BigInteger OrdersCompleted => ordersCompleted;
    private int DeepSlots => deepCargo[0] * DeepSizes[0] + deepCargo[1] * DeepSizes[1];
    private int DeepSaleValue => deepCargo[0] * DeepValues[0] + deepCargo[1] * DeepValues[1];

    // A number the player previews can never silently change inside BuyShipPart.
    public int? ShipyardPrice(ShipPart part)
    {
        if (!Enum.IsDefined(typeof(ShipPart), part)) throw new ArgumentOutOfRangeException(nameof(part));
        var prices = part == ShipPart.Hold ? HoldPrices : TacklePrices;
        int tier = part == ShipPart.Hold ? holdTier : tackleTier;
        return tier < prices.Length ? prices[tier] : (int?)null;
    }
    public bool BuyShipPart(ShipPart part)
    {
        DockOnly();
        int? price = ShipyardPrice(part);
        if (!price.HasValue || Credits < price.Value) return false;
        Credits -= price.Value;
        if (part == ShipPart.Hold) holdTier++; else tackleTier++;
        return true;
    }

    public bool DeepFish(DeepCatch fish)
    {
        if (!Enum.IsDefined(typeof(DeepCatch), fish)) throw new ArgumentOutOfRangeException(nameof(fish));
        int i = (int)fish;
        var day = Minute / 1440;
        if (Place != Water.BellmouthEdge || Towing || tackleTier <= i ||
            OccupiedSlots + DeepSizes[i] > HoldCapacity || (i == 1 && Daylight != "night"))
            return false;
        if (day == deepDay && deepCaught[i] >= 2) return false;
        long time = Future(i == 0 ? 40 : 55);
        if (deepDay != day) { deepDay = day; Array.Clear(deepCaught, 0, deepCaught.Length); }
        deepCaught[i]++;
        deepCargo[i]++;
        Minute = time;
        return true;
    }

    public DockOrder GetMarketOrder(MarketBuyer buyer)
    {
        DockOnly();
        if (!Enum.IsDefined(typeof(MarketBuyer), buyer)) throw new ArgumentOutOfRangeException(nameof(buyer));
        BigInteger rank = ordersCompleted + 1;
        // The order is optional. Capacity is bounded for a real hold but market
        // earnings and rank use arbitrary precision; no reset or prestige layer.
        BigInteger premium = 100 + 25 * rank * rank;
        if (buyer == MarketBuyer.QuayKitchen)
        {
            int count = ordersCompleted < 4 ? 2 : ordersCompleted < 12 ? 3 : 4;
            return new DockOrder("wicksprat", count, count * SaleCredits[0] + premium, cargo[0] >= count);
        }
        else
        {
            int species = ordersCompleted.IsEven ? 0 : 1;
            string fish = species == 0 ? "lantern skate" : "glassback cod";
            return new DockOrder(fish, 2, 2 * DeepValues[species] + 3 * premium, deepCargo[species] >= 2);
        }
    }

    public BigInteger FillMarketOrder(MarketBuyer buyer)
    {
        var order = GetMarketOrder(buyer);
        if (!order.Ready) return BigInteger.Zero;
        if (buyer == MarketBuyer.QuayKitchen) cargo[0] -= order.Count;
        else deepCargo[ordersCompleted.IsEven ? 0 : 1] -= order.Count;
        ordersCompleted += 1;
        Credit(order.Payout);
        return order.Payout;
    }

    private static bool ValidShip(Snapshot s, out BigInteger orders)
    {
        orders = default;
        if (s.HoldTier < 0 || s.HoldTier >= HoldTiers.Length ||
            s.TackleTier < 0 || s.TackleTier > TacklePrices.Length || s.OrderCount == null ||
            !BigInteger.TryParse(s.OrderCount, NumberStyles.None, CultureInfo.InvariantCulture, out orders) ||
            s.DeepCargo == null || s.DeepCargo.Length != 2 || s.DeepCaught == null || s.DeepCaught.Length != 2 ||
            s.DeepCargo.Any(n => n < 0 || n > HoldTiers[HoldTiers.Length - 1]) ||
            s.DeepCaught.Any(n => n < 0 || n > 2) ||
            (s.TackleTier == 0 && (s.DeepCargo[0] != 0 || s.DeepCaught[0] != 0 || s.DeepDay != -1)) ||
            (s.TackleTier < 2 && (s.DeepCargo[1] != 0 || s.DeepCaught[1] != 0)) ||
            s.DeepDay < -1 || s.DeepDay > s.Minute / 1440 ||
            (s.DeepDay == -1 && (s.DeepCaught[0] != 0 || s.DeepCaught[1] != 0 || s.DeepCargo[0] != 0 || s.DeepCargo[1] != 0)))
            return false;
        return s.Version >= 4 || (s.HoldTier == 0 && s.TackleTier == 0 && orders.IsZero);
    }

    private static int ShipSpent(Snapshot s) =>
        HoldPrices.Take(s.HoldTier).Sum() + TacklePrices.Take(s.TackleTier).Sum();
}
