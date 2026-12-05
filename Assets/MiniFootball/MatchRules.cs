using System;

namespace MiniFootball
{
    public enum RestartKind { None, Goal, ThrowIn, Corner, GoalKick, FreeKick, IndirectFreeKick, Penalty }
    public enum ChallengeResult { Fair, Careless, Reckless, SeriousFoulPlay }
    public enum Card { None, Yellow, SecondYellow, Red }

    public readonly struct BoundaryDecision
    {
        public readonly RestartKind Kind;
        public readonly int Team, EndSign;
        public readonly float X, Z;

        internal BoundaryDecision(RestartKind kind, int team, int endSign, float x, float z)
        {
            Kind = kind;
            Team = team;
            EndSign = endSign;
            X = x;
            Z = z;
        }
    }

    public static class MatchRules
    {
        // Dimensions in metres match the markings on the generated small-sided pitch.
        public const float PenaltyAreaHalfWidth = 6.1f, PenaltyAreaDepth = 5.1f, PenaltySpotDepth = 4.1f;

        public static ChallengeResult JudgeTackle(float bodyDistance, float ballDistance, bool ballPlayable,
            float approachSpeed, float approachFromBehind)
        {
            // Contact occurs on the tackle's animation event. A missed challenge without
            // opponent contact stays in play. Reach the ball before the player for a fair tackle.
            if (bodyDistance > .95f) return ChallengeResult.Fair;
            bool fromBehind = approachFromBehind > .58f;
            if (fromBehind && approachSpeed >= 6.2f && ballDistance > bodyDistance + .25f)
                return ChallengeResult.SeriousFoulPlay;
            if (ballPlayable && ballDistance <= bodyDistance + .10f) return ChallengeResult.Fair;
            if ((fromBehind && approachSpeed >= 2.5f) || approachSpeed >= 5.2f) return ChallengeResult.Reckless;
            return ChallengeResult.Careless;
        }

        public static Card Sanction(ChallengeResult challenge, int previousCautions)
        {
            if (challenge == ChallengeResult.SeriousFoulPlay) return Card.Red;
            if (challenge == ChallengeResult.Reckless) return previousCautions > 0 ? Card.SecondYellow : Card.Yellow;
            return Card.None;
        }

        public static RestartKind FoulRestart(int offendingTeam, float x, float z, float halfLength)
        {
            float distanceFromOwnLine = halfLength + (offendingTeam == 0 ? z : -z);
            return Math.Abs(x) <= PenaltyAreaHalfWidth && distanceFromOwnLine <= PenaltyAreaDepth
                ? RestartKind.Penalty : RestartKind.FreeKick;
        }

        // A restart cannot score directly into the taker's own goal. Throws and
        // indirect free kicks also require a second player to touch the ball before scoring.
        public static RestartKind DirectGoal(RestartKind restart, bool opponentsGoal)
        {
            if (!opponentsGoal) return RestartKind.Corner;
            return restart == RestartKind.ThrowIn || restart == RestartKind.IndirectFreeKick
                ? RestartKind.GoalKick : RestartKind.Goal;
        }

        public static bool OffsideApplies(int playersPerTeam, RestartKind delivery)
            => playersPerTeam == 6 && delivery != RestartKind.ThrowIn && delivery != RestartKind.Corner
                && delivery != RestartKind.GoalKick;

        public static bool AheadOfOffsideLine(float signedPlayerDepth, float signedBallDepth, float signedSecondLastOpponent)
            => signedPlayerDepth > Math.Max(0, Math.Max(signedBallDepth, signedSecondLastOpponent)) + .02f;

        // Return the first line wholly crossed during this physics step. Team zero attacks +Z.
        // Goal dimensions are measured to the inside edges of the woodwork.
        public static bool TryCrossing(float ax, float ay, float az, float bx, float by, float bz,
            float halfWidth, float halfLength, float goalHalf, float goalHeight, float radius,
            int lastTouchTeam, out BoundaryDecision decision)
        {
            decision = default;
            float sideTime = ExitFraction(ax, bx, halfWidth + radius);
            float endTime = ExitFraction(az, bz, halfLength + radius);
            if (float.IsPositiveInfinity(sideTime) && float.IsPositiveInfinity(endTime)) return false;

            bool touchline = sideTime < endTime;
            float time = touchline ? sideTime : endTime;
            float x = ax + time * (bx - ax);
            float z = az + time * (bz - az);
            if (touchline)
            {
                decision = new BoundaryDecision(RestartKind.ThrowIn, 1 - lastTouchTeam, 0, Math.Sign(bx) * halfWidth,
                    Math.Max(-halfLength, Math.Min(halfLength, z)));
                return true;
            }

            int end = Math.Sign(bz);
            int attacker = end > 0 ? 0 : 1;
            float y = ay + time * (by - ay);
            if (Math.Abs(x) + radius < goalHalf && y + radius < goalHeight)
                decision = new BoundaryDecision(RestartKind.Goal, attacker, end, x, end * halfLength);
            else if (lastTouchTeam == attacker)
                decision = new BoundaryDecision(RestartKind.GoalKick, 1 - attacker, end, x, end * halfLength);
            else
                decision = new BoundaryDecision(RestartKind.Corner, attacker, end, x, end * halfLength);
            return true;
        }

        static float ExitFraction(float from, float to, float extent)
        {
            if (to > extent && from <= extent) return (extent - from) / (to - from);
            if (to < -extent && from >= -extent) return (-extent - from) / (to - from);
            return float.PositiveInfinity;
        }
    }
}
