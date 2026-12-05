using System.Numerics;
using MiniFootball;
using Play = MiniFootball.FootballTactics.Play;

internal static class TacticsChecks
{
    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    // Feed the same formation rotated through 180 degrees to exercise both ends of the pitch.
    static FootballTactics Formation(int size = 5, TacticalShape shape = TacticalShape.Balanced, FootballDifficulty difficulty = FootballDifficulty.Club)
    {
        var tactics = new FootballTactics(13, 20, 3.2f, .43f, .355f, size, difficulty, shape);
        var positions = new Vector2[] { new(0, -18.5f), new(0, -7), new(-7, -3), new(7, -3), new(0, 4), new(3, -5) };
        var roles = new[] { Role.Keeper, Role.Defender, Role.Midfielder, Role.Midfielder, Role.Forward, Role.Defender };
        for (int team = 0; team < 2; team++)
        for (int slot = 0; slot < size; slot++)
            tactics.Players[team, slot] = new FootballTactics.Player
            {
                Position = positions[slot] * (team == 0 ? 1 : -1),
                Role = roles[slot],
                Velocity = Vector2.Zero,
                Pace = 6
            };
        return tactics;
    }

    static void SixASide()
    {
        var team = Formation(6);
        Require(team.Players.GetLength(1) == 6, "Six-a-side needs six tactical slots per team.");
        for (int i = 0; i < 5; i++) team.Players[0, i].SentOff = i != 1;
        Require(team.FindPass(0, 1, Vector2.Zero) == 5, "The sixth player must be a legitimate passing option.");
        team.Decide(Vector2.Zero, Vector2.Zero, .12f, 0, 1, 3, .3f, -1);
        Require(team.Plans[0, 3].Target == Vector2.Zero, "A dismissed midfielder cannot receive a movement intent.");

        var compact = Formation(6, TacticalShape.Compact);
        var attacking = Formation(6, TacticalShape.Attacking);
        compact.Decide(Vector2.Zero, Vector2.Zero, .12f, 0, 0, 2, .1f, -1);
        attacking.Decide(Vector2.Zero, Vector2.Zero, .12f, 0, 0, 2, .1f, -1);
        Require(attacking.Plans[0, 4].Target.Y > compact.Plans[0, 4].Target.Y, "Attacking shape must push the outlet higher.");
        var rookie = Formation(6, difficulty: FootballDifficulty.Rookie);
        var elite = Formation(6, difficulty: FootballDifficulty.Elite);
        foreach (FootballTactics t in new[] { rookie, elite })
        {
            t.Players[1, 4].Position = new Vector2(0, -17);
            t.Decide(t.Players[1, 4].Position, Vector2.Zero, .12f, 0, 1, 4, .25f, -1);
        }
        Require(rookie.Plans[1, 4].Action != Play.Shoot && elite.Plans[1, 4].Action == Play.Shoot,
            "Changing difficulty must change AI reaction time.");

        var season = League.NewSeason("Rovers", 7, 0, 0, new[] {42, 43, 45, 47, 46, 48}, true);
        Require(season.PlayersPerSide == 5, "Omitted settings must preserve a v2 lineup.");
        season.Format = MatchFormat.SixASide;
        League.FinishRound(season, season.Next, 1, 0, new int[50], new int[50], new int[50]);
        Require(season.Appearances.Sum() == 36, "Three simulated six-a-side games must record 36 appearances.");
    }

