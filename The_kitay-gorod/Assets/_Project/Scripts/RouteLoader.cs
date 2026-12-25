using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

[System.Serializable]
public class RotationData
{
    public float x;
    public float y;
    public float z;
}

[System.Serializable]
public class BlockData
{
    public string type;
    public string street;
    public string house;
    public string address;
    public float x;
    public float y;
    public float z;
    public RotationData rotation;
}

[System.Serializable]
public class StreetInfoData
{
    public string street;
    public int houses_count;
}

[System.Serializable]
public class SingleRouteData
{
    public int route_id;
    public StreetInfoData[] streets;
    public BlockData[] blocks;
}

[System.Serializable]
public class OrderData
{
    public string city;
    public int route_id;
    public string street;
    public string house;
    public string delivery_point;
    public int time;
}

[System.Serializable]
public class RoutesResponse
{
    public OrderData order;
    public SingleRouteData[] routes;
    public ObstacleSlotData[] obstacles;
    public AllDialogsPack dialogs;

}

public class RouteLoader : MonoBehaviour
{
    public GameObject straightPrefab;
    public GameObject endPrefab;
    public Transform generatedParent;
    public GameManager gameManager;
    public MapTable3D mapTable3D;
    public ObstaclePoolManager obstaclePoolManager;
    [SerializeField] DistrictBuildingFootprint spar;
    [SerializeField] Collider authoredGround;
    [SerializeField] Material asphaltFoundation;
    public DistrictBuildingFootprint Spar => spar;

    private string serverUrl = "http://127.0.0.1:5000/generate";
    [SerializeField, HideInInspector] BaseDistrict baseDistrict;
    public bool IsPrepared => baseDistrict && baseDistrict.IsPrepared;
    private DistrictNavigator navigator;
    private Transform authoredRoads;
    private Transform groundApron;
    private readonly System.Collections.Generic.List<(Light light, float intensity)> streetLights = new();
    private Camera streetCamera;
    private readonly BoxCollider[] districtEdges = new BoxCollider[4];

    DistrictBake ready;
#if UNITY_EDITOR
    public const string BakeKey="KitayGorod.BakeDistrict";
    public bool CanBake { get; private set; }
#endif

    void Start()
    {
        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
        if (mapTable3D == null)
            mapTable3D = FindFirstObjectByType<MapTable3D>();

        if (obstaclePoolManager == null)
            obstaclePoolManager = FindFirstObjectByType<ObstaclePoolManager>();

        streetCamera = Camera.main;
        // Avoid drawing the entire district behind opaque city fog.
        if (streetCamera != null) streetCamera.farClipPlane = Mathf.Min(streetCamera.farClipPlane,320);
        if (IsPrepared)
        {
            baseDistrict.Bind(gameManager);
            BindDetails();
        }
        else PrepareGeometry();
        if (gameManager != null)
        {
            gameManager.SetRoutesCache(new SingleRouteData[0]);
            gameManager.SetPendingOrder(new OrderData { city = "Москва, Китай-город", time = 120 });
        }
        if (mapTable3D != null) mapTable3D.Build3DMap(new SingleRouteData[0]);
        if (obstaclePoolManager != null) obstaclePoolManager.SetDistrict(baseDistrict);
        if (gameManager != null)
            navigator = DistrictNavigator.Create(gameManager, baseDistrict, obstaclePoolManager?.Network);
        StartCoroutine(CompleteDistrict());
    }

