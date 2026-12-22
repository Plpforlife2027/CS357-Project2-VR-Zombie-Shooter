using UnityEngine;

/// <summary>
/// Animates the zombie in code, by turning the bones of its humanoid skeleton.
/// All turns are measured from the pose the model was made in, and in the zombie's own
/// directions (right, up, forward), so it doesn't matter how each bone's axes point.
/// </summary>
[RequireComponent(typeof(Animator))]
public class ZombieAnimation : MonoBehaviour
{
    [Header("Walk")]
    public float legSwing = 22f;
    public float kneeBend = 40f;
    public float bodyLean = 10f;
    public float bodySway = 6f;

    /// <summary>Set by ZombieBrain, in meters per second.</summary>
    public float Speed { get; set; }

    /// <summary>0 = arms forward, 1 = arms raised, 2 = arms slammed down, 3 = forward again.</summary>
    public float AttackProgress { get; set; }

    private const float FallSeconds = 0.7f;

    private class Bone
    {
        public Transform transform;
        public Quaternion rest;
    }

    private Bone hips, chest, head;
    private Bone leftThigh, leftShin, leftFoot, rightThigh, rightShin, rightFoot;
    private Bone leftArm, leftForearm, rightArm, rightForearm;

    private Vector3 hipsRest;
    private Vector3 leftArmDirection, rightArmDirection;
    private float ankleHeight, legLength;
    private float phase, walkAmount, lastSway, fallTime = -1f;
    private float stumbleLeft, stumbleLength = 1f;
    private Quaternion standing;

    void Awake()
    {
        Animator animator = GetComponent<Animator>();

        hips = Find(animator, HumanBodyBones.Hips);
        chest = Find(animator, HumanBodyBones.Spine);
        head = Find(animator, HumanBodyBones.Head);
        leftThigh = Find(animator, HumanBodyBones.LeftUpperLeg);
        leftShin = Find(animator, HumanBodyBones.LeftLowerLeg);
        leftFoot = Find(animator, HumanBodyBones.LeftFoot);
        rightThigh = Find(animator, HumanBodyBones.RightUpperLeg);
        rightShin = Find(animator, HumanBodyBones.RightLowerLeg);
        rightFoot = Find(animator, HumanBodyBones.RightFoot);
        leftArm = Find(animator, HumanBodyBones.LeftUpperArm);
        leftForearm = Find(animator, HumanBodyBones.LeftLowerArm);
        rightArm = Find(animator, HumanBodyBones.RightUpperArm);
        rightForearm = Find(animator, HumanBodyBones.RightLowerArm);

        hipsRest = Local(hips);
        ankleHeight = Mathf.Min(Local(leftFoot).y, Local(rightFoot).y);
        legLength = Local(leftThigh).y - Local(leftFoot).y;
        leftArmDirection = Local(leftForearm) - Local(leftArm);
        rightArmDirection = Local(rightForearm) - Local(rightArm);

        // Start at different points, so the zombies don't march in step
        phase = Random.Range(0f, 2f * Mathf.PI);

        // This script moves the bones from here on
        animator.enabled = false;
    }

    Bone Find(Animator animator, HumanBodyBones part)
    {
        Transform bone = animator.GetBoneTransform(part);
        return new Bone
        {
            transform = bone,
            rest = Quaternion.Inverse(transform.rotation) * bone.rotation
        };
    }

    Vector3 Local(Bone bone) => transform.InverseTransformPoint(bone.transform.position);

    public void Stumble(float seconds)
    {
        stumbleLeft = seconds;
        stumbleLength = seconds;
    }

    public void FallOver()
    {
        fallTime = 0f;
        standing = transform.rotation;
    }

    // After Update, so the zombie has already moved this frame
    void LateUpdate()
    {
        bool falling = fallTime >= 0f;
        if (falling)
        {
            // Speeds up on the way down, like a real fall
            fallTime += Time.deltaTime;
            float fallen = Mathf.Clamp01(fallTime / FallSeconds);
            transform.rotation = standing * Turn(-88f * fallen * fallen, Vector3.right);
        }

        // One full cycle is two steps. Tying it to the distance keeps the feet from sliding.
        float stepLength = 2f * legLength * transform.lossyScale.y * Mathf.Sin(legSwing * Mathf.Deg2Rad);
        phase += Mathf.PI * Speed * Time.deltaTime / stepLength;
        stumbleLeft = Mathf.Max(0f, stumbleLeft - Time.deltaTime);
        walkAmount = Mathf.MoveTowards(walkAmount, Speed > 0.1f ? 1f : 0f, 4f * Time.deltaTime);

        PoseBody();
        PoseLeg(leftThigh, leftShin, leftFoot, phase);
        PoseLeg(rightThigh, rightShin, rightFoot, phase + Mathf.PI);
        PoseArms(falling);

        if (!falling)
            KeepFeetOnGround();
    }

