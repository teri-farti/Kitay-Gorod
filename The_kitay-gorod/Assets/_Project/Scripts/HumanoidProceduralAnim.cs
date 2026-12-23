using System.Collections.Generic;
using UnityEngine;

public class HumanoidProceduralAnim : MonoBehaviour
{
    public enum AnimMode { IdleNPC, Walker, PlayerRunner, ScooterRider }
    public AnimMode mode = AnimMode.IdleNPC;
    public Transform leftGrip, rightGrip, leftFootrest, rightFootrest;
    public bool alignHandsWithGrips;

    private Transform leftThigh, rightThigh, leftCalf, rightCalf, leftFoot, rightFoot;
    private Transform leftArm, rightArm, leftForearm, rightForearm, leftHand, rightHand, spine, head, visualRoot;
    private readonly Dictionary<Transform, Quaternion> baseRot = new Dictionary<Transform, Quaternion>();
    private Vector3 baseVisualLocalPos;

    private float moveSpeed = 0f;
    private float turnAmount = 0f;
    private float smoothTurn = 0f;
    private bool isTalking = false;
    private float phase = 0f;

    void Start()
    {
        phase = Random.Range(0f, 10f);
        visualRoot = transform.childCount > 0 ? transform.GetChild(0) : transform;
        baseVisualLocalPos = visualRoot.localPosition;
        AutoBindBones();
        ApplyScooterPose();
    }

    public void SetPreviewPose()
    {
        baseRot.Clear();
        AutoBindBones();
        ApplyScooterPose();
    }

    public void SetMoveSpeed(float spd) { moveSpeed = Mathf.Abs(spd); }
    public void SetTurnAmount(float turn) { turnAmount = Mathf.Clamp(turn, -1f, 1f); }
    public void SetTalking(bool talking) { isTalking = talking; }

    void AutoBindBones()
    {
        Animator anim = GetComponentInChildren<Animator>();
        if (anim != null && anim.isHuman)
        {
            leftThigh = anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            rightThigh = anim.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            leftCalf = anim.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            rightCalf = anim.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            leftArm = anim.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            rightArm = anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
            leftForearm = anim.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            rightForearm = anim.GetBoneTransform(HumanBodyBones.RightLowerArm);
            leftHand = anim.GetBoneTransform(HumanBodyBones.LeftHand);
            rightHand = anim.GetBoneTransform(HumanBodyBones.RightHand);
            leftFoot = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
            rightFoot = anim.GetBoneTransform(HumanBodyBones.RightFoot);
            spine = anim.GetBoneTransform(HumanBodyBones.Spine);
            head = anim.GetBoneTransform(HumanBodyBones.Head);
            anim.enabled = false;
        }
        else
        {
            Transform[] all = GetComponentsInChildren<Transform>();
            leftArm = FindBone(all, "upperarm_l"); rightArm = FindBone(all, "upperarm_r");
            leftForearm = FindBone(all, "lowerarm_l"); rightForearm = FindBone(all, "lowerarm_r");
            leftHand = FindBone(all, "hand_l"); rightHand = FindBone(all, "hand_r");
            leftThigh = FindBone(all, "upperleg_l"); rightThigh = FindBone(all, "upperleg_r");
            leftCalf = FindBone(all, "lowerleg_l"); rightCalf = FindBone(all, "lowerleg_r");
            leftFoot = FindBone(all, "foot_l"); rightFoot = FindBone(all, "foot_r");
            for (int i = 0; i < all.Length; i++)
            {
                string n = all[i].name.ToLowerInvariant();
                if (n.Contains("scooter") || n.Contains("bike") || n.Contains("wheel")) continue;

                if (leftThigh == null && IsSide(n, true) && (n.Contains("upleg") || n.Contains("thigh") || n.Contains("upperleg"))) leftThigh = all[i];
                else if (rightThigh == null && IsSide(n, false) && (n.Contains("upleg") || n.Contains("thigh") || n.Contains("upperleg"))) rightThigh = all[i];
                else if (leftCalf == null && IsSide(n, true) && (n.Contains("leg") || n.Contains("calf") || n.Contains("shin")) && all[i] != leftThigh) leftCalf = all[i];
                else if (rightCalf == null && IsSide(n, false) && (n.Contains("leg") || n.Contains("calf") || n.Contains("shin")) && all[i] != rightThigh) rightCalf = all[i];
                else if (leftArm == null && IsSide(n, true) && (n.Contains("arm") || n.Contains("shoulder")) && !n.Contains("fore")) leftArm = all[i];
                else if (rightArm == null && IsSide(n, false) && (n.Contains("arm") || n.Contains("shoulder")) && !n.Contains("fore")) rightArm = all[i];
                else if (spine == null && (n.Contains("spine") || n.Contains("chest") || n.Contains("torso"))) spine = all[i];
                else if (head == null && n.Contains("head")) head = all[i];
            }
        }

        RelaxArm(leftArm, leftForearm, leftHand, -1f);
        RelaxArm(rightArm, rightForearm, rightHand, 1f);
        Remember(leftThigh); Remember(rightThigh); Remember(leftCalf); Remember(rightCalf);
        Remember(leftArm); Remember(rightArm); Remember(spine); Remember(head);
        Remember(leftForearm); Remember(rightForearm);
    }

