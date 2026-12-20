#if LAST_LIGHT_TERRAIN_DEV
using System;
using System.Linq;
using UnityEngine;

namespace DrownedLedger;

// The survey and the actual island must test the same rock, not merely a
// small disk at the future pier. Unity owns the oriented physics query.
internal readonly struct LastLightHeadlandPose
{
    internal const float Scale = .27f;
    internal readonly Vector3 Origin, Center, Half;
    internal readonly float MeshScale;
    internal readonly Quaternion Rotation;
    private readonly Quaternion inverse;

    private LastLightHeadlandPose(Vector3 origin, Quaternion rotation, Bounds bounds, float meshScale)
    {
        Origin=origin;
        MeshScale=meshScale;
        Rotation=rotation;
        inverse=Quaternion.Inverse(rotation);
        Center=origin+rotation*(bounds.center*meshScale);
        Half=bounds.extents*meshScale+new Vector3(.65f,.4f,.65f);
    }

    internal static bool TryCreate(Vector3 dock, Vector3 slot, float water, Bounds bounds,
                                   out LastLightHeadlandPose pose, float size=1f)
    {
        pose=default;
        var off=slot-dock;
        off.y=0;
        if (!(size>=.72f && size<=1f) || !(off.sqrMagnitude>=9 && off.sqrMagnitude<=64) ||
            float.IsNaN(water) || float.IsInfinity(water)) return false;
        var outward=off.normalized;
        var origin=dock-outward*9f;
        origin.y=water;
        var rotation=Quaternion.LookRotation(outward,Vector3.up);
        float scaled=Scale*size;
        // The smaller fallback fits wholly inside the sampled envelope.
        origin+=rotation*(bounds.center*(Scale-scaled));
        pose=new LastLightHeadlandPose(origin,rotation,bounds,scaled);
        return true;
    }

    internal bool ClearOfSolids(NativeHullClearance clearance, System.Collections.Generic.ISet<int> blockedLayers=null,
                                   Transform rearOfOwnedPier=null) =>
        clearance != null && clearance.Clear(Center,Half,Rotation,blockedLayers,rearOfOwnedPier);

    internal bool ClearOfFish(Vector3 fish)
    {
        var local=inverse*(fish-Center);
        return Math.Abs(local.x)>Half.x+2 || Math.Abs(local.z)>Half.z+2;
    }

    internal double Gap(Vector3 point)
    {
        var local=inverse*(point-Center);
        double x=Math.Max(0,Math.Abs(local.x)-Half.x);
        double z=Math.Max(0,Math.Abs(local.z)-Half.z);
        return Math.Sqrt(x*x+z*z);
    }

    internal bool HasNativeCollisionRoom(GameManager game, Vector3 slot, out int rockLayer)
    {
        int rock=LayerMask.NameToLayer("CollidesWithPlayer");
        rockLayer=rock;
        var hullLayer=LayerMask.NameToLayer("Player");
        if (rock<0 || hullLayer<0 || game?.Player==null) return false;
        var hulls=game.Player.GetComponentsInChildren<Collider>()
            .Where(h=>h!=null && h.enabled && !h.isTrigger && h.gameObject.layer==hullLayer)
            .ToArray();
        if (hulls.Length==0) return false;
        var center=Center;
        bool nativeWitness=Winch.Util.DockUtil.GetAllDocks().Any(d=>d!=null && d.Data!=null &&
            d.Data.Id.StartsWith("dock.pontoon-",StringComparison.Ordinal) &&
            d.gameObject.activeInHierarchy && d.gameObject.scene.isLoaded &&
            (d.transform.position-center).sqrMagnitude<=150*150 &&
            d.GetComponentsInChildren<Collider>().Any(c=>c!=null && c.enabled && !c.isTrigger &&
                c.attachedRigidbody==null && c.gameObject.layer==rock));
        var pose=this;
        var gap=hulls.Min(h=>pose.Gap(h.bounds.center)-h.bounds.extents.magnitude);
        return HeadlandCollisionRule.CanAttach(rock,hullLayer,nativeWitness,
            Physics.GetIgnoreLayerCollision(rock,hullLayer),gap,Gap(slot));
    }
}
#endif
