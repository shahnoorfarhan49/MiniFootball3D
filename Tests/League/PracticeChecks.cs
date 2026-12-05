using System.Numerics;
using MiniFootball;

internal static class PracticeChecks
{
    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    public static void Run()
    {
        const float radius = .112f;
        const PracticeDrill carry = PracticeDrill.ReceiveAndTurn, pass = PracticeDrill.MovingGate;
        GateResult Cross(PracticeDrill drill, bool controlled = false, bool kicked = false, float x = 0,
            float height = radius, float fromZ = 0, float toZ = 5.2f, float oldX = 0, float newX = 0)
            => PracticeRules.CrossGate(drill, x, height, fromZ, x, height, toZ, oldX, newX, radius, controlled, kicked);

        Require(Cross(carry, controlled: true) == GateResult.Complete, "A controlled carry through the posts should score.");
        Require(Cross(carry, kicked: true) == GateResult.NeedsControl, "A loose pass must not score the turn drill.");
        Require(Cross(pass, kicked: true) == GateResult.Complete, "A released pass through the moving gate should score.");
        Require(Cross(pass, controlled: true) == GateResult.NeedsPass, "A dribble must not score the passing drill.");
        Require(Cross(pass, kicked: true, x: 1.1f) == GateResult.Outside, "The whole ball must fit between the posts.");
        Require(Cross(pass, kicked: true, height: 1) == GateResult.Outside, "A ball above the gate should miss.");
        Require(Cross(pass, kicked: true, oldX: -2, newX: 2) == GateResult.Complete, "Use the moving gate position at ball crossing.");
        Require(Cross(pass, kicked: true, oldX: 2, newX: 0, x: -.5f) == GateResult.Outside, "Gate movement after ball crossing must not turn a miss into a goal.");
        Require(Cross(pass, kicked: true, fromZ: 3, toZ: 1) == GateResult.Approaching, "Backwards crossings must not score.");
        Require(Cross(carry, controlled: true, toZ: 2) == GateResult.Approaching, "An approaching ball hasn't cleared the gate.");
        Require(PracticeRules.GateCentre(carry, 1, .5f) == -PracticeRules.GateCentre(carry, 2, .5f) &&
            PracticeRules.GateCentre(pass, 1, 0) != PracticeRules.GateCentre(pass, 1, 1), "Repeat service side and moving path.");

        Require(PracticeRules.Scored(PracticeDrill.Finish, RestartKind.Goal, 0, true), "An attacking shot crossing the goal line should score.");
        Require(!PracticeRules.Scored(PracticeDrill.Finish, RestartKind.Goal, 0, false) &&
            !PracticeRules.Scored(PracticeDrill.Finish, RestartKind.Goal, 1, true) &&
            !PracticeRules.Scored(PracticeDrill.Finish, RestartKind.GoalKick, 1, true) &&
            !PracticeRules.Scored(pass, RestartKind.Goal, 0, true), "A carry, own goal, wide shot or pass drill must not score the finishing drill.");

        foreach (int size in new[] { 5, 6 })
        foreach (PracticeDrill drill in Enum.GetValues<PracticeDrill>())
        {
            var tactics = new FootballTactics(13, 20, 3.2f, .2f, .2f, size);
            for (int team = 0; team < 2; team++)
            for (int slot = 0; slot < size; slot++)
            {
                bool active = team == 0 && (slot == 3 || drill == pass && slot == 2) ||
                              team == 1 && slot == 0 && drill == PracticeDrill.Finish;
                tactics.Players[team, slot] = new FootballTactics.Player {
                    SentOff = !active, Position = team == 0 ? new Vector2(0, slot == 3 ? 0 : 7) : new Vector2(0, 18),
                    Pace = 6, Role = slot == 0 ? Role.Keeper : Role.Midfielder
                };
            }
            tactics.Decide(Vector2.Zero, Vector2.Zero, .12f, 0, 0, 3, .1f, 3);
            int outlet = tactics.FindPass(0, 3, Vector2.UnitY);
            Require(outlet == (drill == pass ? 2 : 3), "Pass selection must ignore every parked practice actor.");
            tactics.Decide(new Vector2(.5f, 17), Vector2.UnitY * 8f, .6f, 0, -1, -1, 0, 3);
            if (drill == PracticeDrill.Finish)
                Require(tactics.Plans[1, 0].Action == FootballTactics.Play.Save, "The finishing keeper should attempt a reachable shot.");
        }
        Console.WriteLine("Practice checks passed for controlled turns, moving pass gates, finishing and reduced drill lineups.");
    }
}
