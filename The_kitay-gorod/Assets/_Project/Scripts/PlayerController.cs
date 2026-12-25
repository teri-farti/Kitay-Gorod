using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public GameManager gameManager;

    [Header("Штраф столкновения")]
    private float nextCollisionTime = 0f;
    public float collisionCooldown = 1.5f;

    [Header("Привязка к земле и режим скутера")]
    public bool autoSnapFeetToGround = true;
    public bool ridingScooter = true;
    public float manualVisualYOffset = 0f;
    [SerializeField] Transform scooterVisual;
    [SerializeField] Transform centerStand;
    VehicleWheels wheels;
    ScooterControls controls;
    private float standAngle;
    private float stoppedTime;

    [Header("Звук мотора скутера")]
    [Range(0f, 1f)] public float motorMasterVolume = 0.45f;

    [Header("Движение и разгон")]
    public float forwardSpeed = 16f;
    public float reverseSpeed = 7f;
    public float acceleration = 10f;
    public float sprintAcceleration = 7f;
    public float deceleration = 22f;
    public float turnSpeed = 160f;

    [Header("Спринт и Стамина (Left Shift)")]
    public float sprintMultiplier = 1.65f;
    public float maxStamina = 100f;
    public float staminaDrainRate = 5f;
    public float staminaRegenRate = 18f;
    public float staminaRegenDelay = 0.8f;

    [Header("Прыжок и Гравитация")]
    public float jumpHeight = 1.6f;
    public float gravity = -25f;

    [Header("Debug Fly (F)")]
    public float debugFlySpeed = 45f;
    private bool isFlying = false;

    private CharacterController controller;
    private ObstaclePoolManager obstaclePool;
    private HumanoidProceduralAnim humanAnim;
    private AudioSource motorAudio;

    private float currentSpeed;
    private Vector3 recoil;
    private float prevSpeed;
    private float verticalVelocity;
    private float currentStamina;
    private float regenDelayTimer;
    private bool isExhausted;

    private float baseForwardSpeed;
    private float baseMaxStamina;
    private float baseStaminaRegenRate;
    private float baseStaminaDrainRate;
    private Vector3 initialSpawnPos;
    private Quaternion initialSpawnRot;
    void Awake()
    {
        controller = GetComponent<CharacterController>();
        controller.skinWidth = 0.02f;
        if (ridingScooter) controller.radius = .285f;

        obstaclePool = FindFirstObjectByType<ObstaclePoolManager>();

        baseForwardSpeed = forwardSpeed;
        baseMaxStamina = maxStamina;
        baseStaminaRegenRate = staminaRegenRate;
        baseStaminaDrainRate = staminaDrainRate;

        SnapPlayerGroundAndMesh();
        if (ridingScooter && scooterVisual != null)
        {
            wheels = scooterVisual.gameObject.AddComponent<VehicleWheels>();
            wheels.SetupScooter();
        }

        initialSpawnPos = transform.position;
        initialSpawnRot = transform.rotation;
        currentStamina = maxStamina;

        humanAnim = GetComponent<HumanoidProceduralAnim>();
        if (humanAnim == null) humanAnim = gameObject.AddComponent<HumanoidProceduralAnim>();
        humanAnim.mode = ridingScooter
            ? HumanoidProceduralAnim.AnimMode.ScooterRider
            : HumanoidProceduralAnim.AnimMode.PlayerRunner;
        if (wheels != null)
        {
            controls = scooterVisual.gameObject.AddComponent<ScooterControls>();
            controls.Setup(humanAnim);
        }

        SetupMotorAudio();
    }

    BaseDistrict district;

    void Start()
    {
        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
        if (obstaclePool == null) obstaclePool = FindFirstObjectByType<ObstaclePoolManager>();
    }

    void SetupMotorAudio()
    {
        motorAudio = gameObject.AddComponent<AudioSource>();
        motorAudio.clip = SoundFX.GetScooterLoopClip();
        motorAudio.loop = true;
        motorAudio.spatialBlend = 0f;
        motorAudio.volume = 0f;
        motorAudio.pitch = 0.8f;
        motorAudio.Play();
    }

    void UpdateMotorSound(float dt, bool activeInput, bool sprinting)
    {
        if (motorAudio == null) return;

        if (isFlying || (gameManager != null && (gameManager.IsInMenu() || gameManager.IsDayEnded())))
        {
            motorAudio.volume = Mathf.MoveTowards(motorAudio.volume, 0f, dt * 3f);
            return;
        }

        float absSpd = Mathf.Abs(currentSpeed);
        float maxPossible = Mathf.Max(1f, forwardSpeed * sprintMultiplier);
        float speedRatio = Mathf.Clamp01(absSpd / maxPossible);

        bool isAccelerating = activeInput && (absSpd > prevSpeed + 0.02f);
        float accelBoost = isAccelerating ? 0.22f : 0f;
        float sprintBoost = sprinting ? 0.14f : 0f;

        float targetPitch = 0.78f + speedRatio * 1.15f + accelBoost + sprintBoost;
        float targetVol = (0.14f + speedRatio * 0.72f + (isAccelerating ? 0.14f : 0f)) * motorMasterVolume;

        motorAudio.pitch = Mathf.Lerp(motorAudio.pitch, targetPitch, dt * 8f);
        motorAudio.volume = Mathf.Lerp(motorAudio.volume, targetVol, dt * 8f);
    }

    void SnapPlayerGroundAndMesh()
    {
        if (!autoSnapFeetToGround) return;

        float groundDistance = float.PositiveInfinity;
        float groundY = 0f;
        foreach (var hit in Physics.RaycastAll(transform.position + Vector3.up * 2f, Vector3.down, 10f,
                     Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform.IsChildOf(transform) || hit.distance >= groundDistance) continue;
            groundDistance = hit.distance;
            groundY = hit.point.y;
        }
        if (!float.IsPositiveInfinity(groundDistance))
        {
            float capsuleBottomLocal = controller.center.y - controller.height * 0.5f;
            controller.enabled = false;
            Vector3 p = transform.position;
            p.y = groundY - capsuleBottomLocal + 0.02f;
            transform.position = p;
            controller.enabled = true;
        }

        Renderer[] rends = ridingScooter && scooterVisual != null
            ? scooterVisual.GetComponentsInChildren<Renderer>()
            : GetComponentsInChildren<Renderer>();
        if (rends != null && rends.Length > 0)
        {
            bool hasBounds = false;
            Bounds b = new Bounds();
            for (int i = 0; i < rends.Length; i++)
            {
                if (PlayerHasOrderBox(rends[i].gameObject)) continue;
                if (!hasBounds) { b = rends[i].bounds; hasBounds = true; }
                else b.Encapsulate(rends[i].bounds);
            }

            if (hasBounds)
            {
                float capsuleWorldBottom = transform.position.y + controller.center.y - controller.height * 0.5f;
                float diff = capsuleWorldBottom - b.min.y + manualVisualYOffset;
                if (Mathf.Abs(diff) > 0.01f && Mathf.Abs(diff) < 2.5f)
                {
                    for (int c = 0; c < transform.childCount; c++)
                    {
                        Transform child = transform.GetChild(c);
                        if (child.GetComponent<Camera>() != null) continue;
                        child.localPosition += new Vector3(0f, diff, 0f);
                    }
                }
            }
        }
    }

    bool PlayerHasOrderBox(GameObject go)
    {
        return gameManager != null && gameManager.playerOrderBox != null &&
               (go == gameManager.playerOrderBox || go.transform.IsChildOf(gameManager.playerOrderBox.transform));
    }

    public void ApplyDrinkLevels(int flashLvl, int pinaLvl, int whiskeyLvl, int jagerLvl)
    {
        maxStamina = baseMaxStamina + flashLvl * 25f;
        staminaRegenRate = baseStaminaRegenRate + pinaLvl * 5f;
        forwardSpeed = baseForwardSpeed + whiskeyLvl * 2.5f + jagerLvl * 1.2f;
        staminaDrainRate = Mathf.Max(1.5f, baseStaminaDrainRate * Mathf.Pow(0.8f, jagerLvl));
        currentStamina = maxStamina;
    }

    public void MoveToStationDoor(Vector3 floor, float yaw)
    {
        controller.enabled = false;
        float bottom = controller.center.y - controller.height * .5f;
        transform.SetPositionAndRotation(floor + Vector3.up * (.05f - bottom), Quaternion.Euler(0, yaw, 0));
        currentSpeed = prevSpeed = verticalVelocity = 0;
        recoil=Vector3.zero;
        controller.enabled = true;
    }

    public void TeleportToStart()
    {
        recoil=Vector3.zero;
        if (controller != null) controller.enabled = false;
        transform.SetPositionAndRotation(initialSpawnPos, initialSpawnRot);
        currentSpeed = 0f;
        prevSpeed = 0f;
        verticalVelocity = 0f;
        currentStamina = maxStamina;
        isExhausted = false;
        if (controller != null) controller.enabled = true;
        standAngle = stoppedTime = 0f;
        if (centerStand != null) centerStand.localRotation = Quaternion.identity;
        if (humanAnim != null) humanAnim.SetMoveSpeed(0f);
    }

    void UpdateStand(bool parked, float dt)
    {
        if (!ridingScooter || centerStand == null) return;
        // Avoid deploying during a brief stop or a change of direction.
        stoppedTime = parked ? stoppedTime + dt : 0f;
        bool lower = parked && (standAngle == 0f || stoppedTime >= .2f);
        standAngle = Mathf.MoveTowards(standAngle, lower ? 0f : 78f, (lower ? 260f : 520f) * dt);
        centerStand.localRotation = Quaternion.AngleAxis(standAngle, Vector3.right);
    }

    void Update()
    {
        if (Keyboard.current == null) return;

        if (gameManager != null && (gameManager.IsInMenu() || gameManager.IsDayEnded()))
        {
            controls?.SetInput(false, false, Time.unscaledDeltaTime);
            if (humanAnim != null) humanAnim.SetMoveSpeed(0f);
            UpdateMotorSound(Time.unscaledDeltaTime, false, false);
            return;
        }

        float deltaTime = Time.deltaTime;

        if (Keyboard.current.fKey.wasPressedThisFrame)
        {
            isFlying = !isFlying;
            recoil=Vector3.zero;
            verticalVelocity = 0f;
            currentSpeed = 0f;
        }

        if (isFlying)
        {
            controls?.SetInput(false, false, deltaTime);
            HandleDebugFly(deltaTime);
            UpdateStand(false, deltaTime);
            if (humanAnim != null) humanAnim.SetMoveSpeed(0f);
            UpdateMotorSound(deltaTime, false, false);
            return;
        }

        bool grounded = controller.isGrounded;
        if (grounded && verticalVelocity < 0f)
            verticalVelocity = -3.5f;

        if (grounded && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            SoundFX.PlayJump();
        }

        verticalVelocity += gravity * deltaTime;

        float forwardInput = 0f;
        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) forwardInput += 1f;
        if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) forwardInput -= 1f;
        controls?.SetInput(forwardInput > 0, forwardInput < 0, deltaTime);

        float turnInput = 0f;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) turnInput -= 1f;
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) turnInput += 1f;

        transform.Rotate(0f, turnInput * turnSpeed * deltaTime, 0f);

        bool hasThrottle = Mathf.Abs(forwardInput) > 0.01f;
        bool wantsSprint = Keyboard.current.leftShiftKey.isPressed && hasThrottle;
        bool isSprinting = false;

        if (wantsSprint && !isExhausted && currentStamina > 0f)
        {
            isSprinting = true;
            currentStamina -= staminaDrainRate * deltaTime;
            regenDelayTimer = staminaRegenDelay;

            if (currentStamina <= 0f)
            {
                currentStamina = 0f;
                isExhausted = true;
            }
        }
        else
        {
            if (regenDelayTimer > 0f)
            {
                regenDelayTimer -= deltaTime;
            }
            else if (currentStamina < maxStamina)
            {
                currentStamina = Mathf.Min(maxStamina, currentStamina + staminaRegenRate * deltaTime);
                if (isExhausted && currentStamina >= maxStamina * 0.2f)
                    isExhausted = false;
            }
        }

        float speedMult = isSprinting ? sprintMultiplier : 1f;
        float targetSpeed = forwardInput >= 0f
            ? forwardInput * forwardSpeed * speedMult
            : forwardInput * reverseSpeed * speedMult;

        float speedChange = Mathf.Abs(targetSpeed) > Mathf.Abs(currentSpeed)
            ? (isSprinting ? sprintAcceleration : acceleration)
            : deceleration;

        prevSpeed = Mathf.Abs(currentSpeed);
        // A held throttle must not cancel the first part of the rebound.
        currentSpeed = recoil.sqrMagnitude>6.25f ? 0 :
            Mathf.MoveTowards(currentSpeed, targetSpeed, speedChange * deltaTime);

        Vector3 before = transform.position;
        // Substep scooter motion as well as traffic. A long frame must
        // not let either one pass completely through a pedestrian.
        int steps=Mathf.Max(1,Mathf.CeilToInt((Mathf.Abs(currentSpeed)+recoil.magnitude)*deltaTime/.32f));
        float stepTime=deltaTime/steps;
        for(int i=0;i<steps;i++)
        {
            const float drag=3.6f;
            float decay=Mathf.Exp(-drag*stepTime);
            controller.Move((transform.forward*currentSpeed+Vector3.up*verticalVelocity)*stepTime+
                recoil*((1-decay)/drag));
            recoil*=decay;
            if(obstaclePool && obstaclePool.ResolveRider(controller,ridingScooter,currentSpeed,ref recoil))
            {
                if(recoil.sqrMagnitude>1) currentSpeed=0;
                if(Time.time>=nextCollisionTime) TriggerObstaclePenalty();
            }
        }
        if (!district) district=FindFirstObjectByType<BaseDistrict>();
        if (district && !district.Contains(transform.position) && district.Contains(before))
        {
            controller.enabled=false;
            transform.position=before;
            controller.enabled=true;
            currentSpeed=0;
        }
        if (wheels != null) wheels.Roll(Vector3.Dot(transform.position - before, transform.forward));

        UpdateStand(controller.isGrounded && !hasThrottle && turnInput == 0f && Mathf.Abs(currentSpeed) < .05f, deltaTime);
        UpdateMotorSound(deltaTime, hasThrottle, isSprinting);

        if (humanAnim != null)
        {
            humanAnim.SetMoveSpeed(Mathf.Abs(currentSpeed));
            humanAnim.SetTurnAmount(turnInput);
        }

    }

    private void TriggerObstaclePenalty()
    {
        SoundFX.PlayHit();
        if (gameManager != null) gameManager.ApplyPenalty();
        nextCollisionTime = Time.time + collisionCooldown;
    }

    private void HandleDebugFly(float deltaTime)
    {
        float forward = 0f;
        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) forward += 1f;
        if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) forward -= 1f;

        float turn = 0f;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) turn -= 1f;
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) turn += 1f;

        float up = 0f;
        if (Keyboard.current.spaceKey.isPressed) up += 1f;
        if (Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.cKey.isPressed) up -= 1f;

        transform.Rotate(0f, turn * turnSpeed * deltaTime, 0f);
        float mult = Keyboard.current.leftShiftKey.isPressed ? 2.2f : 1f;
        if (!district) district=FindFirstObjectByType<BaseDistrict>();
        Vector3 next=transform.position+(transform.forward*forward+Vector3.up*up)*debugFlySpeed*mult*deltaTime;
        if (!district || district.Contains(next)) transform.position=next;
    }

    void OnGUI()
    {
        using var viewport = UITheme.BeginViewport();
        if (gameManager != null && (gameManager.IsInMenu() || gameManager.IsDayEnded())) return;

        Rect card = new Rect(16f, 182f, 390f, 34f);
        UITheme.FillRect(new Rect(card.x + 3f, card.y + 4f, card.width, card.height), new Color(0f, 0f, 0f, 0.45f));
        UITheme.FillRect(card, UITheme.BgDark);

        float ratio = Mathf.Clamp01(currentStamina / Mathf.Max(1f, maxStamina));
        Color barCol = isExhausted ? UITheme.AccentRed : Color.Lerp(UITheme.AccentGold, UITheme.AccentGreen, ratio);

        Rect inner = new Rect(card.x + 5f, card.y + 5f, (card.width - 10f) * ratio, card.height - 10f);
        UITheme.FillRect(inner, barCol);
        UITheme.DrawOutline(card, 1.5f, new Color(0.55f, 0.43f, 0.28f, 0.75f));

        int curS = Mathf.CeilToInt(currentStamina);
        int maxS = Mathf.CeilToInt(maxStamina);

        UITheme.LabelCentered(card, $"{curS} / {maxS}", UITheme.TextLight);


        if (isFlying)
        {
            Rect flyRect = new Rect(16f, 222f, 390f, 28f);
            UITheme.FillRect(flyRect, UITheme.BgCard);
            UITheme.DrawOutline(flyRect, 1f, UITheme.AccentCyan);
            UITheme.LabelCentered(flyRect,
                UITheme.Tr("СВОБОДНАЯ КАМЕРА [F] : Space / Ctrl / Shift", "FREE CAMERA [F] : Space / Ctrl / Shift"),
                UITheme.AccentCyan);
        }
    }


    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (isFlying || !hit.collider.CompareTag("Obstacle")) return;
        if (Time.time < nextCollisionTime) return;
        TriggerObstaclePenalty();
    }
}
