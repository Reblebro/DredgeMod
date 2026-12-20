#if LAST_LIGHT_TERRAIN_DEV
using System;
using UnityEngine;

namespace DrownedLedger;

internal static class LastLightSlate
{
    internal static Texture2D Dress(Mesh mesh, Material mat)
    {
        bool baseMap=mat.HasProperty("_BaseMap");
        bool main=mat.HasProperty("_MainTex");
        if (!baseMap && !main) return null;
        var v=mesh.vertices;
        var uv=new Vector2[v.Length];
        for(int i=0;i<v.Length;i++)
            uv[i]=new Vector2((v[i].x+v[i].y*.35f)/26f,(v[i].z*.35f+v[i].y*.9f)/15f);
        mesh.uv=uv;
        const int width=128;
        var pixels=new Color32[width*width];
        for(int y=0;y<width;y++)
        for(int x=0;x<width;x++)
        {
            // Broad diagonal seams, broken at the edges; no external texture.
            float s=2f*Mathf.PI/width;
            float ledge=Mathf.Sin(s*(y*4+x)*1f+.45f*Mathf.Sin(x*s*3));
            float cloud=Mathf.Sin(s*(x*2-y))*.5f+.5f;
            int hash=unchecked((x*73856093)^(y*19349663));
            float grain=(hash&15)-7.5f;
            float seam=ledge<-.72f?-13:ledge>.8f?10:0;
            byte Color(float tone)=>(byte)Mathf.Clamp(tone+seam+cloud*8+grain*.4f,0,255);
            pixels[x+y*width]=new Color32(Color(69),Color(77),Color(71),255);
        }
        var tile=new Texture2D(width,width,TextureFormat.RGBA32,true);
        tile.name="Last Light | rain-dark shale";
        tile.wrapMode=TextureWrapMode.Repeat;
        tile.filterMode=FilterMode.Trilinear;
        try
        {
            tile.SetPixels32(pixels);
            tile.Apply(true,true);
            if (baseMap) mat.SetTexture("_BaseMap",tile);
            if (main) mat.SetTexture("_MainTex",tile);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color",UnityEngine.Color.white);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor",UnityEngine.Color.white);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness",.23f);
            return tile;
        }
        catch { UnityEngine.Object.Destroy(tile); throw; }
    }
}
#endif
