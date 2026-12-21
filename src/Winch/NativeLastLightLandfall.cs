#if LAST_LIGHT_TERRAIN_DEV
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Winch.Core;
using Winch.Components;
using Winch.Util;

namespace DrownedLedger;

// Small visual landfall tied to the loaded native berth, never to the
// rejected offshore coordinates. The native dock owns navigation and saves.
public sealed class NativeLastLightLandfall : MonoBehaviour
{
    private Func<DlcGate> gate;
    private GameObject bluff;
    private Mesh mesh, markerMesh;
    private Material material, markers;
    private Texture2D slate;
    private int scene, attempts, collisionRetries;
    private bool collisionRequested, collisionDeferred;
    private LastLightHeadlandPose mountedPose;
    private float next;
    internal void Bind(Func<DlcGate> ownership, bool enableCollision)
    { gate=ownership; collisionRequested=enableCollision; }
    internal void Stop() { gate=null; Clear(); }
    private void OnDisable() => Stop();
    private void Clear()
    {
        if (bluff != null) { bluff.SetActive(false); Destroy(bluff); bluff=null; }
        if (mesh != null) { Destroy(mesh); mesh=null; }
        if (material != null) { Destroy(material); material=null; }
        if (slate != null) { Destroy(slate); slate=null; }
        if (markers != null) { Destroy(markers); markers=null; }
        if (markerMesh != null) { Destroy(markerMesh); markerMesh=null; }
        collisionDeferred=false;
        collisionRetries=0;
    }

    private void Update()
    {
        if (gate == null || Time.unscaledTime < next) return;
        next=Time.unscaledTime+2;
        if (!gate().Open) { Stop(); return; }
        int handle=SceneManager.GetActiveScene().handle;
        if (scene!=handle) { Clear(); scene=handle; attempts=0; }
        if (bluff==null && attempts>=4) return;
        var game=GameManager.Instance;
        var dock=DockUtil.GetModdedDock(IslandBerthCheck.LastLightDock);
        if (game?.Player==null || game.WaveController==null || dock==null ||
            !dock.gameObject.activeInHierarchy || !dock.gameObject.scene.isLoaded ||
            (game.Player.transform.position-dock.transform.position).sqrMagnitude>150*150) return;
        if (bluff!=null)
        {
            if (collisionDeferred && !game.Player.IsDocked) RetryCollision(game,dock);
            return;
        }
        attempts++;
        try
        {
            if (TryMount(game,dock)) return;
            if (attempts==4) WinchCore.Log.Info("[Drowned Ledger] Last Light headland withheld. Native dock and shoal unchanged.");
            Clear();
        }
        catch (Exception ex)
        {
            Clear();
            attempts=4;
            WinchCore.Log.Warn("[Drowned Ledger] Last Light headland unavailable: "+ex.GetType().Name);
        }
    }

    private bool TryMount(GameManager game, ModdedDock dock)
    {
        var slots=dock.dockPOI?.dockSlots;
        if (slots==null || slots.Length!=1 || slots[0]==null)
        {
            if (attempts==1) WinchCore.Log.Info("[Drowned Ledger] Last Light rock check: the dock slot was not ready.");
            return false;
        }
        mesh=LastLightTerrainPreview.ReadMesh();
        var clearance=NativeHullClearance.For(game.Player);
        var fish=LoadedHarvestSpots.Snapshot();
        var blocked=new System.Collections.Generic.SortedSet<int>();
        var pose=default(LastLightHeadlandPose);
        bool matched=false, validPose=false, fishConflict=false;
        foreach(float size in new[] {1f,.88f,.76f})
        {
            if (!LastLightHeadlandPose.TryCreate(dock.transform.position,slots[0].position,
                    game.WaveController.WaterHeight,mesh.bounds,out var sample,size)) continue;
            validPose=true;
            if (sample.Gap(slots[0].position)<5) continue;
            // This call is restricted to the registered Last Light berth; our
            // new rock may meet its own pier behind the native boat slot.
            if (!sample.ClearOfSolids(clearance,blocked,dock.transform)) continue;
            if (fish.Any(p=>!sample.ClearOfFish(p.transform.position))) { fishConflict=true; continue; }
            pose=sample;
            matched=true;
            break;
        }
        if (!matched)
        {
            if (attempts==1)
                WinchCore.Log.Info("[Drowned Ledger] Last Light rock check: native geometry="+validPose+
                    "; hull verified="+(clearance!=null)+"; fish conflict="+fishConflict+
                    "; blocking layers="+string.Join(",",blocked.Select(i=>$"{i}:{LayerMask.LayerToName(i)}"))+".");
            return false;
        }
        material=RockMaterial(dock);
        if (material==null)
        {
            if (attempts==1) WinchCore.Log.Warn("[Drowned Ledger] Last Light rock check: no supported shoreline material.");
            return false;
        }
        bluff=new GameObject("Drowned Ledger | Last Light headland");
        bluff.SetActive(false);
        bluff.transform.SetParent(transform,false);
        bluff.transform.SetPositionAndRotation(pose.Origin,pose.Rotation);
        bluff.transform.localScale=Vector3.one*pose.MeshScale;
        bluff.AddComponent<MeshFilter>().sharedMesh=mesh;
        bluff.AddComponent<MeshRenderer>().sharedMaterial=material;
        try
        {
            slate=LastLightSlate.Dress(mesh,material);
            WinchCore.Log.Info("[Drowned Ledger] Last Light slate texture bound: "+(slate!=null)+".");
        }
        catch(Exception ex) { WinchCore.Log.Warn("[Drowned Ledger] Slate texture unavailable: "+ex.GetType().Name); }
        bool hasCollision = collisionRequested && !game.Player.IsDocked && TryAttachCollision(game,slots[0],pose);
        collisionDeferred=collisionRequested && !hasCollision;
        mountedPose=pose;
        // The lane markers are optional. Never remove a successfully
        // placed headland because a harbor light could not be created.
        try
        {
            var outward=slots[0].position-dock.transform.position;
            markers=LastLightLeadingLights.TryMount(bluff,slots[0].position,outward,
                game.WaveController.WaterHeight,game.WaveController,pose.MeshScale,material,out markerMesh);
        }
        catch (Exception ex)
        {
            WinchCore.Log.Warn("[Drowned Ledger] Last Light channel lanterns unavailable: "+ex.GetType().Name);
        }
        try
        {
            int dressed=LastLightStockScenery.Mount(bluff,mesh.bounds);
            WinchCore.Log.Info($"[Drowned Ledger] Last Light reused {dressed} loaded native rock meshes inside the headland.");
            bool bench=LastLightWorkshopSet.Mount(bluff,mesh,material);
            WinchCore.Log.Info("[Drowned Ledger] Last Light roofed workshop set mounted: "+bench+". Visual only.");
        }
        catch (Exception ex)
        {
            WinchCore.Log.Warn("[Drowned Ledger] Last Light native rock dressing unavailable: "+ex.GetType().Name);
        }
        bluff.SetActive(true);
        if (markers!=null)
            WinchCore.Log.Info("[Drowned Ledger] Six non-colliding channel lanterns marked the local Last Light entrance.");
        WinchCore.Log.Info("[Drowned Ledger] Last Light headland mounted behind native berth; " +
            (hasCollision ? "shore collider attached; boat contact unverified." :
             collisionRequested ? "shore collision deferred until the boat is underway and the footprint is clear." : "visual only."));
        return true;
    }

