using UnityEngine;

public partial class BaseDistrict
{
    // Baked in scene XZ coordinates. Grass and paths share edges, never faces.
    [System.Serializable] class Park
    {
        public string name;
        public float[] lawn, walk;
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

    void BuildQuarter(ref int number)
    {
        var plan = JsonUtility.FromJson<Quarter>(Resources.Load<TextAsset>("District/Quarter").text);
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
            AddBuilding(building);
            RegisterHouse(building.WorldBounds, number++, house.transform);
        }

        var grass = Resources.Load<Material>("District/ParkGreen");
        var gravel = Resources.Load<Material>("District/Stone");
        foreach (var park in plan.parks)
        {
            var obj = new GameObject(park.name);
            obj.transform.SetParent(root, false);
            var mesh = CreateParkMesh(park);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterials = new[] { grass, gravel };
            footprints.Add(new Footprint { center = mesh.bounds.center, size = mesh.bounds.size, parkMesh = mesh,
                rotation = Quaternion.identity, park = true,
                title = park.name == "Gorka" ? "Парк Горка" : park.name == "Ilyinsky" ? "Ильинский сквер" : null });
        }

        var tree = Resources.Load<GameObject>("District/LindenTree");
        var canopy = LindenCanopy();
        foreach (Vector3 p in plan.trees)
        {
            var linden = Instantiate(tree, new Vector3(p.x, .18f, p.y), Quaternion.identity, root);
            linden.transform.localScale = Vector3.one * p.z;
            // Cylinder primitives have a native height of two units.
            linden.transform.Find("Trunk").localScale = new Vector3(.46f, 2, .46f);
            var crown = linden.transform.Find("Crown");
            crown.localScale = Vector3.one;
            crown.localRotation = Quaternion.Euler(0, p.x * 17, 0);
            crown.GetComponent<MeshFilter>().sharedMesh = canopy;
            crown.GetComponent<Renderer>().sharedMaterial = foliage[Mathf.Abs(Mathf.RoundToInt(p.y)) % foliage.Length];
        }
        BuildRotunda(root, gravel);
        var bench = Resources.Load<GameObject>("District/ParkBench");
        foreach (Vector3 p in plan.benches)
            Instantiate(bench, new Vector3(p.x, .18f, p.y), Quaternion.Euler(0, p.z, 0), root);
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

    Mesh canopyMesh;
    Material[] foliage;
    Material copper;

    Mesh LindenCanopy()
    {
        var green = Resources.Load<Material>("District/ParkGreen");
        foliage = System.Array.ConvertAll(new[] { new Color(.26f,.41f,.14f), new Color(.12f,.31f,.16f),
            new Color(.34f,.48f,.19f), new Color(.19f,.37f,.12f) },
            color => new Material(green) { color = color, enableInstancing = true });
        foreach (var leaf in foliage) leaf.SetFloat("_Smoothness", .04f);
        var vertices = new System.Collections.Generic.List<Vector3>();
        var random = new System.Random(101);
        // Flat-shaded, irregular clusters share one mesh across the entire quarter.
        void Cluster(Vector3 center, Vector3 size)
        {
            var rings = new Vector3[6, 9];
            for (int i = 0; i <= 5; i++)
            for (int j = 0; j < 9; j++)
            {
                float a = Mathf.PI * (i / 5f - .5f), b = j * Mathf.PI * 2 / 9 + i * .24f;
                var dir = new Vector3(Mathf.Cos(b) * Mathf.Cos(a), Mathf.Sin(a), Mathf.Sin(b) * Mathf.Cos(a));
                float scale = i == 0 || i == 5 ? 1 : .86f + (float)random.NextDouble() * .24f;
                rings[i,j] = center + Vector3.Scale(size, dir) * scale;
            }
            for (int i = 0; i < 5; i++)
            for (int j = 0; j < 9; j++)
            {
                int k = (j + 1) % 9;
                if (i > 0) vertices.AddRange(new[] { rings[i,j], rings[i+1,j], rings[i,k] });
                if (i < 4) vertices.AddRange(new[] { rings[i,k], rings[i+1,j], rings[i+1,k] });
            }
        }
        Cluster(new Vector3(0,.82f,0), new Vector3(1.86f,2.4f,1.9f));
        for (int i = 0; i < 5; i++)
        {
            float a = i * Mathf.PI * .4f;
            Cluster(new Vector3(Mathf.Cos(a), -.52f + .27f * (i % 3), Mathf.Sin(a)), new Vector3(1.45f,1.9f,1.52f));
        }
        var indices = new int[vertices.Count];
        for (int i = 0; i < indices.Length; i++) indices[i] = i;
        canopyMesh = new Mesh { name = "Linden foliage", vertices = vertices.ToArray(), triangles = indices };
        canopyMesh.RecalculateNormals();
        return canopyMesh;
    }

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
        if (Application.isPlaying)
        {
            Destroy(canopyMesh);
            Destroy(copper);
            if (foliage != null) foreach (var mat in foliage) Destroy(mat);
        }
        foreach (var footprint in footprints)
            if (footprint.parkMesh != null)
            {
                if (Application.isPlaying) Destroy(footprint.parkMesh);
                else DestroyImmediate(footprint.parkMesh);
            }
    }
}