    static Transform FindBone(Transform[] bones, string name)
    {
        foreach (Transform bone in bones)
            if (bone.name.Equals(name, System.StringComparison.OrdinalIgnoreCase) ||
                bone.name.EndsWith("_" + name, System.StringComparison.OrdinalIgnoreCase)) return bone;
        return null;
    }

    void RelaxArm(Transform upper, Transform lower, Transform hand, float side)
    {
        if (upper == null || lower == null || hand == null) return;
        Vector3 inwardClearance = transform.right * (side * .14f);
        AimBone(upper, lower, -transform.up + inwardClearance - transform.forward * .04f);
        AimBone(lower, hand, -transform.up + inwardClearance * .12f + transform.forward * .13f);
    }

    static void AimBone(Transform bone, Transform tip, Vector3 direction)
    {
        bone.rotation = Quaternion.FromToRotation(tip.position - bone.position, direction) * bone.rotation;
    }

    void ApplyScooterPose()
    {
        if (mode != AnimMode.ScooterRider) return;
        Reach(leftArm, leftForearm, leftHand, leftGrip, -transform.up - transform.right * .35f);
        Reach(rightArm, rightForearm, rightHand, rightGrip, -transform.up + transform.right * .35f);
        if (alignHandsWithGrips)
        {
            if (leftHand != null && leftGrip != null) leftHand.rotation = leftGrip.rotation;
            if (rightHand != null && rightGrip != null) rightHand.rotation = rightGrip.rotation;
        }
        SeatLeg(leftThigh, leftCalf, leftFoot, leftFootrest, -1);
        SeatLeg(rightThigh, rightCalf, rightFoot, rightFootrest, 1);
    }

    void SeatLeg(Transform thigh, Transform calf, Transform foot, Transform rest, float side)
    {
        if (!rest || !thigh || !calf || !foot) return;
        // The markers sit 31 mm above the deck. The ankle is 85 mm above
        // the sole. Give the knees clearance around the centre of the scooter.
        Vector3 ankle = rest.TransformPoint(side*.025f,.054f,-.012f);
        Reach(thigh, calf, foot, ankle, rest.forward + rest.right*(side*.16f), rest.rotation);
        foot.rotation = rest.rotation * Quaternion.Euler(0,side*4,0);
    }

    void Reach(Transform upper, Transform lower, Transform tip, Transform target, Vector3 bend)
    {
        if (target != null) Reach(upper, lower, tip, target.position, bend);
    }

    void Reach(Transform upper, Transform lower, Transform tip, Vector3 target, Vector3 bend, Quaternion? neutral = null)
    {
        if (upper == null || lower == null || tip == null) return;
        if (neutral.HasValue)
        {
            // CourierMesh has parallel bone axes at bind time. Starting from
            // the authored seat pose would retain its mirrored shin twist.
            upper.rotation = neutral.Value;
            lower.rotation = neutral.Value;
        }
        else
        {
            upper.localRotation = baseRot[upper];
            lower.localRotation = baseRot[lower];
        }
        float a = Vector3.Distance(upper.position, lower.position);
        float b = Vector3.Distance(lower.position, tip.position);
        Vector3 offset = target - upper.position;
        if (offset.sqrMagnitude < .000001f || a + b < .002f) return;
        Vector3 direction = offset.normalized;
        float distance = Mathf.Clamp(offset.magnitude, Mathf.Abs(a - b) + .001f, a + b - .001f);
        float along = (a * a + distance * distance - b * b) / (2f * distance);
        float height = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
        Vector3 elbow = direction * along + Vector3.ProjectOnPlane(bend, direction).normalized * height;
        AimBone(upper, lower, elbow);
        if (neutral.HasValue) lower.rotation = neutral.Value;
        AimBone(lower, tip, upper.position + direction * distance - lower.position);
    }

    bool IsSide(string n, bool left)
    {
        return left
            ? (n.Contains("left") || n.Contains("_l") || n.Contains(".l") || n.StartsWith("l_"))
            : (n.Contains("right") || n.Contains("_r") || n.Contains(".r") || n.StartsWith("r_"));
    }

    void Remember(Transform t) { if (t != null && !baseRot.ContainsKey(t)) baseRot[t] = t.localRotation; }

    void Walk(float dt)
    {
        // A planted foot travels backwards in model space at the traffic speed.
        float stride = Mathf.Clamp(1.05f + moveSpeed * .18f, 1.1f, 1.64f);
        phase = Mathf.Repeat(phase + moveSpeed * dt / stride, 1f);
        float reach = moveSpeed > .01f ? stride * .25f : 0f;
        float swing = Mathf.Cos(phase * 2f * Mathf.PI) * reach;
        // Lower the hips at full extension so the knee can stay slightly bent.
        if (visualRoot != transform)
            visualRoot.localPosition = baseVisualLocalPos - Vector3.up * (.012f + .66f * swing * swing);

        Step(leftThigh, leftCalf, leftFoot, phase, reach, -1f);
        Step(rightThigh, rightCalf, rightFoot, Mathf.Repeat(phase + .5f, 1f), reach, 1f);
        SwingArm(leftArm, swing * 55f);
        SwingArm(rightArm, -swing * 55f);
    }

