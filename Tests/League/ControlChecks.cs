using System.Numerics;
using MiniFootball;

internal static class ControlChecks
{
    internal static void Run()
    {
        static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }

        Vector2 forward = Vector2.UnitY, right = Vector2.UnitX;
        var diagonal = Vector2.Normalize(forward + right * .4f);
        Check(BallControl.PassDirection(forward, diagonal * 10, 0) == forward, "Manual delivery must follow the stick.");
        var semi = BallControl.PassDirection(forward, diagonal * 10, .5f);
        Check(semi.X > 0 && semi.X < diagonal.X, "Semi assistance must correct only part of the angle.");
        Check(Vector2.Distance(BallControl.PassDirection(forward, diagonal * 10, 1), diagonal) < .0001f,
            "Assisted delivery must lead an in-cone receiver.");
        Check(BallControl.PassDirection(forward, Vector2.Zero, 1) == forward, "An empty lane must preserve the aim.");
        Check(BallControl.PassDirection(Vector2.Zero, right * 6, 1) == right, "Neutral assisted passes use the selected teammate.");
        Check(float.IsPositiveInfinity(BallControl.ReceiverCost(forward, -forward * 6, 1)), "Never redirect an aimed pass behind the passer.");
        Check(float.IsPositiveInfinity(BallControl.ReceiverCost(forward, diagonal * 6, 0)) &&
            !float.IsInfinity(BallControl.ReceiverCost(forward, diagonal * 6, 1)), "Assistance must widen the intended receiver cone.");

        BallControl.FirstTouch Receive(Vector2 incoming, Vector2 stick, bool sprint = false,
            float gap = 5, float skill = .8f, float verticalSpeed = 0) =>
            BallControl.Receive(incoming, verticalSpeed, Vector2.Zero, forward * .22f, forward, stick, sprint, skill, gap);

        var cushion = Receive(forward * 5, Vector2.Zero);
        var unopposed = Receive(forward * 5, Vector2.Zero, gap: float.PositiveInfinity);
        Check(!unopposed.Loose && unopposed.Velocity == cushion.Velocity && unopposed.Recovery == cushion.Recovery,
            "A drill with no opponents must produce an unpressured, finite first touch.");
        var left = Receive(forward * 5, -right);
        var turned = Receive(forward * 5, right);
        var stride = Receive(forward * 5, right, true);
        Check(!cushion.Loose && cushion.Velocity.Length() < 1, "Releasing the stick should cushion a manageable pass.");
        Check(turned.Velocity.X > 2 && left.Velocity.X < -2, "The first touch must follow either side of the receiver.");
        Check(stride.Velocity.X * stride.Recovery > turned.Velocity.X * turned.Recovery,
            "Sprinting must take a longer touch than jogging.");
        var clear = Receive(-right * 12, right, true, 5, .7f, -3);
        var rushed = Receive(-right * 12, right, true, .3f, .7f, -3);
        var tidy = Receive(-right * 8, right, false, 5, .94f);
        var lowerSkill = Receive(-right * 8, right, false, 5, .54f);
        Check(!clear.Loose && rushed.Loose && rushed.Recovery > clear.Recovery,
            "Crowding a rushed reversal should make a heavy ball contestable.");
        Check(tidy.Recovery < lowerSkill.Recovery && tidy.Velocity.X > lowerSkill.Velocity.X,
            "A more skilled player must absorb more inbound momentum.");
        var moving = BallControl.Receive(forward * 6, 0, forward * 6, forward * .29f, forward,
            Vector2.Zero, false, .8f, 5);
        Check(Math.Abs(moving.Velocity.Y - 6) < .01f, "A matched-speed reception must retain the runner's momentum.");
        Console.WriteLine("Directional pass assistance and first-touch control checks passed.");
    }
}
