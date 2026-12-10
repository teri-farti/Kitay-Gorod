using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public GameManager gameManager; 

    [Header("Time")]
    private float nextCollisionTime = 0f; 
    public float collisionCooldown = 1.5f; 

    [Header("Movement")]
    public float forwardSpeed = 12f;
    public float reverseSpeed = 3f;
    public float acceleration = 8f;
    public float deceleration = 10f;
    public float turnSpeed = 100f;

    [Header("Jump and Gravity")]
    public float jumpHeight = 1.5f;
    public float gravity = -20f;

    [Header("Dash")]
    public float dashSpeed = 22f;
    public float dashDuration = 0.12f;
    public float dashCooldown = 1f;

    private CharacterController controller;
    private float currentSpeed;
    private float verticalVelocity;
    private float dashTimer;
    private float cooldownTimer;
    private bool isDashing;
    private Vector3 dashDirection;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    void Update()
    {
        if (Keyboard.current == null)
            return;

        float deltaTime = Time.deltaTime;

        if (cooldownTimer > 0f)
            cooldownTimer -= deltaTime;

        bool grounded = controller.isGrounded;
        grounded = true;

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
            {
                isDashing = false;
                cooldownTimer = dashCooldown;
            }

            return;
        }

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

        transform.Rotate(0f, turnInput * turnSpeed * deltaTime, 0f);

        float targetSpeed = forwardInput >= 0f
            ? forwardInput * forwardSpeed
            : forwardInput * reverseSpeed;

        float speedChange = Mathf.Abs(targetSpeed) > Mathf.Abs(currentSpeed)
            ? acceleration
            : deceleration;

        currentSpeed = Mathf.MoveTowards(
            currentSpeed,
            targetSpeed,
            speedChange * deltaTime
        );

        controller.Move(
            transform.forward * currentSpeed * deltaTime +
            Vector3.up * verticalVelocity * deltaTime
        );

        if (Keyboard.current.leftShiftKey.wasPressedThisFrame &&
            cooldownTimer <= 0f)
        {
            dashDirection = currentSpeed < -0.1f
                ? -transform.forward
                : transform.forward;

            isDashing = true;
            dashTimer = dashDuration;
        }
    }
    void OnControllerColliderHit(ControllerColliderHit hit) 
{
    if (!hit.collider.CompareTag("Obstacle")) 
    {
        return; 
    }

    if (Time.time < nextCollisionTime) 
    {
        return; 
    }

    if (gameManager != null) 
    {
        gameManager.ApplyPenalty(); 
    }

    nextCollisionTime = Time.time + collisionCooldown; 
}

}
