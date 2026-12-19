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
    private int scene, attempts;
    private bool collisionRequested;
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
        if (markers != null) { Destroy(markers); markers=null; }
        if (markerMesh != null) { Destroy(markerMesh); markerMesh=null; }
    }

    private void Update()
    {
        if (gate == null || Time.unscaledTime < next) return;
        next=Time.unscaledTime+2;
        if (!gate().Open) { Stop(); return; }
        int handle=SceneManager.GetActiveScene().handle;
        if (scene!=handle) { Clear(); scene=handle; attempts=0; }
        if (bluff!=null || attempts>=4) return;
        var game=GameManager.Instance;
        var dock=DockUtil.GetModdedDock(IslandBerthCheck.LastLightDock);
        if (game?.Player==null || game.WaveController==null || dock==null ||
            !dock.gameObject.activeInHierarchy || !dock.gameObject.scene.isLoaded ||
            (game.Player.transform.position-dock.transform.position).sqrMagnitude>150*150) return;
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
        if (slots==null || slots.Length!=1 || slots[0]==null) return false;
        mesh=LastLightTerrainPreview.ReadMesh();
        if (!LastLightHeadlandPose.TryCreate(dock.transform.position,slots[0].position,
                game.WaveController.WaterHeight,mesh.bounds,out var pose) || !pose.ClearOfSolids(NativeHullClearance.For(game.Player)) ||
            LoadedHarvestSpots.Snapshot().Any(p=>!pose.ClearOfFish(p.transform.position))) return false;
        var shader=Shader.Find("Universal Render Pipeline/Lit");
        if (shader==null || !shader.isSupported) shader=Shader.Find("Standard");
        if (shader==null || !shader.isSupported) return false;
        material=new Material(shader){name="Last Light coastal shale",color=new Color(.29f,.34f,.32f)};
        bluff=new GameObject("Drowned Ledger | Last Light headland");
        bluff.SetActive(false);
        bluff.transform.SetParent(transform,false);
        bluff.transform.SetPositionAndRotation(pose.Origin,pose.Rotation);
        bluff.transform.localScale=Vector3.one*LastLightHeadlandPose.Scale;
        bluff.AddComponent<MeshFilter>().sharedMesh=mesh;
        bluff.AddComponent<MeshRenderer>().sharedMaterial=material;
        bool hasCollision = collisionRequested && TryAttachCollision(game,slots[0],pose);
        // The lane markers are optional. Never remove a successfully
        // placed headland because a harbor light could not be created.
        try
        {
            var outward=slots[0].position-dock.transform.position;
            markers=LastLightLeadingLights.TryMount(bluff,slots[0].position,outward,
                game.WaveController.WaterHeight,game.WaveController,out markerMesh);
        }
        catch (Exception ex)
        {
            WinchCore.Log.Warn("[Drowned Ledger] Last Light channel lanterns unavailable: "+ex.GetType().Name);
        }
        bluff.SetActive(true);
        if (markers!=null)
            WinchCore.Log.Info("[Drowned Ledger] Six non-colliding channel lanterns marked the local Last Light entrance.");
        WinchCore.Log.Info("[Drowned Ledger] Last Light headland mounted behind native berth; " +
            (hasCollision ? "shore collider attached; boat contact unverified." :
             collisionRequested ? "shore collision withheld; visual only." : "visual only."));
        return true;
    }

    private bool TryAttachCollision(GameManager game, Transform slot, LastLightHeadlandPose pose)
    {
        if (!pose.HasNativeCollisionRoom(game,slot.position,out int rockLayer)) return false;
        bluff.layer=rockLayer;
        var collider=bluff.AddComponent<MeshCollider>();
        collider.convex=false;
        collider.sharedMesh=mesh;
        bluff.AddComponent<LastLightContactWitness>();
        return true;
    }
}
#endif
