using UnityEngine;

public partial class BaseDistrict
{
    // Baked in scene XZ coordinates. Grass and paths share edges, never faces.
    [System.Serializable] class Park
    {
        public string name;
        public float[] lawn, walk, rise;
    }
    [System.Serializable] class Lot
    {
        public float x, z, yaw, width, height, depth;
    }
    [System.Serializable] class Quarter
    {
        public Park[] parks;
        public Lot[] houses;
        // x, z and scale (tree) or heading (bench).
        public Vector3[] trees, benches;
    }

    void BuildQuarter(Quarter plan, ref int number,bool prepared)
    {
        var root = new GameObject("Kitay-Gorod").transform;
        root.SetParent(transform, true);
        var styles = new[] { "OchreBlock", "BrickHouse", "CornerHouse", "CourtyardBlock" };
        var houses = System.Array.ConvertAll(styles, name => Resources.Load<GameObject>("District/" + name));
        foreach (var lot in plan.houses)
        {
            var prefab = houses[number % houses.Length];
            var house = Instantiate(prefab, new Vector3(lot.x, .15f, lot.z), Quaternion.Euler(0, lot.yaw, 0), root);
            var building = house.GetComponent<DistrictBuildingFootprint>();
            var size = building.LocalBounds.size;
            house.transform.localScale = new Vector3(lot.width / size.x, lot.height / size.y, lot.depth / size.z);
            FitFacadeModules(house.transform);
            AddBuilding(building);
            RegisterHouse(building.WorldBounds, number++, house.transform);
        }

        paving = Surface("ParkPaving");
        var gravel = Resources.Load<Material>("District/Stone");
        foreach (var park in plan.parks)
        {
            var obj = new GameObject(park.name);
            obj.transform.SetParent(root, false);
            var mesh = CreateParkMesh(park);
            // The lawn triangles are a planting mask and map data only.
            // Leave the original continuous Ground texture exposed in play.
            var path = BuildPath(park);
            pavingMeshes.Add(path);
            obj.AddComponent<MeshFilter>().sharedMesh = path;
            obj.AddComponent<MeshRenderer>().sharedMaterial = paving;
            obj.AddComponent<MeshCollider>().sharedMesh = path;
            footprints.Add(new Footprint { center = mesh.bounds.center, size = mesh.bounds.size, parkMesh = mesh,
                rotation = Quaternion.identity, park = true,
                title = park.name == "Gorka" ? "Парк Горка" : park.name == "Ilyinsky" ? "Ильинский сквер" : null });
        }

        if (!prepared)
        {
            var plants=new GameObject("Park vegetation").transform;
            plants.SetParent(root,false);
            gameObject.AddComponent<ParkVegetation>().Build(plants,plan.trees,plan.benches,footprints);
        }
        BuildRotunda(root, gravel);
        FurnishParks(root,plan.benches);
    }

    static Mesh BuildPath(Park park)
    {
        // The layout is triangulated offline. Only the outside edges need
        // thickness. Keep the planting/map triangles separate from the ramps.
        var points = new System.Collections.Generic.List<Vector3>();
        var uv = new System.Collections.Generic.List<Vector2>();
        var triangles = new System.Collections.Generic.List<int>();
        var boundary = new System.Collections.Generic.HashSet<(Vector3,Vector3)>();
        for (int i=0;i<park.walk.Length/2;i++)
        {
            var p = new Vector3(park.walk[2*i],.18f+(park.rise?[i] ?? 0),park.walk[2*i+1]);
            points.Add(p);
            uv.Add(new Vector2(p.x,p.z)/2);
            triangles.Add(i);
        }
        for (int i=0;i<points.Count;i++)
        {
            var a=points[i];
            var b=points[i%3==2 ? i-2 : i+1];
            if (!boundary.Remove((b,a))) boundary.Add((a,b));
        }
        foreach (var (a,b) in boundary)
        {
            int i=points.Count;
            float length=Vector3.Distance(a,b)/2;
            points.Add(a); points.Add(new Vector3(a.x,.1f,a.z));
            points.Add(new Vector3(b.x,.1f,b.z)); points.Add(b);
            uv.Add(new Vector2(0,a.y/2)); uv.Add(new Vector2(0,.05f));
            uv.Add(new Vector2(length,.05f)); uv.Add(new Vector2(length,b.y/2));
            triangles.Add(i);triangles.Add(i+1);triangles.Add(i+2);
            triangles.Add(i);triangles.Add(i+2);triangles.Add(i+3);
        }
        var path = new Mesh { name = park.name + " paving" };
        path.SetVertices(points);
        path.SetUVs(0,uv);
        path.SetTriangles(triangles,0);
        path.RecalculateNormals();
        path.RecalculateTangents();
        return path;
    }

