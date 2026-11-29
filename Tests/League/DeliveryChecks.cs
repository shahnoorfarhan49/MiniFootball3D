using MiniFootball;

internal static class DeliveryChecks
{
    public static void Run()
    {
        void Check(bool test, string description)
        {
            if (!test) throw new InvalidOperationException(description);
        }
        var shortPass = BallDelivery.Pass(PassType.Ground, 9, .8f, -9.81f);
        var through = BallDelivery.Pass(PassType.Through, 9, .8f, -9.81f);
        var loft = BallDelivery.Pass(PassType.Loft, 9, .8f, -9.81f);
        Check(through.Speed > shortPass.Speed && loft.Lift > 4 && shortPass.Lift < .4f, "Pass trajectories must differ.");
        Check(BallDelivery.Pass(PassType.Loft, 40, .8f, -9.81f).Speed <= 24, "Long deliveries must stay within launch limits.");
        float curve = BallDelivery.CurveAcceleration(24, 18, 1);
        Check(curve > 0 && curve == -BallDelivery.CurveAcceleration(-24, 18, 1), "Both finesse directions must bend.");
        Check(BallDelivery.CurveAcceleration(24, 18, 0) < curve && BallDelivery.CurveAcceleration(0, 18, 1) == 0, "Surface and spin must govern curvature.");

        var stats = new MatchNumbers();
        stats.Hold(0, 3); stats.Hold(1, 1);
        Check(stats.Possession(0) == 75 && stats.Possession(1) == 25, "Controlled time must determine possession.");
        stats.Pass(0, 42); stats.Gain(0, 43); stats.Gain(0, 43);
        stats.Pass(0, 42); stats.Touch(1); stats.Gain(0, 43);
        stats.Pass(0, 42); stats.Gain(0, 42);
        stats.Pass(0, 42); stats.Loose(); stats.Gain(0, 43);
        stats.Shot(1);
        Check(stats.Passes(0) == 4 && stats.Completions(0) == 1 && stats.Shots(1) == 1, "Count only completed passes and released shots.");
        Console.WriteLine("Delivery, spin and match statistics checks passed.");
    }
}
