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

public sealed partial class LastLight
{
    private static readonly int[] SaleCredits = { 45, 58, 72 };
    private static readonly int[] SlotCost = { 1, 2, 2 };
    private readonly int[] cargo = new int[3];
    private readonly int[] remaining = { 3, 2, 2 };
    public const int WinchPrice = 260, HoldSlots = 7, ChartedTrialVersion = 4;
    public Water Place { get; private set; } = Water.Harbor;
    public long Minute { get; private set; } = 360;
    public BigInteger Credits { get; private set; } = 120;
    public BigInteger LifetimeSales { get; private set; }
    public bool Winch { get; private set; }
    private RayVoyage voyage;
    private int rayQuote;
    public TowContract Contract { get; private set; }
    public bool Towing { get; private set; }
    public bool DeliveredTow => rayQuote > 0;
    public TowReport? Crossing => voyage?.Report;
    public int PendingRayQuote => rayQuote;
    public bool CanHookRay => Winch && Place == Water.BellmouthEdge && !Towing && !DeliveredTow;
    public int OccupiedSlots => Enumerable.Range(0, cargo.Length).Sum(i => cargo[i] * SlotCost[i]) + DeepSlots;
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
        if (OccupiedSlots + SlotCost[i] > HoldCapacity) throw new InvalidOperationException("Not enough hold space.");
        long time = Future(30);
        remaining[i]--;
        cargo[i]++;
        Minute = time;
    }

    public BigInteger SellCatch()
    {
        DockOnly();
        BigInteger amount = Enumerable.Range(0, cargo.Length).Sum(i => cargo[i] * SaleCredits[i]) + DeepSaleValue;
        Array.Clear(cargo, 0, cargo.Length);
        Array.Clear(deepCargo, 0, deepCargo.Length);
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
        voyage = null;
        Towing = true;
    }

    public void SelectTowContract(TowContract contract)
    {
        DockOnly();
        if (!Winch || DeliveredTow || !Enum.IsDefined(typeof(TowContract), contract))
            throw new InvalidOperationException("Choose a valid contract with an empty mooring and a fitted winch.");
        Contract = contract;
    }

    public void ChoosePassage(Route route)
    {
        if (!Towing || voyage != null) throw new InvalidOperationException("Hook a ray and choose one route.");
        voyage = new RayVoyage(route);
    }

    public void CutLine()
    {
        if (!Towing) throw new InvalidOperationException("No tow to cut loose.");
        voyage?.Cut();
        Towing = false;
    }

    public TowReport RunTowLeg(Helm helm)
    {
        if (!Towing || voyage == null) throw new InvalidOperationException("Choose a passage first.");
        // Check the upper bound before modifying the line or advancing the clock.
        _ = Future(RayVoyage.LegMinutes(voyage.Route, helm, voyage.Report.ReachedLegs));
        var before = voyage.Report.ElapsedMinutes;
        var report = voyage.Advance(helm, Daylight == "night");
        Minute += report.ElapsedMinutes - before;
        if (report.Outcome == TowOutcome.Underway) return report;
        Towing = false;
        if (report.Outcome == TowOutcome.Delivered)
        {
            Place = Water.Harbor;
            rayQuote = voyage.Quote(Daylight == "night", Contract);
            Contract = TowContract.Standard;
        }
        return report;
    }

    // Retain the original scripted entry point, now backed by the same line.
    public StepResult TowHome(Route route, Helm helm)
    {
        _ = RayVoyage.LegMinutes(route, helm, 0);
        _ = Future(400);
        ChoosePassage(route);
        TowReport last;
        do { last = RunTowLeg(helm); } while (last.Outcome == TowOutcome.Underway);
        if (last.Outcome == TowOutcome.Delivered) return StepResult.ArrivedWithTow;
        Sail(Water.Harbor);
        return StepResult.LineParted;
    }

    public BigInteger SellRay()
    {
        DockOnly();
        if (!DeliveredTow) throw new InvalidOperationException("No ray is moored for sale.");
        BigInteger amount = rayQuote;
        rayQuote = 0;
        Credit(amount);
        return amount;
    }

    public Snapshot Export()
    {
        DockOnly(); // Never restore into an unverified open-water tow.
        return new Snapshot {
            Version = ChartedTrialVersion, Minute = Minute, Credits = Credits.ToString(CultureInfo.InvariantCulture),
            LifetimeSales = LifetimeSales.ToString(CultureInfo.InvariantCulture),
            Winch = Winch, DeliveredTow = DeliveredTow, PendingRayQuote = rayQuote, Contract = Contract, HarborPhotos = harborPhotos, SeaGlass = seaGlass,
            PierDay = pierDay, PierCasts = pierCasts, HoldTier = holdTier, TackleTier = tackleTier,
            OrderCount = ordersCompleted.ToString(CultureInfo.InvariantCulture), DeepDay = deepDay,
            DeepCargo = (int[])deepCargo.Clone(), DeepCaught = (int[])deepCaught.Clone(), Cargo = (int[])cargo.Clone(), Stock = (int[])remaining.Clone()
        };
    }

    // The buyer locks the quote on arrival, even if the captain sails again before cashing out.
    private static bool ValidQuote(int value) =>
        value == 0 || value == 1200 || value == 1300 || value == 1500 || value == 1800 ||
        value == 2000 || value == 2300 || value == 2600 || value == 6400;

    public static LastLight Restore(DlcGate gate, Snapshot s)
    {
        DemandGate(gate);
        if (s == null || (s.Version < 1 || s.Version > ChartedTrialVersion) || s.Minute < 360 || s.Minute > long.MaxValue - 2880 ||
            !BigInteger.TryParse(s.Credits, NumberStyles.None, CultureInfo.InvariantCulture, out var money) ||
            !BigInteger.TryParse(s.LifetimeSales, NumberStyles.None, CultureInfo.InvariantCulture, out var sales) ||
            !ValidShip(s, out var orders) || orders > sales / 125 ||
            money != 120 + sales - (s.Winch ? WinchPrice : 0) - ShipSpent(s) || (s.DeliveredTow && !s.Winch) ||
            !Enum.IsDefined(typeof(TowContract), s.Contract) ||
            (!s.Winch && s.Contract != TowContract.Standard) ||
            (s.Version == 1 && (s.PendingRayQuote != 0 || s.Contract != TowContract.Standard)) ||
            (s.Version >= 2 &&
                (s.DeliveredTow != (s.PendingRayQuote > 0) ||
                 (s.DeliveredTow && s.Contract != TowContract.Standard) ||
                 !ValidQuote(s.PendingRayQuote))) ||
            !ValidHarbor(s) ||
            s.Cargo == null || s.Cargo.Length != 3 || s.Stock == null || s.Stock.Length != 3 ||
            s.Cargo.Any(n => n < 0 || n > HoldTiers[s.HoldTier]) || s.Stock[0] < 0 || s.Stock[0] > 3 ||
            s.Stock.Skip(1).Any(n => n < 0 || n > 2))
            throw new FormatException("Invalid or incompatible Last Light snapshot.");
        var t = new LastLight { Minute = s.Minute, Credits = money, LifetimeSales = sales, Winch = s.Winch, Contract = s.Contract,
            harborPhotos = s.HarborPhotos, seaGlass = s.SeaGlass, pierDay = s.PierDay, pierCasts = s.PierCasts,
            holdTier = s.HoldTier, tackleTier = s.TackleTier, ordersCompleted = orders, deepDay = s.DeepDay };
        t.rayQuote = s.Version == 1 && s.DeliveredTow ? (t.Daylight == "night" ? 1800 : 2600) : s.PendingRayQuote;
        Array.Copy(s.Cargo, t.cargo, 3);
        Array.Copy(s.Stock, t.remaining, 3);
        Array.Copy(s.DeepCargo, t.deepCargo, 2);
        Array.Copy(s.DeepCaught, t.deepCaught, 2);
        if (t.OccupiedSlots > t.HoldCapacity || money < 0) throw new FormatException("Invalid cargo or credits.");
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
    public int PendingRayQuote { get; set; }
    public TowContract Contract { get; set; }
    public int HarborPhotos { get; set; }
    public int SeaGlass { get; set; }
    public long PierDay { get; set; } = -1;
    public int PierCasts { get; set; }
    public int HoldTier { get; set; }
    public int TackleTier { get; set; }
    public string OrderCount { get; set; } = "0";
    public long DeepDay { get; set; } = -1;
    public int[] DeepCargo { get; set; } = new int[2];
    public int[] DeepCaught { get; set; } = new int[2];
    public int[] Cargo { get; set; } = Array.Empty<int>();
    public int[] Stock { get; set; } = Array.Empty<int>();
}
