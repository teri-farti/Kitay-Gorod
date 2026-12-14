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

    private string serverUrl = "http://127.0.0.1:5000/generate";
    private BaseDistrict baseDistrict;

    void Start()
    {
        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
        if (mapTable3D == null)
            mapTable3D = FindFirstObjectByType<MapTable3D>();

        if (obstaclePoolManager == null)
            obstaclePoolManager = FindFirstObjectByType<ObstaclePoolManager>();

        baseDistrict = gameObject.AddComponent<BaseDistrict>();
        baseDistrict.Initialize(gameManager);
        if (gameManager != null)
        {
            gameManager.SetRoutesCache(new SingleRouteData[0]);
            gameManager.SetPendingOrder(new OrderData { city = "Москва, Китай-город", time = 120 });
        }
        if (mapTable3D != null) mapTable3D.Build3DMap(new SingleRouteData[0]);
        if (obstaclePoolManager != null) obstaclePoolManager.SetObstacleSlots(baseDistrict.traffic.ToArray());
        StartCoroutine(LoadRoutes());
    }

    IEnumerator LoadRoutes()
    {
        using (UnityWebRequest request = UnityWebRequest.Get(serverUrl))
        {
            request.timeout = 10;
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Ошибка получения маршрутов: " + request.error);
                yield break;
            }

            string json = request.downloadHandler.text;
            RoutesResponse response = JsonUtility.FromJson<RoutesResponse>(json);

            if (response == null || response.routes == null)
            {
                Debug.LogError("Не удалось прочитать данные маршрутов.");
                yield break;
            }

            BuildAllRoutes(response.routes);
            DialogDatabase.ServerBaseUrl = serverUrl.Replace("/generate", "");
            if (response.dialogs != null) DialogDatabase.SetPack(response.dialogs);

            if (gameManager != null)
            {
                gameManager.SetRoutesCache(response.routes);
                gameManager.SetPendingOrder(response.order);
            }

            if (mapTable3D != null)
            {
                mapTable3D.Build3DMap(response.routes);
            }

            if (obstaclePoolManager != null && response.obstacles != null)
            {
                var slots = new System.Collections.Generic.List<ObstacleSlotData>(baseDistrict.traffic);
                slots.AddRange(response.obstacles);
                obstaclePoolManager.SetObstacleSlots(slots.ToArray());
            }
        }
    }

    void BuildAllRoutes(SingleRouteData[] routes)
    {
        foreach (SingleRouteData route in routes)
        {
            if (route.blocks == null) continue;

            GameObject routeContainer = new GameObject($"Route_{route.route_id}");
            routeContainer.transform.SetParent(generatedParent);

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

                if (block.type != "end" && !string.IsNullOrEmpty(block.address))
                {
                    instance.name = $"{block.street}, {block.house}";

                    StreetBlock streetBlock = instance.GetComponent<StreetBlock>();
                    if (streetBlock != null)
                    {
                        streetBlock.Setup(block);
                    }

                    if (gameManager != null)
                    {
                        gameManager.RegisterAddress(block.address, instance.transform);
                    }
                }
            }
        }
    }
}
