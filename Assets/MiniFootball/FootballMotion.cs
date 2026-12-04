using UnityEngine;

namespace MiniFootball
{
    public enum FootballAction { Pass, Shoot, Tackle, Jump, SaveLeft, SaveRight, Celebrate, ThrowIn, Loft, RollLeft, RollRight, KnockOn }

    // The generated clip uses these exact points for its wind-up, contact and follow-through.
    public static class MotionTiming
    {
        public static float Duration(FootballAction action) => action switch
        {
            FootballAction.Pass => .46f,
            FootballAction.Shoot => .65f,
            FootballAction.Tackle => .59f,
            FootballAction.Jump => .74f,
            FootballAction.SaveLeft or FootballAction.SaveRight => .93f,
            FootballAction.Celebrate => 1.48f,
            FootballAction.ThrowIn => .78f,
            FootballAction.Loft => .57f,
            FootballAction.RollLeft or FootballAction.RollRight => .56f,
            FootballAction.KnockOn => .43f,
            _ => .5f
        };

        // Authored gaits and the runtime foot lock share the same heel-strike/toe-off phases.
        public static float StanceEnd(float metresPerSecond) =>
            Mathf.Lerp(.54f, .31f, Mathf.InverseLerp(1.55f, 6.6f, metresPerSecond));

        public static bool IsDive(FootballAction action) =>
            action == FootballAction.SaveLeft || action == FootballAction.SaveRight;

        public static float ContactTime(FootballAction action) => Duration(action) * ContactPhase(action);

        public static float ContactPhase(FootballAction action) => action switch
        {
            FootballAction.Pass => .43f,
            FootballAction.Shoot => .47f,
            FootballAction.Tackle => .41f,
            FootballAction.Jump => .48f,
            FootballAction.SaveLeft or FootballAction.SaveRight => .46f,
            FootballAction.ThrowIn => .50f,
            FootballAction.Loft => .48f,
            FootballAction.RollLeft or FootballAction.RollRight => .44f,
            FootballAction.KnockOn => .39f,
            _ => .50f
        };
    }

    [DisallowMultipleComponent, RequireComponent(typeof(Animator))]
    public sealed class FootballMotion : MonoBehaviour
    {
        static readonly int Speed = Animator.StringToHash("Speed");
        static readonly int Turn = Animator.StringToHash("Turn");
        static readonly int Carry = Animator.StringToHash("Carry");
        static readonly int KeeperSet = Animator.StringToHash("KeeperSet");
        static readonly int StepAcross = Animator.StringToHash("StepAcross");
        static readonly int StepForward = Animator.StringToHash("StepForward");
        static readonly int Tempo = Animator.StringToHash("Tempo");
        static readonly int Locomotion = Animator.StringToHash("Base Layer.Locomotion");
        static readonly int[] Actions = {
            Animator.StringToHash("Base Layer.Pass"), Animator.StringToHash("Base Layer.Shoot"),
            Animator.StringToHash("Base Layer.Tackle"), Animator.StringToHash("Base Layer.Jump"),
            Animator.StringToHash("Base Layer.SaveLeft"), Animator.StringToHash("Base Layer.SaveRight"),
            Animator.StringToHash("Base Layer.Celebrate"), Animator.StringToHash("Base Layer.ThrowIn"),
            Animator.StringToHash("Base Layer.Loft"), Animator.StringToHash("Base Layer.RollLeft"),
            Animator.StringToHash("Base Layer.RollRight"), Animator.StringToHash("Base Layer.KnockOn")
        };

        struct Plant
        {
            public bool Grounded;
            public Vector3 Anchor;
            public Vector3 Forward;
        }

        Animator rig;
        FootballAction action;
        double actionStart;
        bool playingAction, pendingContact, contactReached;
        float velocity, turn, forwardLoad, sideLoad;
        Vector3 previousVelocity, receiptPoint;
        bool keeperParameters, trackingGoal, receiveLeft;
        float receiptDuration, keeperWeight;
        double receiptTime;
        Transform leftAnkle, rightAnkle;
        Plant left, right;

