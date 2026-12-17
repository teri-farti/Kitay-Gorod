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

    private Camera view;
    private float yaw;
    private float pitch;
    private bool dragging;

    void Start()
    {
        if (target == null)
            return;

        view = GetComponent<Camera>();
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
        if (target == null)
            return;

        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.rightButton.wasPressedThisFrame)
        {
            dragging = true;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        if (mouse != null && mouse.rightButton.wasReleasedThisFrame)
        {
            dragging = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (dragging && mouse != null)
        {
            Vector2 mouseDelta = mouse.delta.ReadValue();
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

        float followAlpha = 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime);
        Vector3 candidate = Vector3.Lerp(transform.position, desiredPosition, followAlpha);
        Vector3 offset = candidate - lookPoint;
        float candidateDistance = offset.magnitude;
        if (candidateDistance <= Mathf.Epsilon)
            return;

        // Check the actual smoothed position, including when the camera swings around a corner.
        direction = offset / candidateDistance;
        // The near plane widens with the window. Keep its corners out of
        // walls even when the centre ray clears the edge of a building.
        float radius = collisionRadius;
        if (view != null)
        {
            float halfHeight = view.nearClipPlane * Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad * .5f);
            radius = Mathf.Max(radius, halfHeight * Mathf.Sqrt(1 + view.aspect * view.aspect));
        }
        if (Physics.SphereCast(
            lookPoint,
            radius,
            direction,
            out RaycastHit hit,
            candidateDistance,
            cameraCollisionMask,
            QueryTriggerInteraction.Ignore))
        {
            candidate = lookPoint + direction *
                Mathf.Max(0f, hit.distance - collisionPadding);
        }

        transform.SetPositionAndRotation(candidate, Quaternion.LookRotation(-direction));
    }

    void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
