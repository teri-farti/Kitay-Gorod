using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;

public static class DistrictPrefabBuilder
{
    const string Folder = "Assets/_Project/Resources/District";
    const string Models = "Assets/_Project/Models/DistrictArchitecture";
    static Material stone, green, red, metal, wood, white;

    [MenuItem("Kitay-Gorod/Rebuild district prefabs")]
    public static void Build()
    {
        Directory.CreateDirectory(Folder);
        stone = Mat("Stone", new Color(.67f, .65f, .59f));
        green = Mat("ParkGreen", new Color(.17f, .38f, .15f));
        red = Mat("SparRed", new Color(.8f, .025f, .035f));
        metal = Mat("PlaqueBlue", new Color(.035f, .1f, .23f));
        wood = Mat("Wood", new Color(.33f, .18f, .09f));
        white = Mat("EnamelWhite", new Color(.95f, .94f, .87f));
        Save(Plaque(), "AddressPlaque");
        Save(House("OchreHouse", "PokrovkaHouse", 10.5f), "OchreHouse");
        Save(House("BrickHouse", "Brick", 12f), "BrickHouse");
        Save(House("CornerHouse", "Corner", 11f), "CornerHouse");
        Save(House("CourtyardHouse", "ZabelinaEstate", 9f), "CourtyardHouse");
        Save(House("OchreBlock", "Ochre", 10.5f), "OchreBlock");
        Save(House("CourtyardBlock", "Courtyard", 9f), "CourtyardBlock");
        Save(Store(), "Spar");
        Save(Park(), "GorkaPark");
        Save(Bench(), "ParkBench");
        Save(Tree(), "LindenTree");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    static Material Mat(string name, Color color)
    {
        string path = Folder + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.color = color;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, bool collider = true, PrimitiveType type = PrimitiveType.Cube)
    {
        var obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = pos;
        obj.transform.localScale = size;
        obj.GetComponent<Renderer>().sharedMaterial = mat;
        if (!collider) UnityEngine.Object.DestroyImmediate(obj.GetComponent<Collider>());
        return obj;
    }

    static TextMeshPro Text(Transform parent, string name, string text, Vector3 pos, Vector2 size, float fontSize, Color color)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = pos;
        var label = obj.AddComponent<TextMeshPro>();
        label.text = text;
        label.fontSize = fontSize;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.rectTransform.sizeDelta = size;
        return label;
    }

    static GameObject Plaque()
    {
        var root = new GameObject("AddressPlaque");
        Box(root.transform, "CastMetalFrame", Vector3.zero, new Vector3(1.70f, .64f, .076f), metal, false);
        Box(root.transform, "WhiteEnamel", new Vector3(0, 0, -.045f), new Vector3(1.61f, .55f, .026f), white, false);
        Box(root.transform, "EnamelRule", new Vector3(0, -.047f, -.063f), new Vector3(1.41f, .008f, .006f), metal, false);
        var sign = Text(root.transform, "StreetAndHouse", "КИТАЙ-ГОРОД\nАДРЕС", new Vector3(0, 0, -.073f), new Vector2(1.48f, .50f), 1.42f, metal.color);
        sign.enableAutoSizing = true;
        sign.fontSizeMin = .7f; sign.fontSizeMax = 1.42f;
        root.AddComponent<StreetBlock>().signText = sign;
        for (int x = -1; x <= 1; x += 2)
        for (int y = -1; y <= 1; y += 2)
            Box(root.transform, "MountingBolt", new Vector3(x * .765f, y * .238f, -.067f), Vector3.one * .026f, metal, false, PrimitiveType.Sphere);
        return root;
    }

