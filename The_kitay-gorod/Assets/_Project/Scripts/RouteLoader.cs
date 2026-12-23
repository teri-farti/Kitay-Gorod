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
    private BaseDistrict baseDistrict;
    private DistrictNavigator navigator;
    private Transform authoredRoads;
    private Transform groundApron;
    private readonly System.Collections.Generic.List<(Light light, float intensity)> streetLights = new();
    private Camera streetCamera;
    private readonly BoxCollider[] districtEdges = new BoxCollider[4];

    void Start()
    {
        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
        if (mapTable3D == null)
            mapTable3D = FindFirstObjectByType<MapTable3D>();

        if (obstaclePoolManager == null)
            obstaclePoolManager = FindFirstObjectByType<ObstaclePoolManager>();

        authoredRoads = GameObject.Find("Roads")?.transform;
        streetCamera = Camera.main;
        // Avoid drawing the entire district behind opaque city fog.
        if (streetCamera != null) streetCamera.farClipPlane = Mathf.Min(streetCamera.farClipPlane,320);
        RegisterStreetLights(authoredRoads);
        var paving = gameObject.AddComponent<SidewalkPaving>();
        paving.Lay(authoredRoads);
        if (spar) paving.LayEntrances(spar.transform);
        Physics.SyncTransforms();
        baseDistrict = gameObject.AddComponent<BaseDistrict>();
        baseDistrict.Initialize(gameManager, spar);
        FitHouseColliders(baseDistrict.transform);
        ExtendGround(null);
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

    IEnumerator CompleteDistrict()
    {
        yield return LoadRoutes();
        foreach (var sign in FindObjectsByType<StreetBlock>(FindObjectsSortMode.None))
            if (sign.signText != null) details.Add((sign.gameObject,sign.transform.position,65));
        RegisterFacades();
        SetDetailVisibility();
        yield return GetComponent<ParkVegetation>().FillGround(authoredGround,baseDistrict);
    }

    IEnumerator LoadRoutes()
    {
        const int maxAttempts = 10;
        RoutesResponse response = null;
        string lastError = "Сервер не ответил.";

        string mode = DialogDatabase.Mode;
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

        ExtendGround(response.routes);
        BuildAllRoutes(response.routes);
        FitHouseColliders(generatedParent);
        RegisterStreetLights(generatedParent);
        GetComponent<SidewalkPaving>().Lay(generatedParent, authoredRoads);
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
    static void FitHouseColliders(Transform root)
    {
        if (!root) return;
        foreach (var box in root.GetComponentsInChildren<BoxCollider>())
        {
            if (!box.enabled || box.isTrigger) continue;
            bool prefab = box.name == "BuildingCollision";
            if (!prefab && !box.name.StartsWith("Historic building ") && !box.name.StartsWith("TerminalRow_")) continue;
            var row = prefab ? box.transform.parent : box.transform;
            bool replaced = false;
            foreach (var model in row.GetComponentsInChildren<MeshFilter>())
            {
                if (model.name != "default" || !model.sharedMesh) continue;
                var style = model.transform.parent.name;
                if (style == "PokrovkaHouse" || style == "ZabelinaEstate")
                {
                    // Irregular footprints leave a walkable wedge at each corner.
                    model.gameObject.AddComponent<MeshCollider>().sharedMesh = model.sharedMesh;
                }
                else if (style == "Brick" || style == "Ochre" || style == "Corner" || style == "Courtyard")
                {
                    // Match each bay's masonry. The roof and gutters overhang it.
                    var wall = model.gameObject.AddComponent<BoxCollider>();
                    wall.center = model.sharedMesh.bounds.center;
                    wall.size = new Vector3(.94f, model.sharedMesh.bounds.size.y, .92f);
                }
                else continue;
                replaced = true;
            }
            if (replaced) box.enabled = false;
        }
    }

    void RegisterStreetLights(Transform root)
    {
        if (root == null) return;
        foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>())
            if (renderer.name == "Lamp_Model") lamps.Add((renderer, renderer.bounds.center));
        foreach (var light in root.GetComponentsInChildren<Light>())
            if (light.type == LightType.Point && light.name == "Point_Light" && light.enabled)
                streetLights.Add((light, light.intensity));
    }

    readonly System.Collections.Generic.List<(GameObject obj, Vector3 position, float range)> details = new();
    readonly System.Collections.Generic.List<(MeshRenderer renderer, Vector3 position)> lamps = new();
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
                facades.Add((filter,filter.transform.TransformPoint(mesh.bounds.center),mesh,far));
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
        foreach (var (renderer, position) in lamps)
        {
            bool visible = (position-lastEye).sqrMagnitude < 155*155;
            if (renderer.enabled != visible) renderer.enabled = visible;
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

        Camera camera = Camera.main;
        float horizon = (camera != null ? camera.farClipPlane : 1000f) + 60f;
        groundApron.position = new Vector3(limits.center.x, surface - 1f, limits.center.z);
        groundApron.localScale = new Vector3(limits.size.x + horizon * 2f, 2f, limits.size.z + horizon * 2f);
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
                StreetBlock streetBlock = instance.GetComponent<StreetBlock>();
                if (block.type == "end") streetBlock?.Setup(lastAddress);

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