    static Mesh CreateParkMesh(Park park)
    {
        var vertices = new Vector3[(park.lawn.Length + park.walk.Length) / 2];
        var mesh = new Mesh { name = park.name };
        int cursor = 0;
        int[] Triangles(float[] coords)
        {
            var indices = new int[coords.Length / 2];
            for (int i = 0; i < indices.Length; i++)
            {
                vertices[cursor] = new Vector3(coords[2*i], .18f, coords[2*i+1]);
                indices[i] = cursor++;
            }
            return indices;
        }
        var lawn = Triangles(park.lawn);
        var walk = Triangles(park.walk);
        mesh.vertices = vertices;
        mesh.subMeshCount = 2;
        mesh.SetTriangles(lawn, 0);
        mesh.SetTriangles(walk, 1);
        mesh.RecalculateNormals();
        return mesh;
    }

    Material copper;

    void BuildRotunda(Transform root, Material stone)
    {
        var pavilion = new GameObject("Ilyinsky rotunda").transform;
        pavilion.SetParent(root, false);
        pavilion.localPosition = new Vector3(-256, .18f, -74);
        copper = new Material(stone) { color = new Color(.12f, .29f, .25f) };
        void Part(Vector3 p, float radius, float height, Material mat, PrimitiveType type = PrimitiveType.Cylinder)
        {
            var obj = GameObject.CreatePrimitive(type);
            obj.transform.SetParent(pavilion, false);
            obj.transform.localPosition = p;
            obj.transform.localScale = new Vector3(radius * 2, type == PrimitiveType.Cylinder ? height * .5f : height, radius * 2);
            obj.GetComponent<Renderer>().sharedMaterial = mat;
        }
        for (int i = 0; i < 3; i++)
            Part(Vector3.up * (.055f + i * .13f), 5.8f - i * .4f, .14f, stone);
        for (int i = 0; i < 10; i++)
        {
            Vector3 p = Quaternion.Euler(0, i * 36 + 18, 0) * Vector3.forward * 4.35f;
            Part(p + Vector3.up * 2.54f, .21f, 4.42f, stone);
            Part(p + Vector3.up * .62f, .36f, .54f, stone);
            Part(p + Vector3.up * 4.63f, .37f, .32f, stone);
        }
        Part(Vector3.up * 4.9f, 5.04f, .34f, stone);
        Part(Vector3.up * 5.13f, 5.18f, .18f, copper);
        Part(Vector3.up * 5.16f, 4.95f, 4.15f, copper, PrimitiveType.Sphere);
        Part(Vector3.up * 7.24f, .24f, .85f, copper);
    }

    void OnDestroy()
    {
        if (IsPrepared) return;
        if (Application.isPlaying)
        {
            Destroy(copper);
            ReleaseShop();
            Destroy(paving);
            Destroy(oak);
            Destroy(iron);
            Destroy(benchMesh);
            Destroy(masonry);
            Destroy(coping);
            foreach (var mesh in wallMeshes) Destroy(mesh);
            foreach (var mesh in pavingMeshes) Destroy(mesh);
        }
        foreach (var footprint in footprints)
            if (footprint.parkMesh != null)
            {
                if (Application.isPlaying) Destroy(footprint.parkMesh);
                else DestroyImmediate(footprint.parkMesh);
            }
    }
}
