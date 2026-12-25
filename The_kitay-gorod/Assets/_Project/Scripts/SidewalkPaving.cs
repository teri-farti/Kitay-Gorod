using System.Collections.Generic;
using UnityEngine;

public sealed partial class SidewalkPaving : MonoBehaviour
{
    const float Top = .51f, RoadTop = .34f;
    readonly Dictionary<Vector3Int,Mesh> sections = new();
    readonly List<(BoxCollider box,float level)> surfaces = new();
    readonly Dictionary<int,Mesh> roadSections = new();
    Material road;
    Material[] materials;
    Bounds shopFloor;

    public void LayEntrances(Transform store)
    {
        if (!store || materials == null) return;
        var floor=store.Find("TileFloor")?.GetComponent<MeshRenderer>();
        if (floor) shopFloor=floor.bounds;
        foreach (var filter in store.GetComponentsInChildren<MeshFilter>())
        {
            if (!filter.name.StartsWith("EntranceRamp")) continue;
            if (filter.name=="EntranceRamp" && floor)
            {
                // Only the shop apron slopes down from the kerb. The other
                // ramp in this hierarchy belongs to the metro plaza.
                var ramp=filter.transform;
                var threshold=new Vector3(ramp.position.x,shopFloor.max.y,shopFloor.min.z);
                var street=new Vector3(threshold.x,Top-.008f,threshold.z-3.1f);
                var direction=threshold-street;
                var rotation=Quaternion.LookRotation(direction);
                var size=ramp.localScale;
                size.z=direction.magnitude;
                ramp.localScale=size;
                // Position the top face, so the existing box collider and
                // the rendered paving end on exactly the same line.
                ramp.SetPositionAndRotation((street+threshold)*.5f-
                    rotation*Vector3.up*(ramp.lossyScale.y*.5f),rotation);
            }
            Vector3 scale = filter.transform.lossyScale;
            Pave(filter,filter.GetComponent<MeshRenderer>(),
                new Vector3(Mathf.Abs(scale.x),Mathf.Abs(scale.y),Mathf.Abs(scale.z)));
        }
    }

    void Pave(MeshFilter filter, MeshRenderer renderer, Vector3 size)
    {
        var key = Vector3Int.RoundToInt(size*1000);
        if (!sections.TryGetValue(key,out var mesh))
            sections.Add(key,mesh = Section(size));
        filter.sharedMesh = mesh;
        renderer.sharedMaterials = materials;
    }

    public void Lay(Transform group, Transform authored = null)
    {
        if (!group) return;
        if (materials == null)
        {
            var tile = new Material(Resources.Load<Material>("District/Stone"))
                { name = "Asphalt", color = Color.white, enableInstancing = true };
            tile.SetTexture("_BaseMap",Resources.Load<Texture2D>("District/SidewalkSlabs"));
            tile.SetFloat("_Smoothness",.19f);
            var curb = new Material(tile) { name = "Kerb", color = new Color(.71f,.71f,.70f) };
            curb.SetTexture("_BaseMap",Resources.Load<Texture2D>("District/CutGranite"));
            materials = new[]{tile,curb};
            road = new Material(tile) { name = "Road" };
            road.SetTexture("_BaseMap",Resources.Load<Texture2D>("District/StreetAsphalt"));
            road.SetFloat("_Smoothness",.13f);
        }
        foreach (var filter in group.GetComponentsInChildren<MeshFilter>())
        {
            if (!filter.TryGetComponent(out BoxCollider box) || !filter.TryGetComponent(out MeshRenderer r)
                || !r.sharedMaterial) continue;
            var t = filter.transform;
            Vector3 size = Vector3.Scale(box.size,t.lossyScale);
            if (size.x < 1 || size.z < 10 || size.y > .4f ||
                Vector3.Dot(t.up,Vector3.up)<.9999f) continue;
            float level;
            if (filter.name=="WideAsphaltBase")
            {
                // Only the forecourt between the houses and pavement is
                // exposed. Keep its texture at the same scale as the slabs.
                size.x=28;
                t.localScale=size;
                Pave(filter,r,size);
                continue;
            }
            if (r.sharedMaterial.name == "Road")
            {
                streets.Add(new Strip(box,size));
                Asphalt(filter,r,size);
                level = RoadTop;
            }
            else if (size.x <= 8 && (r.sharedMaterial.name == "Asphalt" || r.sharedMaterial.name == "AsphaltWorldShader"))
            {
                // Every 50 m prefab has a 9 m road. Its old sidewalks started
                // at 4 m, leaving a half-metre notch at the first approach.
                if (authored && Mathf.Abs(t.localPosition.x)==6 && Mathf.Abs(size.z-50)<.02f)
                {
                    var p=t.localPosition;
                    p.x=Mathf.Sign(p.x)*6.25f;
                    t.localPosition=p;
                    size.x=3.5f;
                    size.z=50;
                    t.localScale=size;
                }
                walks.Add(new Strip(box,size));
                Pave(filter,r,size);
                level = Top;
            }
            else continue;
            t.position += Vector3.up*(level - t.TransformPoint(box.center+Vector3.up*box.size.y*.5f).y);
            surfaces.Add((box,level));
        }
        StreetSurfaceDepth.Separate(group,authored);
        foreach (var (box,level) in surfaces)
        {
            var t = box.transform;
            Vector3 center = box.center;
            center.y = t.InverseTransformPoint(new Vector3(t.position.x,level,t.position.z)).y - box.size.y*.5f;
            box.center = center;
        }
        surfaces.Clear();
    }

