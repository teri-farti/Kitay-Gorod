using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

public class GameManager : MonoBehaviour
{
    [Header("Игровой день и Солнце")]
    public Light sunLight;
    public float startHour = 9f;
    public float endHour = 22f;
    public float realSecondsPerGameHour = 45f;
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
    private float deadlineHour = 0f;
    private int deliveredToday = 0;
    private int totalDelivered = 0;

    private OrderData nextAvailableOrder;
    private Dictionary<string, Transform> addressToTransform = new Dictionary<string, Transform>();

    void Start()
    {
        currentHour = startHour;
        if (deliveryPointObject != null) deliveryPointObject.SetActive(false);
        if (playerOrderBox != null) playerOrderBox.SetActive(false);
    }

    public void RegisterAddress(string fullAddress, Transform blockTransform)
    {
        if (!string.IsNullOrEmpty(fullAddress) && !addressToTransform.ContainsKey(fullAddress))
            addressToTransform.Add(fullAddress, blockTransform);
    }

    public void SetPendingOrder(OrderData order)
    {
        nextAvailableOrder = order;
    }

    public bool HasActiveOrder() => hasActiveOrder;
    public bool IsDayEnded() => dayEnded;
    public OrderData GetPendingOrder() => nextAvailableOrder;
    public float GetDeadlineHour() => deadlineHour;

    public void AssignOrderFromCurator()
    {
        if (hasActiveOrder || nextAvailableOrder == null || dayEnded) return;

        hasActiveOrder = true;
        activeAddress = nextAvailableOrder.delivery_point;
        deadlineHour = currentHour + 1.25f;

        if (playerOrderBox != null)
            playerOrderBox.SetActive(true);

        if (deliveryPointObject != null && addressToTransform.TryGetValue(activeAddress, out Transform targetBlock))
        {
            deliveryPointObject.transform.position = targetBlock.position + deliveryOffset;
            deliveryPointObject.SetActive(true);
        }
    }

    public void AcceptOrder()
    {
        AssignOrderFromCurator();
    }

    public void CompleteOrderDelivery()
    {
        if (!hasActiveOrder || dayEnded) return;

        hasActiveOrder = false;
        deliveredToday++;
        totalDelivered++;

        if (playerOrderBox != null) playerOrderBox.SetActive(false);
        if (deliveryPointObject != null) deliveryPointObject.SetActive(false);

        bool onTime = currentHour <= deadlineHour;
        int reward = onTime ? baseDeliveryReward : Mathf.RoundToInt(baseDeliveryReward * 0.4f);
        rubles += reward;

        gameSpeedMultiplier += speedEscalation;
        Time.timeScale = Mathf.Min(1.6f, 1f + (totalDelivered * 0.03f));

        StartCoroutine(FetchNextOrder());
    }

    IEnumerator FetchNextOrder()
    {
        using (UnityWebRequest req = UnityWebRequest.Get("http://127.0.0"))
        {
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success)
            {
                nextAvailableOrder = JsonUtility.FromJson<OrderData>(req.downloadHandler.text);
            }
        }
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

        float hoursPerSecond = (1f / realSecondsPerGameHour) * gameSpeedMultiplier;
        currentHour += hoursPerSecond * Time.deltaTime;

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
        float dayProgress = Mathf.InverseLerp(startHour, endHour, currentHour);
        float sunAngle = Mathf.Lerp(15f, 175f, dayProgress);
        sunLight.transform.rotation = Quaternion.Euler(sunAngle, -30f, 0f);
    }

    public string FormatTime(float hourFloat)
    {
        int h = Mathf.FloorToInt(hourFloat);
        int m = Mathf.FloorToInt((hourFloat - h) * 60f);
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

        GUI.Label(new Rect(25, 110, 330, 25), $"Баланс: {rubles} руб.  |  Темп: x{gameSpeedMultiplier:F1}");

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