    static void OneTwo(int size, int team)
    {
        int sign = team == 0 ? 1 : -1;
        var tactics = Formation(size);
        Vector2 passFrom = new Vector2(-2, -4) * sign;
        Vector2 wall = new Vector2(4, -2) * sign;
        tactics.Players[team, 2].Position = passFrom;
        tactics.Players[team, 3].Position = wall;
        for (int i = 0; i < size; i++)
            tactics.Players[1 - team, i].Position = new Vector2(9, 14 + i * .45f) * sign;

        void Pass() => tactics.TrackPass(team, 2, 3, passFrom, wall);
        void Receive() => tactics.Decide(wall, Vector2.Zero, .15f, 0, team, 3, .31f, -1);
        bool ReturnSelected() => tactics.Plans[team, 3].Action == Play.Pass && tactics.Plans[team, 3].Receiver == 2;

        Pass();
        Vector2 path = Vector2.Normalize(wall - passFrom);
        tactics.Decide(passFrom + path, path * 8f, .15f, 0, -1, -1, 0, -1);
        Require((tactics.Plans[team, 2].Target.Y - passFrom.Y) * sign >= 5 && tactics.Plans[team, 2].Sprint,
            "The passer must run beyond the ball while the original delivery is still travelling.");
        Require((tactics.Plans[team, 1].Target.Y - passFrom.Y) * sign <= -2.4f &&
            Math.Abs(tactics.Plans[team, 1].Target.X) < 7.2f, "A teammate should provide central turnover cover.");
        Require(Vector2.Dot(tactics.Plans[team, 3].Target - passFrom, path) > 2f,
            "The wall player should anticipate the arriving pass.");

        tactics.TouchBy(team, 3);
        Receive();
        Require(!ReturnSelected(), "Wait for the passer to move before returning the ball.");
        Vector2 run = passFrom + new Vector2(0, 3 * sign);
        tactics.Players[team, 2].Position = run;
        Receive();
        Require(ReturnSelected(), "An open return lane should trigger a timed one-two.");
        Vector2 originalDefender = tactics.Players[1 - team, 1].Position;
        tactics.Players[1 - team, 1].Position = (wall + run) * .5f;
        Receive();
        Require(!ReturnSelected(), "A defender blocking the return pass must stop the combination.");
        tactics.Players[1 - team, 1].Position = originalDefender;
        tactics.TrackPass(team, 3, 2, wall, run);
        Receive();
        Require(!ReturnSelected(), "A completed return should release the supporting players.");

        Pass();
        tactics.Advance(2.8f);
        Receive();
        Require(!ReturnSelected(), "Expired runs should revert to ordinary possession.");
        Pass();
        tactics.TouchBy(1 - team, 4);
        Receive();
        Require(!ReturnSelected(), "An opposing touch must break the combination.");
        Pass();
        tactics.TouchBy(team, 4);
        Receive();
        Require(!ReturnSelected(), "An unintended teammate's touch must break the combination.");
        Pass();
        tactics.ResetReturnRun();
        Receive();
        Require(!ReturnSelected(), "A restart must clear the pending return.");
        Pass();
        tactics.Players[team, 2].SentOff = true;
        Receive();
        Require(!ReturnSelected(), "An unavailable runner must never receive the return.");
    }

    static void OffsideTrap(int size, int team)
    {
        int sign = team == 0 ? 1 : -1;
        var tactics = Formation(size);
        Vector2 start = new Vector2(-3, -.5f) * sign;
        Vector2 wall = new Vector2(3, 1) * sign;
        tactics.Players[team, 2].Position = start;
        tactics.Players[team, 3].Position = wall;
        tactics.Players[1 - team, 0].Position = new Vector2(0, 17) * sign;
        for (int i = 1; i < size; i++)
            tactics.Players[1 - team, i].Position = new Vector2(9, 2) * sign;
        tactics.TrackPass(team, 2, 3, start, wall);
        tactics.Decide(wall, Vector2.Zero, .15f, 0, team, 3, .31f, -1);
        float targetDepth = tactics.Plans[team, 2].Target.Y * sign;
        Require(size == 6 ? targetDepth < 2f : targetDepth > 4f, "Time the run against the offside line only in six-a-side.");
        tactics.Players[team, 2].Position = new Vector2(-3, 4) * sign;
        tactics.Decide(wall, Vector2.Zero, .15f, 0, team, 3, .31f, -1);
        bool passed = tactics.Plans[team, 3].Action == Play.Pass && tactics.Plans[team, 3].Receiver == 2;
        Require(passed == (size == 5), "AI must respect the current format's offside rule before returning the ball.");
    }

    static void DefensiveCover(int team)
    {
        int sign = team == 0 ? 1 : -1;
        var tactics = Formation();
        int attack = 1 - team;
        tactics.Players[team, 3].SentOff = tactics.Players[team, 4].SentOff = true;
        tactics.Players[attack, 1].SentOff = tactics.Players[attack, 3].SentOff = true;
        tactics.Players[attack, 2].Position = Vector2.Zero;
        tactics.Players[attack, 4].Position = new Vector2(7, -6) * sign;
        tactics.Players[team, 2].Position = new Vector2(0, -.9f) * sign;
        tactics.Decide(Vector2.Zero, Vector2.Zero, .15f, 0, attack, 2, .2f, -1);
        Vector2 holding = tactics.Plans[team, 1].Target;
        tactics.Players[team, 2].Position = new Vector2(0, .9f) * sign;
        tactics.Decide(Vector2.Zero, Vector2.Zero, .15f, 0, attack, 2, .2f, -1);
        Vector2 covering = tactics.Plans[team, 1].Target;
        Require(Math.Abs(covering.X) < Math.Abs(holding.X) - .5f && covering.Y * sign < 0,
            "When the first presser is beaten the covering back should narrow the central channel.");
        Require(tactics.Plans[team, 2].Action == Play.Tackle && tactics.Plans[team, 1].Action == Play.Move,
            "The covering defender should keep tracking their lane while the primary presser challenges.");
    }

