#if LAST_LIGHT_TERRAIN_DEV
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace DrownedLedger;

internal sealed class LastLightWorkshopSet : MonoBehaviour
{
    private readonly List<Material> paints=new();
    private readonly List<Mesh> meshes=new();
    private readonly Dictionary<Material,HarborMesh> sections=new();
    private readonly List<(SpriteRenderer Sprite,Vector3 Position,float Offset)> lanterns=new();
    private Texture2D lanternTexture;
    private Sprite lanternSprite;
    private Material lanternMaterial;
    private Mesh ground;
    private Material cedar, paleWood, iron, roof, blueRoof, stone, lightStone, beaconStone, moss, amber;
    private Vector3 bench;

    internal static bool Mount(GameObject headland,Mesh shape,Material fallback)
    {
        if (headland==null || shape==null || fallback==null || !Surface(shape,2,4,out float height)) return false;
        var set=new GameObject("Last Light | lighthouse and chart house");
        set.transform.SetParent(headland.transform,false);
        var art=set.AddComponent<LastLightWorkshopSet>();
        art.ground=shape;
        art.bench=new Vector3(2,height,4);
        try
        {
            art.CreatePaints(fallback);
            art.BuildHouse();
            art.BuildBeacon();
            art.DressYard();
            art.RenderDetails();
            art.DressCoast(headland.GetComponent<MeshRenderer>());
            return true;
        }
        catch
        {
            set.SetActive(false);
            Destroy(set);
            throw;
        }
    }

    private void CreatePaints(Material fallback)
    {
        var shader=fallback.shader;
        LastLightWorkshopExit.Report("Harbor material "+shader.name+" palette: "+string.Join(", ",
            Enumerable.Range(0,shader.GetPropertyCount())
                .Where(i=>shader.GetPropertyType(i)==ShaderPropertyType.Color)
                .Select(i=>shader.GetPropertyName(i))));
        cedar=Paint(fallback,"Tarred cedar",new Color(.44f,.32f,.24f));
        paleWood=Paint(fallback,"Salt-worn boards",new Color(.65f,.51f,.37f));
        iron=Paint(fallback,"Grey iron",new Color(.13f,.16f,.19f));
        roof=Paint(fallback,"Green copper",new Color(.29f,.43f,.43f));
        blueRoof=Paint(fallback,"Blue copper",new Color(.36f,.52f,.55f));
        stone=Paint(fallback,"Wave-dark basalt",new Color(.22f,.26f,.265f));
        lightStone=Paint(fallback,"Dry shale",new Color(.40f,.405f,.356f));
        beaconStone=Paint(fallback,"Beacon limewash",new Color(.70f,.68f,.57f));
        moss=Paint(fallback,"Saltgrass",new Color(.38f,.46f,.26f));
        amber=Paint(fallback,"Lantern glass",new Color(1f,.67f,.32f));
    }

    private Material Paint(Material original,string label,Color color)
    {
        var material=new Material(original){name="Last Light | "+label};
        paints.Add(material);
        bool tinted=false;
        foreach (var property in new[]{"_BaseColor","_Color","_TintColor","_AlbedoColor","_MainColor"})
        {
            if (!material.HasProperty(property)) continue;
            material.SetColor(property,color);
            tinted=true;
        }
        if (tinted) return material;
        // Retail shaders can expose their palette with Shader Graph property names.
        var shader=material.shader;
        for(int i=0;i<shader.GetPropertyCount();i++)
        {
            if (shader.GetPropertyType(i)!=ShaderPropertyType.Color) continue;
            string description=shader.GetPropertyDescription(i);
            if (description.IndexOf("emission",StringComparison.OrdinalIgnoreCase)>=0 ||
                description.IndexOf("fog",StringComparison.OrdinalIgnoreCase)>=0) continue;
            string property=shader.GetPropertyName(i);
            if (material.HasProperty(property)) material.SetColor(property,color);
        }
        return material;
    }

    private void DressCoast(MeshRenderer original)
    {
        if (original==null) return;
        var points=ground.vertices;
        var faces=ground.triangles;
        var ash=new HarborMesh();
        var bluff=new HarborMesh();
        var grass=new HarborMesh();
        var shore=new HarborMesh();
        for (int i=0;i+2<faces.Length;i+=3)
        {
            var a=points[faces[i]]; var b=points[faces[i+1]]; var c=points[faces[i+2]];
            var center=(a+b+c)/3;
            var normal=Vector3.Cross(b-a,c-a).normalized;
            bool ridge=center.y>1.8f && normal.y>.48f;
            bool inland=center.x*center.x+center.z*center.z<155;
            HarborMesh band=center.y<-.32f ? shore : normal.y<.58f ? ash :
                ridge && inland && center.x<-3 ? grass : bluff;
            band.Face(a,b,c);
        }
        // Use a separate render mesh. The registered solid retains its original triangles.
        Render("weathered ridge",bluff,lightStone);
        Render("basalt ledges",ash,stone);
        Render("tufted ridge",grass,moss);
        Render("wet shoreline",shore,stone);
        original.enabled=false;
    }

