#if LAST_LIGHT_TERRAIN_DEV
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace DrownedLedger;

// A low surface current and a sparse starfield over the real fishing spot.
internal sealed class CosmicShoalLight : MonoBehaviour
{
    private const int Stars = 27;
    private const int RibbonSteps = 48;
    private const float Tau = 2*Mathf.PI;
    private readonly ParticleSystem.Particle[] points=new ParticleSystem.Particle[Stars];
    private Material material;
    private Texture2D texture;
    private Material currentMaterial;
    private Texture2D currentTexture;
    private Mesh currentMesh;
    private Transform current;
    private ParticleSystem particles;
    private GameManager game;
    private float next;

    internal static CosmicShoalLight Mount(HarvestPOI shoal, GameManager game)
    {
        var root=new GameObject("Last Light | Starwater shoal");
        root.transform.SetParent(shoal.transform,false);
        root.transform.position=new Vector3(shoal.transform.position.x,game.WaveController.WaterHeight,shoal.transform.position.z);
        try
        {
            var light=root.AddComponent<CosmicShoalLight>();
            light.game=game;
            if (light.Build()) return light;
        }
        catch(Exception ex) { LastLightWorkshopExit.Report("Starwater effect unavailable: "+ex.GetType().Name); }
        Destroy(root);
        return null;
    }

    private bool Build()
    {
        var shader=Shader.Find("Sprites/Default");
        if (shader!=null && shader.isSupported) material=new Material(shader);
        else
        {
            var native=Resources.FindObjectsOfTypeAll<ParticleSystemRenderer>().Select(r=>r.sharedMaterial)
                .FirstOrDefault(m=>m!=null && m.shader!=null && m.shader.isSupported &&
                    (m.HasProperty("_MainTex") || m.HasProperty("_BaseMap")));
            if (native==null) return false;
            material=new Material(native);
        }
        texture=new Texture2D(32,32,TextureFormat.RGBA32,false) { wrapMode=TextureWrapMode.Clamp };
        var pixels=new Color32[32*32];
        for(int y=0;y<32;y++)
        for(int x=0;x<32;x++)
        {
            float dx=(x-15.5f)/15.5f, dy=(y-15.5f)/15.5f;
            float radius=Mathf.Sqrt(dx*dx+dy*dy);
            float glow=Mathf.Pow(Mathf.Clamp01(1-radius),3)*.42f;
            float flare=Mathf.Pow(Mathf.Clamp01(1-Mathf.Min(Mathf.Abs(dx),Mathf.Abs(dy))*11),3)*Mathf.Clamp01(1-radius*1.3f)*.75f;
            pixels[y*32+x]=new Color32(255,255,255,(byte)Mathf.RoundToInt(255*Mathf.Clamp01(glow+flare)));
        }
        texture.SetPixels32(pixels);
        texture.Apply(false,true);
        if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex",texture);
        if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap",texture);
        if (material.HasProperty("_Color")) material.SetColor("_Color",Color.white);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor",Color.white);
        if (material.HasProperty("_TintColor")) material.SetColor("_TintColor",Color.white);
        particles=gameObject.AddComponent<ParticleSystem>();
        particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=particles.main;
        main.maxParticles=Stars;
        main.loop=true;
        main.simulationSpace=ParticleSystemSimulationSpace.Local;
        main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
        var emission=particles.emission;
        emission.enabled=false;
        var renderer=particles.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial=material;
        renderer.renderMode=ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        renderer.lightProbeUsage=LightProbeUsage.Off;
        particles.Play();
        BuildCurrent();
        LastLightWorkshopExit.Report("Starwater effect bound: "+material.shader.name+", surface ribbons and 27 sparks.");
        return true;
    }

