using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static class DistrictSceneBuilder
{
    const string Project="Assets/_Project/";
    public const string Source=Project+"Editor/DistrictSource.unity";
    public const string Target=Project+"Scenes/MainStreet.unity";
    const string Folder=Project+"Scenes/CityData";

    [MenuItem("Tools/Kitay-Gorod/Rebuild MainStreet from DistrictSource")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.sceneCount!=1 ||
            SceneManager.GetActiveScene().isDirty || SceneManager.GetActiveScene().path!=Source)
            throw new InvalidOperationException("Open the saved DistrictSource scene alone in Edit Mode.");
        if (!Application.isBatchMode && !EditorUtility.DisplayDialog("Rebuild MainStreet",
            "Replace MainStreet and its saved street data from DistrictSource?", "Rebuild", "Cancel")) return;
        var scene=SceneManager.GetActiveScene();
        var loader=Object.FindFirstObjectByType<RouteLoader>();
        var plan=JsonUtility.FromJson<RoutesResponse>(File.ReadAllText(Project+"Editor/StreetPlan.json"));
        if (!loader || !loader.Spar || !Resources.Load<DistrictBake>(DistrictBake.Resource) ||
            !Resources.Load<GameObject>(DistrictBake.Scenery)) throw new InvalidOperationException("Missing district inputs.");
        var shop=loader.Spar.gameObject;
        if (PrefabUtility.IsOutermostPrefabInstanceRoot(shop))
            PrefabUtility.UnpackPrefabInstance(shop,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        loader.BakeScene(plan.routes);
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder(Project+"Scenes","CityData");
        SaveSurfaces(loader);
        foreach (Transform street in loader.generatedParent)
        {
            var prefab=PrefabUtility.SaveAsPrefabAssetAndConnect(street.gameObject,
                Folder+"/"+street.name+".prefab",InteractionMode.AutomatedAction);
            if (!prefab) throw new InvalidOperationException("Failed to save "+street.name);
        }
        if (!EditorSceneManager.SaveScene(scene,Target,true))
            throw new InvalidOperationException("Could not save MainStreet.");
        EditorSceneManager.OpenScene(Target);
        Verify();
        Debug.Log("MainStreet prepared and reopened.");
    }

    [MenuItem("Tools/Kitay-Gorod/Verify saved MainStreet")]
    public static void Verify()
    {
        if (Application.isBatchMode && SceneManager.GetActiveScene().path!=Target)
            EditorSceneManager.OpenScene(Target);
        var loader=Object.FindFirstObjectByType<RouteLoader>();
        if (Application.isPlaying || !loader || !loader.IsPrepared)
            throw new InvalidOperationException("Open the prepared MainStreet scene in Edit Mode.");
        var district=loader.GetComponent<BaseDistrict>();
        var city=loader.transform.Find("CityScenery");
        if (!city || !city.Find("Kitay-Gorod • vestibule") || !city.Find("Ground vegetation") ||
            !city.Find("Park vegetation") || !city.Find("Street junctions") || !loader.Spar ||
            !loader.Spar.transform.Find("Shop trim") || !GameObject.Find("GorkaPark") ||
            district.roads.Count==0 || district.traffic.Count==0)
            throw new InvalidOperationException("Missing a district group or its saved navigation data.");
        foreach (var lot in district.footprints)
            if (lot.park && !lot.parkMesh) throw new InvalidOperationException("Missing park mask: "+lot.title);
        var plan=JsonUtility.FromJson<RoutesResponse>(File.ReadAllText(Project+"Editor/StreetPlan.json"));
        foreach (var route in plan.routes)
        {
            var street=loader.generatedParent.Find("Route_"+route.route_id);
            if (!street || street.childCount!=route.blocks.Length)
                throw new InvalidOperationException("Incomplete street "+route.route_id);
        }
        var state=new SerializedObject(loader);
        void Check(string name, params string[] fields)
        {
            var items=state.FindProperty(name);
            if (items.arraySize==0) throw new InvalidOperationException("Empty "+name);
            for (int i=0;i<items.arraySize;i++)
            {
                var item=items.GetArrayElementAtIndex(i);
                foreach (string field in fields)
                    if (!(field==null ? item : item.FindPropertyRelative(field)).objectReferenceValue)
                        throw new InvalidOperationException($"Missing {name}[{i}] {field}");
            }
        }
        Check("savedPosts","frame","glass");
        Check("savedSigns",(string)null);
        Check("savedFacades","filter","full","far");
        Debug.Log("Verified MainStreet scenery, street sections and visibility references.");
    }

    // Save shared meshes and materials once, including map-only park masks.
    // Unity regenerates text meshes from the serialized TMP labels.
    static void SaveSurfaces(RouteLoader loader)
    {
        const string path=Folder+"/CityDetails.asset";
        bool first=true;
        void Save(Object item)
        {
            if (!item || EditorUtility.IsPersistent(item)) return;
            if (first) AssetDatabase.CreateAsset(item,path);
            else AssetDatabase.AddObjectToAsset(item,path);
            first=false;
        }
        foreach (var lot in loader.GetComponent<BaseDistrict>().footprints) Save(lot.parkMesh);
        foreach (var f in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            if (f.GetComponentInParent<TMPro.TMP_Text>()) continue;
            Save(f.sharedMesh);
            if (f.TryGetComponent(out MeshRenderer r))
                foreach (var material in r.sharedMaterials) Save(material);
        }
        foreach (var c in Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            Save(c.sharedMesh);
        AssetDatabase.SaveAssets();
    }
}

