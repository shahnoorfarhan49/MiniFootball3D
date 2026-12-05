using System;

namespace MiniFootball
{
    public enum PassType { Ground, Through, Loft }

    // Distances in metres, time in seconds, speeds in m/s. Unity supplies gravity,
    // surface friction and damping once the ball has left the foot.
    public readonly struct BallDelivery
    {
        public readonly float Speed, Lift;
        BallDelivery(float speed, float lift) { Speed = speed; Lift = lift; }

        public static BallDelivery Pass(PassType type, float distance, float accuracy, float gravity)
        {
            distance = Math.Max(.2f, distance);
            accuracy = Math.Max(0, Math.Min(1, accuracy));
            if (type == PassType.Loft)
            {
                float flight = Math.Min(1.85f, .68f + distance * .034f);
                return new BallDelivery(Math.Min(24, distance / flight * 1.09f),
                    .5f * Math.Abs(gravity) * flight * 1.04f);
            }
            float pace = type == PassType.Through ? 7.8f + .73f * distance : 5.8f + .66f * distance;
            return new BallDelivery(Math.Min(22f, pace) * (.96f + .05f * accuracy), type == PassType.Through ? .34f : .16f);
        }

        // A bounded Magnus acceleration. A predominantly rolling ball couples less
        // sideways spin to its flight path after ground contact.
        public static float CurveAcceleration(float sideSpin, float horizontalSpeed, float heightAboveGrass)
        {
            float air = Math.Max(0, Math.Min(1, heightAboveGrass / .28f));
            return Math.Max(-8f, Math.Min(8f, sideSpin * horizontalSpeed * .0135f)) * (.18f + .82f * air);
        }
    }
}