        void Awake()
        {
            rig = GetComponent<Animator>();
            // Locally generated controllers from before goalkeeper footwork still support regular locomotion.
            foreach (var parameter in rig.parameters)
                if (parameter.nameHash == KeeperSet) { keeperParameters = true; break; }
            if (rig.isHuman)
            {
                leftAnkle = rig.GetBoneTransform(HumanBodyBones.LeftFoot);
                rightAnkle = rig.GetBoneTransform(HumanBodyBones.RightFoot);
            }
            rig.applyRootMotion = false;
            rig.fireEvents = true;
            rig.updateMode = AnimatorUpdateMode.Fixed;
            rig.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        public void SetLocomotion(Vector3 worldVelocity, float signedAngularSpeedDegreesPerSecond, bool dribbling, bool facingPlay)
        {
            float dt = Time.fixedDeltaTime;
            Vector3 acceleration = (worldVelocity - previousVelocity) / dt;
            previousVelocity = worldVelocity;
            velocity = worldVelocity.magnitude;
            float response = 1f - Mathf.Exp(-dt / .095f);
            // The root can rotate faster than the player's momentum during a cut.
            // Load the hips from the measured acceleration in the new facing frame.
            forwardLoad = Mathf.Lerp(forwardLoad, Mathf.Clamp(Vector3.Dot(acceleration, transform.forward) / 14f, -1, 1), response);
            sideLoad = Mathf.Lerp(sideLoad, Mathf.Clamp(Vector3.Dot(acceleration, transform.right) / 13f, -1, 1), response);
            turn = Mathf.Lerp(turn, Mathf.Clamp(signedAngularSpeedDegreesPerSecond / 180f, -1, 1), response);
            rig.SetFloat(Speed, velocity, .065f, dt);
            rig.SetFloat(Turn, turn, .075f, dt);
            rig.SetFloat(Carry, dribbling ? 1 : 0, .12f, dt);
            trackingGoal = facingPlay && keeperParameters;
            if (trackingGoal || keeperWeight > 0)
            {
                keeperWeight = Mathf.MoveTowards(keeperWeight, trackingGoal ? 1f : 0f, dt * 7f);
                rig.SetFloat(KeeperSet, keeperWeight);
                if (trackingGoal)
                {
                    Vector3 localStep = transform.InverseTransformDirection(worldVelocity) / 3.1f;
                    rig.SetFloat(StepAcross, Mathf.Clamp(localStep.x, -1, 1), .07f, dt);
                    rig.SetFloat(StepForward, Mathf.Clamp(localStep.z, -1, 1), .07f, dt);
                }
            }
            // Blending between sampled speeds covers the middle of the gait range.
            // Adjust cadence at the extremes and for athlete stature.
            float tempo = 1f;
            if (velocity > .2f && velocity < 1.55f) tempo = Mathf.Lerp(.72f, 1f, velocity / 1.55f);
            if (velocity > 6.6f) tempo = Mathf.Min(1.24f, velocity / 6.6f);
            if (trackingGoal && velocity > 3.1f) tempo = Mathf.Min(1.5f, velocity / 3.1f);
            rig.SetFloat(Tempo, tempo / Mathf.Clamp(transform.lossyScale.y, .87f, 1.15f));
        }

        public void Receive(Vector3 ballPosition, float incomingPace)
        {
            if (incomingPace < 1.25f || !leftAnkle || !rightAnkle) return;
            Vector3 localPoint = transform.InverseTransformPoint(ballPosition);
            if (localPoint.y > .8f) return;
            receiptPoint = localPoint;
            receiveLeft = (leftAnkle.position - ballPosition).sqrMagnitude < (rightAnkle.position - ballPosition).sqrMagnitude;
            // A firmer pass needs a longer withdrawal of the instep to cushion the ball.
            receiptDuration = Mathf.Lerp(.17f, .31f, Mathf.InverseLerp(2f, 13f, incomingPace));
            receiptTime = Time.timeAsDouble;
        }

        public void Play(FootballAction nextAction)
        {
            receiptDuration = 0;
            action = nextAction;
            actionStart = Time.timeAsDouble;
            contactReached = false;
            playingAction = true;
            pendingContact = action != FootballAction.Celebrate;
            left = right = default;
            float blend = action == FootballAction.Celebrate ? .15f : Mathf.Min(.09f, MotionTiming.ContactTime(action) * .33f);
            rig.CrossFadeInFixedTime(Actions[(int)action], blend, 0, 0);
        }

        // Invoked by the action clip on its authored contact key.
        public void OnBallContact(int actionIndex)
        {
            if (pendingContact && actionIndex == (int)action) contactReached = true;
        }

        public bool ConsumeContact()
        {
            if (!pendingContact) return false;
            if (!contactReached)
            {
                AnimatorStateInfo pose = rig.GetCurrentAnimatorStateInfo(0);
                if (rig.IsInTransition(0))
                {
                    AnimatorStateInfo next = rig.GetNextAnimatorStateInfo(0);
                    if (next.fullPathHash == Actions[(int)action]) pose = next;
                }
                bool atContact = pose.fullPathHash == Actions[(int)action] &&
                    pose.normalizedTime >= MotionTiming.ContactPhase(action);
                // If an Animator transition suppresses the event, release on the
                // evaluated contact pose. A skipped gesture may never become current.
                if (!atContact && Time.timeAsDouble - actionStart < MotionTiming.Duration(action)) return false;
                contactReached = true;
            }
            pendingContact = false;
            return true;
        }

        public void ResetPose()
        {
            playingAction = pendingContact = contactReached = false;
            left = right = default;
            previousVelocity = Vector3.zero;
            receiptDuration = 0;
            trackingGoal = false;
            keeperWeight = 0;
            if (keeperParameters)
            {
                rig.SetFloat(KeeperSet, 0);
                rig.SetFloat(StepAcross, 0);
                rig.SetFloat(StepForward, 0);
            }
            velocity = turn = forwardLoad = sideLoad = 0;
            rig.SetFloat(Speed, 0);
            rig.SetFloat(Turn, 0);
            rig.SetFloat(Carry, 0);
            rig.SetFloat(Tempo, 1);
            rig.Play(Locomotion, 0, 0);
        }

        void OnAnimatorIK(int layer)
        {
            if (layer != 0 || rig == null || !rig.isHuman) return;
            rig.SetIKPositionWeight(AvatarIKGoal.LeftFoot, 0);
            rig.SetIKPositionWeight(AvatarIKGoal.RightFoot, 0);
            rig.SetIKRotationWeight(AvatarIKGoal.LeftFoot, 0);
            rig.SetIKRotationWeight(AvatarIKGoal.RightFoot, 0);
            AnimatorStateInfo state = rig.GetCurrentAnimatorStateInfo(0);
            if (playingAction)
            {
                int target = Actions[(int)action];
                AnimatorStateInfo gesture = state;
                if (rig.IsInTransition(0))
                {
                    var next = rig.GetNextAnimatorStateInfo(0);
                    if (next.fullPathHash == target) gesture = next;
                }
                if (gesture.fullPathHash == target && gesture.normalizedTime < 1)
                {
                    // Body offsets are visual and relative to the game-controlled feet/root.
                    float envelope = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp01(gesture.normalizedTime)), 2);
                    float size = rig.humanScale;
                    if (action == FootballAction.Jump || action == FootballAction.Celebrate)
                        rig.bodyPosition += Vector3.up * (size * envelope * (action == FootballAction.Jump ? .38f : .20f));
                    else if (MotionTiming.IsDive(action))
                        DiveBody(Mathf.Clamp01(gesture.normalizedTime), size);
                    else if (action == FootballAction.Pass || action == FootballAction.Shoot || action == FootballAction.Loft)
                    {
                        float phase = gesture.normalizedTime;
                        float weight = Mathf.SmoothStep(0, 1, phase / .14f) * (1 - Mathf.SmoothStep(0, 1, (phase - .53f) / .22f));
                        if (leftAnkle) AnchorFoot(AvatarIKGoal.LeftFoot, leftAnkle, ref left, weight);
                    }
                    return;
                }
                // CrossFade may still be queued on the first fixed frame after Play().
                if ((pendingContact && !contactReached) || Time.timeAsDouble - actionStart < .16f) return;
                playingAction = false;
                left = right = default;
            }
            if (state.fullPathHash != Locomotion || (velocity < .12f && Mathf.Abs(turn) < .12f))
            {
                left = right = default;
                if (state.fullPathHash == Locomotion) CushionBall();
                return;
            }

