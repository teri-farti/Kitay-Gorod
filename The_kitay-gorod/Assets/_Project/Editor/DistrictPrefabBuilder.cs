using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;

public static class DistrictPrefabBuilder
{
    const string Folder = "Assets/_Project/Resources/District";
    static Material cream, brick, stone, green, red, glass, metal, wood, white;

    [MenuItem("Kitay-Gorod/Rebuild district prefabs")]
    public static void Build()
    {
        Directory.CreateDirectory(Folder);
        cream = Mat("Ochre", new Color(.83f, .65f, .42f));
        brick = Mat("Brick", new Color(.52f, .24f, .18f));
        stone = Mat("Stone", new Color(.67f, .65f, .59f));
        green = Mat("ParkGreen", new Color(.17f, .38f, .15f));
        red = Mat("SparRed", new Color(.8f, .025f, .035f));
        glass = Mat("WindowBlue", new Color(.19f, .36f, .44f));
        metal = Mat("PlaqueBlue", new Color(.035f, .1f, .23f));
        wood = Mat("Wood", new Color(.33f, .18f, .09f));
        white = Mat("EnamelWhite", new Color(.95f, .94f, .87f));
        Save(Plaque(), "AddressPlaque");
        Save(House("OchreHouse", cream, 3), "OchreHouse");
        Save(House("BrickHouse", brick, 4), "BrickHouse");
        Save(House("CornerHouse", stone, 3), "CornerHouse");
        Save(House("CourtyardHouse", cream, 2), "CourtyardHouse");
        Save(Store(), "Spar");
        Save(Park(), "GorkaPark");
        Save(Bench(), "ParkBench");
        Save(Tree(), "LindenTree");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Validate();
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
        Box(root.transform, "CastMetalFrame", Vector3.zero, new Vector3(2.5f, .78f, .09f), metal, false);
        Box(root.transform, "WhiteEnamel", new Vector3(0, 0, -.055f), new Vector3(2.38f, .66f, .035f), white, false);
        var sign = Text(root.transform, "StreetAndHouse", "Большой Спасоглинищевский пер.\nд. 1", new Vector3(0, 0, -.08f), new Vector2(2.2f, .6f), 1.65f, metal.color);
        sign.enableAutoSizing = true;
        sign.fontSizeMin = .8f; sign.fontSizeMax = 1.65f;
        root.AddComponent<StreetBlock>().signText = sign;
        for (int x = -1; x <= 1; x += 2)
        for (int y = -1; y <= 1; y += 2)
            Box(root.transform, "MountingBolt", new Vector3(x * 1.17f, y * .3f, -.08f), Vector3.one * .045f, metal, false, PrimitiveType.Sphere);
        return root;
    }

    static GameObject House(string name, Material facade, int floors)
    {
        var root = new GameObject(name);
        float height = floors * 3;
        Box(root.transform, "Facade", new Vector3(0, height / 2, 0), new Vector3(16, height, 12), facade);
        Box(root.transform, "Plinth", new Vector3(0, .4f, -.12f), new Vector3(16.2f, .8f, 12.2f), stone);
        Box(root.transform, "RoofCornice", new Vector3(0, height, 0), new Vector3(16.6f, .45f, 12.6f), white);
        Box(root.transform, "MetalRoof", new Vector3(0, height + .5f, 0), new Vector3(16.2f, .65f, 12.2f), metal);
        for (int floor = 0; floor < floors; floor++)
        for (int x = -6; x <= 6; x += 3)
        {
            Box(root.transform, "WindowSurround", new Vector3(x, 1.8f + floor * 3, -6.06f), new Vector3(1.7f, 2.1f, .16f), white, false);
            Box(root.transform, "Window", new Vector3(x, 1.8f + floor * 3, -6.16f), new Vector3(1.3f, 1.7f, .08f), glass, false);
        }
        Box(root.transform, "EntranceDoor", new Vector3(0, 1.25f, -6.25f), new Vector3(1.6f, 2.5f, .16f), wood);
        Box(root.transform, "EntranceCanopy", new Vector3(0, 2.9f, -6.6f), new Vector3(2.5f, .15f, 1.5f), metal);
        if (name == "CornerHouse")
            for (int x = -7; x <= 7; x += 14)
                Box(root.transform, "CornerPilaster", new Vector3(x, height / 2, -6.1f), new Vector3(.65f, height, .4f), white);
        if (name == "CourtyardHouse")
            Box(root.transform, "CourtyardArch", new Vector3(5, 1.8f, -6.18f), new Vector3(2.8f, 3.6f, .1f), metal, false);
        return root;
    }