    // A standalone CPU measurement of the production planner. Rendering and Unity physics
    // are outside this executable. Keep warm-up and output allocations outside the sample.
    public static void Profile()
    {
        var planner = Formation(6, TacticalShape.Attacking, FootballDifficulty.Elite);
        void Decide(int i)
        {
            int owner = i % 3 - 1;
            int slot = i % 5 + 1;
            var position = new Vector2(9 * MathF.Sin(i * .13f), 16 * MathF.Cos(i * .09f));
            planner.Decide(position, new Vector2(1, -4), .2f, 0, owner, owner < 0 ? -1 : slot, .6f, -1);
        }

        for (int i = 0; i < 5000; i++) Decide(i);
        const int count = 50000;
        var timer = new System.Diagnostics.Stopwatch();
        long bytes = GC.GetAllocatedBytesForCurrentThread();
        timer.Start();
        for (int i = 0; i < count; i++) Decide(i);
        timer.Stop();
        bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
        Console.WriteLine($"6v6 tactical planner: {count} decisions, {timer.Elapsed.TotalMilliseconds:F1} ms, {bytes} managed bytes on the measured thread.");
    }

    public static void Run()
    {
        SixASide();
        for (int team = 0; team < 2; team++)
        {
            OneTwo(5, team);
            OneTwo(6, team);
            OffsideTrap(5, team);
            OffsideTrap(6, team);
            DefensiveCover(team);
            int other = 1 - team;
            int sign = team == 0 ? 1 : -1;
            var tactics = Formation();
            Vector2 ball = Vector2.Zero;
            tactics.Players[team, 2].Position = ball;
            tactics.Decide(ball, Vector2.Zero, .23f, 0, team, 2, .15f, -1);
            Require(tactics.Plans[team, 1].Target.Y * sign < -1, "Defender should offer a passing option behind possession.");
            Require(tactics.Plans[team, 4].Target.Y * sign > 6, "Forward should stretch the opposition.");
            Require(Math.Abs(tactics.Plans[team, 3].Target.X) > 6, "Far midfielder should retain width.");

            // Surround the ball but provide multiple opponents to mark. Only the closest
            // presser may tackle while the other outfielders cover the passing lanes.
            tactics.Players[other, 1].Position = new Vector2(0, .4f);
            tactics.Players[other, 2].Position = new Vector2(0, .7f);
            tactics.Players[other, 3].Position = new Vector2(1, .2f);
            tactics.Decide(ball, Vector2.Zero, .23f, 0, team, 2, .8f, -1);
            Require(Enumerable.Range(1, 4).Count(s => tactics.Plans[other, s].Action == Play.Tackle) == 1,
                "A single outfielder should commit to the challenge.");
            Require(tactics.Plans[team, 2].Action == Play.Pass && tactics.Plans[team, 2].Receiver != 2,
                "Pressured carrier should release the ball to a teammate.");
            Require(Enumerable.Range(1, 4).Count(s => tactics.Plans[other, s].Target.Length() > 2.5f) >= 2,
                "Covering players should stay goal-side of receivers.");

            tactics = Formation();
            tactics.Players[team, 1].Position = Vector2.Zero;
            // Leave both wide outlets open for a deliberate sideways pass.
            tactics.Players[other, 4].Position = new Vector2(0, 8 * sign);
            int left = tactics.FindPass(team, 1, new Vector2(-sign, 0));
            int right = tactics.FindPass(team, 1, new Vector2(sign, 0));
            Require(left == 2 && right == 3, "Directional passing should select the requested wide teammate.");
            tactics.Players[team, 4].Position = new Vector2(.4f, sign * 16);
            tactics.Decide(tactics.Players[team, 4].Position, Vector2.Zero, .23f, 0, team, 4, .7f, -1);
            Require(tactics.Plans[team, 4].Action == Play.Shoot, "Forward should finish a central chance near goal.");

            ball = new Vector2(1, -sign * 11);
            Vector2 velocity = new Vector2(1, -sign * 15);
            tactics.Decide(ball, velocity, .7f, 1, -1, -1, 0, -1);
            Require(tactics.Plans[team, 0].Action == Play.Save && tactics.Plans[team, 0].Target.X > 1,
                "Keeper should move to the predicted crossing and attempt a reachable save.");
            Require(Math.Abs(tactics.Plans[team, 0].WindupDelay - .07f) < .002f,
                "Keeper should time the animation contact with the predicted ball arrival.");
            tactics.Decide(ball, -velocity, .7f, 1, -1, -1, 0, -1);
            Require(tactics.Plans[team, 0].Action != Play.Save, "Keeper should stay on feet when ball moves away.");

            tactics = Formation();
            tactics.Players[team, 2].Position = new Vector2(2, 0);
            tactics.Decide(Vector2.Zero, new Vector2(7, 0), .23f, 0, -1, -1, 0, -1);
            Require(tactics.Plans[team, 2].Target.X > .5f && Math.Abs(tactics.Plans[team, 2].Target.Y) < .01f,
                "Nearby midfielder should lead a moving ball to its interception point.");
            tactics.Decide(tactics.Players[team, 0].Position, Vector2.Zero, .23f, 0, team, 0, 1, -1);
            Require(tactics.Plans[team, 0].Action == Play.Pass && tactics.Plans[team, 0].Receiver != 0,
                "Keeper in possession should distribute the ball.");
        }
    }
}
