using System.Collections.Generic;
using UnityEngine;

public partial class BaseDistrict
{
    readonly List<Material> shopMaterials=new();
    readonly List<Mesh> shopMeshes=new();
    Texture2D shopTile;

    // Four staggered rows of warm white ceramic with narrow recessed
    // grout lines. One repeat is 1.2 m wide and 0.6 m high.
    static Texture2D Ceramic()
    {
        const int width=512, height=256;
        var tile=new Texture2D(width,height,TextureFormat.RGB24,true)
            {name="Ivory ceramic",wrapMode=TextureWrapMode.Repeat,anisoLevel=4};
        var pixels=new Color32[width*height];
        var noise=new System.Random(352);
        for (int y=0;y<height;y++)
        for (int x=0;x<width;x++)
        {
            int row=y/64,shifted=(x+64*(row%2))%width;
            int u=shifted%128,v=y%64;
            int edge=Mathf.Min(Mathf.Min(u,127-u),Mathf.Min(v,63-v));
            int value=235+((shifted/128*7+row*11)%9)+noise.Next(-2,3);
            if (edge==0) value=172+noise.Next(-5,6);
            else if (edge<=2) value+=(u<3 || v>60 ? 4 : -5)*(3-edge);
            pixels[y*width+x]=new Color32((byte)value,(byte)(value-2),(byte)(value-9),255);
        }
        tile.SetPixels32(pixels);
        tile.Apply(true,!Application.isEditor);
        return tile;
    }

    static void ProtectStaff(Transform store)
    {
        foreach (var name in new[]{"CuratorAnchor","BartenderAnchor"})
        {
            var anchor=store.Find(name);
            if (!anchor || anchor.childCount==0) continue;
            var staff=anchor.GetChild(0);
            if (staff.GetComponentInChildren<Collider>()) continue;
            var solid=staff.gameObject.AddComponent<CapsuleCollider>();
            solid.center=Vector3.up*.89f;
            solid.height=1.78f;
            solid.radius=.33f;
        }
    }