    static GameObject Store()
    {
        var root = new GameObject("Spar");
        Box(root.transform, "Floor", new Vector3(0, .08f, 0), new Vector3(20, .16f, 14), stone);
        Box(root.transform, "BackWall", new Vector3(0, 3, 7), new Vector3(20, 6, .3f), cream);
        Box(root.transform, "LeftWall", new Vector3(-10, 3, 0), new Vector3(.3f, 6, 14), cream);
        Box(root.transform, "RightWall", new Vector3(10, 3, 0), new Vector3(.3f, 6, 14), cream);
        Box(root.transform, "Roof", new Vector3(0, 6, 0), new Vector3(20.3f, .25f, 14.3f), metal);
        // The middle four metres remain open for walking and riding inside.
        for (int side = -1; side <= 1; side += 2)
        {
            Box(root.transform, "ShopFront", new Vector3(side * 6, 2, -7), new Vector3(8, 4, .18f), glass);
            Box(root.transform, "DoorPost", new Vector3(side * 2, 2, -7.1f), new Vector3(.16f, 4, .25f), metal);
        }
        Box(root.transform, "ShopFascia", new Vector3(0, 4.9f, -7.1f), new Vector3(20, 1.7f, .2f), red);
        Text(root.transform, "SPARSign", "SPAR", new Vector3(0, 4.9f, -7.24f), new Vector2(12, 1.4f), 12, Color.white);
        Box(root.transform, "CoffeeCounter", new Vector3(5, .7f, 2), new Vector3(5, 1.2f, 1), wood);
        Box(root.transform, "DispatchCounter", new Vector3(-5, .7f, 2), new Vector3(5, 1.2f, 1), green);
        for (int side = -1; side <= 1; side += 2)
        {
            var anchor = new GameObject(side < 0 ? "CuratorAnchor" : "BartenderAnchor");
            anchor.transform.SetParent(root.transform, false);
            anchor.transform.localPosition = new Vector3(side * 5, .16f, 3.2f);
            anchor.transform.localRotation = Quaternion.Euler(0, 180, 0);
            Text(root.transform, "CounterLabel", side < 0 ? "КУРАТОР / DISPATCH" : "КОФЕ / COFFEE", new Vector3(side * 5, 2.8f, 2.9f), new Vector2(5, .6f), 2.5f, Color.white);
        }
        for (int i = -1; i <= 1; i++)
            Box(root.transform, "GroceryShelf", new Vector3(i * 5, 1.2f, 6), new Vector3(3.6f, 2, .8f), wood);
        var light = new GameObject("ShopLight");
        light.transform.SetParent(root.transform, false); light.transform.localPosition = new Vector3(0, 4, 0);
        var lamp = light.AddComponent<Light>(); lamp.type = LightType.Point; lamp.range = 18; lamp.intensity = 3;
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
        var district = loader.gameObject.AddComponent<BaseDistrict>();
        district.Initialize(UnityEngine.Object.FindFirstObjectByType<GameManager>());
        if (district.roads.Count < 14) throw new Exception("Authored roads were not captured");
        if (GameObject.Find("Spar(Clone)") == null || GameObject.Find("GorkaPark(Clone)") == null)
            throw new Exception("Landmark placement failed");
        var map = UnityEngine.Object.FindFirstObjectByType<MapTable3D>();
        map.Build3DMap(new SingleRouteData[0], district.roads[0].center);
        map.Build3DMap(new SingleRouteData[0]);
        var store = GameObject.Find("Spar(Clone)").transform;
        foreach (var npc in new[] { UnityEngine.Object.FindFirstObjectByType<CuratorNPC>().transform, UnityEngine.Object.FindFirstObjectByType<BartenderNPC>().transform })
        {
            Vector3 local = store.InverseTransformPoint(npc.position);
            if (Mathf.Abs(local.x) > 9 || Mathf.Abs(local.z) > 6) throw new Exception("NPC is outside SPAR");
        }
        foreach (var slot in district.traffic)
            if (Vector2.Distance(new Vector2(slot.startX, slot.startZ), new Vector2(slot.endX, slot.endZ)) < 1)
                throw new Exception("Degenerate base traffic path");
        Debug.Log($"DISTRICT VALIDATED: {district.roads.Count} roads, {district.footprints.Count} footprints, {district.traffic.Count} moving slots");
        // Validation modifies an in-memory scene only.
    }
}
