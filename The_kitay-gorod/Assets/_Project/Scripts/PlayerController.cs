using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public GameManager gameManager;

    [Header("Time")]
    private float nextCollisionTime = 0f;
    public float collisionCooldown = 1.5f;

    [Header("Dynamic Movement & Acceleration")]
    public float forwardSpeed = 16f;
    public float reverseSpeed = 7f;
    public float acceleration = 10f;
    public float sprintAcceleration = 7f;
    public float deceleration = 22f;
    public float turnSpeed = 160f;

    [Header("Sprint & Stamina (Left Shift)")]
    public float sprintMultiplier = 1.65f;
    public float maxStamina = 100f;
    public float staminaDrainRate = 5f;
    public float staminaRegenRate = 18f;
    public float staminaRegenDelay = 0.8f;

    [Header("Double-Tap Dash (No Cooldown)")]
    public float dashSpeed = 32f;
    public float dashDuration = 0.14f;
    public float doubleTapWindow = 0.25f;
    public float dashStaminaCost = 4f;

    [Header("Jump and Gravity")]
    public float jumpHeight = 1.6f;
    public float gravity = -25f;

    [Header("Debug Fly (F)")]
    public float debugFlySpeed = 45f;
    private bool isFlying = false;

    private CharacterController controller;
    private float currentSpeed;
    private float verticalVelocity;

    private float currentStamina;
    private float regenDelayTimer;
    private bool isExhausted;
    private Texture2D barTexture;

    private float dashTimer;
    private bool isDashing;
    private Vector3 dashDirection;

    private float lastTapW = -1f;
    private float lastTapA = -1f;
    private float lastTapD = -1f;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        currentStamina = maxStamina;

        barTexture = new Texture2D(1, 1);
        barTexture.SetPixel(0, 0, Color.white);
        barTexture.Apply();
    }

    void Update()
    {
        if (Keyboard.current == null)
            return;

        float deltaTime = Time.deltaTime;

        if (Keyboard.current.fKey.wasPressedThisFrame)
        {
            isFlying = !isFlying;
            verticalVelocity = 0f;
            currentSpeed = 0f;
            isDashing = false;
        }

        if (isFlying)
        {
            HandleDebugFly(deltaTime);
            return;
        }

        bool grounded = controller.isGrounded;
        if (grounded && verticalVelocity < 0f)
            verticalVelocity = -2f;

        if (grounded && Keyboard.current.spaceKey.wasPressedThisFrame)
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

        verticalVelocity += gravity * deltaTime;

        if (isDashing)
        {
            dashTimer -= deltaTime;
            controller.Move(
                dashDirection * dashSpeed * deltaTime +
                Vector3.up * verticalVelocity * deltaTime
            );

            if (dashTimer <= 0f)
                isDashing = false;

            return;
        }

        CheckDoubleTapDash();
        if (isDashing)
            return;

        float forwardInput = 0f;
        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed)
            forwardInput += 1f;
        if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)
            forwardInput -= 1f;

        float turnInput = 0f;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
            turnInput -= 1f;
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
            turnInput += 1f;

        float dynamicTurn = turnInput * turnSpeed * deltaTime;
        transform.Rotate(0f, dynamicTurn, 0f);

        bool wantsSprint = Keyboard.current.leftShiftKey.isPressed && Mathf.Abs(forwardInput) > 0.01f;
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
                currentStamina += staminaRegenRate * deltaTime;
                if (currentStamina >= maxStamina)
                    currentStamina = maxStamina;

                if (isExhausted && currentStamina >= maxStamina * 0.2f)
                    isExhausted = false;
            }
        }

        float speedMult = isSprinting ? sprintMultiplier : 1f;
        float targetSpeed = forwardInput >= 0f
            ? forwardInput * forwardSpeed * speedMult
            : forwardInput * reverseSpeed * speedMult;

        float speedChange;
        if (Mathf.Abs(targetSpeed) > Mathf.Abs(currentSpeed))
        {
            speedChange = isSprinting ? sprintAcceleration : acceleration;
        }
        else
        {
            speedChange = deceleration;
        }

        currentSpeed = Mathf.MoveTowards(
            currentSpeed,
            targetSpeed,
            speedChange * deltaTime
        );

        controller.Move(
            transform.forward * currentSpeed * deltaTime +
            Vector3.up * verticalVelocity * deltaTime
        );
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
        Vector3 move = (transform.forward * forward + Vector3.up * up) * debugFlySpeed * mult;
        transform.position += move * deltaTime;
    }

    private void CheckDoubleTapDash()
    {
        if (isDashing || currentStamina < dashStaminaCost)
            return;

        bool holdingForward = Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed;

        if (Keyboard.current.wKey.wasPressedThisFrame)
        {
            if (Time.time - lastTapW <= doubleTapWindow)
                StartDash(transform.forward, true);
            lastTapW = Time.time;
        }

        if (Keyboard.current.aKey.wasPressedThisFrame)
        {
            if (Time.time - lastTapA <= doubleTapWindow)
            {
                Vector3 dir = holdingForward
                    ? (transform.forward - transform.right).normalized
                    : -transform.right;
                StartDash(dir, holdingForward);
            }
            lastTapA = Time.time;
        }

        if (Keyboard.current.dKey.wasPressedThisFrame)
        {
            if (Time.time - lastTapD <= doubleTapWindow)
            {
                Vector3 dir = holdingForward
                    ? (transform.forward + transform.right).normalized
                    : transform.right;
                StartDash(dir, holdingForward);
            }
            lastTapD = Time.time;
        }
    }

    private void StartDash(Vector3 direction, bool preserveForwardMomentum)
    {
        dashDirection = direction.normalized;
        isDashing = true;
        dashTimer = dashDuration;

        if (preserveForwardMomentum)
            currentSpeed = Mathf.Max(currentSpeed, forwardSpeed);

        currentStamina = Mathf.Max(0f, currentStamina - dashStaminaCost);
        regenDelayTimer = staminaRegenDelay;
        if (currentStamina <= 0f)
            isExhausted = true;
    }

    void OnGUI()
    {
        float barX = 10f;
        float barY = 145f;
        float barWidth = 360f;
        float barHeight = 22f;

        GUI.color = new Color(0f, 0f, 0f, 0.7f);
        GUI.DrawTexture(new Rect(barX, barY, barWidth, barHeight), barTexture);

        float fillRatio = Mathf.Clamp01(currentStamina / maxStamina);
        GUI.color = isExhausted
            ? new Color(0.85f, 0.25f, 0.25f, 0.95f)
            : new Color(0.2f, 0.85f, 0.35f, 0.95f);

        GUI.DrawTexture(new Rect(barX + 2f, barY + 2f, (barWidth - 4f) * fillRatio, barHeight - 4f), barTexture);

        GUI.color = Color.white;
        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.alignment = TextAnchor.MiddleCenter;
        style.fontStyle = FontStyle.Bold;
        GUI.Label(new Rect(barX, barY, barWidth, barHeight), $"СТАМИНА: {Mathf.CeilToInt(currentStamina)}%", style);

        if (isFlying)
        {
            GUI.Box(new Rect(10f, 175f, 360f, 28f), "DEBUG FLY [F]: Space Вверх | Ctrl Вниз | Shift Быстрее");
        }
    }

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (isFlying || !hit.collider.CompareTag("Obstacle"))
            return;

        if (Time.time < nextCollisionTime)
            return;

        if (gameManager != null)
            gameManager.ApplyPenalty();

        nextCollisionTime = Time.time + collisionCooldown;
    }
}
