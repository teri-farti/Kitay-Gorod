using System.Collections.Generic;
using UnityEngine;

// Shared tree models and spatial batches of low vegetation. A separate seed
// keeps the landscape stable without affecting traffic or the order generator.
public sealed partial class ParkVegetation : MonoBehaviour
{
    readonly System.Random random = new(1529);
    readonly List<Object> owned = new();
    float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
    static Vector3 Radial(float a) => new(Mathf.Cos(a), 0, Mathf.Sin(a));

    sealed class Geometry
    {
        public readonly List<Vector3> vertices = new();
        public readonly List<int>[] faces = { new(), new(), new() };

        public void Face(int material, Vector3 a, Vector3 b, Vector3 c)
        {
            var indices = faces[material];
            indices.Add(vertices.Count);
            indices.Add(vertices.Count+1);
            indices.Add(vertices.Count+2);
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
        }

        public void Branch(Vector3 start, Vector3 end, float baseRadius, float tipRadius)
        {
            Vector3 axis = (end - start).normalized;
            Vector3 x = Vector3.Cross(axis, Vector3.forward).normalized;
            Vector3 z = Vector3.Cross(axis, x);
            Vector3 Point(float angle) => x * Mathf.Cos(angle) + z * Mathf.Sin(angle);
            for (int i = 0; i < 7; i++)
            {
                Vector3 p = Point(i * Mathf.PI * 2/7), q = Point((i+1) * Mathf.PI * 2/7);
                Face(0, start+p*baseRadius, start+q*baseRadius, end+p*tipRadius);
                Face(0, end+p*tipRadius, start+q*baseRadius, end+q*tipRadius);
            }
        }
    }

    Material Leaf(float r, float g, float b, bool doubleSided = false)
    {
        var mat = new Material(Resources.Load<Material>("District/ParkGreen"))
            { color = new Color(r,g,b), enableInstancing = true };
        mat.SetFloat("_Smoothness", .04f);
        if (doubleSided) mat.SetFloat("_Cull", 0);
        owned.Add(mat);
        return mat;
    }