    void Step(Transform thigh, Transform calf, Transform foot, float cycle, float reach, float side)
    {
        if (thigh == null || calf == null || foot == null) return;
        float swing = Mathf.Max(0f, 2f * cycle - 1f);
        float lift = reach * .32f * Mathf.Sin(Mathf.PI * swing);
        float z = cycle < .5f ? reach * (1f - 4f * cycle) : Mathf.SmoothStep(-reach, reach, swing);
        Vector3 hip = transform.InverseTransformPoint(thigh.position);
        Vector3 target = new Vector3(hip.x * .8f, .09f + lift, hip.z + z);
        Reach(thigh, calf, foot, transform.TransformPoint(target), transform.forward);
        // Both traffic rigs use mirrored ankle axes, with local Z pointing right.
        float toePitch = lift * 150f * (1f - swing);
        foot.rotation = Quaternion.AngleAxis(toePitch, transform.right)
            * Quaternion.LookRotation(transform.right, transform.forward * side);
    }

    void SwingArm(Transform arm, float degrees)
    {
        if (arm == null) return;
        arm.localRotation = baseRot[arm];
        arm.rotation = Quaternion.AngleAxis(degrees, transform.right) * arm.rotation;
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        smoothTurn = Mathf.Lerp(smoothTurn, turnAmount, dt * 8f);

        if (mode == AnimMode.ScooterRider)
        {
            phase += dt * (moveSpeed > 0.3f ? 14f : 2f);
            float roadVib = moveSpeed > 0.3f ? Mathf.Sin(phase) * 1.2f : Mathf.Sin(phase) * 1.5f;
            float leanForward = Mathf.Min(moveSpeed * .22f, 4f);
            float leanSide = -smoothTurn * Mathf.Min(moveSpeed * .40f, 8f);

            PoseBone(spine, leanForward + roadVib * 0.4f, smoothTurn * 6f, leanSide);
            PoseBone(head, -leanForward * 0.4f, smoothTurn * 14f, -leanSide * 0.3f);
            ApplyScooterPose();
            return;
        }

        if (mode == AnimMode.Walker)
        {
            Walk(dt);
            return;
        }

        if (mode == AnimMode.PlayerRunner && moveSpeed > .25f)
        {
            float freq = Mathf.Clamp(moveSpeed * 0.72f, 6f, 15f);
            float amp = Mathf.Clamp(moveSpeed * 2.2f, 22f, 52f);
            phase += dt * freq;

            float s = Mathf.Sin(phase);
            PoseBone(leftThigh, s * amp, 0f, 0f);
            PoseBone(rightThigh, -s * amp, 0f, 0f);
            PoseBone(leftCalf, Mathf.Max(0f, -s) * amp * 0.75f, 0f, 0f);
            PoseBone(rightCalf, Mathf.Max(0f, s) * amp * 0.75f, 0f, 0f);
            PoseBone(leftArm, -s * amp * 0.65f, 0f, 0f);
            PoseBone(rightArm, s * amp * 0.65f, 0f, 0f);
            PoseBone(spine, 9f, s * 5f, 0f);

            if (visualRoot != null && visualRoot != transform)
                visualRoot.localPosition = baseVisualLocalPos + Vector3.up * (Mathf.Abs(Mathf.Cos(phase)) * 0.035f);
        }
        else
        {
            phase += dt * (isTalking ? 5.5f : 1.8f);
            float breath = Mathf.Sin(phase);
            PoseBone(leftThigh, 0f, 0f, 0f); PoseBone(rightThigh, 0f, 0f, 0f);
            PoseBone(leftCalf, 0f, 0f, 0f); PoseBone(rightCalf, 0f, 0f, 0f);
            PoseBone(spine, breath * 2.2f, isTalking ? Mathf.Sin(phase * 0.7f) * 5f : 0f, 0f);
            PoseBone(head, isTalking ? Mathf.Sin(phase * 1.4f) * 6f : breath * 1.5f, Mathf.Sin(phase * 0.45f) * 7f, 0f);
            PoseBone(leftArm, isTalking ? Mathf.Sin(phase * 1.1f) * 14f : breath * 2f, 0f, 0f);
            PoseBone(rightArm, isTalking ? -Mathf.Sin(phase * 1.3f) * 18f : -breath * 2f, 0f, 0f);

            if (visualRoot != null && visualRoot != transform)
                visualRoot.localPosition = baseVisualLocalPos;
        }
    }

    void PoseBone(Transform bone, float x, float y, float z)
    {
        if (bone != null && baseRot.TryGetValue(bone, out Quaternion q))
            bone.localRotation = q * Quaternion.Euler(x, y, z);
    }
}
