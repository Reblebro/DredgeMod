using System;

namespace DrownedLedger;

public enum TowContract { Standard, NightPremium }
public enum TowOutcome { Underway, Delivered, Parted, Cut, SignalLost }

public readonly struct TowReport
{
    public TowOutcome Outcome { get; }
    public int ReachedLegs { get; }
    public int ElapsedMinutes { get; }
    public double PeakLoad { get; }
    public double PeakStrain { get; }
    internal TowReport(TowOutcome outcome, int legs, int minutes, double load, double strain)
    { Outcome = outcome; ReachedLegs = legs; ElapsedMinutes = minutes; PeakLoad = load; PeakStrain = strain; }
}

// Route rehearsal inputs, not map coordinates or an in-game clock. Every leg
// advances the same line, so throttle changes cannot reset fatigue.
internal sealed class RayVoyage
{
    private readonly TowLine line = new(default, new SeaPoint(1, 0));
    private SeaPoint anchor;
    private double speed, peakStrain;
    private int leg, minutes;
    public Route Route { get; }
    public TowOutcome Outcome { get; private set; }
    public static int LegMinutes(Route route, Helm helm, int leg)
    {
        if (!Enum.IsDefined(typeof(Route), route) || !Enum.IsDefined(typeof(Helm), helm) ||
            leg < 0 || leg >= 3) throw new ArgumentOutOfRangeException(nameof(leg));
        int baseMinutes = route == Route.OpenWater ? 32 : 52;
        return baseMinutes + (helm == Helm.Ease ? 20 : helm == Helm.Steady ? 5 : 0)
            + (leg == 2 ? 4 : 0);
    }

    public RayVoyage(Route route)
    {
        _ = LegMinutes(route, Helm.Ease, 0);
        Route = route;
    }

    public TowReport Report => new(Outcome, leg, minutes, line.HighestLoad, peakStrain);

    public TowReport Advance(Helm helm, bool night)
    {
        if (Outcome != TowOutcome.Underway) throw new InvalidOperationException("Crossing already ended.");
        int transitMinutes = LegMinutes(Route, helm, leg);
        double target = helm == Helm.Ease ? 3.4 : helm == Helm.Steady ? 6.3 : 12;
        double headCurrent = Route == Route.OpenWater
            ? (leg == 0 ? 4.7 : leg == 1 ? 3.3 : 1.2)
            : (leg == 0 ? .7 : leg == 1 ? 2.5 : .4);
        if (night) headCurrent += .5;
        double sideCurrent = leg == 1 ? (Route == Route.OpenWater ? 3.1 : 1.6) : .35;
        const double h = 1.0 / 120;
        for (int tick = 0; tick < 840; tick++)
        {
            speed += Math.Max(-5 * h, Math.Min(5 * h, target - speed));
            anchor += new SeaPoint(speed * h, 0);
            double gust = .8 * Math.Sin(tick * h * 1.8 + leg);
            line.Sample(anchor, new SeaPoint(-headCurrent - gust, sideCurrent), h);
            peakStrain = Math.Max(peakStrain, line.Strain);
            if (line.Status != LineStatus.Attached)
            {
                minutes += Math.Max(1, transitMinutes * (tick + 1) / 840);
                Outcome = line.Status == LineStatus.Parted ? TowOutcome.Parted : TowOutcome.SignalLost;
                return Report;
            }
        }
        minutes += transitMinutes;
        leg++;
        if (leg == 3) Outcome = TowOutcome.Delivered;
        return Report;
    }

    public TowReport Cut()
    {
        if (Outcome != TowOutcome.Underway) throw new InvalidOperationException("Crossing already ended.");
        line.Cut();
        Outcome = TowOutcome.Cut;
        return Report;
    }

    public int Quote(bool arrivalAtNight, TowContract contract)
    {
        if (Outcome != TowOutcome.Delivered) throw new InvalidOperationException("No landed ray.");
        if (contract == TowContract.NightPremium)
            return arrivalAtNight && peakStrain <= .25 ? 6400 : 1300;
        int grade = peakStrain > .60 ? 600 : peakStrain > .25 ? 300 : 0;
        return (arrivalAtNight ? 1800 : 2600) - grade;
    }
}
