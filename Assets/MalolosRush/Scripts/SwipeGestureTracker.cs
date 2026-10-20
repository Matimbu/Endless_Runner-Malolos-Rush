using System;

namespace MalolosRush.Controls
{
    public enum SwipeDirection { None, Left, Right, Up, Down }

    /// <summary>
    /// Distance-only gesture state, independent of Unity and frame timing.
    /// A continuous drag cannot repeat its action without a deliberate return stroke.
    /// </summary>
    public sealed class SwipeGestureTracker
    {
        private bool active;
        private bool rearmed;
        private float anchorX, anchorY;
        private float peakX, peakY;
        private float turnX, turnY;
        private SwipeDirection lastDirection;

        public void Begin(float x, float y)
        {
            Reset();
            active = true;
            anchorX = peakX = turnX = x;
            anchorY = peakY = turnY = y;
        }

        public void Reset()
        {
            active = false;
            rearmed = false;
            lastDirection = SwipeDirection.None;
        }

        public SwipeDirection Move(float x, float y, float swipeDistance, float rearmDistance)
        {
            if (!active) return SwipeDirection.None;
            float threshold = Math.Max(1f, swipeDistance);
            float rearm = Math.Min(threshold * 0.9f, Math.Max(1f, rearmDistance));
            if (lastDirection == SwipeDirection.None)
            {
                SwipeDirection first = Direction(x - anchorX, y - anchorY, threshold);
                return first == SwipeDirection.None ? first : Fire(first, x, y);
            }

            int ux = lastDirection == SwipeDirection.Right ? 1 : lastDirection == SwipeDirection.Left ? -1 : 0;
            int uy = lastDirection == SwipeDirection.Up ? 1 : lastDirection == SwipeDirection.Down ? -1 : 0;
            float fromPeak = (x - peakX) * ux + (y - peakY) * uy;

            // An intentional opposite swipe is measured from the furthest point,
            // so re-arming does not add latency to a left-right or jump-slide pair.
            SwipeDirection opposite = Direction(x - peakX, y - peakY, threshold);
            if (IsOpposite(lastDirection, opposite)) return Fire(opposite, x, y);

            // A deliberate 90-degree stroke can also change action while held.
            float originX = rearmed ? anchorX : turnX;
            float originY = rearmed ? anchorY : turnY;
            SwipeDirection turn = Direction(x - originX, y - originY, threshold);
            if (IsPerpendicular(lastDirection, turn)) return Fire(turn, x, y);

            if (!rearmed && -fromPeak >= rearm)
            {
                rearmed = true;
                anchorX = x;
                anchorY = y;
            }

            if (rearmed)
            {
                SwipeDirection next = Direction(x - anchorX, y - anchorY, threshold);
                if (next == lastDirection) return Fire(next, x, y);
            }
            else
            {
                // Track the actual extreme: jitter or a pause cannot unlock a
                // long drag. Update the turn anchor by distance, not a cooldown.
                if (fromPeak > 0f) { peakX = x; peakY = y; }
                float forward = (x - turnX) * ux + (y - turnY) * uy;
                if (forward >= rearm) { turnX = x; turnY = y; }
            }
            return SwipeDirection.None;
        }

        private SwipeDirection Fire(SwipeDirection direction, float x, float y)
        {
            lastDirection = direction;
            rearmed = false;
            anchorX = peakX = turnX = x;
            anchorY = peakY = turnY = y;
            return direction;
        }

        private static SwipeDirection Direction(float dx, float dy, float threshold)
        {
            // Threshold the dominant axis; diagonal jitter must not lower it.
            if (Math.Abs(dx) > Math.Abs(dy))
                return Math.Abs(dx) < threshold ? SwipeDirection.None : dx > 0 ? SwipeDirection.Right : SwipeDirection.Left;
            return Math.Abs(dy) < threshold ? SwipeDirection.None : dy > 0 ? SwipeDirection.Up : SwipeDirection.Down;
        }

        private static bool IsOpposite(SwipeDirection a, SwipeDirection b)
        {
            return a == SwipeDirection.Left && b == SwipeDirection.Right
                || a == SwipeDirection.Right && b == SwipeDirection.Left
                || a == SwipeDirection.Up && b == SwipeDirection.Down
                || a == SwipeDirection.Down && b == SwipeDirection.Up;
        }

        private static bool IsPerpendicular(SwipeDirection a, SwipeDirection b)
        {
            if (b == SwipeDirection.None) return false;
            bool horizontalA = a == SwipeDirection.Left || a == SwipeDirection.Right;
            bool horizontalB = b == SwipeDirection.Left || b == SwipeDirection.Right;
            return horizontalA != horizontalB;
        }
    }
}
