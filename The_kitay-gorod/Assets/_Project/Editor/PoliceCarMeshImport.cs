using System.Collections.Generic;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

public class PoliceCarMeshImport : AssetPostprocessor
{
    const string ModelPath = "Assets/_Project/Models/Cars/Car2/source/8O9XY6GQR0I8JFTRB85U35IST.fbx";

    void OnPostprocessModel(GameObject root)
    {
        if (assetPath != ModelPath) return;
        var meshes = new HashSet<Mesh>();
        foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            if (filter.sharedMesh != null && meshes.Add(filter.sharedMesh)) RemoveDuplicateFaces(filter.sharedMesh);
    }

    static void RemoveDuplicateFaces(Mesh mesh)
    {
        var faces = new Dictionary<(string, string, string), (Vector3 normal, bool hasBackFace)>();
        var triangles = new List<int>[mesh.subMeshCount];
        using (var data = MeshUtility.AcquireReadOnlyMeshData(mesh))
        using (var vertices = new NativeArray<Vector3>(mesh.vertexCount, Allocator.Temp))
        {
            data[0].GetVertices(vertices);
            for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
            {
                if (mesh.GetTopology(submesh) != MeshTopology.Triangles) continue;
                using var indices = new NativeArray<int>((int)mesh.GetIndexCount(submesh), Allocator.Temp);
                data[0].GetIndices(indices, submesh, true);
                var unique = new List<int>(indices.Length);
                for (int i = 0; i < indices.Length; i += 3)
                {
                    int ia = indices[i], ib = indices[i + 1], ic = indices[i + 2];
                    Vector3 a = vertices[ia], b = vertices[ib], c = vertices[ic];
                    Vector3 normal = Vector3.Cross(b - a, c - a);
                    if (normal.sqrMagnitude < 1e-18f) continue;
                    var key = FaceKey(a, b, c);
                    if (faces.TryGetValue(key, out var existing))
                    {
                        if (Vector3.Dot(existing.normal, normal) > 0f || existing.hasBackFace) continue;
                        faces[key] = (existing.normal, true);
                    }
                    else faces.Add(key, (normal, false));
                    unique.Add(ia);
                    unique.Add(ib);
                    unique.Add(ic);
                }
                if (unique.Count != indices.Length) triangles[submesh] = unique;
            }
        }

        for (int submesh = 0; submesh < triangles.Length; submesh++)
            if (triangles[submesh] != null) mesh.SetTriangles(triangles[submesh], submesh, false);
    }

    static (string, string, string) FaceKey(Vector3 a, Vector3 b, Vector3 c)
    {
        string x = a.ToString("F5"), y = b.ToString("F5"), z = c.ToString("F5");
        if (string.CompareOrdinal(x, y) > 0) (x, y) = (y, x);
        if (string.CompareOrdinal(y, z) > 0) (y, z) = (z, y);
        if (string.CompareOrdinal(x, y) > 0) (x, y) = (y, x);
        return (x, y, z);
    }
}
