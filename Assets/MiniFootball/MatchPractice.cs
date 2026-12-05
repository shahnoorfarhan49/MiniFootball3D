using UnityEngine;
using static MiniFootball.FootballArt;

namespace MiniFootball
{
    public sealed partial class Match
    {
        const int TraineeSlot = 3, TargetSlot = 2;
        Transform leftPost, rightPost;
        bool practicePass, practiceShot;
        float gateX;

        public bool IsPractice { get; private set; }
        public PracticeDrill Drill { get; private set; }
        public int PracticeAttempts { get; private set; }
        public int PracticeSuccesses { get; private set; }
        public bool PracticeComplete { get; private set; }
        public bool PracticeSucceeded { get; private set; }
        public string PracticeMessage { get; private set; }
        public float PracticeTime { get; private set; }

        public void StartPractice(PracticeDrill drill, Material marker)
        {
            IsPractice = true;
            Drill = drill;
            openingTime = OpeningDuration;
            if (drill != PracticeDrill.Finish)
            {
                leftPost = Part("Gate left", PrimitiveType.Cylinder, root.transform, Vector3.zero,
                    new Vector3(PracticeRules.PostRadius * 2, .47f, PracticeRules.PostRadius * 2), marker).transform;
                rightPost = Part("Gate right", PrimitiveType.Cylinder, root.transform, Vector3.zero, leftPost.localScale, marker).transform;
            }
            RetryPractice();
        }

        public void RetryPractice()
        {
            if (!IsPractice) return;
            PracticeAttempts++;
            PracticeComplete = PracticeSucceeded = false;
            PracticeMessage = "";
            PracticeTime = 0;
            float side = PracticeAttempts % 2 == 1 ? 1f : -1f;
            ClearInput();
            selected = TraineeSlot;
            carrier = taker = lastDecisionCarrier = null;
            restartPlayer = lastId = assistId = assistTeam = -1;
            loosePassFromSlot = -1;
            offsideCandidates = 0;
            lastTeam = 0;
            decisionIn = holdTime = freeTime = touchDelay = 0;
            Numbers.Loose();
            tactics.ResetReturnRun();
            phase = Phase.Live;
            restartKind = RestartKind.None;
            Announce("", 0);
            practiceShot = practicePass = false;
            foreach (Athlete[] team in teams)
            foreach (Athlete a in team)
            {
                bool present = a.Team == 0 && (a.Slot == TraineeSlot || (Drill == PracticeDrill.MovingGate && a.Slot == TargetSlot))
                    || a.Team == 1 && a.Slot == 0 && Drill == PracticeDrill.Finish;
                // The match and tactical planner already exclude off-pitch slots from all contacts and decisions.
                a.SentOff = !present;
                a.Actor.gameObject.SetActive(present);
                if (!present) continue;
                CancelAction(a);
                a.Cooldown = 0;
                a.Energy = 1;
                a.SprintExhausted = false;
                a.Velocity = Vector3.zero;
                a.Marker.gameObject.SetActive(a.Team == 0 && a.Slot == selected);
            }
            Athlete trainee = teams[0][TraineeSlot];
            Vector3 spot = Vector3.zero, facing = Vector3.forward;
            if (Drill == PracticeDrill.ReceiveAndTurn) facing = Vector3.left * side;
            else if (Drill == PracticeDrill.MovingGate)
            {
                spot = Vector3.back * 4f;
                teams[0][TargetSlot].Actor.SetPositionAndRotation(Vector3.forward * 6.6f, Quaternion.LookRotation(Vector3.back));
            }
            else
            {
                spot = new Vector3(2.6f * side, 0, HalfLength - 10.5f);
                facing = (Vector3.forward * HalfLength - spot).normalized;
                teams[1][0].Actor.SetPositionAndRotation(Vector3.forward * (HalfLength - 1.45f), Quaternion.LookRotation(Vector3.back));
            }
            trainee.Actor.SetPositionAndRotation(spot, Quaternion.LookRotation(facing));
            Vector3 service = Drill == PracticeDrill.ReceiveAndTurn ? facing * 4.6f : spot + facing * .45f;
            FreezeBall(service + Vector3.up * (BallRadius + .015f));
            ball.isKinematic = false;
            ball.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            if (Drill == PracticeDrill.ReceiveAndTurn)
            {
                ball.linearVelocity = -facing * 6.1f;
                ball.angularVelocity = Vector3.Cross(Vector3.up, ball.linearVelocity) / BallRadius;
            }
            else Claim(trainee);
            PositionGate(0);
            broadcast.ResetSequence();
            UpdateCamera(true);
        }

