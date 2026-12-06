using System;
using Fragsurf.Movement;
using UnityEngine;
// THIS WAS AN ATTEMPT TO MAKE A JUMP ANIMATION PURELY WITH AI SINCE I DO NOT ANIMATE. THE RESULTS ARE A BIT OF MESS.
// Poses the Paradox rig procedurally using movement state and action timestamps from SurfCharacter.
[DisallowMultipleComponent]
[RequireComponent(typeof(SurfCharacter))]
public sealed class ParadoxJumpAnimation : MonoBehaviour
{
    [SerializeField] private Transform model;

    private const float LandingDuration = 0.22f;

    private SurfCharacter player;
    private Vector3 restPosition;
    private Quaternion restRotation;
    private Bone spine, leftThigh, rightThigh, leftCalf, rightCalf, leftFoot, rightFoot;
    private Bone leftArm, rightArm, leftForearm, rightForearm;
    private float stridePhase;
    private float walkWeight;
    private float jumpWeight;
    private float dashWeight;
    private float airJumpWeight;
    private float landingTime = LandingDuration;
    private bool wasJumping;

    private void Awake()
    {
        player = GetComponent<SurfCharacter>();
        if (model == null)
        {
            enabled = false;
            return;
        }

        // Capture the model's rest transform and bind the named joints in the imported rig.
        restPosition = model.localPosition;
        restRotation = model.localRotation;
        Transform[] rig = model.GetComponentsInChildren<Transform>(true);
        spine = Bind(rig, "Spine1");
        leftThigh = Bind(rig, "Thigh_L");
        rightThigh = Bind(rig, "Thigh_R");
        leftCalf = Bind(rig, "Calf_L");
        rightCalf = Bind(rig, "Calf_R");
        leftFoot = Bind(rig, "Foot_L");
        rightFoot = Bind(rig, "Foot_R");
        leftArm = Bind(rig, "UpperArm_L");
        rightArm = Bind(rig, "UpperArm_R");
        leftForearm = Bind(rig, "Forearm_L");
        rightForearm = Bind(rig, "Forearm_R");
    }

    private Bone Bind(Transform[] rig, string name)
    {
        Transform joint = Array.Find(rig, bone => bone.name == "ValveBiped.Bip01_" + name);
        return new Bone(joint, transform.right, transform.forward);
    }

