using System.Collections.Generic;
using UnityEngine;

public class HumanoidProceduralAnim : MonoBehaviour
{
    public enum AnimMode { IdleNPC, Walker, PlayerRunner, ScooterRider }
    public AnimMode mode = AnimMode.IdleNPC;

    private Transform leftThigh, rightThigh, leftCalf, rightCalf;
    private Transform leftArm, rightArm, spine, head, visualRoot;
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
            spine = anim.GetBoneTransform(HumanBodyBones.Spine);
            head = anim.GetBoneTransform(HumanBodyBones.Head);
            anim.enabled = false;
        }
        else
        {
            Transform[] all = GetComponentsInChildren<Transform>();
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

        Remember(leftThigh); Remember(rightThigh); Remember(leftCalf); Remember(rightCalf);
        Remember(leftArm); Remember(rightArm); Remember(spine); Remember(head);
    }

    bool IsSide(string n, bool left)
    {
        return left
            ? (n.Contains("left") || n.Contains("_l") || n.Contains(".l") || n.StartsWith("l_"))
            : (n.Contains("right") || n.Contains("_r") || n.Contains(".r") || n.StartsWith("r_"));
    }

    void Remember(Transform t) { if (t != null && !baseRot.ContainsKey(t)) baseRot[t] = t.localRotation; }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        smoothTurn = Mathf.Lerp(smoothTurn, turnAmount, dt * 8f);

        if (mode == AnimMode.ScooterRider)
        {
            phase += dt * (moveSpeed > 0.3f ? 14f : 2f);
            float roadVib = moveSpeed > 0.3f ? Mathf.Sin(phase) * 1.2f : Mathf.Sin(phase) * 1.5f;
            float leanForward = Mathf.Clamp(moveSpeed * 0.45f, 3f, 11f);
            float leanSide = -smoothTurn * Mathf.Clamp(moveSpeed * 0.65f, 2f, 12f);

            PoseBone(spine, leanForward + roadVib * 0.4f, smoothTurn * 6f, leanSide);
            PoseBone(head, -leanForward * 0.4f, smoothTurn * 14f, -leanSide * 0.3f);
            PoseBone(leftThigh, -8f, 0f, 0f);
            PoseBone(rightThigh, 6f, 0f, 0f);
            PoseBone(leftCalf, 12f, 0f, 0f);
            PoseBone(rightCalf, 8f, 0f, 0f);
            return;
        }

        bool moving = (mode == AnimMode.Walker && moveSpeed > 0.1f) || (mode == AnimMode.PlayerRunner && moveSpeed > 0.25f);

        if (moving)
        {
            float freq = mode == AnimMode.PlayerRunner ? Mathf.Clamp(moveSpeed * 0.72f, 6f, 15f) : Mathf.Clamp(moveSpeed * 2.4f, 5f, 9f);
            float amp = mode == AnimMode.PlayerRunner ? Mathf.Clamp(moveSpeed * 2.2f, 22f, 52f) : 28f;
            phase += dt * freq;

            float s = Mathf.Sin(phase);
            PoseBone(leftThigh, s * amp, 0f, 0f);
            PoseBone(rightThigh, -s * amp, 0f, 0f);
            PoseBone(leftCalf, Mathf.Max(0f, -s) * amp * 0.75f, 0f, 0f);
            PoseBone(rightCalf, Mathf.Max(0f, s) * amp * 0.75f, 0f, 0f);
            PoseBone(leftArm, -s * amp * 0.65f, 0f, 0f);
            PoseBone(rightArm, s * amp * 0.65f, 0f, 0f);
            PoseBone(spine, mode == AnimMode.PlayerRunner ? 9f : 3f, s * 5f, 0f);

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
