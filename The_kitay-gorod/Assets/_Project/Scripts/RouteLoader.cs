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
    public float x;
    public float y;
    public float z;
    public RotationData rotation;
}

[System.Serializable]
public class SingleRouteData
{
    public int route_id;
    public BlockData[] blocks;
}

[System.Serializable]
public class OrderData
{
    public string city;
    public string delivery_point;
    public int time;
}

[System.Serializable]
public class RoutesResponse
{
    public OrderData order;
    public SingleRouteData[] routes;
}

public class RouteLoader : MonoBehaviour
{
    public GameObject straightPrefab;
    public GameObject endPrefab;
    public Transform generatedParent;
    public GameManager gameManager;

    private string serverUrl = "http://127.0.0.1:5000/generate";

    void Start()
    {
        StartCoroutine(LoadRoutes());
    }

    IEnumerator LoadRoutes()
    {
        using (UnityWebRequest request = UnityWebRequest.Get(serverUrl))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Ошибка получения маршрутов: " + request.error);
                yield break;
            }

            string json = request.downloadHandler.text;
            Debug.Log("Получен JSON: " + json);

            RoutesResponse response = JsonUtility.FromJson<RoutesResponse>(json);

            if (response == null || response.routes == null)
            {
                Debug.LogError("Не удалось прочитать данные маршрутов.");
                yield break;
            }

            BuildAllRoutes(response.routes);

            if (gameManager != null && response.order != null)
            {
                gameManager.SetOrder(response.order);
            }
        }
    }

    void BuildAllRoutes(SingleRouteData[] routes)
    {
        foreach (SingleRouteData route in routes)
        {
            if (route.blocks == null) continue;

            // Создаём пустой родительский объект для каждой из 14 веток (для порядка в иерархии)
            GameObject routeContainer = new GameObject($"Route_{route.route_id}");
            routeContainer.transform.SetParent(generatedParent);

            foreach (BlockData block in route.blocks)
            {
                GameObject prefab = null;
                if (block.type == "straight")
                {
                    prefab = straightPrefab;
                }
                else if (block.type == "end")
                {
                    prefab = endPrefab;
                }

                if (prefab == null)
                {
                    Debug.LogWarning("Не найден Prefab для блока: " + block.type);
                    continue;
                }

                Vector3 position = new Vector3(block.x, block.y, block.z);
                Quaternion rotation = block.rotation != null
                    ? Quaternion.Euler(block.rotation.x, block.rotation.y, block.rotation.z)
                    : Quaternion.identity;

                Instantiate(prefab, position, rotation, routeContainer.transform);
            }
        }

        Debug.Log($"Успешно создано маршрутов: {routes.Length}");
    }
}