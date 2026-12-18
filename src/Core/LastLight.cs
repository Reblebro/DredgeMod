using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Linq;

namespace DrownedLedger;

public enum Dlc { BlackstoneKey, PaleReach, IronRig }
public enum EntitlementStatus { Unknown, NotOwned, Owned }
public enum Water { Harbor, FishingGround, BellmouthEdge }
public enum Helm { Ease, Steady, GunIt }
public enum Route { LeeOfTheReef, OpenWater }
public enum Catch { Wicksprat, Brassfin, WakeEel }
public enum StepResult { Docked, ArrivedWithTow, LineParted }

public sealed class DlcGate
{
    private readonly Dlc[] missing;
    private DlcGate(Dlc[] missing) { this.missing = missing; }
    public bool Open => missing.Length == 0;
    public string Reason => Open ? "All gameplay DLC verified." : "Required DLC not verified: " + string.Join(", ", missing);
    public static DlcGate Check(Func<Dlc, EntitlementStatus> probe)
    {
        if (probe == null) throw new ArgumentNullException(nameof(probe));
        var missing = new List<Dlc>();
        foreach (Dlc dlc in Enum.GetValues(typeof(Dlc)))
        {
            EntitlementStatus status;
            try { status = probe(dlc); }
            catch (Exception) { status = EntitlementStatus.Unknown; } // Store unavailable is not evidence of ownership.
            if (status != EntitlementStatus.Owned) missing.Add(dlc);
        }
        return new DlcGate(missing.ToArray());
    }
}

public sealed class LastLight
{
    private static readonly int[] SaleCredits = { 45, 58, 72 };
    private static readonly int[] SlotCost = { 1, 2, 2 };
    private readonly int[] cargo = new int[3];
    private readonly int[] remaining = { 3, 2, 2 };
    public const int WinchPrice = 260, HoldSlots = 7, ChartedTrialVersion = 1;
    public Water Place { get; private set; } = Water.Harbor;
    public long Minute { get; private set; } = 360;
    public BigInteger Credits { get; private set; } = 120;
    public BigInteger LifetimeSales { get; private set; }
    public bool Winch { get; private set; }
    public bool Towing { get; private set; }
    public bool DeliveredTow { get; private set; }
    public bool CanHookRay => Winch && Place == Water.BellmouthEdge && !Towing && !DeliveredTow;
    public int OccupiedSlots => Enumerable.Range(0, cargo.Length).Sum(i => cargo[i] * SlotCost[i]);
    public string Daylight => Minute % 1440 >= 360 && Minute % 1440 < 1140 ? "daylight" : "night";

    private LastLight() {}
    public static LastLight Start(DlcGate gate) { DemandGate(gate); return new LastLight(); }
    private static void DemandGate(DlcGate gate)
    {
        if (gate == null || !gate.Open) throw new InvalidOperationException(gate?.Reason ?? "No DLC evidence.");
    }
    private void DockOnly() { if (Place != Water.Harbor) throw new InvalidOperationException("Dock at Last Light first."); }
    private long Future(int minutes) => checked(Minute + minutes);

    public void Sail(Water target)
    {
        if (!Enum.IsDefined(typeof(Water), target) || target == Place || Towing)
            throw new InvalidOperationException("Invalid passage or a tow is attached.");
        int journey = target == Water.BellmouthEdge || Place == Water.BellmouthEdge ? 105 : 55;
        long arrival = Future(journey);
        Place = target;
        Minute = arrival;
    }

    public void Fish(Catch fish)
    {
        if (Place != Water.FishingGround || Towing || !Enum.IsDefined(typeof(Catch), fish))
            throw new InvalidOperationException("This catch is not available here.");
        int i = (int)fish;
        if (remaining[i] <= 0) throw new InvalidOperationException("This shoal is depleted.");
        bool night = Daylight == "night";
        if (fish == Catch.WakeEel && !night) throw new InvalidOperationException("Wake eel only bites at night.");
        if (OccupiedSlots + SlotCost[i] > HoldSlots) throw new InvalidOperationException("Not enough hold space.");
        long time = Future(30);
        remaining[i]--;
        cargo[i]++;
        Minute = time;
    }

    public BigInteger SellCatch()
    {
        DockOnly();
        BigInteger amount = Enumerable.Range(0, cargo.Length).Sum(i => cargo[i] * SaleCredits[i]);
        Array.Clear(cargo, 0, cargo.Length);
        Credit(amount);
        return amount;
    }

    private void Credit(BigInteger amount) { Credits += amount; LifetimeSales += amount; }

