
using UnityEngine;

public class PlayerAnimationController : MonoBehaviour
{
    [Header("Player References")]
    public Animator playerAnimator;

    [Header("Animation Settings")]
    public float movementThreshold = 0.05f;
    [Min(0f)] public float rotationSpeed = 10f;

    private Vector3 previousPosition;

    void Awake()
    {
        if (playerAnimator == null)
        {
            Transform model = transform.Find("TRASHFORM_Player");
            if (model != null)
                playerAnimator = model.GetComponent<Animator>();
        }

        if (playerAnimator == null)
        {
            Debug.LogWarning("Missing Animator on Player/TRASHFORM_Player.", this);
            enabled = false;
            return;
        }

        controller = GetComponent<CharacterController>();
        var transforms = playerAnimator.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < joints.Length; i++)
        {
            joints[i] = System.Array.Find(transforms, t => t.name == jointNames[i]);
            if (!joints[i]) Debug.LogWarning("Missing jump joint " + jointNames[i], this);
        }
        for (int i = 0; i < standingPose.Length; i++)
        {
            if (!joints[i]) continue;
            standingPose[i] = joints[i].localRotation;
        }
        playerAnimator.applyRootMotion = false;
        previousPosition = transform.position;
    }

    private CharacterController controller;
    private static readonly string[] jointNames = {
        "LeftUpperLeg", "LeftLowerLeg", "LeftFoot", "RightUpperLeg", "RightLowerLeg", "RightFoot",
        "Spine", "LeftUpperArm", "LeftForearm", "RightUpperArm", "RightForearm", "LeftHand", "RightHand"
    };
    private readonly Transform[] joints = new Transform[jointNames.Length];
    private readonly Quaternion[] basePose = new Quaternion[jointNames.Length];
    private readonly Quaternion[] standingPose = new Quaternion[6];
    public bool MenuIdle { get; set; }
    private float standWeight;
    private float airWeight;
    private float landing;
    private bool jumping;
    private bool posed;
    private Vector3 modelPosition;
    private bool lowered;

    // Layer the interaction over the current locomotion pose, after LateUpdate.
    public void PoseWaste(Transform hand, float weight, float crouch, float aim, float wind, float swing)
    {
        if (!enabled || !hand || !joints[9] || !joints[10] || weight <= 0f) return;
        posed = true;
        if (crouch > 0f)
        {
            float angle = 48f * crouch;
            modelPosition = playerAnimator.transform.localPosition;
            lowered = true;
            playerAnimator.transform.position -= Vector3.up * (.88f * (1f - Mathf.Cos(angle * Mathf.Deg2Rad)));
            for (int i = 0; i <= 3; i += 3)
            {
                Bend(i, -angle);
                Bend(i + 1, 2f * angle);
                Bend(i + 2, -angle);
            }
        }
        Bend(6, 43f * crouch - 12f * wind + 15f * swing);
        Bend(7, 24f * crouch - 38f * wind + 26f * swing);
        Bend(8, -18f * wind);

        // Aim the upper arm and forearm independently of the walking arm swing.
        float upper = Mathf.Lerp(18f + 38f * aim, 21f, crouch);
        float lower = Mathf.Lerp(85f + 16f * aim, 32f, crouch);
        upper = Mathf.Lerp(upper, -32f, wind);
        lower = Mathf.Lerp(lower, 96f, wind);
        upper = Mathf.Lerp(upper, 92f, swing);
        lower = Mathf.Lerp(lower, 113f, swing);
        PointSegment(joints[9], joints[10], upper, weight);
        PointSegment(joints[10], hand, lower, weight);
    }

    // Apply after locomotion. RestorePose removes the offsets before the next animation sample.
    public void PoseCargo(Vector3 centre, float halfWidth, float weight, float squat, float lean)
    {
        Vector3 middle=centre-transform.forward*.095f;
        Vector3 spread=transform.right*(halfWidth+.048f);
        PoseHands(middle+spread,middle-spread,weight,squat,lean);
    }

    public void PoseHands(Vector3 rightGrip, Vector3 leftGrip, float weight, float squat, float lean)
    {
        if (!enabled || weight<=0 || !joints[11] || !joints[12]) return;
        posed=true;
        if(squat>0){
            float angle=46f*squat;
            modelPosition=playerAnimator.transform.localPosition;
            lowered=true;
            playerAnimator.transform.position-=Vector3.up*(.82f*(1-Mathf.Cos(angle*Mathf.Deg2Rad)));
            for(int i=0;i<=3;i+=3){
                Bend(i,-angle);Bend(i+1,2*angle);Bend(i+2,-angle);
            }
        }
        Bend(6,lean);
        Reach(joints[7],joints[8],joints[11]);
        Reach(joints[9],joints[10],joints[12]);

        void Reach(Transform shoulder,Transform elbow,Transform hand){
            var side=transform.right*Mathf.Sign(Vector3.Dot(shoulder.position-transform.position,transform.right));
            var wrist=Vector3.Dot(side,transform.right)>0 ? rightGrip : leftGrip;
            float upper=Vector3.Distance(shoulder.position,elbow.position);
            float lower=Vector3.Distance(elbow.position,hand.position);
            var delta=wrist-shoulder.position;
            float length=Mathf.Clamp(delta.magnitude,Mathf.Abs(upper-lower)+.001f,upper+lower-.002f);
            var axis=delta.normalized;
            var pole=Vector3.ProjectOnPlane(Vector3.down+side*.32f-transform.forward*.34f,axis).normalized;
            float along=(upper*upper-lower*lower+length*length)/(2*length);
            var bend=axis*along+pole*Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
            var arm=shoulder.localRotation;
            var fore=elbow.localRotation;
            var palm=hand.localRotation;
            shoulder.rotation=Quaternion.FromToRotation(elbow.position-shoulder.position,bend)*shoulder.rotation;
            var direction=axis*length-bend;
            elbow.rotation=Quaternion.FromToRotation(hand.position-elbow.position,direction)*elbow.rotation;
            hand.rotation=Quaternion.FromToRotation(direction,transform.forward-side*.17f)*hand.rotation;
            shoulder.localRotation=Quaternion.Slerp(arm,shoulder.localRotation,weight);
            elbow.localRotation=Quaternion.Slerp(fore,elbow.localRotation,weight);
            hand.localRotation=Quaternion.Slerp(palm,hand.localRotation,weight);
        }
    }

    private void PointSegment(Transform joint, Transform tip, float degrees, float weight)
    {
        Vector3 direction = Quaternion.AngleAxis(-degrees, transform.right) * Vector3.down;
        var turn = Quaternion.FromToRotation(tip.position - joint.position, direction);
        joint.rotation = Quaternion.Slerp(Quaternion.identity, turn, weight) * joint.rotation;
    }


    // Remove the previous offset before the Animator evaluates Idle or Walk.
    void Update() => RestorePose();
    void OnDisable() => RestorePose();

    private void RestorePose()
    {
        if (!posed) return;
        if (lowered && playerAnimator) playerAnimator.transform.localPosition = modelPosition;
        lowered = false;
        for (int i = 0; i < joints.Length; i++)
            if (joints[i]) joints[i].localRotation = basePose[i];
        posed = false;
    }

    private void Bend(int index, float degrees)
    {
        Transform joint = joints[index];
        if (!joint) return;

        joint.Rotate(transform.right, degrees, Space.World);
    }

    private void AlignFeet(bool walking)
    {
        bool standing = MenuIdle || (!walking && controller && controller.isGrounded);
        standWeight = Mathf.MoveTowards(standWeight, standing ? 1f : 0f,
            (MenuIdle ? Time.unscaledDeltaTime : Time.deltaTime) * (standing ? 5f : 10f));
        if (standWeight <= 0f) return;

        // Blend away the stride baked into Idle, keeping the soles level.
        float blend = Mathf.SmoothStep(0f, 1f, standWeight);
        for (int i = 0; i < 6; i++)
            if (joints[i]) joints[i].localRotation =
                Quaternion.Slerp(basePose[i], standingPose[i], blend);

        for (int i = 0; i <= 3; i += 3)
        {
            Transform hip = joints[i], foot = joints[i + 2];
            if (!hip || !foot) continue;
            Vector3 leg = foot.position - hip.position;
            float side = Mathf.Sign(Vector3.Dot(hip.position - transform.position, transform.right));
            Vector3 target = Vector3.down * leg.magnitude - transform.right * (side * .065f);
            Quaternion tilt = Quaternion.Slerp(Quaternion.identity,
                Quaternion.FromToRotation(leg, target), blend);
            // Undo the forward/back pitch of the imported stride at the ankle too.
            Quaternion level = Quaternion.FromToRotation(leg, Vector3.down);
            Quaternion sole = Quaternion.Slerp(Quaternion.identity, level, blend) * foot.rotation;
            hip.rotation = tilt * hip.rotation;
            foot.rotation = sole;
        }
        posed = true;
    }

    private void AnimateJump()
    {
        if (!controller) return;
        float rise = controller.velocity.y;
        if (!controller.isGrounded && rise > .2f) jumping = true;
        if (jumping && controller.isGrounded)
        {
            jumping = false;
            landing = 1f;
        }

        float dt = Time.deltaTime;
        airWeight = Mathf.MoveTowards(airWeight, jumping ? 1f : 0f, dt * 9f);
        landing = Mathf.MoveTowards(landing, 0f, dt * 4f);
        if (airWeight == 0f && landing == 0f) return;

        // Lift the leading knee, trail the other foot and extend before contact.
        float tuck = airWeight * Mathf.SmoothStep(.18f, 1f, Mathf.InverseLerp(-4.5f, 0f, rise));
        float flex = 12f * landing;
        Bend(0, -55f * tuck - flex);
        Bend(1, 78f * tuck + 2f * flex);
        Bend(2, -13f * tuck - flex);
        Bend(3, -16f * tuck - flex);
        Bend(4, 49f * tuck + 2f * flex);
        Bend(5, -10f * tuck - flex);
        Bend(6, 9f * airWeight + flex);
        Bend(7, 30f * tuck);
        Bend(8, -35f * airWeight);
        Bend(9, -42f * tuck);
        Bend(10, -38f * airWeight);
        posed = true;
    }

    void LateUpdate()
    {
        if (playerAnimator == null)
            return;

        Vector3 movement = transform.position - previousPosition;

        movement.y = 0f;

        float speed = movement.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);

        bool isWalking = speed > movementThreshold;

        playerAnimator.SetBool("IsWalking", isWalking && (!controller || controller.isGrounded));

        if (isWalking)
        {
            Quaternion facing = Quaternion.LookRotation(movement);
            float turn = 1f - Mathf.Exp(-rotationSpeed * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, facing, turn);
        }

        for (int i = 0; i < joints.Length; i++)
            if (joints[i]) basePose[i] = joints[i].localRotation;
        AlignFeet(isWalking);
        AnimateJump();
        previousPosition = transform.position;
    }
}


