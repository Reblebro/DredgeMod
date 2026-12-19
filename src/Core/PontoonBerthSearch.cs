using System;
using System.Collections.Generic;

namespace DrownedLedger;

internal static class PontoonBerthSearch
{
    internal enum Reading { Clear, NoDepth, Obstruction, ExistingSite }
    internal readonly struct Point
    {
        internal readonly double X, Z;
        internal Point(double x, double z) { X=x; Z=z; }
        internal bool Finite => !double.IsNaN(X) && !double.IsInfinity(X) &&
            !double.IsNaN(Z) && !double.IsInfinity(Z);
        internal Point Offset(Point axis, double distance) => new Point(X+axis.X*distance,Z+axis.Z*distance);
        internal double Distance(Point other) => Math.Sqrt((X-other.X)*(X-other.X)+(Z-other.Z)*(Z-other.Z));
    }

    internal sealed class Candidate
    {
        internal readonly Point Dock, Berth, Entrance, Fish, Outward;
        internal Candidate(Point dock, Point berth, Point entrance, Point fish, Point outward)
        { Dock=dock; Berth=berth; Entrance=entrance; Fish=fish; Outward=outward; }
    }

    internal static IEnumerable<Candidate> Near(Point pier, Point workingSlot)
    {
        if (!pier.Finite || !workingSlot.Finite) yield break;
        var length=pier.Distance(workingSlot);
        if (length < .5 || length > 24) yield break;
        var direction=new Point((workingSlot.X-pier.X)/length,(workingSlot.Z-pier.Z)/length);
        foreach (var radius in new[] { 23, 32, 41 })
        foreach (var degrees in new[] { 35, -35, 55, -55 })
        {
            var angle=degrees*Math.PI/180;
            var away=new Point(direction.X*Math.Cos(angle)-direction.Z*Math.Sin(angle),
                               direction.X*Math.Sin(angle)+direction.Z*Math.Cos(angle));
            var side=new Point(-away.Z,away.X);
            var dock=workingSlot.Offset(away,radius);
            var berth=dock.Offset(away,5);
            var entrance=berth.Offset(away,10);
            yield return new Candidate(dock,berth,entrance,berth.Offset(side,degrees>0?10:-10),away);
        }
    }

    internal static Reading Inspect(Candidate site, Func<Point,double,Reading> sample)
    {
        // Cover the immediate footprint, swept approach and connected fish lane
        // separately; visible water is not sufficient proof of clearance.
        var result=sample(site.Dock,2.5);
        if(result != Reading.Clear) return result;
        foreach (var endpoint in new[] { site.Entrance, site.Fish })
        {
            var length=site.Berth.Distance(endpoint);
            int steps=(int)Math.Ceiling(length/1.5);
            var axis=new Point((endpoint.X-site.Berth.X)/length,(endpoint.Z-site.Berth.Z)/length);
            for(int i=0;i<=steps;i++)
            {
                result=sample(site.Berth.Offset(axis,length*i/steps),1.75);
                if(result != Reading.Clear) return result;
            }
        }
        return Reading.Clear;
    }
}