    void PrepareGeometry()
    {
        authoredRoads = GameObject.Find("Roads")?.transform;
#if UNITY_EDITOR
        if (!UnityEditor.SessionState.GetBool(BakeKey,false))
#endif
            ready=Resources.Load<DistrictBake>(DistrictBake.Resource);
        var prefab=ready ? Resources.Load<GameObject>(DistrictBake.Scenery) : null;
        if (prefab)
        {
            ready.city.Apply(authoredRoads,authoredRoads.parent.Find("Lamps"));
            ready.shop.Apply(spar.transform,null);
            authoredGround.GetComponent<MeshFilter>().sharedMesh=ready.ground;
            var scenery=Instantiate(prefab,transform,false).transform;
            scenery.name="CityScenery";
            var trim=scenery.Find("Shop trim");
            trim.SetParent(spar.transform,false);
        }
        else
        {
            ready=null;
            var paving=gameObject.AddComponent<SidewalkPaving>();
            paving.Lay(authoredRoads);
            if (spar) paving.LayEntrances(spar.transform);
        }
        Physics.SyncTransforms();
        baseDistrict = gameObject.AddComponent<BaseDistrict>();
        baseDistrict.Initialize(gameManager, spar, ready);
        FitHouseColliders(baseDistrict.transform);
        ExtendGround(null);
    }

#if UNITY_EDITOR
    public void BakeScene(SingleRouteData[] routes)
    {
        if (Application.isPlaying || baseDistrict || generatedParent.childCount!=0)
            throw new System.InvalidOperationException("Expected a clean district source.");
        var manager=gameManager;
        gameManager=null;
        try
        {
            PrepareGeometry();
            if (!ready) throw new System.InvalidOperationException("Bake district surfaces first.");
            ExtendGround(routes);
            BuildAllRoutes(routes);
            baseDistrict.Enclose(routes,generatedParent);
            FitHouseColliders(generatedParent);
            RegisterStreetLights();
            RegisterFacades();
            foreach (var sign in FindObjectsByType<StreetBlock>(FindObjectsSortMode.None))
                if (sign.signText) savedSigns.Add(sign.gameObject);
            baseDistrict.SealScene();
        }
        finally { gameManager=manager; }
    }
#endif

    IEnumerator CompleteDistrict()
    {
        yield return LoadRoutes();
        if (IsPrepared) yield break;
        if (!ready)
        {
            GetComponent<MetroStation>()?.OpenStairwell(authoredGround ? authoredGround.transform : null,
                groundApron, spar ? spar.transform.Find("EntranceRamp (1)") : null);
            GetComponent<SidewalkPaving>().ConnectStreets();
        }
        Physics.SyncTransforms();
        RegisterStreetLights();
        foreach (var sign in FindObjectsByType<StreetBlock>(FindObjectsSortMode.None))
            if (sign.signText != null) details.Add((sign.gameObject,sign.transform.position,65));
        RegisterFacades();
        SetDetailVisibility();
        if (!ready)
        {
            yield return GetComponent<ParkVegetation>().FillGround(authoredGround,baseDistrict);
#if UNITY_EDITOR
            CanBake=generatedParent.childCount>0;
#endif
        }
    }

    IEnumerator LoadRoutes()
    {
        string mode = DialogDatabase.Mode;
#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR
        // Match the asynchronous Windows startup: let other Start methods finish first.
        yield return null;
        var folder = System.IO.Path.Combine(Application.streamingAssetsPath, "Shifts");
        var files = System.IO.Directory.GetFiles(folder, "*.json");
        if (files.Length == 0)
        {
            Debug.LogError("Missing Linux shift data in " + folder);
            yield break;
        }
        var file = files[Random.Range(0, files.Length)];
        var response = JsonUtility.FromJson<RoutesResponse>(System.IO.File.ReadAllText(file));
#else
        const int maxAttempts = 10;
        RoutesResponse response = null;
        string lastError = "Сервер не ответил.";

        for (int attempt = 1; attempt <= maxAttempts; attempt++)
        {
            using (UnityWebRequest request = UnityWebRequest.Get(serverUrl + "?mode=" + mode))
            {
                request.timeout = 3;
                yield return request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    response = JsonUtility.FromJson<RoutesResponse>(request.downloadHandler.text);
                    if (response != null && response.routes != null) break;
                    lastError = "Не удалось прочитать данные маршрутов.";
                }
                else
                {
                    lastError = request.error;
                }
            }

            if (attempt < maxAttempts)
                yield return new WaitForSecondsRealtime(1f);
        }

        if (response == null || response.routes == null)
        {
            Debug.LogError("Не удалось получить маршруты от Python backend: " + lastError);
            yield break;
        }

#endif
        if (IsPrepared)
        {
            if (!BindRoutes(response.routes)) yield break;
            baseDistrict.Enclose(response.routes);
            // Terminal positions and the active set changed after the server reply.
            BindDetails();
        }
        else
        {
            ExtendGround(response.routes);
            BuildAllRoutes(response.routes);
            baseDistrict.Enclose(response.routes);
            FitHouseColliders(generatedParent);
            if (!ready) GetComponent<SidewalkPaving>().Lay(generatedParent, authoredRoads);
        }
        Physics.SyncTransforms();
        DialogDatabase.ServerBaseUrl = serverUrl.Replace("/generate", "");
        DialogDatabase.SetPack(mode,response.dialogs);