    public void BuyWinch()
    {
        DockOnly();
        if (Winch || Credits < WinchPrice) throw new InvalidOperationException("Winch unavailable or insufficient funds.");
        Credits -= WinchPrice;
        Winch = true;
    }

    public void Rest()
    {
        DockOnly();
        if (DeliveredTow) throw new InvalidOperationException("Claim your moored catch before resting.");
        Minute = checked((Minute / 1440 + 1) * 1440 + 360);
        remaining[0] = 3; remaining[1] = 2; remaining[2] = 2;
    }

    public void HookRay()
    {
        if (!CanHookRay) throw new InvalidOperationException("Fit a winch and reach Bellmouth Edge first.");
        Towing = true;
    }

    public void CutLine()
    {
        if (!Towing) throw new InvalidOperationException("No tow to cut loose.");
        Towing = false;
    }

    public static int Tension(Route route, Helm helm, bool night)
    {
        if (!Enum.IsDefined(typeof(Route), route) || !Enum.IsDefined(typeof(Helm), helm))
            throw new ArgumentOutOfRangeException(nameof(route));
        int sea = route == Route.OpenWater ? 45 : 20;
        int throttle = helm == Helm.GunIt ? 65 : helm == Helm.Steady ? 30 : 12;
        return sea + throttle + (night ? 15 : 0);
    }

    public StepResult TowHome(Route route, Helm helm)
    {
        if (Place != Water.BellmouthEdge || !Towing) throw new InvalidOperationException("No tow is underway.");
        bool lost = Tension(route, helm, Daylight == "night") > 100;
        long arrival = Future((route == Route.LeeOfTheReef ? 160 : 100) +
            (helm == Helm.Ease ? 60 : helm == Helm.Steady ? 15 : 0));
        Towing = false;
        DeliveredTow = !lost;
        Place = Water.Harbor;
        Minute = arrival;
        return lost ? StepResult.LineParted : StepResult.ArrivedWithTow;
    }

    public BigInteger SellRay()
    {
        DockOnly();
        if (!DeliveredTow) throw new InvalidOperationException("No ray is moored for sale.");
        DeliveredTow = false;
        BigInteger amount = Daylight == "night" ? 1800 : 2600;
        Credit(amount);
        return amount;
    }

    public Snapshot Export()
    {
        DockOnly(); // Never restore into an unverified open-water tow.
        return new Snapshot {
            Version = ChartedTrialVersion, Minute = Minute, Credits = Credits.ToString(CultureInfo.InvariantCulture),
            LifetimeSales = LifetimeSales.ToString(CultureInfo.InvariantCulture),
            Winch = Winch, DeliveredTow = DeliveredTow, Cargo = (int[])cargo.Clone(), Stock = (int[])remaining.Clone()
        };
    }

    public static LastLight Restore(DlcGate gate, Snapshot s)
    {
        DemandGate(gate);
        if (s == null || s.Version != ChartedTrialVersion || s.Minute < 360 || s.Minute > long.MaxValue - 2880 ||
            !BigInteger.TryParse(s.Credits, NumberStyles.None, CultureInfo.InvariantCulture, out var money) ||
            !BigInteger.TryParse(s.LifetimeSales, NumberStyles.None, CultureInfo.InvariantCulture, out var sales) ||
            money != 120 + sales - (s.Winch ? WinchPrice : 0) || (s.DeliveredTow && !s.Winch) ||
            s.Cargo == null || s.Cargo.Length != 3 || s.Stock == null || s.Stock.Length != 3 ||
            s.Cargo.Any(n => n < 0 || n > HoldSlots) || s.Stock[0] < 0 || s.Stock[0] > 3 ||
            s.Stock.Skip(1).Any(n => n < 0 || n > 2))
            throw new FormatException("Invalid or incompatible Last Light snapshot.");
        var t = new LastLight { Minute = s.Minute, Credits = money, LifetimeSales = sales, Winch = s.Winch, DeliveredTow = s.DeliveredTow };
        Array.Copy(s.Cargo, t.cargo, 3);
        Array.Copy(s.Stock, t.remaining, 3);
        if (t.OccupiedSlots > HoldSlots || money < 0) throw new FormatException("Invalid cargo or credits.");
        return t;
    }
}

public sealed class Snapshot
{
    public int Version { get; set; }
    public long Minute { get; set; }
    public string Credits { get; set; } = "";
    public string LifetimeSales { get; set; } = "";
    public bool Winch { get; set; }
    public bool DeliveredTow { get; set; }
    public int[] Cargo { get; set; } = Array.Empty<int>();
    public int[] Stock { get; set; } = Array.Empty<int>();
}
