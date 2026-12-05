using UnityEngine;

namespace MiniFootball
{
    public sealed partial class Match
    {
        public MatchNumbers Numbers { get; } = new MatchNumbers();
        public int SelectedSlot => selected;
        public Vector2 MapBall => PitchPoint(ball.position);
        public Vector2 MapPlayer(int team, int slot) => PitchPoint(teams[team][slot].Position);

        static Vector2 PitchPoint(Vector3 world) => new Vector2(
            Mathf.InverseLerp(-FootballArt.HalfWidth, FootballArt.HalfWidth, world.x),
            Mathf.InverseLerp(-FootballArt.HalfLength, FootballArt.HalfLength, world.z));

        Vector3 PassLead(Athlete receiver, Athlete passer, PassType type)
        {
            float distance = Vector3.Distance(receiver.Position, passer.Position);
            Vector3 lead = receiver.Position + receiver.Velocity * Mathf.Clamp(distance / 18, .12f, .85f);
            if (type == PassType.Through)
            {
                Vector3 run = Flat(receiver.Velocity);
                if (run.sqrMagnitude < 2) run = Vector3.forward * Sign(passer);
                lead += run.normalized * Mathf.Clamp(distance * .28f, 1.8f, 5.4f);
            }
            lead.x = Mathf.Clamp(lead.x, -FootballArt.HalfWidth + .4f, FootballArt.HalfWidth - .4f);
            lead.z = Mathf.Clamp(lead.z, -FootballArt.HalfLength + .45f, FootballArt.HalfLength - .45f);
            return Flat(lead - ball.position);
        }

        Athlete DirectionalReceiver(Athlete passer, Vector3 aim, PassType type, float assistance)
        {
            float best = float.PositiveInfinity;
            Athlete target = null;
            foreach (Athlete mate in teams[passer.Team])
            {
                if (mate == passer || mate.SentOff) continue;
                Vector3 offset = PassLead(mate, passer, type);
                float cost = BallControl.ReceiverCost(PlanarPoint(aim), PlanarPoint(offset), assistance);
                if (cost >= best) continue;
                best = cost;
                target = mate;
            }
            return target;
        }

        void PreparePass(Athlete a, Athlete recipient, PassType passType)
        {
            if (!CanPlay(a)) return;
            bool user = a.Team == 0 && a.Slot == selected && recipient == null;
            bool throwing = phase == Phase.Restart && restartKind == RestartKind.ThrowIn;
            PassType leadType = throwing ? PassType.Ground : passType;
            float assistance = user ? FootballControls.PassingAssistance : 1;
            Vector3 aim = user ? aimInput : Vector3.zero;
            if (aim.sqrMagnitude < .003f) aim = assistance == 0 ? a.Actor.forward : Vector3.zero;
            Athlete target = recipient ?? (aim == Vector3.zero
                ? BestPass(a, aim) : DirectionalReceiver(a, aim, leadType, assistance));
            if (target == a || target != null && target.SentOff) target = null;

            Vector3 offset = target == null ? Vector3.zero : PassLead(target, a, leadType);
            if (target == null && aim == Vector3.zero) aim = a.Actor.forward;
            var heading = BallControl.PassDirection(PlanarPoint(aim), PlanarPoint(offset), assistance);
            Vector3 direction = new Vector3(heading.X, 0, heading.Y);
            float distance = target != null ? offset.magnitude :
                passType == PassType.Ground ? 7.5f : passType == PassType.Through ? 12f : 15f;
            var delivery = BallDelivery.Pass(passType, distance, a.Record.Passing / 100f, Physics.gravity.y);
            float error = (100 - a.Record.Passing) * .03f * assistance;
            direction = Quaternion.AngleAxis(Random.Range(-error, error), Vector3.up) * direction;
            FootballAction action = throwing ? FootballAction.ThrowIn :
                passType == PassType.Loft ? FootballAction.Loft : FootballAction.Pass;
            QueueKick(a, action, direction, throwing ? Mathf.Min(16, delivery.Speed) : delivery.Speed,
                throwing ? 3.5f + distance * .055f : delivery.Lift, target);
        }

        void StartSkill(Athlete a, bool knockOn)
        {
            if (!CanPlay(a) || carrier != a || phase != Phase.Live || a.Energy < .12f || charging) return;
            float side = Vector3.Dot(aimInput, a.Actor.right);
            // The player's preferred foot supplies a default when no lateral direction is held.
            if (Mathf.Abs(side) < .15f) side = a.Id % 2 == 0 ? 1 : -1;
            FootballAction next = knockOn ? FootballAction.KnockOn :
                side > 0 ? FootballAction.RollRight : FootballAction.RollLeft;
            BeginAction(a, next, a.Actor.forward, knockOn ? .49f : .58f);
            a.Energy = Mathf.Max(0, a.Energy - (knockOn ? .08f : .055f));
        }

        bool ResolveSkill(Athlete a, float distance)
        {
            if (a.Action != FootballAction.RollRight && a.Action != FootballAction.RollLeft &&
                a.Action != FootballAction.KnockOn) return false;
            if (carrier != a || distance > 1.28f) return true;
            Vector3 forward = a.Actor.forward;
            bool knock = a.Action == FootballAction.KnockOn;
            Vector3 direction = knock ? forward :
                (forward * .45f + a.Actor.right * (a.Action == FootballAction.RollRight ? 1 : -1)).normalized;
            float pace = knock ? Mathf.Clamp(a.Velocity.magnitude + 2.6f, 4.5f, 8.9f) : 2.4f;
            ball.linearVelocity = direction * pace + Vector3.up * (knock ? .44f : .08f);
            ball.angularVelocity = Vector3.Cross(Vector3.up, direction) * pace / FootballArt.BallRadius;
            Touch(a);
            MatchAudio.Kick();
            if (knock)
            {
                carrier = null;
                freeTime = 0;
            }
            else touchDelay = .29f;
            return true;
        }

        void UpdateBallFlight(float dt)
        {
            if (carrier != null)
            {
                Numbers.Hold(carrier.Team, dt);
                return;
            }

            Vector3 horizontal = Flat(ball.linearVelocity);
            if (horizontal.sqrMagnitude < .25f) return;
            float sideAcceleration = BallDelivery.CurveAcceleration(ball.angularVelocity.y, horizontal.magnitude,
                ball.position.y - FootballArt.BallRadius);
            ball.AddForce(Vector3.Cross(Vector3.up, horizontal.normalized) * sideAcceleration, ForceMode.Acceleration);
        }
    }
}
