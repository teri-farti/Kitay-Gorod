using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

// Run from DistrictSource in Edit Mode. The normal route service supplies
// real junctions and the three interchangeable block types for each street.
[InitializeOnLoad]
public sealed class DistrictBaker
{
    const string Folder="Assets/_Project/Resources/District/";
    const string Data=Folder+"ReadyCity.asset";
    const string Prefab=Folder+"CityScenery.prefab";

    static DistrictBaker()
    {
        EditorApplication.playModeStateChanged+=state=>
        {
            if (state==PlayModeStateChange.EnteredEditMode)
                SessionState.EraseBool(RouteLoader.BakeKey);
        };
        EditorApplication.update+=Check;
    }

    [MenuItem("Tools/Kitay-Gorod/Bake district")]
    public static void Begin()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=DistrictSceneBuilder.Source || !Object.FindFirstObjectByType<RouteLoader>())
            throw new InvalidOperationException("Open DistrictSource in Edit Mode before baking.");
        SessionState.SetBool(RouteLoader.BakeKey,true);
        EditorApplication.isPlaying=true;
    }

    static void Check()
    {
        if (!EditorApplication.isPlaying || !SessionState.GetBool(RouteLoader.BakeKey,false)) return;
        var loader=Object.FindFirstObjectByType<RouteLoader>();
        if (!loader || !loader.CanBake) return;
        SessionState.EraseBool(RouteLoader.BakeKey);
        try { new DistrictBaker().Save(loader); }
        finally { EditorApplication.isPlaying=false; }
    }

    readonly Dictionary<Object,Object> saved=new();
    DistrictBake data;

    // Each tuft or shrub is local to a small tile. Millimetre-scale
    // positions and signed byte normals halve its vertex bandwidth.
    struct LeafVertex
    {
        public ushort x,y,z,w;
        public sbyte nx,ny,nz,padding;
    }

    static Mesh PackLeaves(Mesh source)
    {
        var positions=source.vertices;
        var normals=source.normals;
        var buffer=new LeafVertex[positions.Length];
        for (int i=0;i<buffer.Length;i++)
        {
            var p=positions[i];
            var n=normals[i];
            buffer[i]=new LeafVertex {
                x=Mathf.FloatToHalf(p.x),y=Mathf.FloatToHalf(p.y),z=Mathf.FloatToHalf(p.z),w=Mathf.FloatToHalf(1),
                nx=(sbyte)Mathf.RoundToInt(n.x*127),ny=(sbyte)Mathf.RoundToInt(n.y*127),nz=(sbyte)Mathf.RoundToInt(n.z*127)
            };
        }
        var result=new Mesh {name=source.name,indexFormat=source.indexFormat};
        result.SetVertexBufferParams(buffer.Length,
            new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float16,4),
            new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.SNorm8,4));
        result.SetVertexBufferData(buffer,0,0,buffer.Length);
        result.subMeshCount=source.subMeshCount;
        for(int i=0;i<source.subMeshCount;i++) result.SetTriangles(source.GetTriangles(i),i,false);
        result.bounds=source.bounds;
        return result;
    }

    T Store<T>(T source) where T:Object
    {
        if (!source || EditorUtility.IsPersistent(source)) return source;
        if (saved.TryGetValue(source,out var copy)) return (T)copy;
        var item=source is Mesh mesh && (mesh.name.EndsWith("• grass") || mesh.name=="Ground • shrubs")
            ? (T)(Object)PackLeaves(mesh) : Object.Instantiate(source);
        item.name=source.name;
        item.hideFlags=HideFlags.None;
        saved[source]=item;
        if (item is Material mat && mat.HasProperty("_BaseMap"))
        {
            var tex=mat.GetTexture("_BaseMap");
            if (tex is RenderTexture rt)
            {
                var old=RenderTexture.active;
                RenderTexture.active=rt;
                var tile=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,true)
                    {name=rt.name,wrapModeU=rt.wrapModeU,wrapModeV=rt.wrapModeV,filterMode=rt.filterMode};
                tile.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
                tile.Apply();
                RenderTexture.active=old;
                AssetDatabase.AddObjectToAsset(tile,data);
                mat.SetTexture("_BaseMap",tile);
            }
            else if(tex) mat.SetTexture("_BaseMap",Store(tex));
        }
        AssetDatabase.AddObjectToAsset(item,data);
        return item;
    }

    static int[] PathTo(Transform root,Transform t)
    {
        var stack=new Stack<int>();
        for (;t!=root;t=t.parent) stack.Push(t.GetSiblingIndex());
        return stack.ToArray();
    }

    DistrictBake.Layout Capture(Transform root,Transform lamps,bool shop=false)
    {
        var surfaces=new List<DistrictBake.Surface>();
        var posts=new List<DistrictBake.Post>();
        foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
        {
            var t=filter.transform;
            if (!t.TryGetComponent(out MeshRenderer r) || !filter.sharedMesh) continue;
            if (shop)
            {
                if(t.parent!=root || t.name=="Shop trim") continue;
                if (EditorUtility.IsPersistent(filter.sharedMesh) && t.name!="DisplayWindow" &&
                    t.name!="LeftFrontWall" && t.name!="RightFrontWall") continue;
            }
            else if(!t.GetComponent<BoxCollider>()) continue;
            var box=t.GetComponent<BoxCollider>();
            surfaces.Add(new DistrictBake.Surface {
                indices=PathTo(root,t),position=t.localPosition,rotation=t.localRotation,scale=t.localScale,
                center=box ? box.center : Vector3.zero,solid=box && box.enabled,visible=r.enabled,
                mesh=Store(filter.sharedMesh),materials=r.sharedMaterials.Select(Store).ToArray(),
                shadows=r.shadowCastingMode
            });
        }
        if (lamps)
        foreach (var model in lamps.GetComponentsInChildren<MeshCollider>(true))
        {
            if(model.name!="Lamp_Model") continue;
            var t=model.transform.parent;
            posts.Add(new DistrictBake.Post {indices=PathTo(lamps,t),position=t.localPosition,active=t.gameObject.activeSelf});
        }
        return new DistrictBake.Layout {surfaces=surfaces.ToArray(),posts=posts.ToArray()};
    }

    void Save(RouteLoader loader)
    {
        var routes=loader.generatedParent;
        if (routes.childCount!=14) throw new InvalidOperationException("Expected 14 connected streets.");
        var root=loader.transform;
        var scenery=new GameObject("CityScenery");
        void Include(Transform t,Transform parent)
        {
            var copy=Object.Instantiate(t,parent,false);
            copy.name=t.name;
        }
        foreach (Transform t in root)
            if(t.name.StartsWith("Kitay-Gorod •") || t.name.StartsWith("Номерной") ||
                t.name=="Ground vegetation" || t.name=="Street junctions") Include(t,scenery.transform);
        Include(root.Find("Kitay-Gorod/Park vegetation"),scenery.transform);
        var trim=new GameObject("Shop trim").transform;
        trim.SetParent(scenery.transform,false);
        foreach (Transform t in loader.Spar.transform)
            if (t.name=="Shop trim") Include(t,trim);
        if (scenery.transform.childCount!=7 || trim.childCount==0 || !scenery.GetComponentInChildren<TMPro.TextMeshPro>())
            throw new InvalidOperationException("Incomplete scenery.");

        data=ScriptableObject.CreateInstance<DistrictBake>();
        AssetDatabase.CreateAsset(data,Data);
        var roads=GameObject.Find("Roads").transform;
        data.city=Capture(roads,roads.parent.Find("Lamps"));
        data.shop=Capture(loader.Spar.transform,null,true);
        data.ground=Store(GameObject.Find("City/Ground").GetComponent<MeshFilter>().sharedMesh);
        data.foundation=Store(root.Find("Asphalt Foundation").GetComponent<MeshFilter>().sharedMesh);
        data.streets=new DistrictBake.Street[routes.childCount];
        DistrictBake.Layout Block(Transform b)=>Capture(b.Find("Road"),b.Find("Lamps"));
        foreach (Transform route in routes)
        {
            data.streets[route.GetSiblingIndex()]=new DistrictBake.Street {
                id=int.Parse(route.name.Substring(6)),approach=Block(route.GetChild(0)),
                straight=Block(route.GetChild(1)),end=Block(route.GetChild(route.childCount-1))
            };
        }
        foreach (var f in scenery.GetComponentsInChildren<MeshFilter>(true))
        {
            if (f.GetComponentInParent<TMPro.TMP_Text>()) continue;
            f.sharedMesh=Store(f.sharedMesh);
            var r=f.GetComponent<MeshRenderer>();
            r.sharedMaterials=r.sharedMaterials.Select(Store).ToArray();
        }
        foreach (var c in scenery.GetComponentsInChildren<MeshCollider>(true)) c.sharedMesh=Store(c.sharedMesh);
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssetIfDirty(data);
        if (!PrefabUtility.SaveAsPrefabAsset(scenery,Prefab)) throw new InvalidOperationException("Scenery prefab failed.");
        Debug.Log($"District baked: {saved.Count} assets, {data.city.surfaces.Length} surfaces, {data.shop.surfaces.Length} shop parts, {data.city.posts.Length} lamps.");
    }
}
