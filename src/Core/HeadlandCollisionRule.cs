using System;

namespace DrownedLedger;

internal static class HeadlandCollisionRule
{
    internal static bool CanAttach(int rockLayer,int hullLayer,bool nativeWitness,
                                   bool collisionIgnored,double hullGap,double berthGap)
        => rockLayer>=0 && rockLayer<32 && hullLayer>=0 && hullLayer<32 &&
           rockLayer!=hullLayer && nativeWitness && !collisionIgnored &&
           !double.IsNaN(hullGap) && !double.IsInfinity(hullGap) && hullGap>=16 &&
           !double.IsNaN(berthGap) && !double.IsInfinity(berthGap) && berthGap>=5;
}