        if (gameManager != null)
        {
            gameManager.SetRoutesCache(response.routes);
            gameManager.SetPendingOrder(response.order);
        }

        if (mapTable3D != null)
            mapTable3D.Build3DMap(response.routes);

        if (obstaclePoolManager != null && response.obstacles != null)
        {
            obstaclePoolManager.AddRoutes(response.routes, response.obstacles);
        }
        if (navigator != null) navigator.SetRoutes(response.routes);
    }
    // A shift selects an existing prefix of each street. Keep the end house,
    // its lamps and the two courtyard returns together when moving the end.
    bool BindRoutes(SingleRouteData[] routes)
    {
        foreach (var route in routes)
        {
            var street=generatedParent.Find("Route_"+route.route_id);
            var blocks=route.blocks;
            if (!street || blocks==null || blocks.Length<2 || blocks.Length>street.childCount ||
                blocks[blocks.Length-1].type!="end")
            {
                Debug.LogError($"Route {route.route_id} does not match the saved street plan. Rebuild MainStreet.");
                return false;
            }
        }
        foreach (var route in routes)
        {
            var street=generatedParent.Find("Route_"+route.route_id);
            int count=route.blocks.Length-1;
            for (int i=0;i<street.childCount-1;i++)
            {
                var section=street.GetChild(i);
                section.gameObject.SetActive(i<count);
                if (i>=count) continue;
                var block=route.blocks[i];
                section.name=block.address;
                section.GetComponent<StreetBlock>()?.Setup(block);
                gameManager?.RegisterAddress(block.address,section);
            }
            var terminal=street.GetChild(street.childCount-1);
            var end=route.blocks[count];
            terminal.position=new Vector3(end.x,end.y,end.z);
            terminal.GetComponent<StreetBlock>()?.Setup(route.blocks[count-1]);
        }
        return true;
    }

    Material partyWall;
    void FitHouseColliders(Transform root)
    {
        if (!root) return;
        foreach (var box in root.GetComponentsInChildren<BoxCollider>())
        {
            if (!box.enabled || box.isTrigger) continue;
            bool prefab = box.name == "BuildingCollision";
            if (!prefab && !box.name.StartsWith("Historic building ") && !box.name.StartsWith("TerminalRow_")) continue;
            var row = prefab ? box.transform.parent : box.transform;
            bool replaced = false;
            bool irregular=false;
            int modules=0;
            float eaves=float.PositiveInfinity;
            foreach (var model in row.GetComponentsInChildren<MeshFilter>())
            {
                if (model.name != "default" || !model.sharedMesh) continue;
                var style = model.transform.parent.name;
                if (style == "PokrovkaHouse" || style == "ZabelinaEstate")
                {
                    // Irregular footprints leave a walkable wedge at each corner.
                    model.gameObject.AddComponent<MeshCollider>().sharedMesh = model.sharedMesh;
                    irregular=true;
                }
                else if (style == "Brick" || style == "Ochre" || style == "Corner" || style == "Courtyard")
                {
                    // Match each bay's masonry. The roof and gutters overhang it.
                    var wall = model.gameObject.AddComponent<BoxCollider>();
                    wall.center = model.sharedMesh.bounds.center;
                    wall.size = new Vector3(.94f, model.sharedMesh.bounds.size.y, .92f);
                    modules++;
                    eaves=Mathf.Min(eaves,model.transform.TransformPoint(model.sharedMesh.bounds.max).y);
                }
                else continue;
                replaced = true;
            }
            if (replaced) box.enabled = false;
            if (irregular || modules<2) continue;
            // A recessed continuous wall closes the daylight between adjoining
            // bays. Stay behind the windows and below the lowest roof.
            if (!partyWall)
                partyWall=new Material(Resources.Load<Material>("District/Stone"))
                    {color=new Color(.32f,.26f,.22f),enableInstancing=true};
            var core=new GameObject("Party wall");
            core.transform.SetParent(box.transform,false);
            Vector3 center=box.center,size=box.size;
            float baseY=center.y-size.y*.5f;
            size.y=(box.transform.InverseTransformPoint(new Vector3(0,eaves,0)).y-baseY)*.79f;
            if (size.y<=0) { if (Application.isPlaying) Destroy(core); else DestroyImmediate(core); continue; }
            center.y=baseY+size.y*.5f;
            float width=size.x*.94f;
            // Adjoining prefabs also share a wall at the 50 m seam. Keep
            // the exposed end faces recessed, including the end plaza.
            if (root==generatedParent && Mathf.Abs(row.localPosition.x)>9 && row.parent.name=="House")
            {
                var block=row.parent.parent;
                bool start=block.GetSiblingIndex()==0;
                bool end=block.GetSiblingIndex()==block.parent.childCount-1;
                float margin=size.x*.03f;
                width=size.x-margin*((start ? 1 : 0)+(end ? 1 : 0));
                float along=Mathf.Sign(Vector3.Dot(row.right,block.forward));
                center.x+=along*margin*.5f*((start ? 1 : 0)-(end ? 1 : 0));
            }
            core.transform.localPosition=center;
            core.transform.localScale=new Vector3(width,size.y,size.z*.82f);
            core.AddComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            core.AddComponent<MeshRenderer>().sharedMaterial=partyWall;
            core.AddComponent<BoxCollider>();
        }
    }

    [System.Serializable] struct Post
    {
        public MeshRenderer frame, glass;
        public Light light;
        public float intensity;
    }
    [System.Serializable] struct Facade
    {
        public MeshFilter filter;
        public Mesh full, far;
    }
    [SerializeField, HideInInspector] System.Collections.Generic.List<Post> savedPosts = new();
    [SerializeField, HideInInspector] System.Collections.Generic.List<Facade> savedFacades = new();
    [SerializeField, HideInInspector] System.Collections.Generic.List<GameObject> savedSigns = new();

    void BindDetails()
    {
        lamps.Clear();
        streetLights.Clear();
        details.Clear();
        facades.Clear();
        foreach (var post in savedPosts)
        {
            if (!post.frame || !post.glass || !post.frame.gameObject.activeInHierarchy) continue;
            lamps.Add((post.frame,post.glass,post.frame.bounds.center));
            if (post.light) streetLights.Add((post.light,post.intensity));
        }
        // Distant plaques may already be hidden when the routes arrive.
        foreach (var sign in savedSigns)
            if (sign && sign.transform.parent.gameObject.activeInHierarchy)
                details.Add((sign,sign.transform.position,65));
        foreach (var item in savedFacades)
        {
            if (!item.filter || !item.filter.gameObject.activeInHierarchy) continue;
            var center=item.filter.transform.TransformPoint(item.full.bounds.center);
            facades.Add((item.filter,center,item.full,item.far));
        }
        lastEye=Vector3.positiveInfinity;
    }

    Mesh lanternGlass;
    Material opal;

    void RegisterStreetLights()
    {
        // The imported frame has an open, tapered cavity below the cap.
        // Share one frosted shade between the authored and generated posts.
        const int sides=16;
        var points=new Vector3[sides*2];
        var indices=new int[sides*6];
        for (int i=0;i<sides;i++)
        {
            var radial=Quaternion.Euler(0,360f*i/sides,0)*Vector3.forward;
            points[i]=radial*.136f-Vector3.up*.235f;
            points[i+sides]=radial*.178f+Vector3.up*.235f;
            int j=(i+1)%sides,k=i*6;
            indices[k]=i; indices[k+1]=j; indices[k+2]=i+sides;
            indices[k+3]=j; indices[k+4]=j+sides; indices[k+5]=i+sides;
        }
        lanternGlass=new Mesh {name="Opal lantern glass",vertices=points,triangles=indices};
        lanternGlass.RecalculateNormals();
        opal=new Material(Resources.Load<Material>("District/Stone"))
            {name="Lit opal glass",color=new Color(.94f,.82f,.55f),enableInstancing=true};
        opal.SetTexture("_BaseMap",null);
        opal.EnableKeyword("_EMISSION");
        opal.SetColor("_EmissionColor",new Color(1.45f,.97f,.46f));
        foreach (var renderer in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if (renderer.name!="Lamp_Model") continue;
            var frame=renderer.bounds;
            var glass=new GameObject("Opal glass");
            glass.transform.SetParent(renderer.transform.parent,true);
            glass.transform.position=frame.center+Vector3.up*1.46f;
            glass.AddComponent<MeshFilter>().sharedMesh=lanternGlass;
            var shade=glass.AddComponent<MeshRenderer>();
            shade.sharedMaterial=opal;
            shade.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            lamps.Add((renderer,shade,frame.center));
            var light=renderer.transform.parent.GetComponentInChildren<Light>();
            if (light && light.type == LightType.Point && light.name == "Point_Light" && light.enabled)
                streetLights.Add((light, light.intensity));
            else light=null;
            if (!Application.isPlaying) savedPosts.Add(new Post{frame=renderer,glass=shade,light=light,intensity=light ? light.intensity : 0});
        }
    }

    void OnDestroy()
    {
        if (IsPrepared) return;
        if (lanternGlass) Destroy(lanternGlass);
        if (opal) Destroy(opal);
        if (partyWall) Destroy(partyWall);
    }

    readonly System.Collections.Generic.List<(GameObject obj, Vector3 position, float range)> details = new();
    readonly System.Collections.Generic.List<(MeshRenderer renderer, MeshRenderer glass, Vector3 position)> lamps = new();
    readonly System.Collections.Generic.List<(MeshFilter filter, Vector3 center, Mesh full, Mesh far)> facades = new();
    Vector3 lastEye = Vector3.positiveInfinity;

    void RegisterFacades()
    {
        // The distant meshes share the originals' pivots, UVs and materials.
        // Only the visible mesh changes. Footprints and colliders stay intact.
        var models = new System.Collections.Generic.Dictionary<Mesh,Mesh>();
        void Pair(string prefab, string simplified)
        {
            Mesh Model(string path) => Resources.Load<GameObject>("District/" + path)
                ?.GetComponentInChildren<MeshFilter>()?.sharedMesh;
            var full = Model(prefab);
            var far = Model(simplified);
            if (full && far) models[full] = far;
        }
        Pair("BrickHouse","BrickFar");
        Pair("CornerHouse","CornerFar");
        Pair("CourtyardBlock","CourtyardFar");
        Pair("OchreBlock","OchreFar");
        foreach (var filter in FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
        {
            var mesh = filter.sharedMesh;
            if (mesh && models.TryGetValue(mesh,out var far))
            {
                if (!Application.isPlaying) savedFacades.Add(new Facade{filter=filter,full=mesh,far=far});
                else facades.Add((filter,filter.transform.TransformPoint(mesh.bounds.center),mesh,far));
            }
        }
    }

    void SetDetailVisibility()
    {
        if (!streetCamera) return;
        lastEye = streetCamera.transform.position;
        foreach (var (obj, position, range) in details)
        {
            bool visible = (position-lastEye).sqrMagnitude < range*range;
            if (obj.activeSelf != visible) obj.SetActive(visible);
        }
        foreach (var (renderer, glass, position) in lamps)
        {
            bool visible = (position-lastEye).sqrMagnitude < 155*155;
            if (renderer.enabled != visible) renderer.enabled = visible;
            if (glass.enabled != visible) glass.enabled = visible;
        }
        foreach (var (filter, center, full, far) in facades)
        {
            float distance = (center-lastEye).sqrMagnitude;
            if (distance > 110*110 && filter.sharedMesh != far) filter.sharedMesh = far;
            else if (distance < 100*100 && filter.sharedMesh != full) filter.sharedMesh = full;
        }
    }

    void LateUpdate()
    {
        // Hundreds of lamps compete for the same visible light list on long
        // streets. Fade distant ones before the renderer drops nearby lights.
        if (streetCamera == null) return;
        Vector3 eye = streetCamera.transform.position;
        if ((eye-lastEye).sqrMagnitude < 1f) return;
        SetDetailVisibility();
        foreach (var (lamp, intensity) in streetLights)
        {
            float distanceSq = (eye - lamp.transform.position).sqrMagnitude;
            float fade = Mathf.InverseLerp(125f * 125f, 85f * 85f, distanceSq);
            if (lamp.enabled != (fade > 0)) lamp.enabled = fade > 0;
            if (fade > 0) lamp.intensity = intensity * fade;
        }
    }

    void ExtendGround(SingleRouteData[] routes)
    {
        if (authoredGround == null || asphaltFoundation == null) return;
        Bounds limits = authoredGround.bounds;
        if (routes != null)
        {
            foreach (var route in routes)
            {
                if (route.blocks == null) continue;
                foreach (var block in route.blocks)
                    limits.Encapsulate(new Vector3(block.x, block.y, block.z));
            }
        }
        limits.Expand(new Vector3(180f, 0f, 180f));
        float surface = limits.min.y - .24f;

        if (groundApron == null)
        {
            groundApron = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            groundApron.name = "Asphalt Foundation";
            groundApron.SetParent(transform, true);
            groundApron.GetComponent<MeshRenderer>().sharedMaterial = asphaltFoundation;
            for (int i = 0; i < districtEdges.Length; i++)
            {
                var edge = new GameObject("District Boundary");
                edge.transform.SetParent(transform, true);
                districtEdges[i] = edge.AddComponent<BoxCollider>();
            }
        }

        // The stairwell opening is in mesh space. Keep the apron fixed
        // for every street length, but still move the four outer limits.
        groundApron.position=new Vector3(0,surface-1f,0);
        groundApron.localScale=new Vector3(3200,2,3200);
        if (ready) groundApron.GetComponent<MeshFilter>().sharedMesh=ready.foundation;
        float edgeY = surface + 23f;
        SetEdge(0, new Vector3(limits.min.x, edgeY, limits.center.z), new Vector3(2f, 50f, limits.size.z + 2f));
        SetEdge(1, new Vector3(limits.max.x, edgeY, limits.center.z), new Vector3(2f, 50f, limits.size.z + 2f));
        SetEdge(2, new Vector3(limits.center.x, edgeY, limits.min.z), new Vector3(limits.size.x + 2f, 50f, 2f));
        SetEdge(3, new Vector3(limits.center.x, edgeY, limits.max.z), new Vector3(limits.size.x + 2f, 50f, 2f));
    }

    void SetEdge(int index, Vector3 position, Vector3 size)
    {
        districtEdges[index].transform.position = position;
        districtEdges[index].size = size;
    }

    void BuildAllRoutes(SingleRouteData[] routes)
    {
        foreach (SingleRouteData route in routes)
        {
            if (route.blocks == null) continue;

            GameObject routeContainer = new GameObject($"Route_{route.route_id}");
            routeContainer.transform.SetParent(generatedParent);
            BlockData lastAddress = null;

            foreach (BlockData block in route.blocks)
            {
                GameObject prefab = null;
                if (block.type == "straight") prefab = straightPrefab;
                else if (block.type == "end") prefab = endPrefab;

                if (prefab == null) continue;

                Vector3 position = new Vector3(block.x, block.y, block.z);
                Quaternion rotation = block.rotation != null
                    ? Quaternion.Euler(block.rotation.x, block.rotation.y, block.rotation.z)
                    : Quaternion.identity;

                GameObject instance = Instantiate(prefab, position, rotation, routeContainer.transform);
                if (ready) ready.ApplyBlock(route.route_id,instance.transform,block==route.blocks[0],block.type=="end");
                if (block==route.blocks[0] && block.type=="straight")
                    baseDistrict.FitEntrance(instance.transform,routes,route.route_id);
                StreetBlock streetBlock = instance.GetComponent<StreetBlock>();
                if (block.type == "end")
                {
                    // The old backdrop extended 68 m beyond the cul-de-sac
                    // and crossed other streets of different random lengths.
                    var end=instance.transform;
                    end.Find("Road/EndPlazaAsphalt")?.gameObject.SetActive(false);
                    foreach (Transform house in end.Find("House"))
                        if (house.name.StartsWith("TerminalRow_")) house.gameObject.SetActive(false);
                    streetBlock?.Setup(lastAddress);
                }

                if (block.type != "end" && !string.IsNullOrEmpty(block.address))
                {
                    instance.name = $"{block.street}, {block.house}";

                    lastAddress = block;
                    streetBlock?.Setup(block);

                    if (gameManager != null)
                    {
                        gameManager.RegisterAddress(block.address, instance.transform);
                    }
                }
            }
        }
    }
}