    // Blend the visual pose after movement has updated for the frame.
    private void LateUpdate()
    {
        bool jumping = player.IsJumpInProgress;
        if (wasJumping && !jumping)
            landingTime = 0f;
        wasJumping = jumping;

        float dt = Time.deltaTime;
        landingTime = Mathf.Min(LandingDuration, landingTime + dt);
        Vector3 velocity = player.moveData.velocity;
        float speed = new Vector2(velocity.x, velocity.z).magnitude;
        // Fade the walk cycle in with horizontal speed and out while airborne.
        float gaitTarget = player.IsAirborne ? 0f : Mathf.InverseLerp(0.1f, 4f, speed);
        walkWeight = Mathf.MoveTowards(walkWeight, gaitTarget, dt * 8f);
        jumpWeight = Mathf.MoveTowards(jumpWeight, jumping ? 1f : 0f, dt * 12f);

        // Advance the stride with speed and reset its phase after the walk fades out.
        if (gaitTarget > 0f)
            stridePhase = Mathf.Repeat(stridePhase + speed * dt * 2.4f, Mathf.PI * 2f);
        else if (walkWeight <= 0f)
            stridePhase = 0f;

        float stride = Mathf.Cos(stridePhase) * walkWeight;
        float swing = Mathf.Sin(stridePhase);
        float leftLift = Mathf.Max(0f, swing) * walkWeight;
        float rightLift = Mathf.Max(0f, -swing) * walkWeight;
        float landing = jumping ? 0f : 1f - Mathf.SmoothStep(0f, 1f, landingTime / LandingDuration);
        float descent = Mathf.Clamp01(-velocity.y / Mathf.Max(player.moveConfig.jumpForce, 0.01f));
        float takeoff = Mathf.SmoothStep(0f, 1f, (Time.time - player.LastGroundJumpTime) / 0.12f);
        // Air dash and air jump briefly blend over the normal jump pose. Compare timestamps to ignore actions from a previous jump.
        float dashTarget = jumping && player.LastAirDashTime >= player.LastGroundJumpTime
            ? Pulse(player.LastAirDashTime, 0.30f) : 0f;
        float airJumpTarget = jumping && player.LastAirJumpTime >= player.LastGroundJumpTime
            ? Pulse(player.LastAirJumpTime, 0.40f) : 0f;
        dashWeight = Mathf.MoveTowards(dashWeight, dashTarget, dt * 18f);
        airJumpWeight = Mathf.MoveTowards(airJumpWeight, airJumpTarget, dt * 18f);
        float dash = dashWeight;
        float airJump = airJumpWeight;
        float tuck = jumpWeight * takeoff * Mathf.Lerp(1f, 0.4f, descent) * (1f - Mathf.Max(dash, airJump));
        // Convert dash direction into player-local axes so the body leans with forward and sideways movement.
        Vector3 dashDirection = transform.InverseTransformDirection(player.AirDashDirection);
        float bodyPitch = 5f * walkWeight + 11f * tuck + 15f * landing
            + 22f * dashDirection.z * dash + 14f * airJump;
        float yaw = -10f * Mathf.Max(walkWeight, jumpWeight);
        float bob = 0.04f * Mathf.Abs(swing) * walkWeight;

        // Apply body bob and yaw to the model, then pose each joint relative to its own rest rotation.
        model.localPosition = restPosition + Vector3.up * (bob - 0.07f * tuck - 0.10f * landing - 0.10f * airJump);
        model.localRotation = Quaternion.AngleAxis(yaw, Vector3.up) * restRotation;
        spine.Apply(bodyPitch, -17f * dashDirection.x * dash);
        leftThigh.Apply(25f * stride - 18f * tuck - 18f * landing + 24f * dash - 48f * airJump);
        rightThigh.Apply(-28f * stride - 36f * tuck - 25f * landing - 30f * dash - 62f * airJump);
        leftCalf.Apply(28f * leftLift + 37f * tuck + 32f * landing + 33f * dash + 72f * airJump);
        rightCalf.Apply(28f * rightLift + 55f * tuck + 38f * landing + 15f * dash + 83f * airJump);
        leftFoot.Apply(-12f * leftLift - 13f * tuck - 14f * landing - 15f * airJump);
        rightFoot.Apply(-12f * rightLift - 18f * tuck - 18f * landing - 19f * airJump);
        leftArm.Apply(-20f * stride + 9f * tuck + 15f * landing + 35f * dash - 24f * airJump);
        leftForearm.Apply(-9f * walkWeight - 18f * tuck - 12f * landing - 23f * airJump);
        // Keep the gun arm braced as the spine leans and the free arm swings.
        rightArm.Apply(-0.75f * bodyPitch + 3f * stride - 5f * airJump);
        rightForearm.Apply(-3f * tuck + 5f * dash - 5f * airJump);
    }

    private static float Pulse(float startedAt, float duration)
    {
        float elapsed = Time.time - startedAt;
        if (elapsed >= duration)
            return 0f;

        // Ease into the action pose quickly, then fade it out over the rest of the action window.
        return Mathf.SmoothStep(0f, 1f, elapsed / 0.05f)
            * Mathf.SmoothStep(0f, 1f, (duration - elapsed) / (duration - 0.05f));
    }

    private void OnDisable()
    {
        if (model == null || player == null)
            return;

        // Restore the model and joints so disabling the component does not leave a frozen pose.
        model.SetLocalPositionAndRotation(restPosition, restRotation);
        spine.Apply(0f);
        leftThigh.Apply(0f);
        rightThigh.Apply(0f);
        leftCalf.Apply(0f);
        rightCalf.Apply(0f);
        leftFoot.Apply(0f);
        rightFoot.Apply(0f);
        leftArm.Apply(0f);
        rightArm.Apply(0f);
        leftForearm.Apply(0f);
        rightForearm.Apply(0f);
    }

    private readonly struct Bone
    {
        private readonly Transform joint;
        private readonly Quaternion restRotation;
        private readonly Vector3 pitchAxis;
        private readonly Vector3 rollAxis;

        public Bone(Transform joint, Vector3 pitchAxis, Vector3 rollAxis)
        {
            this.joint = joint;
            restRotation = joint != null ? joint.localRotation : Quaternion.identity;
            // Convert player-facing axes into the joint's rest space because imported bones can have different local orientations.
            this.pitchAxis = joint != null ? joint.InverseTransformDirection(pitchAxis) : Vector3.right;
            this.rollAxis = joint != null ? joint.InverseTransformDirection(rollAxis) : Vector3.forward;
        }

        public void Apply(float pitch, float roll = 0f)
        {
            if (joint == null)
                return;

            joint.localRotation = restRotation * Quaternion.AngleAxis(pitch, pitchAxis);
            if (roll != 0f)
                joint.localRotation *= Quaternion.AngleAxis(roll, rollAxis);
        }
    }
}
