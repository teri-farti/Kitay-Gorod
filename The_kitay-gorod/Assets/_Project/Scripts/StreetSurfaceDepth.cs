using System.Collections.Generic;
using UnityEngine;

public static class StreetSurfaceDepth
{
    const float Separation = .016f;
    const float MinimumOverlap = .012f;

    struct Surface
    {
        public Transform transform;
        public Vector2 center, alongX, alongZ;
        public float height;
    }

    public static void Separate(Transform streets, Transform fixedStreets = null)
    {
        if (streets == null) return;

        var placed = new List<Surface>();
        if (fixedStreets != null) ReadSurfaces(fixedStreets, placed);
        var moving = new List<Surface>();
        ReadSurfaces(streets, moving);

        foreach (var original in moving)
        {
            var surface = original;
            string name = surface.transform.name;
            float step = name == "WideAsphaltBase" || name == "EndPlazaAsphalt" ? -Separation : Separation;
            while (placed.Exists(other => Mathf.Abs(other.height - surface.height) < Separation * .75f && Overlaps(surface, other)))
                surface.height += step;

            if (surface.height != original.height)
                surface.transform.position += Vector3.up * (surface.height - original.height);
            placed.Add(surface);
        }
    }

    static void ReadSurfaces(Transform root, List<Surface> result)
    {
        foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
        {
            if (filter.sharedMesh == null || !filter.TryGetComponent(out MeshRenderer renderer)) continue;
            if (!System.Array.Exists(renderer.sharedMaterials,
                material => material != null && (material.name == "Asphalt" || material.name == "Road"))) continue;

            var t = filter.transform;
            if (Vector3.Dot(t.up, Vector3.up) < .9999f || renderer.bounds.size.y > 1f) continue;
            var bounds = filter.sharedMesh.bounds;
            Vector3 center = t.TransformPoint(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z));
            Vector3 x = t.TransformVector(Vector3.right * bounds.extents.x);
            Vector3 z = t.TransformVector(Vector3.forward * bounds.extents.z);
            if (x.sqrMagnitude < .04f || z.sqrMagnitude < .04f) continue;

            result.Add(new Surface
            {
                transform = t,
                center = new Vector2(center.x, center.z),
                alongX = new Vector2(x.x, x.z),
                alongZ = new Vector2(z.x, z.z),
                height = center.y
            });
        }
    }

    static bool Overlaps(Surface a, Surface b)
    {
        Vector2 delta = b.center - a.center;
        return HasOverlap(a, b, delta, a.alongX) && HasOverlap(a, b, delta, a.alongZ) &&
            HasOverlap(a, b, delta, b.alongX) && HasOverlap(a, b, delta, b.alongZ);
    }

    static bool HasOverlap(Surface a, Surface b, Vector2 delta, Vector2 axis)
    {
        axis.Normalize();
        float reach = Mathf.Abs(Vector2.Dot(a.alongX, axis)) + Mathf.Abs(Vector2.Dot(a.alongZ, axis)) +
            Mathf.Abs(Vector2.Dot(b.alongX, axis)) + Mathf.Abs(Vector2.Dot(b.alongZ, axis));
        return Mathf.Abs(Vector2.Dot(delta, axis)) < reach - MinimumOverlap;
    }
}
