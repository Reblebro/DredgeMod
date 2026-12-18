using System;
using System.Globalization;
using System.Numerics;
using DrownedLedger;

internal static class MarketTrial
{
    private static readonly DlcGate Gate = DlcGate.Check(_ => EntitlementStatus.Owned);
    private static void FillPier(LastLight t) { t.FishNetmakersPier(); t.FishNetmakersPier(); }
    private static LastLight RichFixture(string sales, string rank = "0")
    {
        var s = LastLight.Start(Gate).Export();
        s.LifetimeSales = sales;
        s.Credits = (BigInteger.Parse(sales, CultureInfo.InvariantCulture) + 120).ToString(CultureInfo.InvariantCulture);
        s.OrderCount = rank;
        return LastLight.Restore(Gate, s);
    }
    internal static void Verify(Action<bool, string> demand)
    {
        var t = LastLight.Start(Gate);
        demand(t.HoldCapacity == 7 && !t.BuyShipPart(ShipPart.Hold) && !t.DeepFish(DeepCatch.LanternSkate), "A new boat starts with small gear and no premium catch");
        FillPier(t);
        demand(t.GetMarketOrder(MarketBuyer.QuayKitchen).Count == 2 && t.FillMarketOrder(MarketBuyer.QuayKitchen) == 215, "First useful upgrade can be earned entirely on the safe pier");
        demand(t.FillMarketOrder(MarketBuyer.QuayKitchen) == 0 && t.OrdersCompleted == 1, "No duplicate cash-out or promotion when cargo is gone");
        demand(t.BuyShipPart(ShipPart.Hold) && t.HoldCapacity == 10 && t.Credits == 155, "Credits buy actual extra cargo space");
        t.Rest(); FillPier(t);
        demand(t.FillMarketOrder(MarketBuyer.QuayKitchen) == 290 && t.BuyShipPart(ShipPart.Tackle), "The next payout can buy a deeper reel");
        t.Sail(Water.BellmouthEdge);
        demand(t.DeepFish(DeepCatch.LanternSkate) && t.DeepFish(DeepCatch.LanternSkate) &&
            !t.DeepFish(DeepCatch.LanternSkate) && !t.DeepFish(DeepCatch.GlassbackCod) && t.OccupiedSlots == 6, "Fishing stocks deplete and tackle actually restricts depth");
        t.Sail(Water.Harbor);
        var loaded = LastLight.Restore(Gate, t.Export());
        var dockOrder = loaded.GetMarketOrder(MarketBuyer.BellmouthCollector);
        demand(dockOrder.Ready && dockOrder.Catch == "lantern skate" && dockOrder.Payout == 1515, "Deep buyer values eligible catch and current rank");
        demand(loaded.FillMarketOrder(MarketBuyer.BellmouthCollector) == 1515 && loaded.OccupiedSlots == 0, "Rare buyer consumes catch and updates credits");
        var after = LastLight.Restore(Gate, loaded.Export());
        demand(after.OrdersCompleted == 3 && after.Credits == 1650 && after.HoldTier == 1 && after.TackleTier == 1, "Rank, spending, ship and balance round trip");
        demand(after.BuyShipPart(ShipPart.Tackle) && after.TackleTier == 2 && after.ShipyardPrice(ShipPart.Tackle) == null, "Next tackle fits once and is capped by authored tiers");
        after.SitAtLanternBench(720);
        after.Sail(Water.BellmouthEdge);
        demand(after.Daylight == "night" && after.DeepFish(DeepCatch.GlassbackCod), "Glassback cod uses the night-only bite");
        after.Sail(Water.Harbor);
        demand(after.SellCatch() == 620 && after.OccupiedSlots == 0 && after.SellCatch() == 0, "Regular buyer still works at every rank and sells deep fish exactly once");
        var corrupted = after.Export(); corrupted.Credits = (after.Credits + 1).ToString();
        try { LastLight.Restore(Gate, corrupted); throw new Exception("Invalid balance accepted"); }
        catch (FormatException) { demand(true, "Saved spending reconciles against earnings"); }
        corrupted = after.Export(); corrupted.DeepCargo = new[] { 0, int.MaxValue };
        try { LastLight.Restore(Gate, corrupted); throw new Exception("Oversized fish hold accepted"); }
        catch (FormatException) { demand(true, "Impossible item counts rejected before slot arithmetic"); }
        var legacy = LastLight.Start(Gate).Export();
        legacy.Version = 3;
        demand(LastLight.Restore(Gate, legacy).OrdersCompleted == 0, "Old harbor saves have default unupgraded gear");
        var late = RichFixture("1000000000000000000000000000000000000000000000000000000", "1000000000000");
        FillPier(late); late.Rest(); FillPier(late);
        var longRun = late.FillMarketOrder(MarketBuyer.QuayKitchen);
        demand(longRun > long.MaxValue && LastLight.Restore(Gate, late.Export()).Credits == late.Credits, "Long campaign payout stays exact beyond signed 64-bit");
        var regular = LastLight.Start(Gate); FillPier(regular);
        demand(regular.SellCatch() == 90 && regular.OrdersCompleted == 0, "Selling normally never obliges the player to do an order");
        var hold = RichFixture("7000");
        for (int i = 0; i < 3; i++) demand(hold.BuyShipPart(ShipPart.Hold), "Each authored cargo expansion can be bought");
        demand(hold.HoldCapacity == 18 && !hold.BuyShipPart(ShipPart.Hold), "Final hold is genuinely larger and does not take further payments");
        var sustained = LastLight.Start(Gate);
        BigInteger prior = 0;
        for (int order = 0; order < 32; order++)
        {
            int count = sustained.GetMarketOrder(MarketBuyer.QuayKitchen).Count;
            for (int cast = 0; cast < count; cast++)
            {
                if (!sustained.FishNetmakersPier()) { sustained.Rest(); sustained.FishNetmakersPier(); }
            }
            BigInteger price = sustained.FillMarketOrder(MarketBuyer.QuayKitchen);
            demand(price > prior && sustained.OrdersCompleted == order+1 && sustained.OccupiedSlots == 0, $"Never-reset harbor progression, order {order+1}");
            prior = price;
        }
    }