        void PositionGate(float time)
        {
            if (!leftPost) return;
            gateX = PracticeRules.GateCentre(Drill, PracticeAttempts, time);
            var centre = new Vector3(gateX, .47f, PracticeRules.GateZ);
            leftPost.position = centre - Vector3.right * PracticeRules.HalfGap;
            rightPost.position = centre + Vector3.right * PracticeRules.HalfGap;
        }

        // The moving receiver provides an assisted target beyond the posts. Match
        // movement, acceleration and animation still apply while he tracks the gate.
        void MovePracticePartner(Athlete a, float dt)
        {
            Vector3 target = new Vector3(gateX * 1.6f, 0, 6.6f);
            Move(a, Vector3.ClampMagnitude(target - a.Position, 1), false, dt);
        }

        bool StepPractice(float dt)
        {
            if (PracticeComplete) return true;
            if (carrier != null) practiceShot = practicePass = false;
            float oldX = gateX;
            PracticeTime += dt;
            PositionGate(PracticeTime);
            if (Drill != PracticeDrill.Finish)
            {
                Vector3 now = ball.position;
                var result = PracticeRules.CrossGate(Drill, previousBall.x, previousBall.y, previousBall.z, now.x, now.y, now.z,
                    oldX, gateX, BallRadius, carrier == teams[0][TraineeSlot],
                    practicePass && carrier == null && lastId == teams[0][TraineeSlot].Id);
                switch (result)
                {
                    case GateResult.Complete:
                        FinishPractice(true, Drill == PracticeDrill.ReceiveAndTurn ? "Controlled turn through the gate." : "Pass through the moving gate.");
                        break;
                    case GateResult.Outside: FinishPractice(false, "Outside the gate. Aim between the posts and keep it low."); break;
                    case GateResult.NeedsControl: FinishPractice(false, "Ball ran free. Carry it through after your first touch."); break;
                    case GateResult.NeedsPass: FinishPractice(false, "Release a pass before the ball reaches the posts."); break;
                }
            }
            else if (carrier != null && carrier.Team == 1)
                FinishPractice(false, "The keeper collected it. Try aiming across goal.");
            if (!PracticeComplete && PracticeTime >= PracticeRules.Limit)
                FinishPractice(false, "Time expired.");
            return PracticeComplete;
        }

        void RecordPracticeRelease(Athlete player)
        {
            if (!IsPractice) return;
            bool trainee = player == teams[0][TraineeSlot];
            practicePass = trainee && (player.Action == FootballAction.Pass || player.Action == FootballAction.Loft);
            practiceShot = trainee && player.Action == FootballAction.Shoot;
        }

        void PracticeBoundary(BoundaryDecision result)
        {
            bool goal = PracticeRules.Scored(Drill, result.Kind, result.Team, practiceShot && carrier == null);
            FinishPractice(goal, goal ? "Goal. You beat the keeper." :
                result.Kind == RestartKind.Goal && Drill == PracticeDrill.Finish ? "Take a shot to finish this drill." : "Ball out of play.");
        }

        void FinishPractice(bool success, string reason)
        {
            if (PracticeComplete) return;
            PracticeComplete = true;
            PracticeSucceeded = success;
            PracticeMessage = reason;
            if (success) { PracticeSuccesses++; MatchAudio.Cheer(); }
            ClearInput();
            FreezeBall(ball.position);
            foreach (Athlete[] side in teams)
            foreach (Athlete a in side)
            {
                if (a.SentOff) continue;
                CancelAction(a);
                a.Velocity = Vector3.zero;
            }
        }
    }
}
