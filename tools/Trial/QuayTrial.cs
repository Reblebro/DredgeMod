using System;
using DrownedLedger;

internal static class QuayTrial
{
    private static readonly DlcGate gate = DlcGate.Check(_ => EntitlementStatus.Owned);
    internal static void Verify(Action<bool, string> demand)
    {
        var t = LastLight.Start(gate);
        var minute = t.Minute;
        demand(t.ViewQuay(QuaySpot.LanternBench).Light == SkyLight.Dawn, "Harbor opens at dawn");
        demand(t.BoathouseTea().Contains("No charge") && t.Minute == minute && t.Credits == 120, "Tea imposes no price, cooldown or clock");
        demand(t.TakeQuayPhoto(QuaySpot.LanternBench) && !t.TakeQuayPhoto(QuaySpot.LanternBench) && t.HarborPhotoCount == 1, "Album records each distinct light once");
        demand(t.CombSeaGlass().Contains("keepsake") && !t.CombSeaGlass().Contains("keepsake") && t.SeaGlassCount == 1, "Low tide loop and no duplicate keepsakes");
        t.SitAtLanternBench(120);
        demand(t.ViewQuay(QuaySpot.SeaGlassSteps).Light == SkyLight.Day && !t.ViewQuay(QuaySpot.SeaGlassSteps).LowTide && t.CombSeaGlass().Contains("underwater"), "Time of day and tide update independently");
        t.SitAtLanternBench(650);
        demand(t.ViewQuay(QuaySpot.LanternBench).Light == SkyLight.Sunset && t.TakeQuayPhoto(QuaySpot.LanternBench), "Sunset has another album entry");
        t.SitAtLanternBench(130);
        demand(t.ViewQuay(QuaySpot.Boathouse).Light == SkyLight.Night && t.BoathouseTea().Contains("rain"), "Night is distinct and relaxed");
        demand(t.FishNetmakersPier() && t.FishNetmakersPier() && !t.FishNetmakersPier(), "Sheltered rod fishing stays available at night with a bounded catch");
        var reload = LastLight.Restore(gate, t.Export());
        demand(reload.HarborPhotoCount == 2 && reload.SeaGlassCount == 1 && !reload.FishNetmakersPier() &&
            reload.SellCatch() == 90 && reload.Credits == 210, "Reload preserves keepsakes, catch and daily cap");
        reload.Rest();
        demand(reload.FishNetmakersPier(), "Next dawn replenishes the quay");
        reload.Sail(Water.FishingGround);
        try { reload.BoathouseTea(); throw new Exception("Harbor action usable offshore"); }
        catch (InvalidOperationException) { demand(true, "Quiet activities do not suppress danger elsewhere"); }
        t.SitAtLanternBench(250);
        demand(t.FishNetmakersPier(), "Pier limit advances with the clock, not a forced rest");
        var old = LastLight.Start(gate).Export(); old.Version = 2;
        demand(LastLight.Restore(gate, old).HarborPhotoCount == 0, "Version two snapshot remains readable");
        var bad = t.Export(); bad.PierCasts = 3;
        try { LastLight.Restore(gate, bad); throw new Exception("Impossible quay state accepted"); }
        catch (FormatException) { demand(true, "Malformed harbor state fails closed"); }

        var path = new SailContinuity(default, 1);
        for (int i = 1; i <= 25; i++) demand(path.Sample(new SeaPoint(i * 1.5, 0), 1 + i * .2, true), "Continuous step accepted");
        demand(path.HasUsableTrace && path.Distance == 37.5, "A moving trace has enough evidence to review");
        demand(!path.Sample(new SeaPoint(1000, 0), 6.2, true) && path.Failure == "position jump" && !path.HasUsableTrace, "Large relocation invalidates the trace");
        var still = new SailContinuity(default, 1);
        for (int i = 1; i <= 25; i++) still.Sample(default, 1 + i * .2, true);
        demand(!still.HasUsableTrace, "Stationary samples do not count as a crossing");
        demand(!still.Sample(default, 7, true) && still.Failure == "sample gap or duration limit", "Dropped samples invalidate the trace");
        var world = new SailContinuity(default, 1);
        demand(!world.Sample(default, 1.2, false) && world.Failure == "active world changed", "Active scene changes fail the current survey");
        var descent = new SailContinuity(default, 1);
        demand(!descent.Sample(default, 1.2, true, 30) && descent.Failure == "position jump",
            "Vertical relocation fails even with unchanged map position");
        var invalid = new SailContinuity(default, 1);
        demand(!invalid.Sample(new SeaPoint(double.NaN, 1), 1.2, true), "Nonfinite pose fails the survey");
    }

    internal static int Play()
    {
        var t = LastLight.Start(gate);
        var spot = QuaySpot.LanternBench;
        Console.WriteLine("LAST LIGHT · THE QUIET QUAY · offline rehearsal, no game save used");
        Console.WriteLine("1 bench · 2 pier · 3 steps · 4 boathouse · photo · tea · fish · glass · wait 30 · sell · album · leave");
        while (true)
        {
            var view = t.ViewQuay(spot);
            Console.WriteLine($"[{t.Minute % 1440 / 60:00}:{t.Minute % 60:00} · {view.Light} · {view.Name}] {view.Detail}");
            Console.Write("> ");
            var cmd = Console.ReadLine()?.Trim().ToLowerInvariant();
            if (cmd == null || cmd == "leave") return 0;
            if (cmd.StartsWith("wait ") && int.TryParse(cmd.Substring(5), out var minutes) && minutes >= 1 && minutes <= 720)
            { t.SitAtLanternBench(minutes); continue; }
            switch (cmd)
            {
                case "1": spot = QuaySpot.LanternBench; break;
                case "2": spot = QuaySpot.NetmakersPier; break;
                case "3": spot = QuaySpot.SeaGlassSteps; break;
                case "4": spot = QuaySpot.Boathouse; break;
                case "photo": Console.WriteLine(t.TakeQuayPhoto(spot) ? "Added a photograph to the harbor album." : "This view at this time of day is already in the album."); break;
                case "tea": Console.WriteLine(spot == QuaySpot.Boathouse ? t.BoathouseTea() : "Tea is at the boathouse (4)."); break;
                case "fish": Console.WriteLine(spot != QuaySpot.NetmakersPier ? "Try the pier (2)." : t.FishNetmakersPier() ? "One wicksprat in the hold." : "The pier is fished out for today, or your hold is full."); break;
                case "glass": Console.WriteLine(spot == QuaySpot.SeaGlassSteps ? t.CombSeaGlass() : "Try the steps (3)."); break;
                case "album": Console.WriteLine($"Photos {t.HarborPhotoCount}/16 · Keepsakes {t.SeaGlassCount}/4."); break;
                case "sell": Console.WriteLine($"Market paid ${t.SellCatch()}; balance ${t.Credits}."); break;
                default: Console.WriteLine("Try 1–4, photo, tea, fish, glass, wait 30, sell, album or leave."); break;
            }
        }
    }
}
