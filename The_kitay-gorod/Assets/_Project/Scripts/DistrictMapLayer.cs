using UnityEngine;
using UnityEngine.UI;

// One unit per metre. Only rebuild when the backend adds the outer streets.
public sealed class DistrictMapLayer : MaskableGraphic
{
    public BaseDistrict district;
    public SingleRouteData[] routes;
    static readonly Color32 Road = new(204, 184, 150, 255);
    static readonly Color32 Wall = new(138, 98, 75, 255);
    static readonly Color32 Lawn = new(65, 110, 70, 255);
    static readonly Color32 Path = new(151, 137, 107, 255);

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (district == null) return;
        void Vertex(Vector3 p, Color32 tint) => vh.AddVert(new Vector2(p.x, p.z), tint, Vector2.zero);
        void Box(Vector3 center, Quaternion rotation, float width, float depth, Color32 tint)
        {
            int i = vh.currentVertCount;
            Vector3 x = rotation * Vector3.right * (width * .5f);
            Vector3 z = rotation * Vector3.forward * (depth * .5f);
            Vertex(center-x-z, tint);
            Vertex(center-x+z, tint);
            Vertex(center+x+z, tint);
            Vertex(center+x-z, tint);
            vh.AddTriangle(i, i+1, i+2);
            vh.AddTriangle(i, i+2, i+3);
        }

        foreach (var f in district.footprints)
        {
            if (f.parkMesh == null)
            {
                Box(f.center, f.rotation, f.size.x, f.size.z, f.road ? (f.size.x < 6 ? Path : Road) : Wall);
                continue;
            }
            var vertices = f.parkMesh.vertices;
            for (int sub = 0; sub < 2; sub++)
            {
                int first = vh.currentVertCount;
                foreach (int index in f.parkMesh.GetTriangles(sub)) Vertex(vertices[index], sub == 0 ? Lawn : Path);
                for (int i = first; i < vh.currentVertCount; i += 3) vh.AddTriangle(i, i+1, i+2);
            }
        }
        if (routes == null) return;
        foreach (var route in routes)
        {
            if (route.blocks == null) continue;
            foreach (var block in route.blocks)
            {
                Vector3 c = new(block.x, 0, block.z);
                Quaternion r = Quaternion.Euler(0, block.rotation?.y ?? 0, 0);
                if (block.type == "end") { Box(c, r, 14, 14, Path); continue; }
                Box(c, r, 9, 50, Road);
                Vector3 offset = r * Vector3.right * 11;
                Box(c-offset, r, 7, 48, Wall);
                Box(c+offset, r, 7, 48, Wall);
            }
        }
    }
}