    private void RetryCollision(GameManager game, ModdedDock dock)
    {
        // Recheck the cached footprint against today's hull and native geometry.
        // Never switch on a mesh under a docked boat, occupied water or a
        // newly loaded fishing spot. Unchanged retries are bounded.
        if (++collisionRetries>=24) collisionDeferred=false;
        try
        {
            var slots=dock.dockPOI?.dockSlots;
            if (slots==null || slots.Length!=1 || slots[0]==null) return;
            var clearance=NativeHullClearance.For(game.Player);
            if (clearance==null || !mountedPose.ClearOfSolids(clearance,null,dock.transform) ||
                LoadedHarvestSpots.Snapshot().Any(spot=>!mountedPose.ClearOfFish(spot.transform.position)))
                return;
            if (!TryAttachCollision(game,slots[0],mountedPose)) return;
            collisionDeferred=false;
            WinchCore.Log.Info("[Drowned Ledger] Last Light shore collider attached after departure and live clearance; boat contact unverified.");
        }
        catch(Exception ex)
        {
            collisionDeferred=false;
            WinchCore.Log.Warn("[Drowned Ledger] Last Light shores remain visual only: "+ex.GetType().Name);
        }
    }

    private static Material RockMaterial(ModdedDock dock)
    {
        var shader=Shader.Find("Universal Render Pipeline/Lit");
        if (shader==null || !shader.isSupported) shader=Shader.Find("Standard");
        Material result;
        if (shader!=null && shader.isSupported) result=new Material(shader);
        else
        {
            // The retail player may strip generic shaders. Clone an already
            // available, supported game material rather than editing it.
            var rock=Resources.FindObjectsOfTypeAll<Material>().FirstOrDefault(m=>m!=null &&
                m.shader!=null && m.shader.isSupported &&
                (m.name.IndexOf("rock",StringComparison.OrdinalIgnoreCase)>=0 ||
                 m.name.IndexOf("stone",StringComparison.OrdinalIgnoreCase)>=0 ||
                 m.name.IndexOf("cliff",StringComparison.OrdinalIgnoreCase)>=0));
            if (rock==null)
                rock=dock.GetComponentsInChildren<MeshRenderer>(true)
                    .SelectMany(r=>r.sharedMaterials).FirstOrDefault(m=>m!=null && m.shader!=null && m.shader.isSupported);
            if (rock==null) return null;
            result=new Material(rock);
            WinchCore.Log.Info("[Drowned Ledger] Last Light rock used a supported native material.");
        }
        result.name="Last Light coastal shale";
        var tint=new Color(.29f,.34f,.32f);
        if (result.HasProperty("_Color")) result.SetColor("_Color",tint);
        if (result.HasProperty("_BaseColor")) result.SetColor("_BaseColor",tint);
        return result;
    }

    private bool TryAttachCollision(GameManager game, Transform slot, LastLightHeadlandPose pose)
    {
        if (!pose.HasNativeCollisionRoom(game,slot.position,out int rockLayer)) return false;
        bluff.layer=rockLayer;
        var collider=bluff.AddComponent<MeshCollider>();
        collider.convex=false;
        collider.sharedMesh=mesh;
        bluff.AddComponent<LastLightContactWitness>();
        LastLightWorkshopExit.Report(FormattableString.Invariant(
            $"shore collider: x={pose.Center.x:0.0}, z={pose.Center.z:0.0}, half-width={pose.Half.x:0.0}, half-length={pose.Half.z:0.0}"));
        return true;
    }
}
#endif
