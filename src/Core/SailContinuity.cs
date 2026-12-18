using System;

namespace DrownedLedger;

// This validates sampled continuity, not collisions or terrain clearance.
public sealed class SailContinuity
{
    public const double Interval = .2, MaxGap = .75, MaxSpeed = 45, MaxSeconds = 900;
    private readonly SeaPoint origin;
    private SeaPoint previous;
    private readonly double start;
    private double last, lastHeight;
    public string Failure { get; private set; }
    public int Samples { get; private set; }
    public double Distance { get; private set; }
    public double Displacement => (previous - origin).Length;
    public double LargestStep { get; private set; }
    public SailContinuity(SeaPoint position, double time, double height = 0)
    {
        if (!position.Valid || !HeightValid(height) || !(time >= 0 && time <= 1e9)) throw new ArgumentException("Invalid first sail sample.");
        origin = previous = position;
        start = last = time;
        lastHeight = height;
        Samples = 1;
    }
    public bool Sample(SeaPoint position, double time, bool sameWorld, double height = 0)
    {
        if (Failure != null) return false;
        if (!sameWorld) { Failure = "active world changed"; return false; }
        double gap = time - last;
        if (!(gap > 0 && gap <= MaxGap) || time - start > MaxSeconds)
        { Failure = "sample gap or duration limit"; return false; }
        if (!position.Valid || !HeightValid(height)) { Failure = "invalid position"; return false; }
        double horizontal = (position - previous).Length;
        double vertical = height - lastHeight;
        double step = Math.Sqrt(horizontal * horizontal + vertical * vertical);
        if (step > MaxSpeed * gap + .25) { Failure = "position jump"; return false; }
        LargestStep = Math.Max(LargestStep, step);
        Distance += step;
        last = time;
        previous = position;
        lastHeight = height;
        Samples++;
        return true;
    }
    private static bool HeightValid(double height) => Math.Abs(height) <= 1000000;
    public bool HasUsableTrace => Failure == null && Samples >= 20 && Distance >= 25 && Displacement >= 10;
}
