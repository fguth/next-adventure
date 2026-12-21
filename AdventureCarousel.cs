using System;

namespace AdventureGuide
{
    internal sealed class AdventureCarousel
    {
        internal const int Capacity = 3;
        private int _wheel;
        internal int Count { get; private set; }
        internal int Selected { get; private set; } = -1;
        internal int First { get; private set; }
        internal bool CanGoBack => Selected > 0;
        internal bool CanGoForward => Selected < Count - 1;

        internal void Reset()
        {
            ResetWheel();
            Refresh(0, -1);
        }

        internal void ResetWheel() => _wheel = 0;

        internal bool Scroll(int delta)
        {
            if (delta == 0) return false;
            // Accumulate high-resolution deltas and stop at either end.
            if (Math.Sign(delta) != Math.Sign(_wheel)) ResetWheel();
            _wheel += delta;
            if (Math.Abs(_wheel) < 120) return false;
            _wheel %= 120;
            int previous = Selected;
            Step(-Math.Sign(delta));
            return Selected != previous;
        }

        internal void Refresh(int count, int restoredIndex)
        {
            Count = count;
            if (restoredIndex >= 0 && restoredIndex < Count) Select(restoredIndex);
            else
            {
                First = ClampFirst(First);
                Selected = IndexAt(0);
            }
        }

        private int ClampFirst(int first) => Math.Max(0, Math.Min(first, Count - Capacity));

        internal int IndexAt(int slot) =>
            slot >= 0 && slot < Capacity && First + slot < Count ? First + slot : -1;

        internal void Select(int absoluteIndex)
        {
            // A click can land on an outgoing cover before the row settles.
            // The card validates the press and release against its bound ID.
            if (absoluteIndex < 0 || absoluteIndex >= Count) return;
            Selected = absoluteIndex;
            First = ClampFirst(Selected - Capacity / 2);
        }

        internal void Step(int direction)
        {
            if (direction != 0) Select(Selected + Math.Sign(direction));
        }
    }

    // Distribute one cover's extra width along the row. The gutters stay
    // constant while the outgoing and incoming covers trade focus.
    internal sealed class AdventureMotion
    {
        internal const int Width = 234, Height = 351, FocusWidth = 288, FocusHeight = 432;
        internal const int Gap = 16;
        internal const int Rail = (Width + Gap) * (AdventureCarousel.Capacity - 1) + FocusWidth;
        // When focus is outside the viewport during a wheel burst, a
        // sliver can appear on both sides of three full-size covers.
        internal const int MaxVisible = AdventureCarousel.Capacity + 2;
        internal const int DurationMs = 205;
        private const int Extra = FocusWidth - Width;
        private float[] _from = Array.Empty<float>();
        private float[] _weight = Array.Empty<float>();
        private float[] _center = Array.Empty<float>();
        private double _start, _end, _velocity, _slope, _duration;
        private int _selected, _count;
        public double Left { get; private set; }
        public float Weight(int index) => _weight[index];
        public float CenterX(int index) => _center[index];
        public float HalfWidth(int index) => (Width + _weight[index] * Extra) / 2;
        public float HalfHeight(int index) => HalfWidth(index) * 1.5f;
        public bool Targets(AdventureCarousel carousel) =>
            _count == carousel.Count && _selected == carousel.Selected && _end == carousel.First;

        // A rapidly retargeted slide may still have some of its extra
        // width on an outgoing card. Clip by actual edges, not slot number.
        internal void VisibleRange(int count, out int first, out int end)
        {
            first = Math.Max(0, (int)Math.Floor(Left) - 1);
            while (first < count && CenterX(first) + HalfWidth(first) <= 0) first++;
            end = first;
            while (end < count && CenterX(end) - HalfWidth(end) < Rail) end++;
        }

        internal int Hit(int count, float x, float y)
        {
            if (x < 0 || x >= Rail || y < 0 || y >= FocusHeight) return -1;
            VisibleRange(count, out int first, out int end);
            for (int i = first; i < end; i++)
                if (Math.Abs(x - CenterX(i)) <= HalfWidth(i) &&
                    Math.Abs(y - FocusHeight / 2f) <= HalfHeight(i)) return i;
            return -1;
        }

        internal void Target(AdventureCarousel carousel, bool animate)
        {
            // Live rotations can extend the row even when focus hasn't moved.
            // Keep the painted weights and start newly added covers at normal size.
            bool grew = carousel.Count > _count;
            if (carousel.Count > _weight.Length)
            {
                int capacity = Math.Max(carousel.Count, _weight.Length * 2);
                Array.Resize(ref _from, capacity);
                Array.Resize(ref _weight, capacity);
                Array.Resize(ref _center, capacity);
            }
            if (grew) Array.Clear(_weight, _count, carousel.Count - _count);
            _count = carousel.Count;
            _start = Left;
            _end = carousel.First;
            _selected = carousel.Selected;
            Array.Copy(_weight, _from, _count);
            double travel = _end - _start;
            // Begin on the first frame and carry speed through repeated
            // steps. Shorten a reversal when there's little left to undo.
            _duration = travel == 0 ? 145 : Math.Min(350, 115 + (DurationMs - 115) * Math.Abs(travel));
            _slope = travel == 0 ? .7 : travel * _velocity > 0
                ? Math.Min(2, _velocity * _duration / travel) : .32;
            if (!animate) Advance(_duration);
            else if (grew) Advance(0); // Arrange can run before the next update.
        }

        internal bool Advance(double milliseconds)
        {
            double t = Math.Min(1, milliseconds / _duration);
            // Keep the start and end velocities of the Hermite curve. Spread
            // some of the peak speed across the first and last thirds so the
            // shorter slide doesn't introduce a jump in the middle.
            double shoulder = _end == _start ? 0 : Math.Min(1.25, 2 - _slope);
            double u = t * (1 - t);
            double blend = t * t * (3 - 2 * t) + _slope * u * (1 - t) + shoulder * u * u * (1 - 2 * t);
            double speed = (1 - t) * (6 * t + _slope * (1 - 3 * t)) + 2 * shoulder * u * (1 - 5 * u);
            _velocity = (_end - _start) * speed / _duration;
            Left = t == 1 ? _end : _start + (_end - _start) * blend;
            double x = -Left * (Width + Gap);
            for (int i = 0; i < _count; i++)
            {
                _weight[i] = (float)(_from[i] * (1 - blend) + (i == _selected ? blend : 0));
                _center[i] = (float)(x + HalfWidth(i));
                x += 2 * HalfWidth(i) + Gap;
            }
            return t < 1;
        }
    }
}
