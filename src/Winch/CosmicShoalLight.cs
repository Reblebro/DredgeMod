#if LAST_LIGHT_TERRAIN_DEV
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace DrownedLedger;

// A small animated starfield over the real fishing spot. Native bubbles and prompts remain visible.
internal sealed class CosmicShoalLight : MonoBehaviour
{
    private const int Stars = 36;
    private const float Tau = 2*Mathf.PI;
    private readonly ParticleSystem.Particle[] points=new ParticleSystem.Particle[Stars];
    private Material material;
    private Texture2D texture;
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
            float glow=Mathf.Pow(Mathf.Clamp01(1-radius),2);
            float flare=Mathf.Pow(Mathf.Clamp01(1-Mathf.Min(Mathf.Abs(dx),Mathf.Abs(dy))*8),2)*Mathf.Clamp01(1-radius*1.4f)*.35f;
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
        LastLightWorkshopExit.Report("Starwater effect bound: "+material.shader.name+", 36 billboards, no additional lights.");
        return true;
    }

    private void Update()
    {
        if (particles==null || game?.Player==null || Time.unscaledTime<next) return;
        next=Time.unscaledTime+.05f;
        if ((game.Player.transform.position-transform.position).sqrMagnitude>60*60)
        {
            if (particles.particleCount!=0) particles.Clear();
            return;
        }
        float time=Time.time;
        for(int i=0;i<Stars;i++)
        {
            int arm=i%3;
            float along=(i/3)/11f;
            float angle=time*.29f+arm*Tau/3+along*3.4f;
            float radius=.35f+along*3.75f;
            float shimmer=.55f+.45f*Mathf.Sin(time*2.3f+i*5.17f);
            var color=Color.Lerp(new Color(.31f,.79f,1),new Color(.72f,.29f,1),along);
            color.a=.35f+.55f*shimmer;
            points[i].position=new Vector3(Mathf.Cos(angle)*radius,.18f+.35f*(1-along)+shimmer*.15f,Mathf.Sin(angle)*radius);
            points[i].startColor=color;
            points[i].startSize=(.25f+shimmer*.28f)*(1.15f-along*.25f);
            points[i].startLifetime=2f;
            points[i].remainingLifetime=2f;
        }
        particles.SetParticles(points,Stars);
    }

    private void OnDestroy()
    {
        if (material!=null) Destroy(material);
        if (texture!=null) Destroy(texture);
    }
}
#endif
