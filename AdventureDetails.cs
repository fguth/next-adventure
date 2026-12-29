using System;

namespace AdventureGuide
{
    // The text and link change together at the dimmest point of the slide.
    // Changing direction mid-transition reuses the current opacity.
    internal sealed class AdventureDetails
    {
        private const double FadeOutMs = 68, FadeInMs = 120;
        private string _target;
        private string _pressedMap;
        private double _level = 1;

        internal string Displayed { get; private set; }
        internal bool Moving => Displayed != _target || _level < 1;
        internal float Opacity => (float)(_level * _level * (3 - 2 * _level));
        internal bool Ready => Displayed != null && Displayed == _target && _level >= .35;

        // A mouse press spanning a carousel change cannot open another route.
        internal void PressMap() => _pressedMap = Ready ? Displayed : null;

        internal bool ReleaseMap()
        {
            bool same = Ready && _pressedMap == Displayed;
            _pressedMap = null;
            return same;
        }

        internal void Select(string id)
        {
            if (_target != id) _pressedMap = null;
            _target = id;
            if (id == null || Displayed == null)
            {
                Displayed = id;
                _level = 1;
            }
        }

        // Return true once, when the new content should replace the old.
        internal bool Advance(double milliseconds)
        {
            bool swap = Displayed != _target;
            if (swap)
            {
                double remaining = _level * FadeOutMs;
                if (milliseconds < remaining)
                {
                    _level -= milliseconds / FadeOutMs;
                    return false;
                }
                milliseconds -= remaining;
                Displayed = _target;
                _level = 0;
            }
            _level = Math.Min(1, _level + milliseconds / FadeInMs);
            return swap;
        }
    }
}
