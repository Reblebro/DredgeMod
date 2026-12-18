using System;
using DrownedLedger;

internal static class ContractTrial
{
    private static LastLight Ready(long minute)
    {
        var gate = DlcGate.Check(_ => EntitlementStatus.Owned);
        var t = LastLight.Start(gate);
        t.Sail(Water.FishingGround);
        t.Fish(Catch.Wicksprat);
        t.Fish(Catch.Wicksprat);
        t.Fish(Catch.Brassfin);
        t.Sail(Water.Harbor);
        t.SellCatch();
        t.BuyWinch();
        var snapshot = t.Export();
        snapshot.Minute = minute;
        return LastLight.Restore(gate, snapshot);
    }
    private static TowReport Steer(LastLight t, Route route, params Helm[] helms)
    {
        t.Sail(Water.BellmouthEdge); t.HookRay(); t.ChoosePassage(route);
        TowReport result = t.Crossing.Value;
        foreach (var helm in helms)
        {
            result = t.RunTowLeg(helm);
            if (result.Outcome != TowOutcome.Underway) break;
        }
        return result;
    }
    public static void Verify(Action<bool, string> demand)
    {
        var day = Ready(600);
        var safe = Steer(day, Route.LeeOfTheReef, Helm.Ease, Helm.Ease, Helm.Ease);
        demand(safe.Outcome == TowOutcome.Delivered && safe.ReachedLegs == 3, "Lee can be steered to the actual mooring");
        demand(safe.ElapsedMinutes == 220 && day.PendingRayQuote == 2600, "Lee passage earns day rate");
        var opening = Ready(1000);
        opening.SelectTowContract(TowContract.NightPremium);
        var carefully = Steer(opening, Route.OpenWater, Helm.Ease, Helm.Ease, Helm.Steady);
        demand(carefully.Outcome == TowOutcome.Delivered && carefully.ReachedLegs == 3, "A mixed helm can use the open passage");
        demand(carefully.ElapsedMinutes < safe.ElapsedMinutes && carefully.PeakLoad > safe.PeakLoad, "Open water trades safety for time");
        demand(opening.PendingRayQuote == 6400 && opening.Contract == TowContract.Standard, "Night window locks premium and consumes the order");
        var gate = DlcGate.Check(_ => EntitlementStatus.Owned);
        var landed = LastLight.Restore(gate, opening.Export());
        demand(landed.SellRay() == 6400 && landed.Credits == 6408 && !landed.DeliveredTow, "Premium survives restart and is paid once");
        var claimed = LastLight.Restore(gate, landed.Export());
        try { claimed.SellRay(); throw new Exception("Duplicate sale"); } catch (InvalidOperationException) { demand(true, "Restart cannot mint a second payout from a redeemed snapshot"); }
        var late = Ready(600);
        late.SelectTowContract(TowContract.NightPremium);
        Steer(late, Route.LeeOfTheReef, Helm.Ease, Helm.Ease, Helm.Ease);
        demand(late.PendingRayQuote == 1300, "Wrong buying window only receives salvage");
        var dawnFast = Ready(1530);
        dawnFast.SelectTowContract(TowContract.NightPremium);
        Steer(dawnFast, Route.OpenWater, Helm.Ease, Helm.Ease, Helm.Steady);
        var dawnSlow = Ready(1530);
        dawnSlow.SelectTowContract(TowContract.NightPremium);
        Steer(dawnSlow, Route.LeeOfTheReef, Helm.Ease, Helm.Ease, Helm.Ease);
        demand(dawnFast.PendingRayQuote == 6400 && dawnSlow.PendingRayQuote == 1300,
            "Same departure: open route can beat dawn when sheltered route misses it");
        foreach (long departure in new long[] { 600, 1000, 1530, 1770 })
        foreach (Route route in Enum.GetValues(typeof(Route)))
        foreach (Helm firstHelm in Enum.GetValues(typeof(Helm)))
        foreach (Helm secondHelm in Enum.GetValues(typeof(Helm)))
        foreach (Helm thirdHelm in Enum.GetValues(typeof(Helm)))
        {
            var trip = Ready(departure);
            var result = Steer(trip, route, firstHelm, secondHelm, thirdHelm);
            bool landedInHarbor = result.Outcome == TowOutcome.Delivered;
            bool coherent = landedInHarbor
                ? trip.Place == Water.Harbor && result.ReachedLegs == 3 && trip.PendingRayQuote > 0
                : result.Outcome == TowOutcome.Parted && trip.Place == Water.BellmouthEdge &&
                  result.ReachedLegs < 3 && trip.PendingRayQuote == 0;
            demand(coherent && !trip.Towing && trip.Credits == 8 && result.ElapsedMinutes > 0,
                $"Coherent terminal state for {departure}/{route}/{firstHelm}/{secondHelm}/{thirdHelm}");
        }
        var broken = Ready(1000);
        broken.SelectTowContract(TowContract.NightPremium);
        var failure = Steer(broken, Route.OpenWater, Helm.GunIt, Helm.GunIt, Helm.GunIt);
        demand(failure.Outcome == TowOutcome.Parted && failure.ElapsedMinutes > 0 && failure.ReachedLegs < 3, "Overload parts the explicitly tracked physical line");
        demand(broken.Place == Water.BellmouthEdge && !broken.Towing && broken.PendingRayQuote == 0, "Loss leaves freedom to retry or sail home");
        broken.Sail(Water.Harbor);
        demand(broken.Credits == 8 && broken.Contract == TowContract.NightPremium, "Failure does not mint money or require a re-order");
        var cut = Ready(1000);
        var first = Steer(cut, Route.LeeOfTheReef, Helm.Ease);
        demand(first.ReachedLegs == 1 && first.Outcome == TowOutcome.Underway && cut.Towing, "Throttle opportunity after leg one");
        cut.CutLine();
        demand(cut.Crossing.Value.Outcome == TowOutcome.Cut && !cut.Towing && cut.PendingRayQuote == 0, "Cut after first leg without reward");
        cut.HookRay();
        demand(cut.Crossing == null, "A fresh catch is not the prior crossing");
        var v1 = day.Export(); v1.Version = 1; v1.PendingRayQuote = 0;
        demand(LastLight.Restore(gate, v1).SellRay() == 2600, "Version one mooring migrated without changing its original payout");
        var bad = day.Export(); bad.PendingRayQuote = 6401;
        try { LastLight.Restore(gate, bad); throw new Exception("Invalid quote accepted"); } catch (FormatException) { demand(true, "Unauthored quote refused"); }
    }
    public static int Play()
    {
        Console.WriteLine("BELLMOUTH CHARTER · offline Last Light rehearsal; no DREDGE installation or save used.");
        var t = Ready(1000);
        Console.Write("Buyer: [S]tandard or [N]ight premium ($6,400 on clean night delivery; otherwise $1,300)? ");
        var buyer = Console.ReadLine()?.Trim().ToLowerInvariant();
        if (buyer != "s" && buyer != "n") return buyer == null ? 0 : 2;
        if (buyer == "n") t.SelectTowContract(TowContract.NightPremium);
        Console.Write("Passage: [L]ee or [O]pen water? ");
        var passage = Console.ReadLine()?.Trim().ToLowerInvariant();
        if (passage != "l" && passage != "o") return passage == null ? 0 : 2;
        t.Sail(Water.BellmouthEdge); t.HookRay();
        t.ChoosePassage(passage == "l" ? Route.LeeOfTheReef : Route.OpenWater);
        while (t.Towing)
        {
            var here = t.Crossing.Value;
            Console.Write($"Leg {here.ReachedLegs + 1}/3, {t.Daylight}, peak load {here.PeakLoad:F1}. [E]ase, [S]teady, [G]un it or [C]ut? ");
            var input = Console.ReadLine()?.Trim().ToLowerInvariant();
            if (input == "c" || input == null) { t.CutLine(); Console.WriteLine("Tow cut. No sale."); break; }
            if (input != "e" && input != "s" && input != "g") continue;
            var end = t.RunTowLeg(input == "e" ? Helm.Ease : input == "s" ? Helm.Steady : Helm.GunIt);
            Console.WriteLine($"{end.Outcome}; {end.ElapsedMinutes} min elapsed; peak load {end.PeakLoad:F1}; peak strain {end.PeakStrain:P0}.");
        }
        if (t.DeliveredTow) Console.WriteLine($"Last Light paid ${t.SellRay()}; new balance ${t.Credits}.");
        return 0;
    }
}