    private void BuildHouse()
    {
        var orientation=Quaternion.Euler(0,-8,0);
        Vector3 Point(float x,float y,float z) => bench+orientation*new Vector3(x,y,z);
        void Timber(Vector3 p,Vector3 size,Material m) => Box(m,bench+orientation*p,size,orientation);
        void Framing(Vector3 a,Vector3 b,float width,Material m) =>
            Beam(m,Point(a.x,a.y,a.z),Point(b.x,b.y,b.z),width);
        for(int i=0;i<12;i++)
            Timber(new Vector3(-5+i*.9f,.30f,.18f),new Vector3(.83f,.35f,7.35f),i%3==0?cedar:paleWood);
        foreach (int side in new[]{-1,1})
        {
            Framing(new Vector3(side*4.65f,.2f,3.25f),new Vector3(side*4.65f,5.92f,3.25f),.44f,cedar);
            Framing(new Vector3(side*4.65f,.2f,-3.0f),new Vector3(side*4.65f,5.87f,-3.0f),.50f,cedar);
            Framing(new Vector3(side*4.65f,3.5f,3.25f),new Vector3(side*3.27f,5.6f,3.25f),.24f,paleWood);
            Framing(new Vector3(side*4.65f,5.85f,-3.5f),new Vector3(side*4.65f,5.85f,3.8f),.32f,cedar);
            for (int row=0;row<7;row++)
            {
                float y=.68f+row*.71f;
                Timber(new Vector3(side*4.57f,y,-1.8f),new Vector3(.24f,.65f,2.35f),row%3==0?paleWood:cedar);
            }
            for (int panel=0;panel<7;panel++)
            {
                float x=(panel-3)*1.63f;
                Box(panel%3==1?blueRoof:roof,Point(x,6.86f,side*1.92f),new Vector3(1.62f,.24f,4.58f),Quaternion.Euler(side*29,-8,0));
                Framing(new Vector3(x-.82f,7.95f,0),new Vector3(x-.82f,5.85f,side*3.98f),.13f,iron);
            }
        }
        Framing(new Vector3(-5.85f,7.98f,0),new Vector3(5.85f,7.98f,0),.36f,iron);
        Framing(new Vector3(-5.7f,5.80f,3.92f),new Vector3(5.7f,5.80f,3.92f),.31f,paleWood);
        for(int i=0;i<11;i++)
            Timber(new Vector3(-4.4f+.86f*i,2.88f,-2.97f),new Vector3(.79f,5.2f,.30f),i%4==0?paleWood:cedar);
        Timber(new Vector3(-.65f,2.17f,.10f),new Vector3(5.8f,.34f,1.52f),paleWood);
        foreach (int side in new[]{-1,1})
            Timber(new Vector3(-.65f+side*2.36f,1.13f,.10f),new Vector3(.43f,1.98f,.48f),cedar);
        Timber(new Vector3(-1.44f,2.46f,.22f),new Vector3(1.34f,.18f,1.06f),blueRoof);
        Timber(new Vector3(-1.23f,2.61f,.11f),new Vector3(.57f,.11f,.69f),paleWood);
        Timber(new Vector3(.73f,2.45f,.46f),new Vector3(.34f,.22f,.56f),iron);
        var lamp=Point(3.35f,4.78f,3.68f);
        Beam(iron,Point(3.35f,5.83f,3.67f),lamp,.08f);
        Box(iron,lamp+Vector3.up*.17f,new Vector3(.73f,.94f,.65f),Quaternion.identity);
        Box(amber,lamp,new Vector3(.57f,.58f,.69f),Quaternion.identity);
        Glow(lamp,new Color(1f,.65f,.32f,.76f),2.45f,.52f);
    }

