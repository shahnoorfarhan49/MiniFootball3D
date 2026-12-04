using MiniFootball;

internal static class BindingChecks
{
    internal static void Run()
    {
        static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
        int[] map = { 10, 12, 25 };
        Check(ControlMapping.Assign(map, 0, 25) == 2 && map.SequenceEqual(new[] { 25, 12, 10 }), "An occupied binding should swap actions.");
        Check(ControlMapping.Assign(map, 2, 17) == -1 && map.SequenceEqual(new[] { 25, 12, 17 }), "A free binding should change only its action.");
        Check(ControlMapping.Assign(map, 0, 25) == -1 && map.SequenceEqual(new[] { 25, 12, 17 }), "Reassigning the same binding should keep it.");
        Check(ControlMapping.IsValid(map, i => i > 0), "A saved unique binding set should be usable.");
        Check(!ControlMapping.IsValid(new[] { 2, 4, 2 }, i => i > 0), "Duplicated saved bindings should fall back to defaults.");
        Check(!ControlMapping.IsValid(new[] { 2, -1, 4 }, i => i > 0), "An unknown saved binding should fall back to defaults.");
        Check(ControlMapping.StickMagnitude(0f, 0) == 0 && ControlMapping.StickMagnitude(.14f, 15) == 0, "A resting stick should give no input.");
        Check(Math.Abs(ControlMapping.StickMagnitude(.575f, 15) - .5f) < .001f, "Stick travel outside the deadzone should be continuous.");
        Check(ControlMapping.StickMagnitude(1.38f, 35) == 1 && ControlMapping.StickMagnitude(1, 0) == 1, "Full stick travel should give full speed.");
        for (int deadzone = 0; deadzone <= 35; deadzone += 5)
        {
            float edge = deadzone * .01f;
            Check(ControlMapping.StickMagnitude(edge, deadzone) == 0, "The radial deadzone edge must stay still.");
            float previous = 0;
            for (int step = 1; step <= 100; step++)
            {
                float input = edge + (1 - edge) * step / 100;
                float output = ControlMapping.StickMagnitude(input, deadzone);
                Check(output > previous && Math.Abs(output - step / 100f) < .0001,
                    "Every deadzone setting must preserve the full analog range.");
                previous = output;
            }
        }
        Console.WriteLine("Control checks passed for rebinding, conflict swaps, corrupted profiles and radial deadzone response.");
    }
}
