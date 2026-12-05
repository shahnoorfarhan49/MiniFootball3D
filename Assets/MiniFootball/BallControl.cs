using System;
using System.Numerics;

namespace MiniFootball
{
    internal static class BallControl
    {
        internal readonly struct FirstTouch
        {
            internal readonly Vector2 Velocity;
            internal readonly float Recovery;
            internal readonly bool Loose;

            internal FirstTouch(Vector2 velocity, float recovery, bool loose)
            {
                Velocity = velocity;
                Recovery = recovery;
                Loose = loose;
            }
        }

        static float Unit(float value) => Math.Max(0, Math.Min(1, value));
        static Vector2 Direction(Vector2 value) =>
            value.LengthSquared() > .0001f ? Vector2.Normalize(value) : Vector2.Zero;

        // All distances are in pitch metres. Predict where the receiving foot can leave
        // the ball at the next touch, then add the portion of the arrival it cannot absorb.
        internal static FirstTouch Receive(Vector2 ballVelocity, float verticalSpeed, Vector2 playerVelocity,
            Vector2 footOffset, Vector2 facing, Vector2 input, bool sprint, float skill, float opponentDistance)
        {
            Vector2 incoming = ballVelocity - playerVelocity;
            float pace = Unit((incoming.Length() - 3) / 10);
            float pressure = Unit((2.4f - opponentDistance) / 2.1f);
            float intent = Unit(input.Length());
            Vector2 aim = intent > .05f ? Direction(input) : Direction(facing);
            float turn = Math.Max(0, -Vector2.Dot(Direction(incoming), aim)) * intent;
            float bounce = Unit(Math.Abs(verticalSpeed) / 5);
            float rush = sprint ? intent : 0;
            float stress = Unit(.49f * pace + .36f * pressure + .16f * turn + .13f * bounce +
                .10f * rush - .32f * Unit(skill));
            float recovery = .15f + .105f * stress + .045f * rush;
            float reach = .29f + intent * (.24f + .34f * rush) + .18f * stress;
            Vector2 correction = (aim * reach - footOffset) / recovery;
            float maxCorrection = 2.6f + 1.3f * intent;
            if (correction.LengthSquared() > maxCorrection * maxCorrection)
                correction = Direction(correction) * maxCorrection;
            Vector2 velocity = playerVelocity + correction + incoming * (.025f + .23f * stress * stress);
            return new FirstTouch(velocity, recovery, stress >= .71f);
        }

        // An empty lane is a valid choice. Even full assistance is confined to the
        // requested cone and cannot redirect a clearance into a backwards pass.
        internal static float ReceiverCost(Vector2 aim, Vector2 offset, float assistance)
        {
            float distance = offset.Length();
            if (distance < .1f) return float.PositiveInfinity;
            float alignment = Vector2.Dot(Direction(aim), offset / distance);
            float threshold = .964f - .32f * Unit(assistance);
            if (alignment < threshold) return float.PositiveInfinity;
            return (1 - alignment) * 26 + Math.Abs(distance - 6f) * .075f;
        }

        internal static Vector2 PassDirection(Vector2 aim, Vector2 receiverOffset, float assistance)
        {
            Vector2 line = Direction(receiverOffset);
            Vector2 chosen = Direction(aim);
            if (line == Vector2.Zero) return chosen;
            if (chosen == Vector2.Zero) return line;
            return Direction(Vector2.Lerp(chosen, line, Unit(assistance)));
        }
    }
}