            float bank = Mathf.Clamp(sideLoad * .65f + Mathf.Clamp01(velocity / 6f) * turn * .35f, -1, 1);
            rig.bodyPosition -= Vector3.up * rig.humanScale * (.045f * Mathf.Max(0, -forwardLoad) + .022f * Mathf.Abs(bank));
            rig.bodyRotation = Quaternion.AngleAxis(-bank * 9f, transform.forward)
                * Quaternion.AngleAxis(forwardLoad * 8f, transform.right) * rig.bodyRotation;

            float cycle = Mathf.Repeat(state.normalizedTime, 1);
            float lift = trackingGoal ? .5f : MotionTiming.StanceEnd(velocity);
            StanceFoot(AvatarIKGoal.LeftFoot, leftAnkle, cycle, lift, ref left);
            StanceFoot(AvatarIKGoal.RightFoot, rightAnkle, Mathf.Repeat(cycle + .5f, 1), lift, ref right);
            CushionBall();
        }

        void CushionBall()
        {
            if (receiptDuration <= 0) return;
            float phase = (float)(Time.timeAsDouble - receiptTime) / receiptDuration;
            if (phase >= 1)
            {
                receiptDuration = 0;
                return;
            }
            AvatarIKGoal goal = receiveLeft ? AvatarIKGoal.LeftFoot : AvatarIKGoal.RightFoot;
            if (receiveLeft) left.Grounded = false;
            else right.Grounded = false;
            float lift = Mathf.Sin(Mathf.PI * phase);
            float side = receiveLeft ? -1 : 1;
            float scale = rig.humanScale;
            Vector3 point = transform.TransformPoint(receiptPoint)
                - transform.right * (side * .10f * scale)
                - transform.forward * ((.06f + .12f * phase) * scale);
            float sole = receiveLeft ? rig.leftFeetBottomHeight : rig.rightFeetBottomHeight;
            point.y = Mathf.Clamp(point.y, transform.position.y + sole, transform.position.y + .38f * scale);
            Vector3 ankle = receiveLeft ? leftAnkle.position : rightAnkle.position;
            rig.SetIKPositionWeight(goal, .83f * lift);
            rig.SetIKPosition(goal, ankle + Vector3.ClampMagnitude(point - ankle, .29f * scale));
            rig.SetIKRotationWeight(goal, .64f * lift);
            rig.SetIKRotation(goal, Quaternion.AngleAxis(side * 29f, Vector3.up) * rig.GetIKRotation(goal));
        }

