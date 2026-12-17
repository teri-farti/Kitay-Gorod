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
        RegisterStreetLights(authoredRoads);
        StreetSurfaceDepth.Separate(authoredRoads);
        Physics.SyncTransforms();
        baseDistrict = gameObject.AddComponent<BaseDistrict>();
        baseDistrict.Initialize(gameManager, spar);
        ExtendGround(null);
        if (gameManager != null)
        {
            gameManager.SetRoutesCache(new SingleRouteData[0]);
            gameManager.SetPendingOrder(new OrderData { city = "Москва, Китай-город", time = 120 });
        }
        if (mapTable3D != null) mapTable3D.Build3DMap(new SingleRouteData[0]);
        if (obstaclePoolManager != null) obstaclePoolManager.SetDistrict(baseDistrict);
        StartCoroutine(LoadRoutes());
    }

    IEnumerator LoadRoutes()
    {
        const int maxAttempts = 10;
        RoutesResponse response = null;
        string lastError = "Сервер не ответил.";

        for (int attempt = 1; attempt <= maxAttempts; attempt++)
        {
            using (UnityWebRequest request = UnityWebRequest.Get(serverUrl))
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
        RegisterStreetLights(generatedParent);
        StreetSurfaceDepth.Separate(generatedParent, authoredRoads);
        Physics.SyncTransforms();
        DialogDatabase.ServerBaseUrl = serverUrl.Replace("/generate", "");
        if (response.dialogs != null) DialogDatabase.SetPack(response.dialogs);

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
    }
    void RegisterStreetLights(Transform root)
    {
        if (root == null) return;
        foreach (var light in root.GetComponentsInChildren<Light>())
            if (light.type == LightType.Point && light.name == "Point_Light" && light.enabled)
                streetLights.Add((light, light.intensity));
    }

    void LateUpdate()
    {
        // Hundreds of lamps compete for the same visible light list on long
        // streets. Fade distant ones before the renderer drops nearby lights.
        if (streetCamera == null) return;
        Vector3 eye = streetCamera.transform.position;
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
