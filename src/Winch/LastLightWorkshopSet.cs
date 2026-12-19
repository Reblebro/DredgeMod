#if LAST_LIGHT_TERRAIN_DEV
using System;
using UnityEngine;

namespace DrownedLedger;

// The player sees this behind the existing dock camera. The skirt of the
// terrain and the boat lane are unmodified; these props are visual only.
internal sealed class LastLightWorkshopSet : MonoBehaviour
{
    private Material wood,roof,light;
    private static readonly int BaseColor=Shader.PropertyToID("_BaseColor");
    private static readonly int TintColor=Shader.PropertyToID("_Color");
    internal static bool Mount(GameObject headland,Mesh shape,Material fallback)
    {
        if (headland==null || shape==null || !Surface(shape,3f,4f,out float height) || height<.15f) return false;
        var set=new GameObject("Last Light | harbor workshop");
        set.transform.SetParent(headland.transform,false);
        set.transform.localPosition=new Vector3(3f,height,4f);
        var workshop=set.AddComponent<LastLightWorkshopSet>();
        var shader=Shader.Find("Universal Render Pipeline/Lit");
        if (shader==null || !shader.isSupported) shader=Shader.Find("Standard");
        workshop.wood=Paint(shader,fallback,new Color(.25f,.16f,.095f));
        workshop.roof=Paint(shader,fallback,new Color(.17f,.29f,.24f));
        workshop.light=Paint(shader,fallback,new Color(1f,.59f,.21f));
        workshop.Build();
        return true;
    }

    private void Build()
    {
        // Slight lean on the tin roof, local +Z facing the mooring.
        Box("shingled roof",new Vector3(0,6.3f,0),new Vector3(9.8f,.36f,6.4f),roof,11);
        Box("rear wall",new Vector3(0,2.8f,-2.75f),new Vector3(8.6f,5.6f,.30f),wood);
        for (int side=-1;side<=1;side+=2)
        {
            Box("front post",new Vector3(side*4.15f,2.75f,2.6f),new Vector3(.42f,5.5f,.40f),wood);
            Box("rear post",new Vector3(side*4.15f,3.15f,-2.7f),new Vector3(.42f,6.3f,.40f),wood);
            Box("bench leg",new Vector3(side*2.15f,.89f,.7f),new Vector3(.45f,1.8f,.53f),wood);
        }
        Box("workbench",new Vector3(0,1.9f,.7f),new Vector3(5.75f,.42f,1.65f),wood);
        Box("tool chest",new Vector3(-2f,2.38f,.7f),new Vector3(1.15f,.54f,.89f),roof);
        Box("bench lantern",new Vector3(1.85f,2.56f,.75f),new Vector3(.62f,.78f,.55f),light);
        Box("lower crate",new Vector3(3.25f,.56f,1.5f),new Vector3(1.35f,1.1f,1.28f),wood);
    }

    private void Box(string label,Vector3 p,Vector3 size,Material m,float pitch=0)
    {
        var b=GameObject.CreatePrimitive(PrimitiveType.Cube);
        b.name="Last Light | "+label;
        b.transform.SetParent(transform,false);
        b.transform.localPosition=p;
        b.transform.localRotation=Quaternion.Euler(pitch,0,0);
        b.transform.localScale=size;
        var collider=b.GetComponent<Collider>();
        collider.enabled=false;
        Destroy(collider);
        b.GetComponent<MeshRenderer>().sharedMaterial=m;
    }

    private static Material Paint(Shader shader,Material fallback,Color color)
    {
        var m=shader!=null && shader.isSupported?new Material(shader):new Material(fallback);
        if (m.HasProperty(BaseColor)) m.SetColor(BaseColor,color);
        if (m.HasProperty(TintColor)) m.SetColor(TintColor,color);
        return m;
    }

    internal static bool Surface(Mesh mesh,float x,float z,out float height)
    {
        height=float.NegativeInfinity;
        var v=mesh.vertices; var t=mesh.triangles;
        for(int j=0;j+2<t.Length;j+=3)
        {
            var a=v[t[j]]; var b=v[t[j+1]]; var c=v[t[j+2]];
            float det=(b.z-c.z)*(a.x-c.x)+(c.x-b.x)*(a.z-c.z);
            if (Math.Abs(det)<.001f) continue;
            float u=((b.z-c.z)*(x-c.x)+(c.x-b.x)*(z-c.z))/det;
            float w=((c.z-a.z)*(x-c.x)+(a.x-c.x)*(z-c.z))/det;
            float last=1-u-w;
            if (u>=0 && w>=0 && last>=0) height=Math.Max(height,u*a.y+w*b.y+last*c.y);
        }
        return !float.IsInfinity(height) && !float.IsNaN(height);
    }

    private void OnDestroy()
    {
        foreach(var m in new[]{wood,roof,light}) if (m!=null) Destroy(m);
    }
}
#endif