    private void BuildBeacon()
    {
        if (!Surface(ground,-8.8f,1.3f,out float y)) return;
        var foot=new Vector3(-8.8f,y,1.3f);
        Column(stone,foot,0,3.6f,2.05f,1.42f,7);
        Column(beaconStone,foot,3.55f,8.65f,1.42f,.94f,7);
        Column(stone,foot,6.55f,6.96f,1.16f,1.13f,7);
        Column(iron,foot,8.58f,8.94f,1.54f,1.54f,8);
        Column(amber,foot,8.95f,10.22f,1.06f,1.02f,8);
        for(int i=0;i<8;i++)
        {
            float angle=i*Mathf.PI/4;
            var offset=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*1.04f;
            Beam(iron,foot+offset+Vector3.up*8.85f,foot+offset+Vector3.up*10.32f,.11f);
        }
        Column(roof,foot,10.19f,11.76f,1.48f,.20f,8);
        Column(iron,foot,11.63f,12.22f,.22f,0,6);
        Glow(foot+Vector3.up*9.6f,new Color(1f,.67f,.34f,.9f),4.4f,1.23f);
    }

    private void DressYard()
    {
        foreach (var (x,z,size) in new (float,float,float)[]{(-3.7f,7.8f,1.45f),(6.3f,7.6f,1.28f),
            (7.95f,5.8f,1.6f),(-1.5f,9.6f,1.06f)})
        {
            if (!Surface(ground,x,z,out float height)) continue;
            var at=new Vector3(x,height,z);
            Box(cedar,at+Vector3.up*size*.5f,new Vector3(size,size,size*.89f),Quaternion.Euler(0,x*4,0));
            for (int row=0;row<3;row++)
                Box(paleWood,at+Vector3.up*(.2f+row*.32f)*size,new Vector3(size*1.02f,.16f*size,size*.92f),Quaternion.Euler(0,x*4,0));
        }
        foreach (var (x,z,radius) in new (float,float,float)[]{(-11,6,1.7f),(-7,8,1.6f),(-3,11,1.2f),(4,11,1.3f),(9,8,1.8f),
            (-7,-4,1.9f),(-2,-7,1.5f),(8,-5,1.7f),(12,1,1.1f)})
        {
            if (!Surface(ground,x,z,out float height)) continue;
            var at=new Vector3(x,height-.22f,z);
            Column(stone,at,0,radius*.54f,radius,radius*.68f,5);
            Column(lightStone,at,radius*.54f,radius*.84f,radius*.68f,radius*.22f,5);
        }
        for(int i=0;i<38;i++)
        {
            float angle=i*2.399963f;
            float radius=8.3f+(i%7)*.74f;
            float x=Mathf.Cos(angle)*radius,z=Mathf.Sin(angle)*radius;
            if (z>1 && Mathf.Abs(x-2)<5.8f || Mathf.Abs(x+8.8f)<2.6f && Mathf.Abs(z-1.3f)<2.1f) continue;
            if (!Surface(ground,x,z,out float height) || height<.3f) continue;
            var root=new Vector3(x,height,z);
            for(int blade=0;blade<3;blade++)
            {
                var turn=Quaternion.Euler(0,i*31+blade*68,0);
                var tip=root+turn*new Vector3(.09f,.58f+(i%4)*.21f,.27f);
                var a=root+turn*Vector3.left*.13f;
                var b=root+turn*Vector3.right*.13f;
                var batch=Section(moss);
                batch.Face(a,tip,b);
                batch.Face(b,tip,a);
            }
        }
    }

