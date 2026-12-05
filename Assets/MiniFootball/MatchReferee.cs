using UnityEngine;
using static MiniFootball.FootballArt;

namespace MiniFootball
{
    public sealed partial class Match
    {
        readonly int[] fouls = new int[2], yellows = new int[2], reds = new int[2], offsides = new int[2];
        readonly byte[] cautions = new byte[League.Players.Length];
        ulong offsideCandidates;
        public int Fouls(int team) => fouls[team];
        public int YellowCards(int team) => yellows[team];
        public int RedCards(int team) => reds[team];
        public int Offsides(int team) => offsides[team];

        bool WhistleForTackle(Athlete tackler, float ballDistance)
        {
            Athlete victim = tackler.ChallengeTarget;
            if (IsPractice || victim == null || victim.SentOff || phase != Phase.Live) return false;
            Vector3 delta = Flat(victim.Position - tackler.Position);
            var verdict = MatchRules.JudgeTackle(delta.magnitude, ballDistance,
                carrier == victim && ball.position.y <= .75f, tackler.ChallengeSpeed,
                Vector3.Dot(delta.normalized, victim.Actor.forward));
            if (verdict == ChallengeResult.Fair) return false;

            int team = tackler.Team;
            fouls[team]++;
            Card card = MatchRules.Sanction(verdict, cautions[tackler.Id]);
            string decision = "Foul";
            if (card == Card.Yellow || card == Card.SecondYellow)
            {
                cautions[tackler.Id]++;
                yellows[team]++;
                decision = "Yellow card";
            }
            if (card == Card.Red || card == Card.SecondYellow)
            {
                reds[team]++;
                decision = card == Card.Red ? "Red card" : "Second yellow · red card";
                Dismiss(tackler);
                if (Finished) return true;
            }
            var kind = MatchRules.FoulRestart(team, victim.Position.x, victim.Position.z, HalfLength);
            BeginRestart(kind, victim.Team, victim.Position);
            Announce(decision + " · " + season.Player(tackler.Id) + "  /  " + Notice, float.PositiveInfinity);
            return true;
        }

        // Snapshot on the foot/head contact frame. A player can subsequently run back
        // onside and still commit the offence by playing that delivery.
        void MarkOffsidePositions(Athlete passer, RestartKind delivery)
        {
            offsideCandidates = 0;
            if (IsPractice || !MatchRules.OffsideApplies(teams[0].Length, delivery)) return;
            int sign = Sign(passer);
            float deepest = float.NegativeInfinity, second = float.NegativeInfinity;
            foreach (Athlete opponent in teams[1 - passer.Team])
            {
                if (opponent.SentOff) continue;
                float z = sign * opponent.Position.z;
                if (z >= deepest) { second = deepest; deepest = z; }
                else if (z > second) second = z;
            }
            foreach (Athlete teammate in teams[passer.Team])
                if (!teammate.SentOff && teammate != passer &&
                    MatchRules.AheadOfOffsideLine(sign * teammate.Position.z, sign * ball.position.z, second))
                    offsideCandidates |= 1UL << teammate.Id;
        }

        bool IllegalTouch(Athlete player, Vector3 point)
        {
            if (player.Id == restartPlayer)
            {
                BeginRestart(RestartKind.IndirectFreeKick, 1 - player.Team, point);
                Announce("Second touch · " + Notice, float.PositiveInfinity);
                return true;
            }
            if ((offsideCandidates & (1UL << player.Id)) == 0) return false;
            offsides[player.Team]++;
            BeginRestart(RestartKind.IndirectFreeKick, 1 - player.Team, point);
            Announce("Offside · " + Notice, float.PositiveInfinity);
            return true;
        }

        Vector3 FreeKickPosition(Athlete player)
        {
            int sign = Sign(player);
            Vector3 ownGoal = Vector3.back * (sign * HalfLength);
            Vector3 shape = Formation[player.Slot] * sign;
            shape.z += restartSpot.z * .5f;
            shape.x += restartSpot.x * .25f;
            if (player.Slot == 0) shape = ownGoal + new Vector3(restartSpot.x * .12f, 0, sign * .45f);
            bool defending = player.Team != taker.Team;
            if (defending && player.Slot > 0 && player.Slot < 3 && (ownGoal - restartSpot).sqrMagnitude < 140f)
            {
                Vector3 wall = Flat(ownGoal - restartSpot).normalized;
                shape = restartSpot + wall * 3.1f + Vector3.Cross(Vector3.up, wall) * (player.Slot == 1 ? -.44f : .44f);
            }
            shape = PitchClamp(shape);
            if ((shape - restartSpot).sqrMagnitude >= 9f) return shape;
            Vector3 away = Flat(shape - restartSpot).normalized;
            if (away.sqrMagnitude < .01f) away = Vector3.right;
            Vector3 spot = PitchClamp(restartSpot + away * 3.35f);
            if ((spot - restartSpot).sqrMagnitude >= 9f) return spot;
            // At the edge, use the open side of the pitch to preserve the required clearance.
            Vector3 inward = Flat(-restartSpot).normalized;
            float angle = (player.Slot - 2) * 14f;
            return PitchClamp(restartSpot + Quaternion.AngleAxis(angle, Vector3.up) * inward * 3.8f);
        }

        Vector3 PenaltyPosition(Athlete player)
        {
            int attack = Sign(taker);
            if (player.Team != taker.Team && player.Slot == 0)
                return new Vector3(0, 0, attack * (HalfLength - .12f));
            if (player.Slot == 0) return new Vector3(0, 0, -attack * (HalfLength - 1f));
            float lane = (player.Slot - teams[0].Length * .5f) * 1.95f;
            return new Vector3(lane, 0, attack * (HalfLength - 8.5f - (player.Team == taker.Team ? 2 : 0)));
        }

        bool LegalRestartPosition(Athlete player)
        {
            if (player == taker) return true;
            if (restartKind == RestartKind.Penalty)
            {
                if (player.Team != taker.Team && player.Slot == 0)
                    return Mathf.Abs(player.Position.z - Sign(taker) * (HalfLength - .12f)) < .32f;
                return Sign(taker) * player.Position.z < HalfLength - MatchRules.PenaltyAreaDepth &&
                    (player.Position - restartSpot).sqrMagnitude > 6.25f;
            }
            if ((restartKind == RestartKind.FreeKick || restartKind == RestartKind.IndirectFreeKick) &&
                player.Team != taker.Team)
                return (player.Position - restartSpot).sqrMagnitude > 5.75f;
            return true;
        }
    }
}
