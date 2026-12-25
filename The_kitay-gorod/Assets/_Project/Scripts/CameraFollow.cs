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

    Camera view;
    GameManager game;
    readonly RaycastHit[] hits = new RaycastHit[32];
    float yaw, pitch, currentDistance, pivotHeight, heightVelocity, returnDelay;
    Vector3 previousTarget;
    bool dragging, initialized;
    Quaternion orbit;
    float avoidanceYaw, avoidancePitch;
    const float Clearance = 3.8f;

    void Start()
    {
        view = GetComponent<Camera>();
        game = FindFirstObjectByType<GameManager>();
        if (view) view.nearClipPlane = Mathf.Min(view.nearClipPlane,.12f);
    }

    void ReleaseMouse()
    {
        if (!dragging) return;
        dragging = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Platform columns share a GameObject with the walls and floor. Test the
    // individual collider, so only the posts pass through the camera boom.
    static bool IsPost(Collider obstacle)
    {
        if (obstacle is not BoxCollider && obstacle is not MeshCollider) return false;
        Vector3 size = obstacle.bounds.size;
        // World bounds include the diagonal of a rotated square column.
        return size.y >= 2.6f && size.x <= 1.35f && size.z <= 1.35f;
    }

    float FreeDistance(Vector3 pivot, Quaternion rotation, float radius)
    {
        Vector3 direction = rotation * Vector3.back;
        int count = Physics.SphereCastNonAlloc(pivot,radius,direction,hits,
            distance + collisionPadding,cameraCollisionMask,QueryTriggerInteraction.Ignore);
        float free = distance;
        for (int i=0;i<count;i++)
        {
            Collider c = hits[i].collider;
            if (c.transform.IsChildOf(target) || c is CapsuleCollider || c is CharacterController || IsPost(c)) continue;
            free = Mathf.Min(free,Mathf.Max(.06f,hits[i].distance - collisionPadding));
        }
        return free;
    }

    void LateUpdate()
    {
        if (!target) { ReleaseMouse(); return; }
        bool menu = game && (game.IsInMenu() || game.IsDayEnded() || GameManager.ActiveDialogOwner);
        Mouse mouse = Mouse.current;
        if (menu || mouse == null || !mouse.rightButton.isPressed) ReleaseMouse();
        else if (mouse.rightButton.wasPressedThisFrame)
        {
            dragging = true;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        bool snap = !initialized || (target.position-previousTarget).sqrMagnitude > 64;
        if (snap)
        {
            initialized = true;
            yaw = target.eulerAngles.y;
            pitch = Mathf.Clamp(19,minPitch,maxPitch);
            pivotHeight = target.position.y;
            currentDistance = distance;
            heightVelocity = avoidanceYaw = avoidancePitch = returnDelay = 0;
            orbit = Quaternion.Euler(pitch,yaw,0);
        }
        previousTarget = target.position;
        if (menu && !snap) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime,.06f);
        if (dragging && !mouse.rightButton.wasPressedThisFrame)
        {
            Vector2 delta = mouse.delta.ReadValue();
            yaw += delta.x * mouseSensitivity;
            pitch = Mathf.Clamp(pitch - delta.y * mouseSensitivity,minPitch,maxPitch);
        }

        // Follow horizontal travel exactly. Damp only the height, so braking,
        // driving towards the lens and crossing a kerb don't change the zoom.
        pivotHeight = Mathf.SmoothDamp(pivotHeight,target.position.y,ref heightVelocity,.10f,Mathf.Infinity,dt);
        pivotHeight = Mathf.Clamp(pivotHeight,target.position.y-.28f,target.position.y+.28f);
        var pivot = target.position;
        pivot.y = pivotHeight + lookHeight - .72f;
        float radius = collisionRadius;
        if (view)
        {
            float y = view.nearClipPlane * Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad * .5f);
            radius = Mathf.Max(radius,y * Mathf.Sqrt(1 + view.aspect * view.aspect));
        }

        Quaternion preferred = Quaternion.Euler(pitch,yaw,0);
        float open = FreeDistance(pivot,preferred,radius);
        Quaternion goal = preferred;
        if (open < Mathf.Min(distance,Clearance+1) && (open < Clearance || avoidanceYaw != 0 || avoidancePitch != 0))
        {
            // Hold the chosen side around a corner instead of swapping every frame.
            goal = Quaternion.Euler(pitch+avoidancePitch,yaw+avoidanceYaw,0);
            if (FreeDistance(pivot,goal,radius) < Clearance)
            {
                float best = open;
                goal = preferred;
                void TryAngle(float turn,float elevation)
                {
                    var q = Quaternion.Euler(elevation,yaw+turn,0);
                    float score = FreeDistance(pivot,q,radius) - .014f*Mathf.Abs(turn) - .02f*Mathf.Abs(elevation-pitch);
                    if (score <= best + .08f) return;
                    best = score;
                    goal = q;
                    avoidanceYaw = turn;
                    avoidancePitch = elevation-pitch;
                }
                float high = Mathf.Min(maxPitch,58);
                TryAngle(0,high);
                for (int angle=35;angle<=140;angle+=35)
                {
                    TryAngle(angle,Mathf.Max(12,pitch));
                    TryAngle(-angle,Mathf.Max(12,pitch));
                    if (best > distance-1) break;
                }
            }
        }
        else avoidanceYaw = avoidancePitch = 0;

        orbit = snap ? goal : Quaternion.Slerp(orbit,goal,1-Mathf.Exp(-smoothSpeed*dt));
        float allowed = FreeDistance(pivot,orbit,radius);
        if (allowed < 1.65f && FreeDistance(pivot,goal,radius) > Clearance)
        {
            orbit = goal;
            allowed = FreeDistance(pivot,orbit,radius);
        }
        if (allowed < currentDistance || snap)
        {
            currentDistance = allowed;
            returnDelay = .12f;
        }
        else if (returnDelay > 0) returnDelay -= dt;
        else currentDistance = Mathf.Lerp(currentDistance,allowed,1-Mathf.Exp(-4.5f*dt));
        transform.SetPositionAndRotation(pivot + orbit * Vector3.back * currentDistance,orbit);
    }

    void OnApplicationFocus(bool focused)
    {
        if (!focused) ReleaseMouse();
    }

    void OnDisable()
    {
        initialized = false;
        ReleaseMouse();
    }
}