        void DiveBody(float phase, float size)
        {
            // Push off, extend to the contact point, land on the hip, then drive up from the knees.
            float contact = MotionTiming.ContactPhase(action);
            float launch = Mathf.SmoothStep(0, 1, (phase - .16f) / (contact - .16f));
            float landing = Mathf.SmoothStep(0, 1, (phase - contact) / (.66f - contact));
            float recovery = 1f - Mathf.SmoothStep(0, 1, (phase - .68f) / .30f);
            float load = Mathf.Sin(Mathf.PI * Mathf.Clamp01(phase / .20f));
            float side = action == FootballAction.SaveLeft ? -1 : 1;
            float lateral = (.52f * launch + .12f * landing) * recovery;
            float vertical = -.065f * load + (.065f * launch - .53f * landing) * recovery;
            rig.bodyPosition += (transform.right * (side * lateral) + Vector3.up * vertical) * size;
            float roll = (51f * launch + 13f * landing) * recovery;
            rig.bodyRotation = Quaternion.AngleAxis(-side * roll, transform.forward) * rig.bodyRotation;
        }

        void StanceFoot(AvatarIKGoal goal, Transform ankle, float phase, float lift, ref Plant foot)
        {
            if (!ankle || phase >= lift)
            {
                foot.Grounded = false;
                return;
            }
            float load = Mathf.SmoothStep(0, 1, phase / .065f);
            float unload = Mathf.SmoothStep(0, 1, (lift - phase) / .085f);
            AnchorFoot(goal, ankle, ref foot, load * unload);
        }

        void AnchorFoot(AvatarIKGoal goal, Transform ankle, ref Plant foot, float weight)
        {
            Vector3 position = ankle.position;
            Quaternion rotation = rig.GetIKRotation(goal);
            Vector3 heading = Vector3.ProjectOnPlane(rotation * Vector3.forward, Vector3.up);
            if (!foot.Grounded)
            {
                foot.Anchor = position;
                foot.Forward = heading;
                foot.Grounded = true;
            }

            float reach = .25f * rig.humanScale;
            Vector3 planar = Vector3.ProjectOnPlane(foot.Anchor - position, Vector3.up);
            // Limit extension as the body travels. The support boot can pivot about the planted sole.
            planar = Vector3.ClampMagnitude(planar, reach);
            foot.Anchor = position + planar;
            float sole = goal == AvatarIKGoal.LeftFoot ? rig.leftFeetBottomHeight : rig.rightFeetBottomHeight;
            float vertical = Mathf.Clamp(transform.position.y + sole - position.y, -.11f, .11f);
            rig.SetIKPositionWeight(goal, .92f * weight);
            rig.SetIKPosition(goal, position + planar + Vector3.up * vertical);
            if (heading.sqrMagnitude < .01f || foot.Forward.sqrMagnitude < .01f) return;
            float yaw = Mathf.Clamp(Vector3.SignedAngle(heading, foot.Forward, Vector3.up), -23f, 23f);
            rig.SetIKRotationWeight(goal, .70f * weight);
            rig.SetIKRotation(goal, Quaternion.AngleAxis(yaw, Vector3.up) * rotation);
        }
    }
}