    internal static int Play()
    {
        var t = LastLight.Start(Gate);
        Console.WriteLine("LAST LIGHT · REELS & LEDGERS · terminal rehearsal (no game files)");
        Console.WriteLine("pier / grounds / bellmouth / home · sprat / brassfin / eel / skate / cod · sell / kitchen / collector · hold / tackle · rest / wait 30 / status / leave");
        while (true)
        {
            Console.Write($"[{t.Place} · {t.Minute % 1440 / 60:00}:{t.Minute % 60:00} · ${t.Credits} · hold {t.OccupiedSlots}/{t.HoldCapacity}] > ");
            var cmd = Console.ReadLine()?.Trim().ToLowerInvariant();
            if (cmd == null || cmd == "leave") return 0;
            try
            {
                if (cmd.StartsWith("wait ") && int.TryParse(cmd.Substring(5), out int minutes))
                { t.SitAtLanternBench(minutes); continue; }
                switch (cmd)
                {
                    case "pier": Console.WriteLine(t.FishNetmakersPier() ? "Wicksprat in the hold." : "No more room or the pier is fished out today."); break;
                    case "grounds": t.Sail(Water.FishingGround); break;
                    case "bellmouth": t.Sail(Water.BellmouthEdge); break;
                    case "home": t.Sail(Water.Harbor); break;
                    case "sprat": t.Fish(Catch.Wicksprat); break;
                    case "brassfin": t.Fish(Catch.Brassfin); break;
                    case "eel": t.Fish(Catch.WakeEel); break;
                    case "skate": Console.WriteLine(t.DeepFish(DeepCatch.LanternSkate) ? "Lantern skate in the hold." : "No bite: Bellmouth, deep tackle, room and stock required."); break;
                    case "cod": Console.WriteLine(t.DeepFish(DeepCatch.GlassbackCod) ? "Glassback cod in the hold." : "No bite: Bellmouth at night, tackle II, room and stock required."); break;
                    case "sell": Console.WriteLine($"Market paid ${t.SellCatch()}."); break;
                    case "kitchen": Fill(t, MarketBuyer.QuayKitchen); break;
                    case "collector": Fill(t, MarketBuyer.BellmouthCollector); break;
                    case "hold": Console.WriteLine(t.BuyShipPart(ShipPart.Hold) ? $"New hold: {t.HoldCapacity} slots." : "Hold upgrade unavailable or insufficient credits."); break;
                    case "tackle": Console.WriteLine(t.BuyShipPart(ShipPart.Tackle) ? $"New tackle tier: {t.TackleTier}." : "Tackle upgrade unavailable or insufficient credits."); break;
                    case "rest": t.Rest(); break;
                    case "status":
                        var q = t.GetMarketOrder(MarketBuyer.QuayKitchen);
                        var b = t.GetMarketOrder(MarketBuyer.BellmouthCollector);
                        Console.WriteLine($"Orders filled: {t.OrdersCompleted}; kitchen: {q.Count} {q.Catch} / ${q.Payout}; collector: {b.Count} {b.Catch} / ${b.Payout}.");
                        Console.WriteLine($"Next hold price: {t.ShipyardPrice(ShipPart.Hold)?.ToString() ?? "maxed"}; next tackle price: {t.ShipyardPrice(ShipPart.Tackle)?.ToString() ?? "maxed"}.");
                        break;
                    default: Console.WriteLine("Unknown action."); break;
                }
            }
            catch (InvalidOperationException ex) { Console.WriteLine(ex.Message); }
            catch (ArgumentOutOfRangeException) { Console.WriteLine("Wait between 1 and 720 minutes."); }
        }
    }

    private static void Fill(LastLight t, MarketBuyer buyer)
    {
        var order = t.GetMarketOrder(buyer);
        Console.WriteLine(order.Ready
            ? $"Order paid ${t.FillMarketOrder(buyer)}."
            : $"Buyer offers ${order.Payout} for {order.Count} {order.Catch}; catch is not ready.");
    }
}
