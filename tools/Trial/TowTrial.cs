using System;
using DrownedLedger;

internal static class TowTrial
{
    private static LineStatus Replay(int fps, bool exposed, bool fullThrottle, out TowLine line)
    {
        line = new TowLine(default, new SeaPoint(1,0));
        var previous = default(SeaPoint);
        double dt = 1.0 / fps;
        for (int i=1; i<=fps*16 && line.Status == LineStatus.Attached; ++i)
        {
            double t=i*dt;
            double ramp=Math.Min(t/2.0, 1);
            double speed=(fullThrottle ? 12 : 4.2) * ramp;
            double heading=(exposed ? .22 : .38) * Math.Sin(t*.3);
            previous += new SeaPoint(Math.Cos(heading),Math.Sin(heading))*(speed*dt);
            var current = exposed ? new SeaPoint(-3.1,2.2*Math.Sin(t*1.8)) : new SeaPoint(.6,.45*Math.Sin(t*.8));
            line.Sample(previous,current,dt);
        }
        return line.Status;
    }

    public static void Verify(Action<bool,string> test)
    {
        var slack = new TowLine(default, new SeaPoint(1,0));
        slack.Sample(new SeaPoint(.1,0), default, 1d/60);
        test(slack.Load == 0 && slack.Reaction.Length == 0, "Slack cable cannot push");
        test(slack.Status == LineStatus.Attached, "Small, valid sample");
        var states = new[] {30,60,120};
        double calm = 0, baselineX = 0, baselineZ = 0;
        foreach (int fps in states)
        {
            test(Replay(fps,false,false,out var lee) == LineStatus.Attached, $"Sheltered ease at {fps}");
            test(lee.HighestLoad > 8 && lee.HighestLoad < TowLine.RatedLoad, $"Sheltered measurable safe load {fps}");
            test(lee.Catch.Z > .2 && lee.Catch.X < lee.Anchor.X - TowLine.RestLength + 2, $"Catch trails and follows the turn {fps}");
            test(lee.Reaction.X < 0, $"Reaction opposes the tow {fps}");
            test(Replay(fps,true,true,out var bad) == LineStatus.Parted, $"Exposed full-throttle can part the line {fps}");
            test(bad.HighestLoad >= TowLine.RatedLoad && bad.Load == 0, $"Part clears pull {fps}");
            if(fps==30) { calm=lee.HighestLoad; baselineX=lee.Catch.X; baselineZ=lee.Catch.Z; }
            else
            {
                test(Math.Abs(calm-lee.HighestLoad)<.5, $"Sample cadence load drift bound {fps}");
                test(Math.Abs(baselineX-lee.Catch.X)<.3 && Math.Abs(baselineZ-lee.Catch.Z)<.3, $"Sample cadence displacement bound {fps}");
            }
        }
        // Ramp gently into a heavy but sub-hard-limit pull, then throttle
        // back. Fatigue warns before failure and recovers without a new tow.
        var fatigue = new TowLine(default, new SeaPoint(1,0));
        var anchor = default(SeaPoint);
        const double step = 1d/120;
        bool warned = false;
        for (int i=1;i<=900;i++)
        {
            double v = 10.4 * Math.Min(1,i/780d);
            anchor += new SeaPoint(v*step,0);
            fatigue.Sample(anchor,new SeaPoint(-1.8,0),step);
            warned |= fatigue.Warning;
        }
        double tired = fatigue.Strain;
        test(warned && tired > .12 && fatigue.HighestLoad < TowLine.HardLimit &&
            fatigue.Status == LineStatus.Attached, "Sustained sub-hard-limit pull gives recoverable fatigue");
        for(int i=0;i<540;i++)
        {
            anchor += new SeaPoint(3*step,0);
            fatigue.Sample(anchor,new SeaPoint(-1.8,0),step);
        }
        test(fatigue.Status==LineStatus.Attached && fatigue.Strain<tired*.5 && fatigue.Load<TowLine.RatedLoad,
            "Easing down recovers existing line instead of forcing a restart");
        var teleport=new TowLine(default,new SeaPoint(1,0));
        teleport.Sample(new SeaPoint(50,0),default,1d/60);
        test(teleport.Status==LineStatus.SignalLost && teleport.HighestLoad==0 && teleport.Catch.X==-7,"Teleport disconnects without a phantom snap");
        var invalid=new TowLine(default,new SeaPoint(1,0));
        invalid.Sample(default,default,double.NaN);
        test(invalid.Status==LineStatus.SignalLost,"Nonfinite frame time fails closed");
        var stale=new TowLine(default,new SeaPoint(1,0));
        stale.Sample(default,default,.5);
        test(stale.Status==LineStatus.SignalLost,"Large sampling gap fails closed");
        var cut=new TowLine(default,new SeaPoint(1,0));
        cut.Cut();
        cut.Sample(new SeaPoint(10,0),default,1d/60);
        test(cut.Status==LineStatus.Cut && cut.Reaction.Length==0 && cut.Catch.X==-7,"Cut is terminal and harmless");
    }

    public static int Demo()
    {
        foreach(var pair in new[] {(false,false),(true,false),(true,true)})
        {
            var result=Replay(60,pair.Item1,pair.Item2,out var line);
            Console.WriteLine(FormattableString.Invariant($"{(pair.Item1 ? "Open water" : "Lee of the reef"),-16} {(pair.Item2?"full":"easy"),-4}: {result,-10} peak {line.HighestLoad:F2}, strain {line.Strain:P0}"));
        }
        Console.WriteLine("Offline line replay; DREDGE opening, hull forces, pay and saves are not simulated here.");
        return 0;
    }
}