    Mesh Bake(Geometry model, string name, Vector3 origin = default)
    {
        var mesh = new Mesh { name = name };
        if (model.vertices.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        for (int i = 0; i < model.vertices.Count; i++) model.vertices[i] -= origin;
        mesh.SetVertices(model.vertices);
        mesh.subMeshCount = 3;
        for (int i = 0; i < 3; i++) mesh.SetTriangles(model.faces[i], i);
        mesh.RecalculateNormals();
        mesh.UploadMeshData(!Application.isEditor);
        owned.Add(mesh);
        return mesh;
    }

    // Stagger the facets and lighten the sunlit tips of each spray.
    void Spray(Geometry model, Vector3 p, Vector3 size, bool bush = false)
    {
        const int count = 7;
        var lower = new Vector3[count];
        var upper = new Vector3[count];
        var top = p + Vector3.up * size.y * .91f;
        var bottom = p - Vector3.up * size.y * .87f;
        for (int i = 0; i < count; i++)
        {
            float angle = i * 2*Mathf.PI/count;
            lower[i] = p + Vector3.Scale(Radial(angle) * Range(.75f,1.04f) - Vector3.up * Range(.22f,.58f),size);
            upper[i] = p + Vector3.Scale(Radial(angle+.44f) * Range(.61f,.94f) + Vector3.up * Range(.32f,.78f),size);
        }
        for (int i = 0; i < count; i++)
        {
            int j = (i+1)%count;
            int shade = bush ? 0 : 1;
            model.Face(shade, bottom, lower[i], lower[j]);
            model.Face(shade, lower[i], upper[i], lower[j]);
            model.Face(random.Next(3) == 0 ? 2 : 1, lower[j], upper[i], upper[j]);
            model.Face(2, top, upper[j], upper[i]);

            // Folded leaf pairs break up the silhouette along each twig.
            Vector3 outward = (upper[i]-p).normalized;
            Vector3 side = Vector3.Cross(outward,Vector3.up).normalized;
            float length = Range(.18f,.4f) * size.x;
            var start = upper[i] - outward * .08f;
            for (int s = -1; s <= 1; s+=2)
            {
                var tip = upper[i] + (outward + side*s*.65f) * length;
                var mid = (start+tip)*.5f + Vector3.up*.04f;
                model.Face(2,start,mid+side*length*.38f,tip);
                model.Face(1,start,tip,mid-side*length*.38f);
            }
        }
    }

    Mesh Tree(bool poplar)
    {
        var model = new Geometry();
        Vector3 fork = new(Range(-.15f,.15f),2.15f,Range(-.1f,.1f));
        model.Branch(Vector3.zero, fork, .29f, .16f);
        model.Branch(fork - Vector3.up*.1f, Vector3.up * 5.7f, .17f,.064f);
        for (int i = 0; i < 5; i++)
            model.Branch(Radial(i*1.257f)*.51f, Vector3.up*.68f, .105f,.16f);
        for (int i = 0; i < 9; i++)
        {
            float angle = 2.4f*i + Range(-.18f,.18f);
            float h = i/8f;
            Vector3 basePoint = Vector3.Lerp(fork, Vector3.up*5.7f, h);
            float spread = (poplar ? .79f : 1.94f) * (1 - .6f*h*h);
            Vector3 tip = basePoint + Radial(angle)*spread + Vector3.up * (poplar ? 1.9f : 1.15f);
            Vector3 elbow = Vector3.Lerp(basePoint,tip,.6f) + Vector3.down*.27f;
            model.Branch(basePoint, elbow, .105f-.047f*h,.059f);
            model.Branch(elbow, tip, .065f,.025f);
            float radius = Range(.88f,1.15f) * (poplar ? .71f : 1.13f);
            Spray(model, tip, new Vector3(radius, poplar ? 1.73f : 1.38f, radius));
            for (int s = -1; s <= 1; s+=2)
            {
                Vector3 shoot = tip + Radial(angle+s*1.64f) * radius*.82f + Vector3.up*Range(-.63f,.85f);
                model.Branch(elbow, shoot, .046f,.018f);
                Spray(model, shoot, new Vector3(.66f,.84f,.68f)*radius);
            }
        }
        return Bake(model, poplar ? "Lombardy poplar" : "Small-leaved linden");
    }

    static MeshRenderer Plant(Transform root, Mesh mesh, Material[] materials, Vector3 position)
    {
        var plant = new GameObject(mesh.name);
        plant.transform.SetParent(root,false);
        plant.transform.position = position;
        plant.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = plant.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = materials;
        return renderer;
    }

    Material[][] palettes;
    Material[] meadow, hedge;
    Mesh[] models;

    void AddTree(Transform root,Vector3 position,float scale)
    {
        var tree = Plant(root, models[random.Next(3)], palettes[random.Next(3)], position);
        tree.transform.localScale = Vector3.one * scale;
        tree.transform.localRotation = Quaternion.Euler(0,Range(0,360),0);
        var trunk = tree.gameObject.AddComponent<CapsuleCollider>();
        trunk.center = Vector3.up * 1.8f;
        trunk.height = 3.6f;
        trunk.radius = .245f;
    }

    void Tuft(Geometry patch, Vector3 p)
    {
        float height = Range(.075f,.23f);
        for (int k = 0; k < 5; k++)
        {
            Vector3 dir = Radial(k*.898f + Range(-.4f,.4f));
            Vector3 foot = p + dir * Range(.015f,.075f);
            Vector3 side = Vector3.Cross(dir,Vector3.up)*Range(.012f,.026f);
            patch.Face(random.Next(3),foot-side,foot+side,foot+dir*.052f+Vector3.up*height*Range(.6f,1.32f));
        }
    }

    void Shrub(Geometry shrubs,Vector3 p)
    {
        float h = Range(.55f,1.18f);
        for (int k = 0; k < 6; k++)
        {
            float r = Range(0,.82f);
            var size = new Vector3(.5f,h*.58f,.48f)*Range(.65f,1.15f);
            Spray(shrubs, p + Radial(k*2.4f)*r + Vector3.up*h*(.48f-r*.3f), size,true);
        }
    }

    void GrassPatch(Transform root,Geometry patch,string name,Vector3 origin)
    {
        var grass = Plant(root,Bake(patch,name+" • grass",origin),meadow,origin);
        grass.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var lod = grass.gameObject.AddComponent<LODGroup>();
        lod.fadeMode = LODFadeMode.CrossFade;
        lod.SetLODs(new[] { new LOD(.39f,new Renderer[] { grass }) { fadeTransitionWidth = .55f } });
        lod.RecalculateBounds();
    }

    public void Build(Transform root, Vector3[] trees, Vector3[] benches, List<BaseDistrict.Footprint> lots)
    {
        var bark = Leaf(.31f,.205f,.13f);
        palettes = new[] {
            new[] { bark, Leaf(.135f,.285f,.125f), Leaf(.33f,.49f,.16f) },
            new[] { bark, Leaf(.12f,.29f,.19f), Leaf(.27f,.47f,.23f) },
            new[] { bark, Leaf(.205f,.35f,.095f), Leaf(.48f,.57f,.17f) }
        };
        models = new[] { Tree(false), Tree(true), Tree(false) };
        foreach (var p in trees)
        {
            AddTree(root,new Vector3(p.x,.15f,p.y),p.z);
        }
        meadow = new[] { Leaf(.12f,.30f,.115f,true), Leaf(.31f,.50f,.135f,true), Leaf(.54f,.64f,.23f,true) };
        hedge = new[] { Leaf(.08f,.245f,.12f), Leaf(.225f,.405f,.115f), Leaf(.355f,.53f,.16f) };
        foreach (var lot in lots)
        {
            if (lot.parkMesh == null) continue;
            var patches = new Dictionary<Vector2Int, Geometry>();
            var shrubs = new Geometry();
            var mesh = lot.parkMesh;
            var indices = mesh.GetTriangles(0);
            var vertices = mesh.vertices;
            for (int i = 0; i < indices.Length; i+=3)
            {
                Vector3 a = vertices[indices[i]], b = vertices[indices[i+1]], c = vertices[indices[i+2]];
                float twiceArea = Vector3.Cross(b-a,c-a).magnitude;
                float perimeter = (a-b).magnitude + (b-c).magnitude + (c-a).magnitude;
                if (twiceArea < perimeter*.13f) continue;
                // Shrink each triangle about its incentre so leaves stay on the lawn.
                Vector3 center = (a*(b-c).magnitude + b*(a-c).magnitude + c*(a-b).magnitude) / perimeter;
                Vector3 Sample(float margin)
                {
                    float u = Range(0,1), v = Range(0,1);
                    if (u+v > 1) { u = 1-u; v = 1-v; }
                    return Vector3.Lerp(a + (b-a)*u + (c-a)*v, center, margin*perimeter/twiceArea);
                }
                int count = Mathf.RoundToInt(twiceArea * .25f);
                for (int j = 0; j < count; j++)
                {
                    Vector3 p = Sample(.13f);
                    p.y = .15f;
                    var cell = new Vector2Int(Mathf.FloorToInt(p.x/20), Mathf.FloorToInt(p.z/20));
                    if (!patches.TryGetValue(cell, out var patch)) patches[cell] = patch = new Geometry();
                    Tuft(patch,p);
                }
                if (twiceArea < perimeter*1.45f) continue;
                int groups = Mathf.RoundToInt(twiceArea/162);
                for (int j = 0; j < groups; j++)
                {
                    var p = Sample(1.45f);
                    if (Near(p, benches,2.4f) || Near(p,trees,1.55f)) continue;
                    Shrub(shrubs,p);
                }
            }
            if (shrubs.vertices.Count > 0) Plant(root, Bake(shrubs,mesh.name+" • shrubs",mesh.bounds.center),hedge,mesh.bounds.center);
            foreach (var pair in patches)
            {
                Vector3 origin = new(pair.Key.x*20+10,0,pair.Key.y*20+10);
                GrassPatch(root,pair.Value,mesh.name,origin);
            }
        }
    }

    static bool Near(Vector3 p, Vector3[] items, float radius)
    {
        foreach (var item in items)
            if ((new Vector2(item.x-p.x,item.y-p.z)).sqrMagnitude < radius*radius) return true;
        return false;
    }

    void OnDestroy()
    {
        foreach (var item in owned) Destroy(item);
    }
}