    public static GameObject AddModel(Transform parent, string name, Vector3 position, Vector3 size)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{Models}/{name}.obj");
        if (model == null) throw new InvalidOperationException($"Missing district model {name}");
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
        instance.transform.localPosition = position;
        instance.transform.localScale = size;
        var material = TexturedMaterial(name);
        foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>()) renderer.sharedMaterial = material;
        return instance;
    }

    static Material TexturedMaterial(string name)
    {
        string path = $"{Models}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetFloat("_Smoothness", .22f);
        if (name != "SparLogo") material.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
        material.enableInstancing = true;
        string albedo = name switch
        {
            "SparLogo" => $"{Models}/SparLogo.png",
            "SparGondola" or "StreetShrub" => $"{Models}/StreetPropsAtlas.png",
            _ => $"{Models}/{name}_BaseColor.jpg"
        };
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(albedo));
        string normals = $"{Models}/{name}_Normal.jpg";
        if (AssetImporter.GetAtPath(normals) is TextureImporter importer)
        {
            if (importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.maxTextureSize = 1024;
                importer.SaveAndReimport();
            }
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normals));
            material.EnableKeyword("_NORMALMAP");
        }
        if (name == "SparLogo")
        {
            material.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(albedo));
            material.SetColor("_EmissionColor", new Color(.5f, .5f, .5f));
            material.EnableKeyword("_EMISSION");
        }
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static GameObject House(string name, string model, float height)
    {
        var root = new GameObject(name);
        Vector3 size = new Vector3(16f, height, 12f);
        AddModel(root.transform, model, Vector3.zero, size);
        var bounds = new Bounds(Vector3.up * (height / 2f), size);
        root.AddComponent<DistrictBuildingFootprint>().LocalBounds = bounds;
        Solid(root.transform, "BuildingCollision", bounds.center, bounds.size);
        var plaque = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/AddressPlaque.prefab");
        if (plaque != null)
        {
            var sign = (GameObject)PrefabUtility.InstantiatePrefab(plaque, root.transform);
            sign.transform.localPosition = new Vector3(1.55f, 2.08f, -6.06f);
        }
        return root;
    }

    static void Solid(Transform parent, string name, Vector3 center, Vector3 size)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = center;
        obj.AddComponent<BoxCollider>().size = size;
    }

    static GameObject Store()
    {
        var root = new GameObject("Spar");
        var t = root.transform;
        Material wall = Mat("SparInteriorWall", new Color(.83f, .81f, .76f));
        wall.SetFloat("_Smoothness", .12f);
        Material glazing = Mat("SparDisplayGlass", new Color(.16f, .31f, .30f));
        glazing.SetFloat("_Smoothness", .46f);
        Material frame = Mat("SparWindowFrame", new Color(.075f, .09f, .095f));
        Vector3 size = new Vector3(13.6f, 4f, 8.6f);
        root.AddComponent<DistrictBuildingFootprint>().LocalBounds = new Bounds(new Vector3(0, 2f, 1.5f), size);

        Box(t, "TileFloor", new Vector3(0, .045f, 1.5f), new Vector3(13.6f, .11f, 8.6f), stone);
        Box(t, "FlatRoof", new Vector3(0, 3.71f, 1.5f), new Vector3(13.82f, .28f, 8.82f), frame);
        Box(t, "Ceiling", new Vector3(0, 3.48f, 1.5f), new Vector3(13.16f, .10f, 8.16f), white);
        Box(t, "BackWall", new Vector3(0, 1.84f, 5.68f), new Vector3(13.24f, 3.56f, .22f), wall);
        var mount = new GameObject("WallMapMount").transform;
        mount.SetParent(t, false);
        mount.localPosition = new Vector3(0, 1.76f, 5.54f);
        Box(mount, "MapBacking", new Vector3(0, 0, .027f), new Vector3(2.42f, 2.46f, .044f), wood, false);
        for (int side = -1; side <= 1; side += 2)
        {
            Box(t, "InteriorSideWall", new Vector3(side * 6.66f, 1.84f, 1.46f), new Vector3(.26f, 3.56f, 8.42f), wall);
            Box(t, side < 0 ? "LeftFrontWall" : "RightFrontWall", new Vector3(side * 4.18f, 1.84f, -2.68f), new Vector3(4.90f, 3.56f, .25f), wall);
            Box(t, "DisplayWindow", new Vector3(side * 4.2f, 1.64f, -2.827f), new Vector3(4.12f, 1.75f, .024f), glazing, false);
            for (int divider = -1; divider <= 1; divider++)
                Box(t, "WindowMullion", new Vector3(side * 4.2f + divider * 1.035f, 1.64f, -2.855f), new Vector3(.055f, 1.75f, .048f), frame, false);
            Box(t, "WindowSill", new Vector3(side * 4.2f, .748f, -2.846f), new Vector3(4.24f, .085f, .14f), frame, false);
            Box(t, "WindowCap", new Vector3(side * 4.2f, 2.535f, -2.838f), new Vector3(4.24f, .074f, .10f), frame, false);
            Box(t, "DoorJamb", new Vector3(side * 1.74f, 1.39f, -2.75f), new Vector3(.16f, 2.56f, .30f), frame);
            Box(t, "Skirting", new Vector3(side * 6.51f, .23f, 1.42f), new Vector3(.042f, .25f, 8.07f), stone, false);
        }
        Box(t, "EntryLintel", new Vector3(0, 3.11f, -2.68f), new Vector3(3.42f, .85f, .24f), wall);
        Box(t, "DoorHeader", new Vector3(0, 2.67f, -2.79f), new Vector3(3.63f, .123f, .39f), frame);
        Box(t, "EntranceCanopy", new Vector3(0, 2.89f, -3.08f), new Vector3(4.75f, .13f, .78f), frame, false);
        Box(t, "FrontFascia", new Vector3(0, 3.29f, -2.825f), new Vector3(13.49f, .58f, .087f), red, false);
        Box(t, "SignFrame", new Vector3(0, 3.30f, -2.915f), new Vector3(4.76f, .76f, .135f), white, false);
        var sign = GameObject.CreatePrimitive(PrimitiveType.Quad);
        sign.name = "SPARLogo";
        sign.transform.SetParent(t, false);
        sign.transform.localPosition = new Vector3(0, 3.30f, -2.988f);
        sign.transform.localScale = new Vector3(4.52f, .67f, 1f);
        sign.GetComponent<Renderer>().sharedMaterial = TexturedMaterial("SparLogo");
        UnityEngine.Object.DestroyImmediate(sign.GetComponent<Collider>());

        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * 4.05f;
            Box(t, side < 0 ? "DispatchCounter" : "CoffeeCounter", new Vector3(x, .55f, 2.78f), new Vector3(2.54f, .90f, .74f), side < 0 ? green : red);
            Box(t, "Countertop", new Vector3(x, 1.019f, 2.78f), new Vector3(2.63f, .063f, .83f), wood);
            AddModel(t, "CashRegister", new Vector3(x + side * .77f, 1.057f, 2.73f), new Vector3(.36f, .28f, .37f));
            var anchor = new GameObject(side < 0 ? "CuratorAnchor" : "BartenderAnchor");
            anchor.transform.SetParent(t, false);
            anchor.transform.localPosition = new Vector3(x, .10f, 3.61f);
            anchor.transform.localRotation = Quaternion.Euler(0, 180f, 0);
            Text(t, "CounterLabel", side < 0 ? "КУРАТОР / DISPATCH" : "КОФЕ / COFFEE",
                new Vector3(x, 2.62f, 5.52f), new Vector2(3.8f, .44f), 1.76f, metal.color);
            var shelves = AddModel(t, "SparGondola", new Vector3(side * 3.05f, .106f, .38f), new Vector3(2.52f, 1.92f, .96f));
            shelves.transform.localRotation = Quaternion.Euler(0, side * 90f, 0);
            Solid(t, "GroceryShelfCollision", new Vector3(side * 3.05f, 1.06f, .38f), new Vector3(.94f, 1.92f, 2.50f));
            for (int row = 0; row < 2; row++)
            {
                float z = -.16f + row * 3.77f;
                Box(t, "LightPanel", new Vector3(side * 3.04f, 3.41f, z), new Vector3(1.82f, .043f, .39f), white, false);
                var light = new GameObject("ShopLight");
                light.transform.SetParent(t, false);
                light.transform.localPosition = new Vector3(side * 3.04f, 2.75f, z);
                var lamp = light.AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.range = 5.8f;
                lamp.intensity = 1.5f;
                lamp.color = new Color(1f, .95f, .89f);
            }
        }
        return root;
    }


    static GameObject Bench()
    {
        var root = new GameObject("ParkBench");
        Box(root.transform, "Seat", new Vector3(0, .55f, 0), new Vector3(2.6f, .15f, .65f), wood);
        Box(root.transform, "Back", new Vector3(0, 1, .3f), new Vector3(2.6f, .75f, .12f), wood);
        for (int side = -1; side <= 1; side += 2)
            Box(root.transform, "Leg", new Vector3(side, .25f, 0), new Vector3(.15f, .5f, .55f), metal);
        return root;
    }

    static GameObject Tree()
    {
        var root = new GameObject("LindenTree");
        Box(root.transform, "Trunk", new Vector3(0, 2, 0), new Vector3(.5f, 4, .5f), wood, true, PrimitiveType.Cylinder);
        Box(root.transform, "Crown", new Vector3(0, 4.8f, 0), new Vector3(4, 4.8f, 4), green, false, PrimitiveType.Sphere);
        return root;
    }

    static GameObject Park()
    {
        var root = new GameObject("GorkaPark");
        Box(root.transform, "Lawn", Vector3.zero, new Vector3(32, .16f, 24), green);
        Box(root.transform, "MainWalk", new Vector3(0, .1f, 0), new Vector3(4, .1f, 24), stone);
        Box(root.transform, "CrossWalk", new Vector3(0, .1f, 0), new Vector3(32, .1f, 3), stone);
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 3; i++)
            {
                var tree = Tree(); tree.transform.SetParent(root.transform, false); tree.transform.localPosition = new Vector3(side * 12, 0, -8 + i * 8);
                var bench = Bench(); bench.transform.SetParent(root.transform, false); bench.transform.localPosition = new Vector3(side * 5, .16f, -7 + i * 7);
            }
            Box(root.transform, "RaisedGarden", new Vector3(side * 8, .45f, 6), new Vector3(6, .9f, 5), green);
            for (int step = 0; step < 4; step++)
                Box(root.transform, "TerraceStep", new Vector3(side * 8, step * .12f, 2 + step * .45f), new Vector3(5, .18f, .5f), stone);
        }
        Box(root.transform, "ParkSign", new Vector3(5, 1.5f, -11.5f), new Vector3(5, 1.8f, .15f), metal);
        Text(root.transform, "GorkaSign", "ПАРК ГОРКА\nGORKA PARK", new Vector3(5, 1.5f, -11.6f), new Vector2(4.8f, 1.7f), 3.2f, Color.white);
        return root;
    }

    static void Save(GameObject obj, string name)
    {
        PrefabUtility.SaveAsPrefabAsset(obj, Folder + "/" + name + ".prefab");
        UnityEngine.Object.DestroyImmediate(obj);
    }

    public static void Validate()
    {
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainStreet.unity");
        var loader = UnityEngine.Object.FindFirstObjectByType<RouteLoader>();
        ValidateBlock(loader.straightPrefab, 8);
        ValidateBlock(loader.endPrefab, 14);
        foreach (var window in new[] { new Vector2(640, 360), new Vector2(800, 600), new Vector2(540, 960),
            new Vector2(1280, 720), new Vector2(3440, 1440), new Vector2(3840, 2160) })
        {
            float scale = UITheme.ScaleFor(window.x, window.y);
            if (scale <= 0 || window.x / scale < 799.9f || window.y / scale < 579.9f)
                throw new Exception("HUD does not fit " + window);
        }
        var district = loader.gameObject.AddComponent<BaseDistrict>();
        district.Initialize(UnityEngine.Object.FindFirstObjectByType<GameManager>(), loader.Spar);
        if (district.roads.Count < 14) throw new Exception("Authored roads were not captured");
        if (loader.Spar == null || GameObject.Find("GorkaPark") == null)
            throw new Exception("Landmark placement failed");
        // Check a grid over the shop floor for pavement that enters the store.
        var shop = loader.Spar;
        var streets = GameObject.Find("Roads").transform;
        for (float x = -6.5f; x <= 6.5f; x += .25f)
        for (float z = -2.55f; z <= 5.55f; z += .25f)
        {
            Vector3 sample = shop.transform.TransformPoint(new Vector3(x, 1, z));
            foreach (var hit in Physics.RaycastAll(sample, Vector3.down, 1f))
                if (hit.transform.IsChildOf(streets))
                    throw new Exception("Street surface inside SPAR at " + hit.point);
        }
        var map = UnityEngine.Object.FindFirstObjectByType<MapTable3D>();
        map.Build3DMap(new SingleRouteData[0], district.roads[0].center);
        map.Build3DMap(new SingleRouteData[0]);
        var store = loader.Spar.transform;
        var mount = store.Find("WallMapMount");
        if (mount == null || map.mapOrigin != mount || mount.Find("WallMap_Container") == null)
            throw new Exception("The district map must be mounted inside SPAR");
        foreach (var npc in new[] { UnityEngine.Object.FindFirstObjectByType<CuratorNPC>().transform, UnityEngine.Object.FindFirstObjectByType<BartenderNPC>().transform })
        {
            Vector3 local = store.InverseTransformPoint(npc.position);
            if (!loader.Spar.LocalBounds.Contains(local)) throw new Exception("NPC is outside SPAR");
        }
        foreach (var slot in district.traffic)
            if (Vector2.Distance(new Vector2(slot.startX, slot.startZ), new Vector2(slot.endX, slot.endZ)) < 1)
                throw new Exception("Degenerate base traffic path");
        if (district.footprints.FindAll(f => f.parkMesh != null).Count != 6 ||
            district.footprints.FindAll(f => !f.road && !f.park).Count < 200)
            throw new Exception("Incomplete central district");
        var parcel = UnityEngine.Object.FindFirstObjectByType<GameManager>().playerOrderBox;
        var scooter = GameObject.Find("Scooter Vespa").transform;
        var rack = scooter.Find("RearRack");
        if (rack == null || parcel.transform != rack.Find("DeliveryParcel"))
            throw new Exception("Parcel must be attached to the scooter rack");
        parcel.SetActive(true);
        float bottom = parcel.transform.Find("Kraft").GetComponent<Renderer>().bounds.min.y;
        float top = rack.Find("Carrier plate").GetComponent<Renderer>().bounds.max.y;
        parcel.SetActive(false);
        if (Mathf.Abs(bottom - top) > .001f)
            throw new Exception("Parcel must rest on the carrier plate");
        var stand = scooter.Find("CenterStand");
        if (stand == null || Mathf.Abs(stand.GetComponent<Renderer>().bounds.min.y -
            scooter.GetComponent<Renderer>().bounds.min.y) > .001f)
            throw new Exception("Parked center stand must reach the ground");
        ValidateTraffic(district);
        Debug.Log($"DISTRICT VALIDATED: {district.roads.Count} roads, {district.footprints.Count} footprints, {district.traffic.Count} moving slots");
        // Validation modifies an in-memory scene only.
    }

    static void ValidateBlock(GameObject prefab, int expected)
    {
        var block = UnityEngine.Object.Instantiate(prefab);
        bool original = UITheme.IsEnglish;
        try
        {
            var root = block.GetComponent<StreetBlock>();
            var labels = block.GetComponentsInChildren<TMP_Text>(true);
            if (root.signText != null || labels.Length != expected || block.transform.Find("Adress") != null)
                throw new Exception("Unexpected address geometry on " + prefab.name);
            foreach (bool english in new[] { false, true })
            {
                UITheme.IsEnglish = english;
                root.Setup(new BlockData { street = "ул. Маросейка", house = "д. 5, стр. 1" });
                string address = english ? "Maroseyka St.\nNo. 5, Bldg. 1" : "ул. Маросейка\nд. 5, стр. 1";
                foreach (var label in labels)
                    if (label.text != address || !label.gameObject.activeInHierarchy)
                        throw new Exception("Broken plaque on " + prefab.name);
            }
        }
        finally
        {
            UITheme.IsEnglish = original;
            UnityEngine.Object.DestroyImmediate(block);
        }
    }

    public static void ValidateTraffic(BaseDistrict district)
    {
        var network = new TrafficNetwork(district.roads);
        int seed = 0;
        foreach (var original in district.traffic)
        {
            var slot = JsonUtility.FromJson<ObstacleSlotData>(JsonUtility.ToJson(original));
            var motion = new TrafficNetwork.Traveller(network, slot, seed++);
            float heading = slot.rotY;
            bool turned = false;
            for (int step = 0; step < 2400; step++)
            {
                var before = new Vector2(slot.x, slot.z);
                motion.Advance(slot, .5f);
                float travelled = Vector2.Distance(before, new Vector2(slot.x, slot.z));
                if (!(travelled > .25f && travelled < .501f)) throw new Exception("Discontinuous traffic at " + before);
                if (Mathf.Abs(Mathf.DeltaAngle(heading, slot.rotY)) > 30) turned = true;
            }
            if (!turned) throw new Exception("No junction turn on " + slot.type + " route " + seed);
        }
    }
}