    void FinishShop(Transform store)
    {
        Material Finish(string texture,Color tint,float sheen=.22f)
        {
            var mat=Surface(texture);
            mat.color=tint;
            mat.SetFloat("_Smoothness",sheen);
            shopMaterials.Add(mat);
            return mat;
        }
        var floor=Finish("MetroFloor",new Color(.97f,.96f,.9f),.36f);
        shopTile=Ceramic();
        var porcelain=new Material(Resources.Load<Material>("District/Stone"))
            {color=Color.white,enableInstancing=true};
        porcelain.SetTexture("_BaseMap",shopTile);
        porcelain.SetTextureScale("_BaseMap",new Vector2(1,2));
        porcelain.SetFloat("_Smoothness",.13f);
        shopMaterials.Add(porcelain);
        var ceiling=Finish("MetroFloor",Color.white,.06f);
        var green=Finish("BrushedMetal",new Color(.12f,.49f,.31f));
        var red=Finish("BrushedMetal",new Color(.8f,.17f,.12f));
        var steel=Finish("BrushedMetal",new Color(.72f,.76f,.79f),.45f);
        var top=Finish("OakBoards",new Color(.91f,.8f,.72f),.32f);
        var plinth=Finish("CutGranite",new Color(.48f,.48f,.46f));

        // Keep the original colliders and project the grain in metres on
        // each face. Cube UVs otherwise stretch along the full shop width.
        void Cover(Transform part,Material mat,float repeat)
        {
            var filter=part.GetComponent<MeshFilter>();
            var mesh=Instantiate(filter.sharedMesh);
            var vertices=mesh.vertices;
            var normals=mesh.normals;
            var uv=new Vector2[vertices.Length];
            for (int i=0;i<vertices.Length;i++)
            {
                var point=Vector3.Scale(vertices[i],part.localScale);
                // Keep all ceramic panels on the same courses, including
                // the short returns above and below the shop windows.
                if (mat==porcelain) point+=part.localPosition;
                var p=point/repeat;
                var n=normals[i];
                uv[i]=Mathf.Abs(n.y)>.9f ? new Vector2(p.x,p.z) :
                    new Vector2(Mathf.Abs(n.x)>.9f ? p.z : p.x,p.y);
            }
            mesh.uv=uv;
            shopMeshes.Add(mesh);
            filter.sharedMesh=mesh;
            part.GetComponent<MeshRenderer>().sharedMaterial=mat;
        }
        void Trim(Vector3 center,Vector3 size,Material finish)
        {
            var band=new GameObject("Shop trim");
            band.transform.SetParent(store,false);
            band.transform.localPosition=center;
            band.transform.localScale=size;
            band.AddComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            band.AddComponent<MeshRenderer>();
            Cover(band.transform,finish,1.2f);
        }
        int count=store.childCount;
        for (int i=0;i<count;i++)
        {
            var part=store.GetChild(i);
            var p=part.localPosition;
            var size=part.localScale;
            // The end walls span the entire floor. The side walls fit
            // between their inner faces without protruding at the corners.
            if (part.name=="InteriorSideWall")
            {
                float start=-2.68f+.125f, end=5.68f-.11f;
                size.z=end-start;
                p.z=(start+end)*.5f;
                p.x=Mathf.Sign(p.x)*(6.8f-size.x*.5f);
            }
            else if (part.name=="BackWall") size.x=13.6f;
            else if (part.name=="LeftFrontWall" || part.name=="RightFrontWall")
            {
                float inner=Mathf.Abs(p.x)-size.x*.5f;
                size.x=6.8f-inner;
                p.x=Mathf.Sign(p.x)*(inner+size.x*.5f);
            }
            part.localPosition=p;
            part.localScale=size;
            switch (part.name)
            {
                case "TileFloor": Cover(part,floor,2.4f); break;
                case "Ceiling": Cover(part,ceiling,3.2f); break;
                case "DisplayWindow":
                    part.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    // Inside reveals extend all the way to the exterior glazing.
                    for (int j=-2;j<=2;j++)
                        Trim(new Vector3(p.x+j*1.03f,p.y,-2.682f),
                            new Vector3(.052f,size.y,.268f),steel);
                    for (int j=-1;j<=1;j+=2)
                        Trim(new Vector3(p.x,p.y+j*.872f,-2.682f),new Vector3(4.14f,.05f,.27f),steel);
                    break;
                case "LeftFrontWall": case "RightFrontWall":
                    // The original box remains solid across the glass.
                    part.GetComponent<MeshRenderer>().enabled=false;
                    float left=p.x-size.x*.5f,right=p.x+size.x*.5f;
                    float center=Mathf.Sign(p.x)*4.2f;
                    void Panel(float x0,float x1,float y0,float y1)
                    {
                        Trim(new Vector3((x0+x1)*.5f,(y0+y1)*.5f,p.z),
                            new Vector3(x1-x0,y1-y0,size.z),porcelain);
                    }
                    Panel(left,right,p.y-size.y*.5f,.765f);
                    Panel(left,right,2.515f,p.y+size.y*.5f);
                    Panel(left,center-2.06f,.765f,2.515f);
                    Panel(center+2.06f,right,.765f,2.515f);
                    break;
                case "BackWall": case "InteriorSideWall": case "EntryLintel":
                    Cover(part,porcelain,1.2f);
                    if (part.name=="EntryLintel") break;
                    bool side=part.name=="InteriorSideWall";
                    var normal=side ? -Mathf.Sign(p.x)*Vector3.right : -Mathf.Sign(p.z)*Vector3.forward;
                    var edge=new Vector3(p.x,0,p.z)+normal*((side ? size.x : size.z)*.5f+.009f);
                    var width=side ? Vector3.forward*8.11f : Vector3.right*Mathf.Min(size.x,13.07f);
                    Trim(edge+Vector3.up*1.14f,width+Vector3.up*.135f+(side ? Vector3.right : Vector3.forward)*.024f,green);
                    Trim(edge+Vector3.up*1.04f,width+Vector3.up*.028f+(side ? Vector3.right : Vector3.forward)*.024f,steel);
                    break;
                case "Skirting": Cover(part,plinth,1); break;
                case "CounterLabel":
                    Trim(p+Vector3.forward*.032f,new Vector3(2.42f,.38f,.04f),steel);
                    break;
                case "Countertop": Cover(part,top,1.5f); break;
                case "DispatchCounter": case "CoffeeCounter":
                    Cover(part,part.name=="DispatchCounter" ? green : red,.78f);
                    Trim(p+Vector3.down*.378f,new Vector3(size.x+.014f,.14f,size.z+.014f),plinth);
                    Trim(p+Vector3.up*.363f,new Vector3(size.x+.017f,.045f,size.z+.017f),steel);
                    Trim(p+Vector3.back*(size.z*.5f+.009f),new Vector3(size.x-.12f,.43f,.024f),top);
                    break;
                case "DoorJamb": case "DoorHeader": case "WindowMullion":
                case "WindowCap": case "WindowSill": Cover(part,steel,1); break;
            }
        }
    }

    void ReleaseShop()
    {
        Destroy(shopTile);
        foreach (var mesh in shopMeshes) Destroy(mesh);
        foreach (var material in shopMaterials) Destroy(material);
    }
}