    void Asphalt(MeshFilter filter, MeshRenderer r, Vector3 size)
    {
        int repeats = Mathf.Max(1,Mathf.RoundToInt(size.z/12.5f));
        if (!roadSections.TryGetValue(repeats,out var mesh))
        {
            mesh = Instantiate(Resources.GetBuiltinResource<Mesh>("Cube.fbx"));
            mesh.name = "Asphalt with lane markings";
            var positions = mesh.vertices;
            var normals = mesh.normals;
            var uv = new Vector2[positions.Length];
            for (int i=0;i<positions.Length;i++)
            {
                var p = positions[i];
                uv[i] = normals[i].y > .5f
                    ? new Vector2(p.x+.5f,(p.z+.5f)*repeats)
                    : new Vector2(.034f+p.y*.022f,(p.z+p.x)*repeats);
            }
            mesh.uv = uv;
            mesh.RecalculateTangents();
            roadSections.Add(repeats,mesh);
        }
        filter.sharedMesh = mesh;
        r.sharedMaterial = road;
    }

    static Mesh Section(Vector3 size,Transform approach=null)
    {
        var points = new List<Vector3>();
        var uvs = new List<Vector2>();
        var top = new List<int>();
        var edges = new List<int>();
        float x = size.x*.5f, z = size.z*.5f, y = size.y*.5f;
        void Quad(List<int> indices, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u, float v)
        {
            int k = points.Count;
            foreach (var p in new[]{a,b,c,d}) points.Add(new Vector3(p.x/size.x,p.y/size.y,p.z/size.z));
            uvs.Add(Vector2.zero); uvs.Add(new Vector2(0,v));
            uvs.Add(new Vector2(u,v)); uvs.Add(new Vector2(u,0));
            indices.Add(k); indices.Add(k+1); indices.Add(k+2);
            indices.Add(k); indices.Add(k+2); indices.Add(k+3);
        }
        float inner = x-.18f;
        // Full rows of roughly 60 x 30 cm slabs meet the granite edging.
        Quad(top,new(-inner,y,-z),new(-inner,y,z),new(inner,y,z),new(inner,y,-z),
            Mathf.Round(2*inner/.60f)/4,Mathf.Round(size.z/.30f)/8);
        // Share the junction's paving grid across its tangent seams.
        // Long repeating delivery blocks keep their instanced sections.
        if (approach)
            for (int i=0;i<points.Count;i++)
            {
                var p=approach.TransformPoint(points[i]);
                uvs[i]=new Vector2(p.x,p.z)/2.4f;
            }
        for (int s=-1;s<=1;s+=2)
        {
            float end = z*s;
            Quad(edges,new(s*inner,y,-end),new(s*inner,y,end),new(s*(x-.024f),y,end),
                new(s*(x-.024f),y,-end),.16f,size.z);
            Quad(edges,new(s*(x-.024f),y,-end),new(s*(x-.024f),y,end),new(s*x,y-.024f,end),
                new(s*x,y-.024f,-end),.034f,size.z);
            Quad(edges,new(s*x,y-.024f,-end),new(s*x,y-.024f,end),new(s*x,-y,end),
                new(s*x,-y,-end),size.y,size.z);
            Quad(edges,new(-x*s,-y,end),new(x*s,-y,end),new(x*s,y,end),new(-x*s,y,end),size.y,size.x);
        }
        var mesh = new Mesh { name="Pavement with chamfered kerbs" };
        mesh.SetVertices(points);
        mesh.SetUVs(0,uvs);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(top,0);
        mesh.SetTriangles(edges,1);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        return mesh;
    }

    void OnDestroy()
    {
        ReleaseJunctions();
        foreach (var mesh in sections.Values) Destroy(mesh);
        foreach (var mesh in roadSections.Values) Destroy(mesh);
        if (road) Destroy(road);
        if (materials != null) foreach (var mat in materials) Destroy(mat);
    }
}
