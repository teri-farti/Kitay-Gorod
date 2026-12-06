using UnityEngine;
using UnityEngine.InputSystem;

public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    public Transform target;
    public float lookHeight = 1.2f;

    [Header("Camera")]
    public float distance = 7f;
    public float smoothSpeed = 12f;
    public float mouseSensitivity = 0.2f;
    public float minPitch = -20f;
    public float maxPitch = 70f;

    [Header("Collision")]
    public LayerMask cameraCollisionMask = ~0;
    public float collisionRadius = 0.25f;
    public float collisionPadding = 0.1f;

    private float yaw;
    private float pitch;
    private bool dragging;

    void Start()
    {
        if (target == null)
            return;

        Vector3 fromTarget = transform.position - target.position;
        distance = fromTarget.magnitude;
        yaw = Mathf.Atan2(fromTarget.x, fromTarget.z) * Mathf.Rad2Deg;
        pitch = Mathf.Atan2(
            fromTarget.y,
            new Vector2(fromTarget.x, fromTarget.z).magnitude
        ) * Mathf.Rad2Deg;
    }

    void LateUpdate()
    {
        if (target == null || Mouse.current == null)
            return;

        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            dragging = true;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        if (Mouse.current.rightButton.wasReleasedThisFrame)
        {
            dragging = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (dragging)
        {
            Vector2 mouseDelta = Mouse.current.delta.ReadValue();
            yaw += mouseDelta.x * mouseSensitivity;
            pitch = Mathf.Clamp(
                pitch - mouseDelta.y * mouseSensitivity,
                minPitch,
                maxPitch
            );
        }

        Vector3 lookPoint = target.position + Vector3.up * lookHeight;
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 direction = rotation * Vector3.back;
        Vector3 desiredPosition = lookPoint + direction * distance;

        // Если между персонажем и камерой есть препятствие — приближаем камеру.
        if (Physics.SphereCast(
            lookPoint,
            collisionRadius,
            direction,
            out RaycastHit hit,
            distance,
            cameraCollisionMask,
            QueryTriggerInteraction.Ignore))
        {
            desiredPosition = lookPoint + direction *
                Mathf.Max(0f, hit.distance - collisionPadding);
        }

        transform.position = Vector3.Lerp(
            transform.position,
            desiredPosition,
            smoothSpeed * Time.deltaTime
        );

        transform.LookAt(lookPoint);
    }

    void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
