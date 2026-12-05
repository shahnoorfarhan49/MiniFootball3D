using System;

namespace MiniFootball
{
    internal static class ControlMapping
    {
        internal static bool IsValid<T>(T[] bindings, Predicate<T> supported)
        {
            for (int i = 0; i < bindings.Length; i++)
                if (!supported(bindings[i]) || Array.IndexOf(bindings, bindings[i]) != i) return false;
            return true;
        }

        // Preserve a binding for both actions when the new key or button is already in use.
        internal static int Assign<T>(T[] bindings, int action, T input)
        {
            int other = Array.IndexOf(bindings, input);
            if (other >= 0) bindings[other] = bindings[action];
            bindings[action] = input;
            return other == action ? -1 : other;
        }

        internal static float StickMagnitude(float rawMagnitude, int deadzonePercent)
        {
            float dead = deadzonePercent * .01f;
            return rawMagnitude <= dead ? 0f : Math.Min(1f, (rawMagnitude - dead) / (1f - dead));
        }
    }
}