    private void Glow(Vector3 position,Color tint,float size,float offset)
    {
        if (lanternTexture==null)
        {
            var shader=Shader.Find("Sprites/Default");
            if (shader==null || !shader.isSupported) return;
            lanternMaterial=new Material(shader){name="Last Light | lantern glow"};
            lanternTexture=new Texture2D(64,64,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[64*64];
            for(int y=0;y<64;y++)
            for(int x=0;x<64;x++)
            {
                float d=Vector2.Distance(new Vector2(x,y),new Vector2(31.5f,31.5f))/31.5f;
                var light=Mathf.Exp(-d*d*5f)*Mathf.Clamp01(1-d);
                pixels[y*64+x]=new Color32(255,238,214,(byte)Mathf.RoundToInt(light*255));
            }
            lanternTexture.SetPixels32(pixels);
            lanternTexture.Apply(false,true);
            lanternSprite=Sprite.Create(lanternTexture,new Rect(0,0,64,64),new Vector2(.5f,.5f),64);
        }
        var lamp=new GameObject("Last Light | lantern light");
        lamp.transform.SetParent(transform,false);
        lamp.transform.localPosition=position;
        lamp.transform.localScale=Vector3.one*size;
        var glow=lamp.AddComponent<SpriteRenderer>();
        glow.sprite=lanternSprite;
        glow.sharedMaterial=lanternMaterial;
        glow.color=tint;
        lanterns.Add((glow,position,offset));
    }

    private void LateUpdate()
    {
        var cam=Camera.main;
        if (lanterns.Count==0 || cam==null) return;
        var cameraTransform=cam.transform;
        var localEye=transform.InverseTransformPoint(cameraTransform.position);
        foreach (var (sprite,source,offset) in lanterns)
        {
            if (sprite==null) continue;
            sprite.transform.localPosition=source+(localEye-source).normalized*offset;
            sprite.transform.rotation=cameraTransform.rotation;
        }
    }

    private HarborMesh Section(Material paint)
    {
        if (!sections.TryGetValue(paint,out var mesh)) sections.Add(paint,mesh=new HarborMesh());
        return mesh;
    }

    private void RenderDetails()
    {
        foreach(var pair in sections) Render(pair.Key.name,pair.Value,pair.Key);
        sections.Clear();
    }

    private void Render(string label,HarborMesh source,Material paint)
    {
        if (source.Empty) return;
        var group=new GameObject(label);
        group.transform.SetParent(transform,false);
        var mesh=source.Build(label);
        meshes.Add(mesh);
        group.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=group.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=paint;
        renderer.receiveShadows=true;
    }

    private void Beam(Material paint,Vector3 a,Vector3 b,float width)
    {
        var direction=b-a;
        Box(paint,(a+b)*.5f,new Vector3(width,direction.magnitude,width),
            Quaternion.FromToRotation(Vector3.up,direction.normalized));
    }

    private void Box(Material paint,Vector3 at,Vector3 full,Quaternion rotation)
    {
        var mesh=Section(paint);
        var half=full/2;
        Vector3 P(int x,int y,int z)=>at+rotation*new Vector3(half.x*x,half.y*y,half.z*z);
        var a=P(-1,-1,-1); var b=P(1,-1,-1); var c=P(1,1,-1); var d=P(-1,1,-1);
        var e=P(-1,-1,1); var f=P(1,-1,1); var g=P(1,1,1); var h=P(-1,1,1);
        mesh.Quad(a,d,c,b); mesh.Quad(e,f,g,h); mesh.Quad(a,e,h,d);
        mesh.Quad(b,c,g,f); mesh.Quad(d,h,g,c); mesh.Quad(e,a,b,f);
    }

    private void Column(Material paint,Vector3 foot,float bottom,float top,float r0,float r1,int sides)
    {
        var mesh=Section(paint);
        Vector3 Edge(int i,float y,float radius)
        {
            float angle=i*Mathf.PI*2/sides;
            return foot+new Vector3(Mathf.Cos(angle)*radius,y,Mathf.Sin(angle)*radius);
        }
        for(int i=0;i<sides;i++)
        {
            var low=Edge(i,bottom,r0);
            var high=Edge(i,top,r1);
            var next=Edge(i+1,top,r1);
            if (r1>0)
            {
                mesh.Quad(low,high,next,Edge(i+1,bottom,r0));
                mesh.Face(foot+Vector3.up*top,next,high);
            }
            else mesh.Face(low,high,Edge(i+1,bottom,r0));
        }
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
        foreach(var mat in paints) if (mat!=null) Destroy(mat);
        foreach(var mesh in meshes) if (mesh!=null) Destroy(mesh);
        if (lanternMaterial!=null) Destroy(lanternMaterial);
        if (lanternSprite!=null) Destroy(lanternSprite);
        if (lanternTexture!=null) Destroy(lanternTexture);
    }

    private sealed class HarborMesh
    {
        private readonly List<Vector3> vertices=new();
        private readonly List<Vector2> uv=new();
        internal bool Empty => vertices.Count==0;

        internal void Face(Vector3 a,Vector3 b,Vector3 c)
        {
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            var normal=Vector3.Cross(b-a,c-a);
            bool top=Mathf.Abs(normal.y)>Mathf.Max(Mathf.Abs(normal.x),Mathf.Abs(normal.z));
            Vector2 Map(Vector3 p)=>top?new Vector2(p.x,p.z)*.23f:
                new Vector2(Mathf.Abs(normal.x)>Mathf.Abs(normal.z)?p.z:p.x,p.y)*.23f;
            uv.Add(Map(a)); uv.Add(Map(b)); uv.Add(Map(c));
        }

        internal void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {
            Face(a,b,c); Face(a,c,d);
        }

        internal Mesh Build(string label)
        {
            var mesh=new Mesh { name=label };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(Enumerable.Range(0,vertices.Count).ToArray(),0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
#endif
