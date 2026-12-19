#if LAST_LIGHT_TERRAIN_DEV
using System;
using System.Collections.Generic;
using UnityEngine;

namespace DrownedLedger;

// The world contains more solid-looking colliders than the hull collides
// with. Use its actual native collision matrix, and refuse an unknown hull.
internal sealed class NativeHullClearance
{
    private readonly Transform player;
    private readonly int worldMask;
    private NativeHullClearance(Transform player,int worldMask)
    { this.player=player; this.worldMask=worldMask; }

    internal static NativeHullClearance For(Player boat)
    {
        if (boat==null) return null;
        int hullLayer=LayerMask.NameToLayer("Player");
        if (hullLayer<0) return null;
        bool witnessed=false;
        foreach(var c in boat.GetComponentsInChildren<Collider>())
        {
            if (c!=null && c.enabled && !c.isTrigger && c.gameObject.layer==hullLayer)
            { witnessed=true; break; }
        }
        if (!witnessed) return null;
        int mask=0;
        for(int layer=0;layer<32;layer++)
            if (!Physics.GetIgnoreLayerCollision(hullLayer,layer))
                mask|=1<<layer;
        return mask==0 ? null : new NativeHullClearance(boat.transform,mask);
    }

    internal bool Clear(Vector3 center,Vector3 extent,Quaternion rotation,ISet<int> blockedLayers=null,
                        Transform rearOfOwnedPier=null)
    {
        bool clear=true;
        foreach(var hit in Physics.OverlapBox(center,extent,rotation,worldMask,QueryTriggerInteraction.Ignore))
        {
            if (hit==null || hit.transform.IsChildOf(player)) continue;
            // The newly authored pier's static foundation may meet its own
            // island. The caller separately enforces an open native boat
            // slot. Never skip a stock dock, loose body or unrelated solid.
            if (rearOfOwnedPier!=null && hit.attachedRigidbody==null &&
                hit.transform.IsChildOf(rearOfOwnedPier)) continue;
            clear=false;
            if (blockedLayers==null) return false;
            blockedLayers.Add(hit.gameObject.layer);
        }
        return clear;
    }
}
#endif