    private void BuildCurrent()
    {
        const int length=128, width=16;
        currentTexture=new Texture2D(length,width,TextureFormat.RGBA32,false) { wrapMode=TextureWrapMode.Clamp };
        var rgba=new Color32[length*width];
        for (int row=0;row<width;row++)
        for (int col=0;col<length;col++)
        {
            float u=col/(float)(length-1);
            float cross=2*row/(float)(width-1)-1;
            float edge=Mathf.Pow(Mathf.Max(0,1-cross*cross),3);
            float filament=.54f+.22f*Mathf.Sin(u*Tau*3)+.22f*Mathf.Sin(u*Tau*7);
            float fade=Mathf.Min(1,Mathf.Min(u*8,(1-u)*7));
            rgba[row*length+col]=new Color32(255,255,255,(byte)Mathf.RoundToInt(255*edge*fade*filament));
        }
        currentTexture.SetPixels32(rgba);
        currentTexture.Apply(false,true);
        currentMaterial=new Material(material) { renderQueue=3000 };
        if (currentMaterial.HasProperty("_MainTex")) currentMaterial.SetTexture("_MainTex",currentTexture);
        if (currentMaterial.HasProperty("_BaseMap")) currentMaterial.SetTexture("_BaseMap",currentTexture);
        material.renderQueue=3001;
        int strip=(RibbonSteps+1)*2;
        var points=new Vector3[3*strip];
        var uv=new Vector2[points.Length];
        var hues=new Color[points.Length];
        var faces=new int[3*RibbonSteps*6];
        int triangle=0;
        for (int arm=0;arm<3;arm++)
        for (int step=0;step<=RibbonSteps;step++)
        {
            float t=step/(float)RibbonSteps;
            float angle=arm*Tau/3+t*3.7f;
            float distance=.44f+4.15f*t;
            float breadth=.12f+.48f*Mathf.Sin(t*Mathf.PI);
            var direction=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
            int i=arm*strip+step*2;
            points[i]=direction*(distance-breadth);
            points[i+1]=direction*(distance+breadth);
            uv[i]=new Vector2(t,0);
            uv[i+1]=new Vector2(t,1);
            var tint=Color.Lerp(new Color(.44f,.91f,.84f,.92f),new Color(.48f,.43f,.84f,.75f),t);
            hues[i]=hues[i+1]=tint;
            if (step==RibbonSteps) continue;
            faces[triangle++]=i; faces[triangle++]=i+2; faces[triangle++]=i+1;
            faces[triangle++]=i+1; faces[triangle++]=i+2; faces[triangle++]=i+3;
        }
        currentMesh=new Mesh { name="Last Light | Starwater current" };
        currentMesh.vertices=points;
        currentMesh.colors=hues;
        currentMesh.uv=uv;
        currentMesh.triangles=faces;
        currentMesh.RecalculateBounds();
        var surface=new GameObject("Last Light | Starwater ribbons");
        current=surface.transform;
        current.SetParent(transform,false);
        surface.AddComponent<MeshFilter>().sharedMesh=currentMesh;
        var renderer=surface.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=currentMaterial;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
    }

    private void Update()
    {
        if (particles==null || game?.Player==null || Time.unscaledTime<next) return;
        next=Time.unscaledTime+.05f;
        float distance=(game.Player.transform.position-transform.position).sqrMagnitude;
        if (distance>60*60)
        {
            if (particles.particleCount!=0) particles.Clear();
            if (current.gameObject.activeSelf) current.gameObject.SetActive(false);
            return;
        }
        if (!current.gameObject.activeSelf) current.gameObject.SetActive(true);
        float time=Time.time;
        float night=game.Time!=null && !game.Time.IsDaytime ? 1f : .75f;
        float visibility=Mathf.Clamp01((60-Mathf.Sqrt(distance))/18)*night;
        current.localPosition=Vector3.up*(.18f+.055f*Mathf.Sin(time*.65f));
        current.localRotation=Quaternion.Euler(0,-time*11,0);
        if (currentMaterial.HasProperty("_Color")) currentMaterial.SetColor("_Color",new Color(1,1,1,visibility));
        for(int i=0;i<Stars;i++)
        {
            int arm=i%3;
            float along=(i/3+.32f)/9f;
            float angle=time*.192f+arm*Tau/3+along*3.7f;
            float radius=.52f+along*4.1f;
            float shimmer=.55f+.45f*Mathf.Sin(time*2.3f+i*5.17f);
            var color=Color.Lerp(new Color(.31f,.79f,1),new Color(.72f,.29f,1),along);
            color.a=(.19f+.75f*shimmer)*visibility;
            points[i].position=new Vector3(Mathf.Cos(angle)*radius,.18f+.35f*(1-along)+shimmer*.15f,Mathf.Sin(angle)*radius);
            points[i].startColor=color;
            points[i].startSize=(.13f+shimmer*.33f)*(1.15f-along*.25f);
            points[i].startLifetime=2f;
            points[i].remainingLifetime=2f;
        }
        particles.SetParticles(points,Stars);
    }

    private void OnDestroy()
    {
        if (material!=null) Destroy(material);
        if (texture!=null) Destroy(texture);
        if (currentMaterial!=null) Destroy(currentMaterial);
        if (currentTexture!=null) Destroy(currentTexture);
        if (currentMesh!=null) Destroy(currentMesh);
    }
}
#endif
