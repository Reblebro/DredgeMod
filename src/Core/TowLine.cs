using System;

namespace DrownedLedger;

public readonly struct SeaPoint
{
    public readonly double X, Z;
    public SeaPoint(double x, double z) { X = x; Z = z; }
    public double Length => Math.Sqrt(X * X + Z * Z);
    public bool Valid => !double.IsNaN(X) && !double.IsNaN(Z) &&
        Math.Abs(X) <= 1_000_000 && Math.Abs(Z) <= 1_000_000;
    public static SeaPoint operator +(SeaPoint a, SeaPoint b) => new(a.X + b.X, a.Z + b.Z);
    public static SeaPoint operator -(SeaPoint a, SeaPoint b) => new(a.X - b.X, a.Z - b.Z);
    public static SeaPoint operator *(SeaPoint a, double s) => new(a.X * s, a.Z * s);
    public static double Dot(SeaPoint a, SeaPoint b) => a.X*b.X + a.Z*b.Z;
}

public enum LineStatus { Attached, Cut, Parted, SignalLost }

// Tow loads are deliberately expressed as game units, not as physical newtons.
// The winch cannot push a slack cable. Water drag and current act on the catch.
public sealed class TowLine
{
    public const double RestLength = 8.0, RatedLoad = 42.0, HardLimit = 76.0;
    public const double WarningLoad = 32.0, MaxTick = .25;
    private const double Spring = 11, Dashpot = 3.2, Mass = 3.5, Drag = 4.0;
    private const double DamageRate = 1.7, RecoveryRate = .27;
    private const double MaximumSampleSpeed = 27;
    public SeaPoint Anchor { get; private set; }
    public SeaPoint Catch { get; private set; }
    public SeaPoint Velocity { get; private set; }
    public double Load { get; private set; }
    public double HighestLoad { get; private set; }
    public double Strain { get; private set; }
    public LineStatus Status { get; private set; } = LineStatus.Attached;
    public SeaPoint Reaction { get; private set; }
    public bool Warning => Status == LineStatus.Attached && (Load >= WarningLoad || Strain >= .5);

    public TowLine(SeaPoint anchor, SeaPoint forward)
    {
        if (!anchor.Valid || !forward.Valid || forward.Length < .001)
            throw new ArgumentException("A tow needs a finite anchor and heading.");
        Anchor = anchor;
        Catch = anchor - forward * ((RestLength - 1.0) / forward.Length);
    }

    public void Cut()
    {
        if (Status == LineStatus.Attached) Finish(LineStatus.Cut);
    }

    public void Disconnect()
    {
        if (Status == LineStatus.Attached) Finish(LineStatus.SignalLost);
    }

    private void Finish(LineStatus status)
    {
        Status = status;
        Load = 0;
        Reaction = default;
    }

    public void Sample(SeaPoint anchor, SeaPoint current, double dt)
    {
        if (Status != LineStatus.Attached) return;
        if (!anchor.Valid || !current.Valid || current.Length > 8 ||
            !(dt > 0 && dt <= MaxTick))
        {
            Disconnect(); return;
        }
        var span = anchor - Anchor;
        if (span.Length > MaximumSampleSpeed * dt + .025)
        {
            Disconnect(); return;  // A teleport or focus gap must not yank the catch.
        }
        var anchorV = span * (1 / dt);
        int count = Math.Max(1, (int)Math.Ceiling(dt * 120 - 1e-9));
        double h = dt / count;
        SeaPoint start = Anchor;
        for (int i=0; i<count; ++i)
        {
            Anchor = start + span * ((i+1.0) / count);
            var separation = Anchor - Catch;
            double distance = separation.Length;
            var direction = distance > 1e-9 ? separation * (1 / distance) : default;
            double stretch = distance - RestLength;
            double radialSpeed = SeaPoint.Dot(anchorV - Velocity, direction);
            Load = stretch > 0 ? Math.Max(0, Spring * stretch + Dashpot * radialSpeed) : 0;
            HighestLoad = Math.Max(HighestLoad, Load);
            var cable = direction * Load;
            Reaction = cable * -1;
            double excess = Math.Max(0, (Load - RatedLoad) / RatedLoad);
            Strain = Math.Max(0, Math.Min(1, Strain + h * (excess > 0 ? DamageRate * excess : -RecoveryRate)));
            if (Load >= HardLimit || Strain >= 1)
            {
                Finish(LineStatus.Parted); return;
            }
            // Semi-implicit integration at 120 Hz or finer. The linear drag
            // prevents a taut-to-slack transition from preserving huge speed.
            var waterDrag = (current - Velocity) * Drag;
            Velocity += (cable + waterDrag) * (h / Mass);
            Catch += Velocity * h;
        }
    }
}
