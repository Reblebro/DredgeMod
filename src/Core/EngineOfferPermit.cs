using System;

namespace DrownedLedger;

// Single-use, session-bound permission from an explicit in-world option.
// Taking it invalidates it before any call that might affect cargo.
internal sealed class EngineOfferPermit<T> where T:class
{
    private T offer;
    private object owner;
    private double expires;
    internal void Set(T value,object session,double time)
    {
        Clear();
        if (value==null || session==null || double.IsNaN(time) || double.IsInfinity(time)) return;
        offer=value;
        owner=session;
        expires=time+120;
    }
    internal T Take(object session,double time)
    {
        var value=ReferenceEquals(owner,session) && time<=expires ? offer:null;
        Clear();
        return value;
    }
    internal void Clear()
    {
        offer=null;
        owner=null;
        expires=0;
    }
}
