#if LAST_LIGHT_TERRAIN_DEV
using System;
using System.Linq;
using UnityEngine;

namespace DrownedLedger;

internal static class LastLightStockScenery
{
    // Read shared renderer assets from already loaded retail scenery. Never
    // instantiate the source object, its colliders, scripts, audio, or POIs.
    internal static int Mount(GameObject island, Bounds footprint)
    {
        var rocks = UnityEngine.Object.FindObjectsOfType<MeshFilter>()
            .Where(f => f != null && f.gameObject.scene.isLoaded &&
                (f.transform.position-island.transform.position).sqrMagnitude <= 600f*600f)
            .Select(f => new { Filter=f, Mesh=f.sharedMesh, Renderer=f.GetComponent<MeshRenderer>() })
            .Where(x => x.Mesh != null && IsRock(x.Mesh.name) && x.Renderer != null &&
                x.Renderer.enabled && !x.Renderer.isPartOfStaticBatch && x.Mesh.vertexCount >= 12 &&
                x.Mesh.vertexCount <= 2200 && x.Mesh.subMeshCount == 1 &&
                x.Mesh.bounds.size.x > .05f && x.Mesh.bounds.size.y > .05f && x.Mesh.bounds.size.z > .05f)
            .Select(x => new { x.Filter, x.Mesh, Materials=x.Renderer.sharedMaterials })
            .Where(x => x.Materials.Length == 1 && x.Materials[0] != null &&
                x.Materials[0].shader != null && x.Materials[0].shader.isSupported)
            .OrderBy(x => (x.Filter.transform.position-island.transform.position).sqrMagnitude)
            .ThenBy(x => x.Mesh.name, StringComparer.Ordinal)
            .Take(24).ToArray();
        if (rocks.Length == 0) return 0;

        int placed=0;
        var size=footprint.size;
        for (int i=0;i<2;i++)
        {
            var stock=rocks.FirstOrDefault(r=>r.Mesh != rocks[0].Mesh && i==1) ?? rocks[0];
            // Fit to two small interior spaces above the existing headland,
            // not to arbitrary world positions or the approach to the dock.
            var target=new Vector3(size.x*.21f,size.y*.43f,size.z*.24f);
            var center=footprint.center+new Vector3(size.x*(i==0?-.15f:.14f),size.y*.19f,-size.z*.12f);
            var bounds=stock.Mesh.bounds;
            var source=bounds.size;
            var scale=Mathf.Min(target.x/source.x,Mathf.Min(target.y/source.y,target.z/source.z));
            if (!(scale>0 && scale<30)) continue;
            var child=new GameObject("Last Light | native shale " + (i+1));
            child.transform.SetParent(island.transform,false);
            child.transform.localScale=Vector3.one*scale;
            child.transform.localRotation=i==0?Quaternion.identity:Quaternion.Euler(0,180,0);
            child.transform.localPosition=center-child.transform.localRotation*(bounds.center*scale);
            child.AddComponent<MeshFilter>().sharedMesh=stock.Mesh;
            child.AddComponent<MeshRenderer>().sharedMaterial=stock.Materials[0];
            placed++;
        }
        return placed;
    }

    private static bool IsRock(string name) =>
        (name.IndexOf("rock",StringComparison.OrdinalIgnoreCase)>=0 ||
         name.IndexOf("cliff",StringComparison.OrdinalIgnoreCase)>=0 ||
         name.IndexOf("basalt",StringComparison.OrdinalIgnoreCase)>=0) &&
        name.IndexOf("combined",StringComparison.OrdinalIgnoreCase)<0 &&
        name.IndexOf("collision",StringComparison.OrdinalIgnoreCase)<0 &&
        name.IndexOf("ice",StringComparison.OrdinalIgnoreCase)<0;
}
#endif
