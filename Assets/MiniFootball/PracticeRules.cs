using System;

namespace MiniFootball
{
    public enum PracticeDrill { ReceiveAndTurn, MovingGate, Finish }

    internal enum GateResult { Approaching, Outside, Complete, NeedsControl, NeedsPass }

    internal static class PracticeRules
    {
        internal const float GateZ = 2.6f;
        internal const float HalfGap = 1.25f;
        internal const float PostRadius = .09f;
        internal const float Limit = 18f;

        // A new service comes from the opposite touchline on alternate attempts.
        internal static float GateCentre(PracticeDrill drill, int attempt, float elapsed)
        {
            float side = attempt % 2 == 1 ? 1 : -1;
            return drill == PracticeDrill.MovingGate ? side * 2.3f * (float)Math.Sin(.85f * elapsed) : side * 1.2f;
        }

        // Interpolate both the moving gate and the physical ball at the instant the
        // ball crosses the plane. Sprinting or a high-speed pass can skip the plane in one step.
        internal static GateResult CrossGate(PracticeDrill drill, float fromX, float fromY, float fromZ,
            float toX, float toY, float toZ, float oldCentre, float newCentre, float radius, bool underControl, bool releasedPass)
        {
            if (fromZ >= GateZ || toZ < GateZ) return GateResult.Approaching;
            float t = (GateZ - fromZ) / (toZ - fromZ);
            float x = fromX + t * (toX - fromX);
            float y = fromY + t * (toY - fromY);
            float centre = oldCentre + t * (newCentre - oldCentre);
            if (Math.Abs(x - centre) + radius > HalfGap - PostRadius || y + radius > .95f) return GateResult.Outside;
            if (drill == PracticeDrill.ReceiveAndTurn) return underControl ? GateResult.Complete : GateResult.NeedsControl;
            return releasedPass ? GateResult.Complete : GateResult.NeedsPass;
        }

        internal static bool Scored(PracticeDrill drill, RestartKind crossing, int scoringTeam, bool releasedShot)
            => drill == PracticeDrill.Finish && crossing == RestartKind.Goal && scoringTeam == 0 && releasedShot;
    }
}
