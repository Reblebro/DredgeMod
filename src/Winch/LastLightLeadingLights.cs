#if LAST_LIGHT_TERRAIN_DEV
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace DrownedLedger;

// A visible entrance, not a substitute for proof of navigability. No Light
// component, physics body, stock map changes, or guidance that steers the boat.
internal static class LastLightLeadingLights
{
    private static readonly float[] Along = {3f, 6f, 9f};
    private const float Rail = 3.5f;

    internal static Material TryMount(GameObject root, Vector3 slot, Vector3 outward,
                                      float water, WaveController wave, float parentScale, Material fallback, out Mesh mesh)
    {
        mesh=null;
        outward.y=0;
        if (outward.sqrMagnitude<.5f) return null;
        outward.Normalize();
        var side=new Vector3(-outward.z,0,outward.x);
        var fish=LoadedHarvestSpots.Snapshot().Select(p=>p.transform.position).ToArray();
        var spots=new Vector3[Along.Length*2];
        for (int i=0; i<Along.Length; ++i)
        for (int bank=0; bank<2; ++bank)
        {
            var at=slot+outward*Along[i]+side*(bank==0 ? Rail : -Rail);
            at.y=water;
            var depth=wave.SampleWaterDepthAtPosition(at);
            if (!(depth>0) || float.IsInfinity(depth) ||
                fish.Any(p=>(new Vector2(at.x-p.x,at.z-p.z)).sqrMagnitude<4) ||
                Physics.CheckBox(at+Vector3.up*.35f,new Vector3(.45f,.7f,.45f),Quaternion.identity,
                                 Physics.AllLayers,QueryTriggerInteraction.Ignore)) return null;
            spots[i*2+bank]=at;
        }

        var shader=Shader.Find("Universal Render Pipeline/Unlit");
        if (shader==null || !shader.isSupported) shader=Shader.Find("Unlit/Color");
        bool ownUnlit=shader!=null && shader.isSupported;
        if (!ownUnlit && (fallback==null || fallback.shader==null || !fallback.shader.isSupported))
            return null;

        var tint=new Color(.95f,.64f,.23f);
        var markerMaterial=ownUnlit ? new Material(shader) : new Material(fallback);
        markerMaterial.name="Last Light harbor amber";
        // URP uses BaseColor; the legacy fallback uses Color.
        if (markerMaterial.HasProperty("_BaseColor")) markerMaterial.SetColor("_BaseColor",tint);
        if (markerMaterial.HasProperty("_Color")) markerMaterial.SetColor("_Color",tint);
        if (!ownUnlit && markerMaterial.HasProperty("_EmissionColor"))
        {
            markerMaterial.EnableKeyword("_EMISSION");
            markerMaterial.SetColor("_EmissionColor",tint);
        }
        var group=new GameObject("Last Light | channel lanterns");
        group.SetActive(false);
        group.transform.SetParent(root.transform,false);
        try
        {
            mesh=new Mesh{name="Last Light spar mesh"};
            mesh.vertices=new[] {
                new Vector3(-.5f,-.5f,-.5f),new Vector3(.5f,-.5f,-.5f),
                new Vector3(.5f,.5f,-.5f),new Vector3(-.5f,.5f,-.5f),
                new Vector3(-.5f,-.5f,.5f),new Vector3(.5f,-.5f,.5f),
                new Vector3(.5f,.5f,.5f),new Vector3(-.5f,.5f,.5f) };
            mesh.triangles=new[] {0,2,1,0,3,2, 4,5,6,4,6,7, 0,4,7,0,7,3,
                                  1,2,6,1,6,5, 3,7,6,3,6,2, 0,1,5,0,5,4};
            mesh.RecalculateBounds();
            foreach (var point in spots)
            {
                var lamp=new GameObject("Amber spar");
                lamp.transform.SetParent(group.transform,false);
                lamp.transform.position=point+Vector3.up*.52f;
                lamp.transform.rotation=Quaternion.Euler(0,45,0);
                // The island root uses the mesh scale. Preserve world size.
                lamp.transform.localScale=new Vector3(.22f,.8f,.22f)/parentScale;
                lamp.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=lamp.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=markerMaterial;
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.receiveShadows=false;
            }
            group.SetActive(true);
            return markerMaterial;
        }
        catch
        {
            group.SetActive(false);
            UnityEngine.Object.Destroy(group);
            UnityEngine.Object.Destroy(markerMaterial);
            if (mesh!=null) UnityEngine.Object.Destroy(mesh);
            mesh=null;
            throw;
        }
    }
}
#endif
