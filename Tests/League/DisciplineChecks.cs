using MiniFootball;

static class DisciplineChecks
{
    public static void Run()
    {
        static void Check(bool ok, string reason)
        {
            if (!ok) throw new InvalidOperationException(reason);
        }

        Check(MatchRules.JudgeTackle(1.5f, 2, false, 7, 1) == ChallengeResult.Fair, "Near misses cannot produce cards.");
        Check(MatchRules.JudgeTackle(.8f, .52f, true, 4, 0) == ChallengeResult.Fair, "Ball-first tackle must be legal.");
        Check(MatchRules.JudgeTackle(.7f, 1, false, 2, .1f) == ChallengeResult.Careless, "Late trip must draw a foul.");
        Check(MatchRules.JudgeTackle(.7f, 1, false, 4, .9f) == ChallengeResult.Reckless, "Reckless challenge from behind.");
        Check(MatchRules.JudgeTackle(.7f, 1.2f, true, 6.6f, .9f) == ChallengeResult.SeriousFoulPlay, "Dangerous rear challenge.");
        Check(MatchRules.Sanction(ChallengeResult.Reckless, 0) == Card.Yellow, "First booking.");
        Check(MatchRules.Sanction(ChallengeResult.Careless, 1) == Card.None, "Ordinary foul by a booked player.");
        Check(MatchRules.Sanction(ChallengeResult.Reckless, 1) == Card.SecondYellow, "Second booking.");
        Check(MatchRules.Sanction(ChallengeResult.SeriousFoulPlay, 0) == Card.Red, "Straight dismissal.");
        for (int team = 0; team <= 1; team++)
        {
            int end = team == 0 ? -1 : 1;
            Check(MatchRules.FoulRestart(team, 6.1f, end * 16, 20) == RestartKind.Penalty, "Area border is inside.");
            Check(MatchRules.FoulRestart(team, 6.2f, end * 16, 20) == RestartKind.FreeKick, "Foul beside area.");
            Check(MatchRules.FoulRestart(team, 2, -end * 17, 20) == RestartKind.FreeKick, "Foul in opponent's area.");
        }
        Check(!MatchRules.OffsideApplies(5, RestartKind.None), "Five-a-side uses no offside.");
        foreach (var restart in new[] { RestartKind.ThrowIn, RestartKind.GoalKick, RestartKind.Corner })
            Check(!MatchRules.OffsideApplies(6, restart), "Direct exempt restart.");
        Check(MatchRules.OffsideApplies(6, RestartKind.FreeKick), "Free kick must check offside.");
        Check(MatchRules.AheadOfOffsideLine(12, 6, 11), "Receiver ahead of second defender.");
        Check(!MatchRules.AheadOfOffsideLine(11, 6, 11), "Level with the defender.");
        Check(!MatchRules.AheadOfOffsideLine(9, 10, 8), "Behind the ball.");
        Check(!MatchRules.AheadOfOffsideLine(-1, -6, -3), "Own half.");
        foreach (RestartKind restart in Enum.GetValues<RestartKind>())
        {
            Check(MatchRules.DirectGoal(restart, false) == RestartKind.Corner, "Direct own goal awards a corner.");
            bool indirect = restart == RestartKind.ThrowIn || restart == RestartKind.IndirectFreeKick;
            Check(MatchRules.DirectGoal(restart, true) == (indirect ? RestartKind.GoalKick : RestartKind.Goal),
                "Direct restart goal eligibility.");
        }
        Console.WriteLine("Discipline checks passed for tackles, cards, penalty areas and offside.");
    }
}