    void PoseBody()
    {
        // Standing zombies still sway a little
        float sway = Mathf.Lerp(
            2f * Mathf.Sin(Time.time * 1.3f + GetInstanceID()),
            bodySway * Mathf.Sin(phase),
            walkAmount);

        hips.transform.position = transform.TransformPoint(hipsRest);
        Set(hips, Quaternion.identity);
        Set(chest, BodyTurn(sway));
        Set(head, Turn(-1.5f * sway, Vector3.forward) * Turn(bodyLean * 0.5f, Vector3.right));
        lastSway = sway;
    }

    Quaternion BodyTurn(float sway)
    {
        float strike = AttackProgress > 1f ? 15f * Mathf.Sin(Mathf.PI * (AttackProgress - 1f) / 2f) : 0f;
        float knockedBack = 25f * Mathf.Sin(Mathf.PI * stumbleLeft / stumbleLength);
        return Turn(sway, Vector3.forward) * Turn(bodyLean + strike - knockedBack, Vector3.right);
    }

    void PoseLeg(Bone thigh, Bone shin, Bone foot, float legPhase)
    {
        float cycle = Mathf.Repeat(legPhase / (2f * Mathf.PI), 1f);
        float reach = Mathf.Sin(legSwing * Mathf.Deg2Rad);
        float knee = 0f;

        if (cycle < 0.5f)
        {
            // On the ground: the foot moves back at an even speed, as fast as the zombie
            // moves forward, so it stays in one place
            reach *= 1f - 4f * cycle;
        }
        else
        {
            // In the air: the leg swings forward again with a bent knee
            float air = Mathf.PI * (2f * cycle - 1f);
            reach *= -Mathf.Cos(air);
            knee = kneeBend * Mathf.Sin(air) * walkAmount;
        }

        // A positive turn around "right" swings the leg back
        float swing = -Mathf.Asin(reach) * Mathf.Rad2Deg * walkAmount;

        Set(thigh, Turn(swing, Vector3.right));
        Set(shin, Turn(swing + knee, Vector3.right));
        Set(foot, Turn(0.4f * knee, Vector3.right));
    }

    void PoseArms(bool falling)
    {
        float raise = AttackProgress <= 1f
            ? Mathf.Lerp(0f, 65f, AttackProgress)
            : AttackProgress <= 2f
                ? Mathf.Lerp(65f, -35f, AttackProgress - 1f)
                : Mathf.Lerp(-35f, 0f, AttackProgress - 2f);
        if (falling)
            raise = 50f;

        float bob = 5f * Mathf.Sin(phase) * walkAmount;
        PoseArm(leftArm, leftForearm, leftArmDirection, -0.12f, raise - 6f + bob);
        PoseArm(rightArm, rightForearm, rightArmDirection, 0.12f, raise + 4f - bob);
    }

    void PoseArm(Bone arm, Bone forearm, Vector3 restDirection, float outward, float raise)
    {
        // The model's arms point sideways: turn them to the front, then up or down
        Quaternion toFront = Quaternion.FromToRotation(restDirection, new Vector3(outward, 0f, 1f));
        Quaternion body = Turn(lastSway, Vector3.forward);

        Set(arm, body * Turn(-raise, Vector3.right) * toFront);
        Set(forearm, body * Turn(-raise - 10f, Vector3.right) * toFront);
    }

    void KeepFeetOnGround()
    {
        float lowest = Mathf.Min(Local(leftFoot).y, Local(rightFoot).y);
        hips.transform.position += transform.TransformVector(0f, ankleHeight - lowest, 0f);
    }

    static Quaternion Turn(float degrees, Vector3 axis) => Quaternion.AngleAxis(degrees, axis);

    void Set(Bone bone, Quaternion turn)
    {
        bone.transform.rotation = transform.rotation * turn * bone.rest;
    }
}
