using System.Collections.Generic;
using UnityEngine;

// The two single-mesh vehicles have disconnected tyres but no axle transforms.
public sealed class VehicleWheels : MonoBehaviour
{
    readonly List<Transform> axles = new();
    readonly List<Mesh> parts = new();
    float radius;

    public void Roll(float metres)
    {
        if (radius <= 0) return;
        float angle = metres * Mathf.Rad2Deg / radius;
        foreach (var axle in axles) axle.Rotate(Vector3.right, angle, Space.Self);
    }

    Transform Axle(Vector3 center, Quaternion orientation)
    {
        var axle = new GameObject("Wheel axle").transform;
        axle.SetParent(transform, false);
        axle.SetPositionAndRotation(center, orientation);
        axles.Add(axle);
        return axle;
    }

    public void SetupScooter()
    {
        Split(GetComponent<MeshFilter>(), true, transform.rotation);
    }

    public void SetupCar(float correction)
    {
        var heading = Quaternion.Euler(0, -correction, 0);
        var filters = GetComponentsInChildren<MeshFilter>();
        if (filters.Length == 1)
        {
            Split(filters[0], false, heading);
            return;
        }

        // The van has four separate tyre, rim and hub assemblies. Keep the
        // suspension fixed and put each pivot above the non-uniform model scale.
        foreach (var tyre in filters)
        {
            if (!tyre.name.StartsWith("Object_Standardmaterial16_")) continue;
            Bounds bounds = tyre.GetComponent<Renderer>().bounds;
            radius = bounds.extents.y;
            float roundness = radius / bounds.extents.x;
            bounds.Expand(.03f);
            var axle = Axle(bounds.center, heading);
            foreach (var part in filters)
            {
                if (!part.name.StartsWith("Object_AM98_") && part != tyre &&
                    !part.name.StartsWith("Object_Standardmaterial9_") &&
                    !part.name.StartsWith("Object_Standardmaterial12_") &&
                    !part.name.StartsWith("Object_Standardmaterial19_") &&
                    !part.name.StartsWith("Object_Standardmaterial20_")) continue;
                if (bounds.Contains(part.GetComponent<Renderer>().bounds.center))
                    part.transform.SetParent(axle, true);
            }
            // The import stretches the body lengthwise. Restore circular
            // wheels before they rotate so the contact height stays constant.
            axle.localScale = new Vector3(1, 1, roundness);
        }
    }

    void Split(MeshFilter filter, bool scooter, Quaternion heading)
    {
        if (!filter || !filter.sharedMesh || !filter.sharedMesh.isReadable) return;
        Mesh source = filter.sharedMesh;
        var vertices = source.vertices;
        var triangles = source.triangles;
        // Measured in ScooterBody metres and E46 import units, before pool scaling.
        float r = scooter ? .2286f : 20.89f;
        float y = scooter ? r : source.bounds.min.y + r;
        float front = scooter ? .6935f : -96.95f;
        float rear = scooter ? -.6055f : 79.52f;
        float halfTrack = scooter ? 0 : 47.3f;
        var centers = new List<Vector3>();
        foreach (float z in new[] { front, rear })
        {
            centers.Add(new Vector3(halfTrack, y, z));
            if (!scooter) centers.Add(new Vector3(-halfTrack, y, z));
        }
        var groups = new List<int>[centers.Count + 1];
        for (int i = 0; i < groups.Length; i++) groups[i] = new List<int>();
        int Group(Vector3 point)
        {
            for (int i = 0; i < centers.Count; i++)
            {
                var d = point - centers[i];
                if (Mathf.Abs(d.x) < (scooter ? .063f : 7.1f) &&
                    d.y*d.y + d.z*d.z < r*r*1.01f) return i + 1;
            }
            return 0;
        }
        for (int i = 0; i < triangles.Length; i += 3)
        {
            int g = Group(vertices[triangles[i]]);
            if (g != Group(vertices[triangles[i+1]]) || g != Group(vertices[triangles[i+2]])) return;
            for (int j = 0; j < 3; j++) groups[g].Add(triangles[i+j]);
        }
        foreach (var group in groups) if (group.Count == 0) return;

        Mesh Part(int group, Vector3 origin)
        {
            var mesh = Instantiate(source);
            mesh.name = group == 0 ? "Body" : "Wheel";
            if (group != 0) mesh.vertices = System.Array.ConvertAll(vertices, v => v - origin);
            mesh.SetTriangles(groups[group], 0);
            var bounds = new Bounds(vertices[groups[group][0]] - origin, Vector3.zero);
            foreach (int i in groups[group]) bounds.Encapsulate(vertices[i] - origin);
            mesh.bounds = bounds;
            parts.Add(mesh);
            return mesh;
        }
        filter.sharedMesh = Part(0, Vector3.zero);
        var model = filter.transform;
        radius = model.TransformVector(Vector3.up * r).magnitude;
        for (int i = 0; i < centers.Count; i++)
        {
            var axle = Axle(model.TransformPoint(centers[i]), heading);
            var wheel = new GameObject("Wheel");
            wheel.transform.SetParent(axle, false);
            wheel.transform.rotation = model.rotation;
            wheel.transform.localScale = model.lossyScale;
            // Only the bottom half of the rear tyre exists in ScooterBody.
            wheel.AddComponent<MeshFilter>().sharedMesh = scooter && i == 1 ? parts[1] : Part(i+1, centers[i]);
            wheel.AddComponent<MeshRenderer>().sharedMaterial = filter.GetComponent<Renderer>().sharedMaterial;
        }
    }

    void OnDestroy()
    {
        foreach (var mesh in parts) Destroy(mesh);
    }
}
