using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class MetroStation : MonoBehaviour
{
    public static Vector3 Entrance { get; private set; }
    public static Quaternion Facing { get; private set; }
    public static Vector3 Platform => Entrance + Vector3.down * 16;

    public static void ReplaceSection(DistrictBuildingFootprint building)
    {
        // The marked bay and three adjoining houses share one collision box.
        // The saved MainStreet also works before the marker rename is saved.
        var row = building.transform;
        var bay = row.Find("THISMETRO") ?? row.GetChild(0);
        Entrance = bay.position;
        Facing = bay.rotation;
        bay.gameObject.SetActive(false);
        Bounds bounds = building.LocalBounds;
        Vector3 end = bounds.max;
        end.x = bay.localPosition.x - Mathf.Abs(bay.localScale.x)*.5f;
        bounds.SetMinMax(bounds.min,end);
        building.LocalBounds = bounds;
        var box = row.GetComponent<BoxCollider>();
        box.center = bounds.center;
        box.size = bounds.size;
    }
    readonly List<Object> owned = new();
    readonly Dictionary<Material, List<CombineInstance>> batches = new();
    Transform root;
    Mesh cube;
    GameManager game;
    bool near, below;

    Material Finish(Color color, float glow = 0, string texture = "BrushedMetal", float repeat = 1.5f)
    {
        var mat = new Material(Resources.Load<Material>("District/Stone")) { color = color };
        mat.SetTexture("_BaseMap",Resources.Load<Texture2D>("District/" + texture));
        mat.SetTextureScale("_BaseMap",Vector2.one / repeat);
        mat.SetFloat("_Smoothness",texture == "MetroGlass" ? .79f : texture == "CutGranite" ? .19f : .38f);
        if (texture == "BrushedMetal") mat.SetFloat("_Metallic",.24f);
        if (glow > 0)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * glow);
        }
        owned.Add(mat);
        return mat;
    }

    void Box(Material mat, float x, float y, float z, float w, float h, float d, bool solid = false, float tilt = 0, float pitch = 0)
    {
        Vector3 p = new(x,y,z), size = new(w,h,d);
        if (!batches.TryGetValue(mat, out var parts)) batches[mat] = parts = new List<CombineInstance>();
        parts.Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(p, Quaternion.Euler(pitch,0,tilt), size) });
        if (!solid) return;
        var collider = root.gameObject.AddComponent<BoxCollider>();
        collider.center = p;
        collider.size = size;
    }

    void Flush()
    {
        foreach (var batch in batches)
        {
            var mesh = new Mesh { name = root.name + " finish" };
            mesh.CombineMeshes(batch.Value.ToArray());
            // Project the assembled surfaces in metres so a long platform
            // keeps the same stone scale as a small panel or pedestal.
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var uv = new Vector2[vertices.Length];
            for (int i=0;i<vertices.Length;i++)
            {
                var n = normals[i];
                var p = vertices[i];
                uv[i] = Mathf.Abs(n.y) > .71f ? new Vector2(p.x,p.z) :
                    Mathf.Abs(n.x) > .71f ? new Vector2(p.z,p.y) : new Vector2(p.x,p.y);
            }
            mesh.uv = uv;
            mesh.RecalculateTangents();
            owned.Add(mesh);
            var part = new GameObject("Architecture");
            part.transform.SetParent(root, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = batch.Key;
        }
        batches.Clear();
    }

    TextMeshPro exitSign;

    TextMeshPro Sign(string name, Vector3 position, float size, float yaw = 0)
    {
        var text = new GameObject("Wayfinding").AddComponent<TextMeshPro>();
        text.transform.SetParent(root, false);
        text.transform.localPosition = position;
        text.transform.localRotation = Quaternion.Euler(0,yaw,0);
        var cyrillic = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF - Fallback");
        if (cyrillic != null) text.font = cyrillic;
        text.text = name;
        text.fontStyle = FontStyles.Bold;
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.rectTransform.sizeDelta = new Vector2(8, 1);
        return text;
    }

    void Lamp(Vector3 p, float intensity, float range)
    {
        var light = new GameObject("Station light").AddComponent<Light>();
        light.transform.SetParent(root,false);
        light.transform.localPosition = p;
        light.color = new Color(1,.87f,.67f);
        light.intensity = intensity;
        light.range = range;
    }

    public void Build(GameManager manager)
    {
        game = manager;
        cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        var stone = Finish(new Color(.97f,.92f,.84f),0,"MetroMarble",2.4f);
        var floor = Finish(new Color(.92f,.90f,.85f),0,"MetroFloor",3);
        var granite = Finish(new Color(.55f,.46f,.43f),0,"CutGranite",1);
        var bronze = Finish(new Color(.94f,.7f,.36f));
        var enamel = Finish(new Color(.055f,.16f,.19f));
        var glass = Finish(new Color(.26f,.48f,.54f), .1f,"MetroGlass",2.6f);
        var red = Finish(new Color(.96f,.065f,.035f), .85f);
        var strip = Finish(new Color(1,.87f,.58f), 2);
        var orange = Finish(new Color(.99f,.41f,.08f), .3f);
        var violet = Finish(new Color(.58f,.24f,.75f), .3f);
        root = new GameObject("Kitay-Gorod • vestibule").transform;
        root.SetParent(transform,true);
        root.SetPositionAndRotation(Entrance,Facing);

        Box(granite,0,.06f,0,9,.12f,7,true);
        Box(floor,0,.17f,0,8.6f,.1f,6.6f,true);
        // The rear cladding must terminate inside the columns. Their outer
        // faces used to share z=3.30 with the back wall and x=4 with the glass.
        Box(enamel,0,1.86f,3.12f,7.62f,3.28f,.24f,true);
        Doors(glass,bronze,enamel,2.96f,-1,.22f);
        for (int s = -1; s <= 1; s+=2)
        {
            Box(glass,s*3.94f,2.18f,0,.12f,2.56f,5.6f,true);
            Box(granite,s*3.94f,.57f,0,.24f,.74f,5.6f);
            for (int z = -3; z <= 3; z++)
            {
                if (z%3 != 0)
                {
                    Box(enamel,s*3.94f,2,z,.2f,3,.1f);
                    continue;
                }
                Box(stone,s*3.94f,2.1f,z,.6f,2.72f,.6f,true);
                Box(granite,s*3.94f,.52f,z,.78f,.7f,.78f);
                Box(bronze,s*3.94f,3.34f,z,.82f,.16f,.82f);
            }
            Box(enamel,s*2.7f,.79f,-.5f,.4f,1.14f,3.3f,true);
            Box(bronze,s*2.7f,1.4f,-.5f,.43f,.09f,3.35f);
            Box(s<0 ? orange : violet,s*2.2f,3.5f,-3.69f,4.4f,.095f,.07f);
            // Freestanding red M, including the feet.
            Box(red,s*.79f,5.02f,-3,.29f,1.62f,.32f,false,s*20);
            Box(red,s*.28f,5.12f,-3,.26f,1.26f,.32f,false,-s*25);
            Box(red,s*1.04f,4.3f,-3,.66f,.18f,.32f);
        }
        Box(enamel,0,3.85f,0,9.3f,.73f,7.3f,true);
        Box(bronze,0,4.19f,0,9.48f,.1f,7.5f);
        Box(strip,0,3.44f,-2.8f,6.9f,.06f,.24f);
        Sign("К И Т А Й - Г О Р О Д", new Vector3(0,3.85f,-3.68f),4.6f);
        Lamp(new Vector3(0,3,-1),3,7);
        Flush();

        root = new GameObject("Kitay-Gorod • platform").transform;
        root.SetParent(transform,true);
        root.position = Platform;
        Box(floor,0,-.25f,22,12,.5f,52,true);
        Box(stone,0,6.2f,22,21,.4f,52,true);
        Box(granite,0,2.5f,-4,21,7,.4f,true);
        Box(granite,0,2.5f,48,21,7,.4f,true);
        Box(enamel,0,1.7f,-3.7f,5,3.4f,.4f,true);
        Doors(glass,bronze,enamel,-3.46f,1,0);
        for (int s=-1;s<=1;s+=2)
        {
            Box(stone,s*2.7f,1.76f,-3.58f,.39f,3.52f,.56f);
            Box(granite,s*2.7f,.24f,-3.55f,.46f,.48f,.64f);
            Box(bronze,s*2.7f,3.41f,-3.55f,.46f,.13f,.64f);
        }
        exitSign = Sign(UITheme.Tr("ВЫХОД","EXIT"),new Vector3(0,3,-3.44f),4,180);
        Box(strip,0,3.46f,-3.5f,5,.08f,.1f);
        for (int s = -1; s <= 1; s+=2)
        {
            Box(bronze,s*5.25f,.015f,22,.24f,.025f,52);
            Box(granite,s*6.05f,.24f,22,.14f,.48f,52,true);
            Box(enamel,s*8,-1.28f,22,4,.2f,52);
            Box(granite,s*10,2.5f,22,.35f,8,52,true);
            for (int i = 0; i < 2; i++) Box(bronze,s*(7.2f+i*1.5f),-1.11f,22,.14f,.18f,52);
            Box(s<0 ? orange : violet,s*9.78f,2.65f,22,.14f,.26f,52);
            Box(strip,s*3,5.84f,22,.32f,.12f,52);
            for (int z = 2; z < 48; z+=6)
            {
                Box(stone,s*3,2.8f,z,.82f,5.6f,.82f,true);
                Box(granite,s*3,.42f,z,1.04f,.84f,1.04f);
                Box(bronze,s*3,4.55f,z,.98f,.15f,.98f);
                Box(stone,s*3,5.25f,z,2.1f,1.18f,.86f,false,s*32);
            }
            // Keep the track edge impassable even during jumps.
            var edge = root.gameObject.AddComponent<BoxCollider>();
            edge.center = new Vector3(s*6.2f,3,22);
            edge.size = new Vector3(.2f,6,52);
        }
        for (int z = 0; z < 48; z+=8)
        {
            Lamp(new Vector3(0,4.7f,z),8,13);
            Box(strip,0,5.86f,z,4.8f,.1f,.42f);
        }
        Box(enamel,0,2.55f,47.73f,10,.99f,.16f);
        Sign("КИТАЙ-ГОРОД",new Vector3(0,2.55f,47.61f),7);
        Flush();
        root = new GameObject("Номерной • 81-717 / 714").transform;
        root.SetParent(transform,true);
        root.position = Platform + new Vector3(-8,0,5);
        BuildNumberedTrain(strip,red);
        Flush();
    }

    void Doors(Material glass, Material brass, Material frame, float z, int facing, float bottom)
    {
        float Z(float offset) => z + facing*offset;
        // Twin swing doors with glazed sidelights, kick plates and pull bars.
        Box(brass,0,bottom+.025f,Z(.06f),4.75f,.05f,.24f);
        Box(brass,0,bottom+2.55f,Z(.055f),4.75f,.095f,.14f);
        Box(frame,0,bottom+1.28f,Z(.06f),.055f,2.48f,.11f);
        for (int s=-1;s<=1;s+=2)
        {
            Box(glass,s*.66f,bottom+1.28f,z,1.28f,2.46f,.085f);
            Box(glass,s*1.83f,bottom+1.28f,z,.94f,2.46f,.085f);
            foreach (float x in new[]{.065f,1.29f,2.33f})
                Box(brass,s*x,bottom+1.28f,Z(.073f),.064f,2.46f,.08f);
            Box(frame,s*.68f,bottom+.22f,Z(.065f),1.15f,.34f,.07f);
            Box(brass,s*.68f,bottom+.405f,Z(.089f),1.15f,.042f,.048f);
            Box(brass,s*1.82f,bottom+1.12f,Z(.07f),.96f,.065f,.08f);
            Box(brass,s*.23f,bottom+1.17f,Z(.20f),.042f,.84f,.052f);
            foreach (float h in new[]{.82f,1.52f})
            {
                Box(brass,s*.23f,bottom+h,Z(.112f),.058f,.058f,.17f);
                Box(frame,s*.23f,bottom+h,Z(.061f),.105f,.105f,.033f);
            }
            foreach (float h in new[]{.55f,2.12f})
                Box(frame,s*1.292f,bottom+h,Z(.119f),.11f,.17f,.036f);
        }
    }

    void BuildNumberedTrain(Material lamps, Material red)
    {
        var blue = Finish(new Color(.07f,.29f,.54f));
        var trim = Finish(new Color(.9f,.87f,.71f));
        var roof = Finish(new Color(.38f,.46f,.49f));
        var black = Finish(new Color(.028f,.037f,.05f));
        var glass = Finish(new Color(.085f,.18f,.24f),.14f,"MetroGlass");
        var cabin = Finish(new Color(.64f,.72f,.64f),.37f,"MetroGlass");
        // Two articulated-looking car bodies with recessed glazing, four
        // paired sliding doors per side and a ribbed lower skirt.
        for (int car=0; car<2; car++)
        {
            float center = 9.35f + car*19.2f;
            Box(black,0,-.45f,center,2.44f,.67f,18.3f);
            Box(blue,0,1.05f,center,2.72f,2.76f,18.7f);
            for (int j=0; j<5; j++)
                Box(roof,0,2.43f+j*.07f,center,2.71f-.065f*j*j,.09f,18.66f-j*.07f);
            for (int j=0; j<8; j++)
                Box(roof,0,2.8f,center-7+j*2,.88f,.16f,.56f);
            Box(trim,1.368f,.74f,center,.04f,.16f,18.64f);
            for (int j=0;j<5;j++)
                Box(blue,1.371f,-.21f+j*.15f,center,.045f,.055f,18.63f);
            for (int j=0;j<4;j++)
            {
                float door = center-6.1f+j*4.32f;
                Box(black,1.39f,1.07f,door,.035f,2.26f,1.49f);
                for (int s=-1;s<=1;s+=2)
                {
                    float leaf = door+s*.36f;
                    Box(blue,1.42f,1.07f,leaf,.055f,2.19f,.686f);
                    Box(black,1.46f,1.48f,leaf,.045f,1.04f,.535f);
                    Box(cabin,1.49f,1.48f,leaf,.025f,.94f,.445f);
                    // Mirrored cream chevrons on the sliding doors.
                    for (int dir=-1; dir<=1; dir+=2)
                        Box(trim,1.46f,.49f+dir*.17f,leaf,.04f,.115f,.77f,pitch:-s*dir*27);
                    if (j==3) continue;
                    float pane = door+2.16f+s*.625f;
                    Box(black,1.38f,1.52f,pane,.075f,1.14f,1.23f);
                    Box(cabin,1.425f,1.52f,pane,.035f,1.04f,1.13f);
                    Box(roof,1.45f,1.78f,pane,.03f,.043f,1.16f);
                }
            }
            Box(black,1.38f,1.53f,center-8.1f,.08f,1.2f,1.75f);
            Box(glass,1.43f,1.53f,center-8.1f,.04f,1.1f,1.61f);
        }
        Box(black,0,1.05f,18.95f,2.38f,2.68f,.52f);
        // Cab mask, split windscreens, red markers and six round headlights.
        Box(black,0,1.3f,-.045f,2.68f,2.17f,.12f);
        Box(trim,0,.81f,-.12f,2.68f,.09f,.04f);
        Box(black,0,-.17f,-.16f,2.64f,.21f,.31f);
        Box(roof,0,-.5f,-.36f,.42f,.27f,.64f);
        for(int s=-1;s<=1;s+=2)
        {
            Box(roof,s*.637f,1.54f,-.126f,1.21f,1.16f,.06f);
            Box(glass,s*.637f,1.54f,-.17f,1.13f,1.08f,.04f);
            Box(black,s*.62f,1.29f,-.208f,.038f,.85f,.035f,false,s*42);
            Box(red,s*1.14f,2.26f,-.12f,.25f,.095f,.04f);
            Box(black,s*1.45f,1.61f,-.03f,.19f,.36f,.12f);
            foreach(float x in new[]{.16f,.88f,1.16f})
            for(int j=0;j<4;j++)
            {
                Box(roof,s*x,.51f,-.127f,.25f,.108f,.08f,false,j*45);
                Box(lamps,s*x,.51f,-.17f,.197f,.084f,.05f,false,j*45);
            }
        }
    }

    void Update()
    {
        string label = UITheme.Tr("ВЫХОД","EXIT");
        if (exitSign && exitSign.text != label) exitSign.text = label;
        near = false;
        if (!game || !game.playerController || game.IsInMenu() || game.IsDayEnded() || GameManager.ActiveDialogOwner) return;
        var player = game.playerController;
        below = player.transform.position.y < Platform.y + 7;
        Vector3 door = below ? Platform + Vector3.back * 2 : Entrance;
        near = Vector3.Distance(player.transform.position, door) < 3.6f;
        if (near && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            player.MoveToStationDoor(below ? Entrance + Facing * Vector3.back * 2.5f + Vector3.up * .22f : Platform,
                below ? Facing.eulerAngles.y + 180 : 0);
    }

    void OnGUI()
    {
        if (!near) return;
        using var viewport = UITheme.BeginViewport();
        UITheme.DrawHintPill(below ? UITheme.Tr("[E] Выйти в город", "[E] Exit to street") :
            UITheme.Tr("[E] Спуститься в метро", "[E] Enter the metro"), UITheme.AccentGold);
    }

    void OnDestroy()
    {
        foreach (var item in owned) Destroy(item);
    }
}
