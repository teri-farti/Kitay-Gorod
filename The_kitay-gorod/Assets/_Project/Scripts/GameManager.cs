using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class GameManager : MonoBehaviour
{
    public static MonoBehaviour ActiveDialogOwner { get; private set; }

    public static bool CanInteract(MonoBehaviour caller)
    {
        return ActiveDialogOwner == null || ActiveDialogOwner == caller;
    }

    public static void ClaimDialog(MonoBehaviour caller)
    {
        ActiveDialogOwner = caller;
    }

    public static void ReleaseDialog(MonoBehaviour caller)
    {
        if (ActiveDialogOwner == caller)
            ActiveDialogOwner = null;
    }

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

    [Header("Прокачка (сохраняется)")]
    public int rewardUpgradeLevel = 0;
    public int armorUpgradeLevel = 0;
    public int flashLevel = 0;
    public int pinaLevel = 0;
    public int whiskeyLevel = 0;
    public int jagerLevel = 0;

    [Header("Игрок и Точка доставки (Клиент)")]
    public PlayerController playerController;
    public GameObject playerOrderBox;
    public GameObject deliveryPointObject;
    public Vector3 deliveryOffset = new Vector3(4.2f, 0f, 0f);
    public float clientExtraGroundOffset = 0f;

    private int currentDay = 1;
    private float currentHour;
    private float gameSpeedMultiplier = 1f;
    private bool dayEnded = false;
    private bool inStartMenu = true;
    private bool isPaused = false;

    private bool hasActiveOrder = false;
    private string activeAddress = "";
    private string lastDeliveredAddress = "";
    private float deadlineHour = 0f;
    private int deliveredToday = 0;
    private int totalDelivered = 0;

    private OrderData nextAvailableOrder;
    private SingleRouteData[] cachedRoutes;
    private MapTable3D wallMap;
    private AtmosphericSky atmosphericSky;


    private const string SAVE_HAS_DATA = "CourierSave_Exists";
    private const string SAVE_DAY = "CourierSave_Day";
    private const string SAVE_RUBLES = "CourierSave_Rubles";
    private const string SAVE_TOTAL_ORDERS = "CourierSave_TotalOrders";
    private const string SAVE_SPEED_MULT = "CourierSave_SpeedMult";
    private const string SAVE_UPG_REWARD = "CourierSave_UpgReward";
    private const string SAVE_UPG_ARMOR = "CourierSave_UpgArmor";
    private const string SAVE_DRINK_FLASH = "CourierSave_DrinkFlash";
    private const string SAVE_DRINK_PINA = "CourierSave_DrinkPina";
    private const string SAVE_DRINK_WHISKEY = "CourierSave_DrinkWhiskey";
    private const string SAVE_DRINK_JAGER = "CourierSave_DrinkJager";
    private const string SAVE_LANG_EN = "CourierSave_LangEN";

    private class SpawnedAddressPoint
    {
        public string address;
        public Transform blockTransform;
        public Vector3 offset;
        public bool baseAddress;
    }

    private readonly List<SpawnedAddressPoint> spawnedBlocks = new List<SpawnedAddressPoint>();
    private SpawnedAddressPoint pendingTargetBlock;
    void Awake()
    {
        DialogDatabase.Initialize();
        // The map and plaques can be built before GameManager.Start.
        UITheme.IsEnglish = PlayerPrefs.GetInt(SAVE_LANG_EN, 1) == 1;
    }

    void Start()
    {
        ActiveDialogOwner = null;
        _ = SoundFX.Instance;

        endHour = 25f;
        realSecondsPerGameHour = 120f;
        currentHour = startHour;

        if (playerController == null)
            playerController = FindFirstObjectByType<PlayerController>();

        if (deliveryPointObject == null)
        {
            DeliveryPoint dp = FindFirstObjectByType<DeliveryPoint>();
            if (dp != null) deliveryPointObject = dp.gameObject;
        }

        wallMap = FindFirstObjectByType<MapTable3D>();

        atmosphericSky = FindFirstObjectByType<AtmosphericSky>();
        if (atmosphericSky == null) atmosphericSky = gameObject.AddComponent<AtmosphericSky>();
        atmosphericSky.sunLight = sunLight;


        if (deliveryPointObject != null) deliveryPointObject.SetActive(false);
        if (playerOrderBox != null) playerOrderBox.SetActive(false);

        inStartMenu = true;
        isPaused = false;
        Time.timeScale = 0f;
        EnsureCursorVisible();
    }

    public bool HasSaveData() => PlayerPrefs.GetInt(SAVE_HAS_DATA, 0) == 1;

    public void SaveProgress()
    {
        PlayerPrefs.SetInt(SAVE_HAS_DATA, 1);
        PlayerPrefs.SetInt(SAVE_DAY, currentDay);
        PlayerPrefs.SetInt(SAVE_RUBLES, rubles);
        PlayerPrefs.SetInt(SAVE_TOTAL_ORDERS, totalDelivered);
        PlayerPrefs.SetFloat(SAVE_SPEED_MULT, gameSpeedMultiplier);
        PlayerPrefs.SetInt(SAVE_UPG_REWARD, rewardUpgradeLevel);
        PlayerPrefs.SetInt(SAVE_UPG_ARMOR, armorUpgradeLevel);
        PlayerPrefs.SetInt(SAVE_DRINK_FLASH, flashLevel);
        PlayerPrefs.SetInt(SAVE_DRINK_PINA, pinaLevel);
        PlayerPrefs.SetInt(SAVE_DRINK_WHISKEY, whiskeyLevel);
        PlayerPrefs.SetInt(SAVE_DRINK_JAGER, jagerLevel);
        PlayerPrefs.Save();
    }

    public void SetLanguage(bool english)
    {
        if (UITheme.IsEnglish == english) return;
        UITheme.IsEnglish = english;
        PlayerPrefs.SetInt(SAVE_LANG_EN, english ? 1 : 0);
        PlayerPrefs.Save();
        SoundFX.PlayTalk();

        if (wallMap != null && cachedRoutes != null)
        {
            Vector3? targetPos = (hasActiveOrder && pendingTargetBlock != null && pendingTargetBlock.blockTransform != null)
                ? pendingTargetBlock.blockTransform.position
                : (Vector3?)null;
            wallMap.Build3DMap(cachedRoutes, targetPos);
        }
    }

    public void TogglePauseMenu()
    {
        isPaused = !isPaused;
        if (isPaused)
        {
            Time.timeScale = 0f;
            EnsureCursorVisible();
        }
        else
        {
            ApplyCurrentTimeScale();
            EnsureCursorVisible();
        }
    }

    public void QuitGame()
    {
        // The title screen has not loaded the saved shift yet.
        if (!inStartMenu) SaveProgress();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void ContinueSavedGame()
    {
        if (!HasSaveData()) { StartNewGame(); return; }

        ActiveDialogOwner = null;
        currentDay = PlayerPrefs.GetInt(SAVE_DAY, 1);
        rubles = PlayerPrefs.GetInt(SAVE_RUBLES, 0);
        totalDelivered = PlayerPrefs.GetInt(SAVE_TOTAL_ORDERS, 0);
        gameSpeedMultiplier = PlayerPrefs.GetFloat(SAVE_SPEED_MULT, 1f);
        rewardUpgradeLevel = PlayerPrefs.GetInt(SAVE_UPG_REWARD, 0);
        armorUpgradeLevel = PlayerPrefs.GetInt(SAVE_UPG_ARMOR, 0);
        flashLevel = PlayerPrefs.GetInt(SAVE_DRINK_FLASH, 0);
        pinaLevel = PlayerPrefs.GetInt(SAVE_DRINK_PINA, 0);
        whiskeyLevel = PlayerPrefs.GetInt(SAVE_DRINK_WHISKEY, 0);
        jagerLevel = PlayerPrefs.GetInt(SAVE_DRINK_JAGER, 0);

        SyncPlayerUpgrades();
        currentHour = startHour;
        deliveredToday = 0;
        dayEnded = false;
        hasActiveOrder = false;
        inStartMenu = false;
        isPaused = false;

        if (playerController != null) playerController.TeleportToStart();
        ApplyCurrentTimeScale();
        EnsureCursorVisible();
        SoundFX.PlayDayStart();
    }

    public void StartNewGame()
    {
        ActiveDialogOwner = null;
        PlayerPrefs.DeleteKey(SAVE_HAS_DATA);
        PlayerPrefs.DeleteKey(SAVE_DAY);
        PlayerPrefs.DeleteKey(SAVE_RUBLES);
        PlayerPrefs.DeleteKey(SAVE_TOTAL_ORDERS);
        PlayerPrefs.DeleteKey(SAVE_SPEED_MULT);
        PlayerPrefs.DeleteKey(SAVE_UPG_REWARD);
        PlayerPrefs.DeleteKey(SAVE_UPG_ARMOR);
        PlayerPrefs.DeleteKey(SAVE_DRINK_FLASH);
        PlayerPrefs.DeleteKey(SAVE_DRINK_PINA);
        PlayerPrefs.DeleteKey(SAVE_DRINK_WHISKEY);
        PlayerPrefs.DeleteKey(SAVE_DRINK_JAGER);

        currentDay = 1;
        rubles = 0;
        totalDelivered = 0;
        deliveredToday = 0;
        gameSpeedMultiplier = 1f;
        rewardUpgradeLevel = 0;
        armorUpgradeLevel = 0;
        flashLevel = 0;
        pinaLevel = 0;
        whiskeyLevel = 0;
        jagerLevel = 0;

        SyncPlayerUpgrades();
        currentHour = startHour;
        dayEnded = false;
        hasActiveOrder = false;
        inStartMenu = false;
        isPaused = false;

        if (playerOrderBox != null) playerOrderBox.SetActive(false);
        if (deliveryPointObject != null) deliveryPointObject.SetActive(false);
        if (playerController != null) playerController.TeleportToStart();

        SaveProgress();
        ApplyCurrentTimeScale();
        EnsureCursorVisible();
        SoundFX.PlayDayStart();
    }
    void SyncPlayerUpgrades()
    {
        if (playerController != null)
            playerController.ApplyDrinkLevels(flashLevel, pinaLevel, whiskeyLevel, jagerLevel);
    }

    public bool TryBuyDrinkUpgrade(int price, int drinkIndex)
    {
        if (rubles < price) return false;
        rubles -= price;
        if (drinkIndex == 0) flashLevel++;
        else if (drinkIndex == 1) pinaLevel++;
        else if (drinkIndex == 2) whiskeyLevel++;
        else if (drinkIndex == 3) jagerLevel++;

        SyncPlayerUpgrades();
        SaveProgress();
        SoundFX.PlayBuy();
        return true;
    }

    void ApplyCurrentTimeScale()
    {
        Time.timeScale = Mathf.Min(1.6f, 1f + (totalDelivered * 0.03f));
    }

    void EnsureCursorVisible()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    public void BuyRewardUpgrade()
    {
        int cost = GetRewardUpgradeCost();
        if (rubles < cost) return;
        rubles -= cost;
        rewardUpgradeLevel++;
        SaveProgress();
        SoundFX.PlayBuy();
    }

    public void BuyArmorUpgrade()
    {
        int cost = GetArmorUpgradeCost();
        if (rubles < cost || armorUpgradeLevel >= 5) return;
        rubles -= cost;
        armorUpgradeLevel++;
        SaveProgress();
        SoundFX.PlayBuy();
    }

    int GetRewardUpgradeCost() => 500 + rewardUpgradeLevel * 350;
    int GetArmorUpgradeCost() => 450 + armorUpgradeLevel * 300;

    public void SetRoutesCache(SingleRouteData[] routes) { cachedRoutes = routes; }

    public void RegisterAddress(string fullAddress, Transform blockTransform, Vector3? offset = null)
    {
        if (string.IsNullOrEmpty(fullAddress) || blockTransform == null) return;
        spawnedBlocks.Add(new SpawnedAddressPoint { address = fullAddress, blockTransform = blockTransform, offset = offset ?? deliveryOffset, baseAddress = offset.HasValue });
    }

    public void SetPendingOrder(OrderData order)
    {
        nextAvailableOrder = order;
        PickRandomLocalOrder();
    }

    private void PickRandomLocalOrder()
    {
        if (spawnedBlocks.Count == 0) return;

        var candidates = spawnedBlocks;
        if (Random.value < .35f)
        {
            var baseAddresses = spawnedBlocks.FindAll(point => point.baseAddress);
            if (baseAddresses.Count > 0) candidates = baseAddresses;
        }
        SpawnedAddressPoint chosen = candidates[Random.Range(0, candidates.Count)];
        if (candidates.Count > 1)
        {
            int attempts = 0;
            while (chosen.address == lastDeliveredAddress && attempts < 10)
            {
                chosen = candidates[Random.Range(0, candidates.Count)];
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
    public Transform NavigationTarget => hasActiveOrder && deliveryPointObject != null
        ? deliveryPointObject.transform : null;
    public bool IsInMenu() => inStartMenu || isPaused;
    public float GetDeadlineHour() => deadlineHour;

    public OrderData GetPendingOrder()
    {
        if (pendingTargetBlock == null) PickRandomLocalOrder();
        return nextAvailableOrder;
    }

    public void AssignOrderFromCurator()
    {
        if (hasActiveOrder || dayEnded || IsInMenu()) return;
        if (pendingTargetBlock == null) PickRandomLocalOrder();
        if (pendingTargetBlock == null) return;

        if (!TeleportRecipientToBlock(pendingTargetBlock))
        {
            PickRandomLocalOrder();
            return;
        }
        hasActiveOrder = true;
        activeAddress = pendingTargetBlock.address;
        deadlineHour = currentHour + 1.25f;

        if (playerOrderBox != null) playerOrderBox.SetActive(true);

        if (wallMap != null && cachedRoutes != null)
            wallMap.Build3DMap(cachedRoutes, pendingTargetBlock.blockTransform.position);
    }

    private bool TeleportRecipientToBlock(SpawnedAddressPoint target)
    {
        if (deliveryPointObject == null || target == null || target.blockTransform == null) return false;

        Vector3 offset = new Vector3(target.offset.x, 0f, target.offset.z);
        Vector3 origin = target.blockTransform.position + target.blockTransform.TransformDirection(offset);
        if (!TryFindClientPavement(origin, target.blockTransform, out Vector3 worldPos)) return false;

        deliveryPointObject.SetActive(false);

        CharacterController cc = deliveryPointObject.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        float surfaceY = worldPos.y;

        deliveryPointObject.transform.position = new Vector3(worldPos.x, surfaceY, worldPos.z);
        deliveryPointObject.transform.rotation = target.blockTransform.rotation * Quaternion.Euler(0f, -90f, 0f);
        deliveryPointObject.SetActive(true);

        var rends = deliveryPointObject.GetComponentsInChildren<SkinnedMeshRenderer>();
        if (rends != null && rends.Length > 0)
        {
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            float lift = deliveryPointObject.transform.position.y - b.min.y;
            deliveryPointObject.transform.position = new Vector3(worldPos.x, surfaceY + lift + clientExtraGroundOffset, worldPos.z);
        }

        Rigidbody rb = deliveryPointObject.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.position = deliveryPointObject.transform.position;
        }

        if (cc != null) cc.enabled = true;
        return true;
    }

    bool TryFindClientPavement(Vector3 origin, Transform address, out Vector3 position)
    {
        for (int ring = 0; ring <= 24; ring++)
        {
            int samples = ring == 0 ? 1 : 16;
            for (int i = 0; i < samples; i++)
            {
                float angle = i * Mathf.PI * 2f / samples;
                Vector3 sample = origin + (address.right * Mathf.Cos(angle) + address.forward * Mathf.Sin(angle)) * ring;
                var hits = Physics.RaycastAll(sample + Vector3.up * 2.5f, Vector3.down, 5f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                foreach (var hit in hits)
                {
                    if (hit.transform.IsChildOf(deliveryPointObject.transform) || hit.collider.CompareTag("Player") ||
                        hit.collider.CompareTag("Obstacle")) continue;
                    if (hit.normal.y > .85f && hit.collider.TryGetComponent(out Renderer renderer) &&
                        renderer.sharedMaterial != null && renderer.sharedMaterial.name == "Asphalt" &&
                        hit.collider.name != "Asphalt Foundation")
                    {
                        position = hit.point;
                        return true;
                    }
                    break;
                }
            }
        }
        position = default;
        return false;
    }

    public void AcceptOrder() { AssignOrderFromCurator(); }

    public void CompleteOrderDelivery()
    {
        if (!hasActiveOrder || dayEnded || IsInMenu()) return;

        hasActiveOrder = false;
        lastDeliveredAddress = activeAddress;
        deliveredToday++;
        totalDelivered++;

        if (playerOrderBox != null) playerOrderBox.SetActive(false);
        if (deliveryPointObject != null) deliveryPointObject.SetActive(false);

        int currentBaseReward = baseDeliveryReward + rewardUpgradeLevel * 75;
        bool onTime = currentHour <= deadlineHour;
        int reward = onTime ? currentBaseReward : Mathf.RoundToInt(currentBaseReward * 0.4f);
        rubles += reward;

        SoundFX.PlayMoney();

        gameSpeedMultiplier += speedEscalation;
        ApplyCurrentTimeScale();
        SaveProgress();
        PickRandomLocalOrder();

        if (wallMap != null && cachedRoutes != null)
            wallMap.Build3DMap(cachedRoutes, null);
    }
    public void ApplyPenalty()
    {
        if (dayEnded || IsInMenu()) return;
        float reduction = Mathf.Clamp(1f - armorUpgradeLevel * 0.15f, 0.25f, 1f);
        currentHour += (collisionTimePenaltyMinutes * reduction) / 60f;
    }

    public void StartNextDay()
    {
        ActiveDialogOwner = null;
        currentDay++;
        currentHour = startHour;
        deliveredToday = 0;
        dayEnded = false;
        hasActiveOrder = false;
        isPaused = false;

        if (playerOrderBox != null) playerOrderBox.SetActive(false);
        if (deliveryPointObject != null) deliveryPointObject.SetActive(false);
        if (playerController != null) playerController.TeleportToStart();
        if (wallMap != null && cachedRoutes != null) wallMap.Build3DMap(cachedRoutes, null);

        SaveProgress();
        ApplyCurrentTimeScale();
        EnsureCursorVisible();
        SoundFX.PlayDayStart();
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.f11Key.wasPressedThisFrame)
            DisplayMode.Toggle();

        if (!inStartMenu && !dayEnded && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            TogglePauseMenu();
            return;
        }

        if (inStartMenu || isPaused || dayEnded) return;

        currentHour += (1f / realSecondsPerGameHour) * Time.unscaledDeltaTime;
        UpdateSunRotation();

        if (currentHour >= endHour)
        {
            ActiveDialogOwner = null;
            currentHour = endHour;
            dayEnded = true;
            isPaused = false;
            Time.timeScale = 0f;
            SaveProgress();
            EnsureCursorVisible();
            SoundFX.PlayDayEnd();
        }
    }

    void UpdateSunRotation()
    {
        if (atmosphericSky != null)
        {
            atmosphericSky.UpdateSkyForHour(currentHour);
            return;
        }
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
        using var viewport = UITheme.BeginViewport();
        if (inStartMenu) { DrawStartMenuGUI(); return; }
        if (isPaused) { DrawEscapePauseGUI(); return; }
        if (dayEnded) { DrawEndOfDayGUI(); return; }

        Rect hud = new Rect(16f, 16f, 390f, 158f);
        string hudHeader = UITheme.Tr(
            $"ДЕНЬ {currentDay}  •  {FormatTime(currentHour)} (до {FormatTime(endHour)})",
            $"DAY {currentDay}  •  {FormatTime(currentHour)} (until {FormatTime(endHour)})");
        UITheme.DrawPanel(hud, hudHeader, UITheme.AccentGold);

        UITheme.FillRect(new Rect(hud.x + 14f, hud.y + 46f, 175f, 32f), UITheme.BgCard);
        UITheme.LabelCentered(new Rect(hud.x + 14f, hud.y + 46f, 175f, 32f),
            UITheme.Tr($"БАЛАНС: {rubles} ₽", $"CASH: {rubles} RUB"), UITheme.AccentGreen);

        int drinks = flashLevel + pinaLevel + whiskeyLevel + jagerLevel;
        UITheme.FillRect(new Rect(hud.x + 201f, hud.y + 46f, 175f, 32f), UITheme.BgCard);
        UITheme.LabelCentered(new Rect(hud.x + 201f, hud.y + 46f, 175f, 32f),
            UITheme.Tr($"БАФФЫ: {drinks} | УР.{rewardUpgradeLevel}", $"BUFFS: {drinks} | LV.{rewardUpgradeLevel}"), UITheme.AccentCyan);

        if (hasActiveOrder)
        {
            bool late = currentHour > deadlineHour;
            Color stCol = late ? UITheme.AccentRed : UITheme.AccentCyan;
            string stTxt = late
                ? UITheme.Tr($"ОПОЗДАНИЕ! (дедлайн {FormatTime(deadlineHour)})", $"LATE! (deadline {FormatTime(deadlineHour)})")
                : UITheme.Tr($"УСПЕТЬ ДО: {FormatTime(deadlineHour)}", $"DELIVER BY: {FormatTime(deadlineHour)}");
            UITheme.LabelSub(new Rect(hud.x + 16f, hud.y + 86f, hud.width - 32f, 22f), stTxt, stCol);
            UITheme.LabelBody(new Rect(hud.x + 16f, hud.y + 110f, hud.width - 32f, 42f),
                UITheme.Tr($"<b>АДРЕС:</b> {activeAddress}", $"<b>ADDRESS:</b> {UITheme.TrAddress(activeAddress)}"));

        }
        else
        {
            UITheme.LabelSub(new Rect(hud.x + 16f, hud.y + 88f, hud.width - 32f, 22f),
                UITheme.Tr("НЕТ АКТИВНОГО ЗАКАЗА", "NO ACTIVE ORDER"), UITheme.TextMuted);
            UITheme.LabelBody(new Rect(hud.x + 16f, hud.y + 112f, hud.width - 32f, 36f),
                UITheme.Tr($"Возьмите коробку у Куратора  •  Сдано: <b>{deliveredToday}</b> ({totalDelivered})",
                           $"Pick up an order from Curator  •  Done: <b>{deliveredToday}</b> ({totalDelivered})"));
        }
    }

    void DrawEscapePauseGUI()
    {
        UITheme.FillRect(new Rect(0f, 0f, UITheme.Width, UITheme.Height), new Color(0.03f, 0.03f, 0.04f, 0.78f));

        float w = 480f;
        float h = 466f;
        Rect box = new Rect((UITheme.Width - w) * 0.5f, (UITheme.Height - h) * 0.5f, w, h);
        UITheme.DrawPanel(box, UITheme.Tr("ПАУЗА И НАСТРОЙКИ [ESC]", "PAUSE & SETTINGS [ESC]"), UITheme.AccentGold);

        UITheme.LabelSub(new Rect(box.x + 28f, box.y + 52f, w - 56f, 22f),
            UITheme.Tr("ЯЗЫК ИНТЕРФЕЙСА", "LANGUAGE"), UITheme.AccentCyan);

        bool ruActive = !UITheme.IsEnglish;
        if (ruActive)
        {
            UITheme.PrimaryButton(new Rect(box.x + 28f, box.y + 78f, 204f, 38f), "РУССКИЙ ✓", UITheme.AccentGold);
            if (UITheme.SecondaryButton(new Rect(box.x + 248f, box.y + 78f, 204f, 38f), "ENGLISH"))
                SetLanguage(true);
        }
        else
        {
            if (UITheme.SecondaryButton(new Rect(box.x + 28f, box.y + 78f, 204f, 38f), "РУССКИЙ"))
                SetLanguage(false);
            UITheme.PrimaryButton(new Rect(box.x + 248f, box.y + 78f, 204f, 38f), "ENGLISH ✓", UITheme.AccentGold);
        }

        float newMusic = UITheme.DrawSlider(
            new Rect(box.x + 28f, box.y + 132f, w - 56f, 44f),
            UITheme.Tr("ГРОМКОСТЬ МУЗЫКИ", "MUSIC VOLUME"),
            SoundFX.MusicVolume, UITheme.AccentCyan);
        if (Mathf.Abs(newMusic - SoundFX.MusicVolume) > 0.001f) SoundFX.SetMusicVolume(newMusic);

        float newSfx = UITheme.DrawSlider(
            new Rect(box.x + 28f, box.y + 186f, w - 56f, 44f),
            UITheme.Tr("ГРОМКОСТЬ ЭФФЕКТОВ (SFX)", "SFX VOLUME"),
            SoundFX.SfxVolume, UITheme.AccentGreen);
        if (Mathf.Abs(newSfx - SoundFX.SfxVolume) > 0.001f) SoundFX.SetSfxVolume(newSfx);

        DisplayMode.DrawButton(new Rect(box.x + 28f, box.y + 242f, w - 56f, 38f));

        DrawDialogueButton(new Rect(box.x + 28f, box.y + 290f, w - 56f, 38f));
        if (UITheme.PrimaryButton(new Rect(box.x + 28f, box.y + 344f, w - 56f, 42f),
            UITheme.Tr("ВЕРНУТЬСЯ В ИГРУ [ESC]", "RESUME SHIFT [ESC]"), UITheme.AccentGreen))
            TogglePauseMenu();

        if (UITheme.SecondaryButton(new Rect(box.x + 28f, box.y + 398f, 204f, 38f),
            UITheme.Tr("В главное меню", "Main Menu")))
        {
            SaveProgress();
            isPaused = false;
            inStartMenu = true;
            Time.timeScale = 0f;
        }

        if (UITheme.PrimaryButton(new Rect(box.x + 248f, box.y + 398f, 204f, 38f),
            UITheme.Tr("ВЫЙТИ ИЗ ИГРЫ", "QUIT GAME"), UITheme.AccentRed))
            QuitGame();
    }

    void DrawDialogueButton(Rect rect)
    {
        string label = DialogDatabase.Original
            ? UITheme.Tr("Диалоги  •  Оригинальные", "Dialogue  •  Original")
            : UITheme.Tr("Диалоги  •  Школьные", "Dialogue  •  School-friendly");
        if (UITheme.SecondaryButton(rect,label))
            StartCoroutine(DialogDatabase.Choose(!DialogDatabase.Original));
    }

    void DrawDialogueChoice()
    {
        Rect panel = new Rect((UITheme.Width-560)*.5f,(UITheme.Height-252)*.5f,560,252);
        UITheme.DrawPanel(panel,UITheme.Tr("РЕЖИМ ДИАЛОГОВ","DIALOGUE SETTINGS"),UITheme.AccentGold);
        if (UITheme.SecondaryButton(new Rect(panel.xMax-90,panel.y+6,76,26),UITheme.IsEnglish ? "RU" : "EN"))
            SetLanguage(!UITheme.IsEnglish);
        UITheme.LabelSub(new Rect(panel.x+24,panel.y+58,512,26),
            UITheme.Tr("Хочешь видеть нежелательный контент?", "Do you want to see mature content?"),UITheme.AccentGold);
        UITheme.LabelBody(new Rect(panel.x+24,panel.y+92,512,80),
            UITheme.Tr("В оригинальных диалогах есть грубые выражения. В школьной версии реплики смягчены. Режим можно изменить в главном меню или на паузе.",
                       "Original dialogue includes strong language. The school-friendly version uses milder wording. You can switch in the main menu or while paused."));
        if (UITheme.PrimaryButton(new Rect(panel.x+24,panel.y+184,248,44),
            UITheme.Tr("Нет, школьные","No, school-friendly"),UITheme.AccentGreen))
            StartCoroutine(DialogDatabase.Choose(false));
        if (UITheme.SecondaryButton(new Rect(panel.x+288,panel.y+184,248,44),
            UITheme.Tr("Да, оригинальные","Yes, original")))
            StartCoroutine(DialogDatabase.Choose(true));
    }

    void DrawStartMenuGUI()
    {
        UITheme.FillRect(new Rect(0f, 0f, UITheme.Width, UITheme.Height), new Color(0.03f, 0.04f, 0.07f, 0.72f));

        if (!DialogDatabase.HasChoice) { DrawDialogueChoice(); return; }
        float w = 500f;
        float h = 424f;
        Rect box = new Rect((UITheme.Width - w) * 0.5f, (UITheme.Height - h) * 0.5f, w, h);
        UITheme.DrawPanel(box, UITheme.Tr("КИТАЙ-ГОРОД", "KITAY-GOROD"), UITheme.AccentGold);

        DisplayMode.DrawButton(new Rect(box.x + 24f, box.y + 46f, w - 170f, 28f));
        if (UITheme.SecondaryButton(new Rect(box.x + w - 134f, box.y + 46f, 110f, 28f), UITheme.IsEnglish ? "RU / EN: EN" : "RU / EN: RU"))
            SetLanguage(!UITheme.IsEnglish);

        if (HasSaveData())
        {
            int sDay = PlayerPrefs.GetInt(SAVE_DAY, 1);
            int sRub = PlayerPrefs.GetInt(SAVE_RUBLES, 0);
            int sOrd = PlayerPrefs.GetInt(SAVE_TOTAL_ORDERS, 0);
            int sRew = PlayerPrefs.GetInt(SAVE_UPG_REWARD, 0);
            int sArm = PlayerPrefs.GetInt(SAVE_UPG_ARMOR, 0);
            int sDrk = PlayerPrefs.GetInt(SAVE_DRINK_FLASH, 0) + PlayerPrefs.GetInt(SAVE_DRINK_PINA, 0) +
                       PlayerPrefs.GetInt(SAVE_DRINK_WHISKEY, 0) + PlayerPrefs.GetInt(SAVE_DRINK_JAGER, 0);

            Rect card = new Rect(box.x + 24f, box.y + 82f, w - 48f, 96f);
            UITheme.FillRect(card, UITheme.BgCard);
            UITheme.DrawOutline(card, 1f, new Color(1f, 1f, 1f, 0.12f));
            UITheme.LabelSub(new Rect(card.x + 16f, card.y + 10f, card.width - 32f, 22f),
                UITheme.Tr($"СОХРАНЕННЫЙ ПРОГРЕСС  •  ДЕНЬ {sDay}", $"SAVED PROGRESS  •  DAY {sDay}"), UITheme.AccentCyan);
            UITheme.LabelBody(new Rect(card.x + 16f, card.y + 36f, card.width - 32f, 52f),
                UITheme.Tr($"Баланс: <b>{sRub} ₽</b>   •   Доставок: <b>{sOrd}</b>   •   Напитки: <b>{sDrk}</b>\nСтавка: <b>Ур. {sRew}</b>   •   Броня: <b>Ур. {sArm}</b>",
                           $"Cash: <b>{sRub} RUB</b>   •   Deliveries: <b>{sOrd}</b>   •   Drinks: <b>{sDrk}</b>\nPay Rate: <b>Lv. {sRew}</b>   •   Armor: <b>Lv. {sArm}</b>"));

            if (UITheme.PrimaryButton(new Rect(box.x + 40f, box.y + 194f, w - 80f, 48f),
                UITheme.Tr($"ПРОДОЛЖИТЬ СМЕНУ (ДЕНЬ {sDay})", $"CONTINUE SHIFT (DAY {sDay})"), UITheme.AccentGreen))
                ContinueSavedGame();

            if (UITheme.SecondaryButton(new Rect(box.x + 40f, box.y + 252f, w - 80f, 40f),
                UITheme.Tr("НОВАЯ ИГРА (СБРОСИТЬ ПРОГРЕСС)", "NEW GAME (RESET SAVE)")))
                StartNewGame();
        }
        else
        {
            UITheme.LabelBody(new Rect(box.x + 32f, box.y + 92f, w - 64f, 65f),
                UITheme.Tr("Добро пожаловать на смену по переулкам Китай-города.\nСверяйтесь с картой на стене, объезжайте машины и берите напитки в баре!",
                           "Welcome to your first shift in Kitay-Gorod.\nCheck the wall map, dodge traffic, and grab upgrades at the bar!"));

            if (UITheme.PrimaryButton(new Rect(box.x + 50f, box.y + 195f, w - 100f, 54f),
            UITheme.Tr("НАЧАТЬ ПЕРВУЮ СМЕНУ", "START FIRST SHIFT"), UITheme.AccentGold))
                StartNewGame();
        }
        DrawDialogueButton(new Rect(box.x + 40f, box.y + 304f, w - 80f, 36f));
        if (UITheme.SecondaryButton(new Rect(box.x + 140f, box.y + 358f, w - 280f, 36f),
        UITheme.Tr("ВЫХОД ИЗ ИГРЫ", "QUIT GAME")))
            QuitGame();
    }
    void DrawEndOfDayGUI()
    {
        UITheme.FillRect(new Rect(0f, 0f, UITheme.Width, UITheme.Height), new Color(0.02f, 0.03f, 0.06f, 0.72f));
        float w = 500f;
        float h = 350f;
        Rect box = new Rect((UITheme.Width - w) * 0.5f, (UITheme.Height - h) * 0.5f, w, h);
        UITheme.DrawPanel(box, UITheme.Tr($"СМЕНА ДНЯ {currentDay} ОКОНЧЕНА  •  01:00 НОЧИ", $"DAY {currentDay} SHIFT COMPLETE  •  01:00 AM"), UITheme.AccentCyan);
        Rect stats = new Rect(box.x + 24f, box.y + 52f, w - 48f, 56f);
        UITheme.FillRect(stats, UITheme.BgCard);
        UITheme.LabelCentered(stats,
        UITheme.Tr($"Сдано за день: {deliveredToday}  |  Всего заказов: {totalDelivered}  |  Касса: {rubles} ₽",
        $"Today: {deliveredToday}  |  Total Orders: {totalDelivered}  |  Cash: {rubles} RUB"), UITheme.AccentGold);
        int rewCost = GetRewardUpgradeCost();
        if (UITheme.SecondaryButton(new Rect(box.x + 24f, box.y + 124f, w - 48f, 42f),
        UITheme.Tr($"ПОВЫСИТЬ СТАВКУ (+75 ₽ к заказу) [Ур.{rewardUpgradeLevel}] : {rewCost} ₽",
        $"UPGRADE PAY RATE (+75 RUB/order) [Lv.{rewardUpgradeLevel}] : {rewCost} RUB")))
            BuyRewardUpgrade();
        string armTxt = armorUpgradeLevel >= 5
        ? UITheme.Tr($"ЗАЩИТА ОТ СТОЛКНОВЕНИЙ [МАКСИМУМ Ур.{armorUpgradeLevel}]", $"CRASH PROTECTION [MAX Lv.{armorUpgradeLevel}]")
        : UITheme.Tr($"СНИЗИТЬ ШТРАФ ПРЕПЯТСТВИЙ (-15%) [Ур.{armorUpgradeLevel}] : {GetArmorUpgradeCost()} ₽",
        $"REDUCE CRASH PENALTY (-15%) [Lv.{armorUpgradeLevel}] : {GetArmorUpgradeCost()} RUB");
        if (UITheme.SecondaryButton(new Rect(box.x + 24f, box.y + 176f, w - 48f, 42f), armTxt))
            BuyArmorUpgrade();
        if (UITheme.PrimaryButton(new Rect(box.x + 24f, box.y + 236f, w - 48f, 48f),
        UITheme.Tr($"ВЫЙТИ НА СМЕНУ • ДЕНЬ {currentDay + 1}", $"START SHIFT • DAY {currentDay + 1}"), UITheme.AccentGreen))
            StartNextDay();
        if (UITheme.SecondaryButton(new Rect(box.x + 130f, box.y + 296f, w - 260f, 36f),
        UITheme.Tr("В главное меню", "Main Menu")))
        {
            SaveProgress();
            inStartMenu = true;
        }
    }
}
