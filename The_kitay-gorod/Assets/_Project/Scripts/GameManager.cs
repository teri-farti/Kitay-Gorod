using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    [Header("Игровой день и Солнце")]
    public Light sunLight;
    public float startHour = 9f;
    public float endHour = 25f;
    public float realSecondsPerGameHour = 120f;
    public float speedEscalation = 0.12f;

    [Header("Экономика и штрафы")]
    public int rubles = 0;
    public int baseDeliveryReward = 250;
    public float collisionTimePenaltyMinutes = 10f;

    [Header("Игрок и Точка доставки")]
    public GameObject playerOrderBox;
    public GameObject deliveryPointObject;
    public Vector3 deliveryOffset = new Vector3(0f, 1f, 0f);

    private int currentDay = 1;
    private float currentHour;
    private float gameSpeedMultiplier = 1f;
    private bool dayEnded = false;

    private bool hasActiveOrder = false;
    private string activeAddress = "";
    private string lastDeliveredAddress = "";
    private float deadlineHour = 0f;
    private int deliveredToday = 0;
    private int totalDelivered = 0;

    private OrderData nextAvailableOrder;
    private SingleRouteData[] cachedRoutes;
    private MapTable3D wallMap;

    private class SpawnedAddressPoint
    {
        public string address;
        public Transform blockTransform;
    }

    private readonly List<SpawnedAddressPoint> spawnedBlocks = new List<SpawnedAddressPoint>();
    private SpawnedAddressPoint pendingTargetBlock;

    void Start()
    {
        endHour = 25f;
        realSecondsPerGameHour = 120f;
        currentHour = startHour;

        if (deliveryPointObject == null)
        {
            DeliveryPoint dp = FindFirstObjectByType<DeliveryPoint>();
            if (dp != null) deliveryPointObject = dp.gameObject;
        }

        wallMap = FindFirstObjectByType<MapTable3D>();

        if (deliveryPointObject != null) deliveryPointObject.SetActive(false);
        if (playerOrderBox != null) playerOrderBox.SetActive(false);
    }

    public void SetRoutesCache(SingleRouteData[] routes)
    {
        cachedRoutes = routes;
    }

    public void RegisterAddress(string fullAddress, Transform blockTransform)
    {
        if (string.IsNullOrEmpty(fullAddress) || blockTransform == null) return;

        spawnedBlocks.Add(new SpawnedAddressPoint
        {
            address = fullAddress,
            blockTransform = blockTransform
        });
    }

    public void SetPendingOrder(OrderData order)
    {
        nextAvailableOrder = order;
        PickRandomLocalOrder();
    }

    private void PickRandomLocalOrder()
    {
        if (spawnedBlocks.Count == 0) return;

        SpawnedAddressPoint chosen = spawnedBlocks[Random.Range(0, spawnedBlocks.Count)];
        if (spawnedBlocks.Count > 1)
        {
            int attempts = 0;
            while (chosen.address == lastDeliveredAddress && attempts < 10)
            {
                chosen = spawnedBlocks[Random.Range(0, spawnedBlocks.Count)];
                attempts++;
            }
        }

        pendingTargetBlock = chosen;

        if (nextAvailableOrder == null)
            nextAvailableOrder = new OrderData { city = "Москва, Китай-город", time = 120 };

        nextAvailableOrder.delivery_point = chosen.address;
    }

    public bool HasActiveOrder() => hasActiveOrder;
    public bool IsDayEnded() => dayEnded;
    public OrderData GetPendingOrder()
    {
        if (pendingTargetBlock == null)
            PickRandomLocalOrder();
        return nextAvailableOrder;
    }
    public float GetDeadlineHour() => deadlineHour;

    public void AssignOrderFromCurator()
    {
        if (hasActiveOrder || dayEnded) return;

        if (pendingTargetBlock == null)
            PickRandomLocalOrder();

        if (pendingTargetBlock == null) return;

        hasActiveOrder = true;
        activeAddress = pendingTargetBlock.address;
        deadlineHour = currentHour + 1.25f;

        if (playerOrderBox != null)
            playerOrderBox.SetActive(true);

        TeleportRecipientToBlock(pendingTargetBlock);

        if (wallMap != null && cachedRoutes != null)
            wallMap.Build3DMap(cachedRoutes, pendingTargetBlock.blockTransform.position);
    }

    private void TeleportRecipientToBlock(SpawnedAddressPoint target)
    {
        if (deliveryPointObject == null || target == null || target.blockTransform == null) return;

        deliveryPointObject.SetActive(false);

        CharacterController cc = deliveryPointObject.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        Vector3 worldOffset = target.blockTransform.TransformDirection(deliveryOffset);
        deliveryPointObject.transform.position = target.blockTransform.position + worldOffset;
        deliveryPointObject.transform.rotation = target.blockTransform.rotation;

        Rigidbody rb = deliveryPointObject.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.position = deliveryPointObject.transform.position;
            rb.linearVelocity = Vector3.zero;
        }

        if (cc != null) cc.enabled = true;

        deliveryPointObject.SetActive(true);
    }

    public void AcceptOrder()
    {
        AssignOrderFromCurator();
    }

    public void CompleteOrderDelivery()
    {
        if (!hasActiveOrder || dayEnded) return;

        hasActiveOrder = false;
        lastDeliveredAddress = activeAddress;
        deliveredToday++;
        totalDelivered++;

        if (playerOrderBox != null) playerOrderBox.SetActive(false);
        if (deliveryPointObject != null) deliveryPointObject.SetActive(false);

        bool onTime = currentHour <= deadlineHour;
        int reward = onTime ? baseDeliveryReward : Mathf.RoundToInt(baseDeliveryReward * 0.4f);
        rubles += reward;

        gameSpeedMultiplier += speedEscalation;
        Time.timeScale = Mathf.Min(1.6f, 1f + (totalDelivered * 0.03f));

        PickRandomLocalOrder();

        if (wallMap != null && cachedRoutes != null)
            wallMap.Build3DMap(cachedRoutes, null);
    }

    public void ApplyPenalty()
    {
        if (dayEnded) return;
        currentHour += collisionTimePenaltyMinutes / 60f;
    }

    public void StartNextDay()
    {
        currentDay++;
        currentHour = startHour;
        deliveredToday = 0;
        dayEnded = false;
        Time.timeScale = Mathf.Min(1.6f, 1f + (totalDelivered * 0.03f));
    }

    void Update()
    {
        if (dayEnded) return;

        float hoursPerSecond = 1f / realSecondsPerGameHour;
        currentHour += hoursPerSecond * Time.unscaledDeltaTime;

        UpdateSunRotation();

        if (currentHour >= endHour)
        {
            currentHour = endHour;
            dayEnded = true;
            Time.timeScale = 1f;
        }
    }

    void UpdateSunRotation()
    {
        if (sunLight == null) return;
        float dayProgress = Mathf.InverseLerp(startHour, 21f, currentHour);
        float sunAngle = Mathf.Lerp(15f, 185f, dayProgress);
        sunLight.transform.rotation = Quaternion.Euler(sunAngle, -30f, 0f);
    }

    public string FormatTime(float hourFloat)
    {
        int totalMinutes = Mathf.FloorToInt(hourFloat * 60f);
        int h = (totalMinutes / 60) % 24;
        int m = totalMinutes % 60;
        return $"{h:00}:{m:00}";
    }

    void OnGUI()
    {
        GUI.Box(new Rect(10, 10, 360, 130), $"ДЕНЬ {currentDay} — СМЕНА КУРЬЕРА");
        GUI.Label(new Rect(25, 35, 330, 25), $"Сейчас времени: {FormatTime(currentHour)} (Смена до {FormatTime(endHour)})");

        if (hasActiveOrder)
        {
            string lateMark = currentHour > deadlineHour ? " [ОПОЗДАНИЕ]" : "";
            GUI.Label(new Rect(25, 60, 330, 25), $"Доставить до: {FormatTime(deadlineHour)}{lateMark}");
            GUI.Label(new Rect(25, 85, 330, 25), $"Адрес: {activeAddress}");
        }
        else
        {
            GUI.Label(new Rect(25, 60, 330, 25), "Доставить до: — (Подойдите к куратору)");
            GUI.Label(new Rect(25, 85, 330, 25), $"Заказов за день: {deliveredToday} (Всего: {totalDelivered})");
        }

        GUI.Label(new Rect(25, 110, 330, 25), $"Баланс: {rubles} руб.  |  Темп: x{Time.timeScale:F2}");

        if (dayEnded)
        {
            GUI.Box(new Rect(Screen.width / 2 - 180, Screen.height / 2 - 85, 360, 170), $"ДЕНЬ {currentDay} ЗАВЕРШЁН");
            GUI.Label(new Rect(Screen.width / 2 - 150, Screen.height / 2 - 45, 300, 25), $"Заказов за сегодня: {deliveredToday}");
            GUI.Label(new Rect(Screen.width / 2 - 150, Screen.height / 2 - 20, 300, 25), $"Всего заказов: {totalDelivered}");
            GUI.Label(new Rect(Screen.width / 2 - 150, Screen.height / 2 + 5, 300, 25), $"Накоплено: {rubles} руб.");

            if (GUI.Button(new Rect(Screen.width / 2 - 95, Screen.height / 2 + 40, 190, 35), $"Начать День {currentDay + 1}"))
            {
                StartNextDay();
            }
        }
    }
}
