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
    private Mesh mesh;
    private Material material;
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
        var origin=dock.transform.position;
        var offset=slots[0].position-origin;
        offset.y=0;
        if (offset.sqrMagnitude<9 || offset.sqrMagnitude>64) return false;
        var away=offset.normalized;
        var yaw=Quaternion.LookRotation(away,Vector3.up);
        const float scale=.27f;
        // Keep all visible rock behind the berth, and re-check the *actual*
        // oriented mesh envelope after the game's native objects are loaded.
        origin-=away*9f;
        origin.y=game.WaveController.WaterHeight;
        if (float.IsNaN(origin.y) || float.IsInfinity(origin.y)) return false;
        mesh=LastLightTerrainPreview.ReadMesh();
        var bounds=mesh.bounds;
        var center=origin+yaw*(bounds.center*scale);
        var half=bounds.extents*scale+new Vector3(.65f,.4f,.65f);
        var hits=Physics.OverlapBox(center,half,yaw,Physics.AllLayers,QueryTriggerInteraction.Ignore);
        if (hits.Length!=0) return false;
        // Do not obscure an existing nearby stock harvest spot even if its
        // trigger collider was (intentionally) not part of the solid query.
        var inverse=Quaternion.Inverse(yaw);
        if (LoadedHarvestSpots.Snapshot().Any(p=>{
            var delta=inverse*(p.transform.position-center);
            return Math.Abs(delta.x)<=half.x+2 && Math.Abs(delta.z)<=half.z+2;
        })) return false;
        var shader=Shader.Find("Universal Render Pipeline/Lit");
        if (shader==null || !shader.isSupported) shader=Shader.Find("Standard");
        if (shader==null || !shader.isSupported) return false;
        material=new Material(shader){name="Last Light coastal shale",color=new Color(.29f,.34f,.32f)};
        bluff=new GameObject("Drowned Ledger | Last Light headland");
        bluff.SetActive(false);
        bluff.transform.SetParent(transform,false);
        bluff.transform.SetPositionAndRotation(origin,yaw);
        bluff.transform.localScale=Vector3.one*scale;
        bluff.AddComponent<MeshFilter>().sharedMesh=mesh;
        bluff.AddComponent<MeshRenderer>().sharedMaterial=material;
        bool hasCollision = collisionRequested && TryAttachCollision(game,slots[0],center,half,inverse);
        bluff.SetActive(true);
        WinchCore.Log.Info("[Drowned Ledger] Last Light headland mounted behind native berth; " +
            (hasCollision ? "shore collider attached; boat contact unverified." :
             collisionRequested ? "shore collision withheld; visual only." : "visual only."));
        return true;
    }

    private static double PlanarGap(Vector3 world, Vector3 center, Vector3 half, Quaternion inverse)
    {
        var local=inverse*(world-center);
        double x=Math.Max(0,Math.Abs(local.x)-half.x);
        double z=Math.Max(0,Math.Abs(local.z)-half.z);
        return Math.Sqrt(x*x+z*z);
    }

    private bool TryAttachCollision(GameManager game, Transform slot, Vector3 center,
                                    Vector3 half, Quaternion inverse)
    {
        var rockLayer=LayerMask.NameToLayer("CollidesWithPlayer");
        var hullLayer=LayerMask.NameToLayer("Player");
        if (rockLayer<0 || hullLayer<0) return false;
        var hulls=game.Player.GetComponentsInChildren<Collider>()
            .Where(h=>h!=null && h.enabled && !h.isTrigger && h.gameObject.layer==hullLayer)
            .ToArray();
        if (hulls.Length==0) return false;
        // Require evidence that this layer is used by a real nearby pontoon
        // solid. Never change the game's collision rules or disable a collider.
        bool nativeWitness=DockUtil.GetAllDocks().Any(d=>d!=null && d.Data!=null &&
            d.Data.Id.StartsWith("dock.pontoon-",StringComparison.Ordinal) &&
            d.gameObject.activeInHierarchy && d.gameObject.scene.isLoaded &&
            (d.transform.position-center).sqrMagnitude<=150*150 &&
            d.GetComponentsInChildren<Collider>().Any(c=>c!=null && c.enabled && !c.isTrigger &&
                c.attachedRigidbody==null && c.gameObject.layer==rockLayer));
        double gap=hulls.Min(h=>PlanarGap(h.bounds.center,center,half,inverse)-h.bounds.extents.magnitude);
        if (!HeadlandCollisionRule.CanAttach(rockLayer,hullLayer,nativeWitness,
            Physics.GetIgnoreLayerCollision(rockLayer,hullLayer),gap,
            PlanarGap(slot.position,center,half,inverse))) return false;
        bluff.layer=rockLayer;
        var collider=bluff.AddComponent<MeshCollider>();
        collider.convex=false;
        collider.sharedMesh=mesh;
        bluff.AddComponent<LastLightContactWitness>();
        return true;
    }
}
#endif
