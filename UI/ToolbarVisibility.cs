using System;

namespace Quoxdoo.UI
{
    internal sealed class ToolbarVisibility
    {
        // Blish is composited over the game in linear light on HDR displays.
        // Let more scenery through while keeping the ivory bright on dark rock.
        internal const float IdleOpacity = .36f;
        private const int IdleTint = 205;
        private static float MenuProgress(float strength) =>
            Math.Max(0, Math.Min(1, (strength - IdleOpacity) / (1 - IdleOpacity)));

        // The rim overlaps the face at antialiased edges. Keep that second
        // pass translucent too, or fine details turn gray against bright sky.
        internal static float EdgeOpacity(float strength) => .54f * (1 - MenuProgress(strength));

        internal static int MenuTint(float strength)
        {
            return IdleTint + (int)Math.Round((255 - IdleTint) * MenuProgress(strength));
        }

        // Three slots span 100 logical units, including the seasonal slots.
        internal static int Boundary(int index) => (100 * index + 1) / 3;

        // IsInGame allows half a second without a Mumble tick. Allow a short
        // hitch, then fade against the age of the last tick, even at low FPS.
        private const double GraceMs = 100;
        private const double StaleFadeMs = 65;
        internal bool Interactive { get; private set; }

        // GW2 sets the map bit before fading the menu out, but only clears
        // it after fading back in. Keep the visual lead separate from input.
        private const float LeadMs = 30f;
        private const float FadeMs = 530f;
        private const float ConfirmMs = 750f;
        private float _hud, _mapTime, _opacity;
        private bool _onMap, _keyDown, _closing;

        internal float Update(float ms, bool shown, bool mapOpen, bool closeKeyDown, double tickAgeMs)
        {
            bool close = closeKeyDown && !_keyDown;
            _keyDown = closeKeyDown;
            bool stale = tickAgeMs > GraceMs;
            Interactive = shown && !stale && !mapOpen;
            if (!shown || stale)
            {
                // Hide immediately on a definite HUD-off signal. A stalled
                // feed can only dim the row, even halfway through a map fade.
                _onMap = _closing = false;
                float limit = shown ? (float)Math.Max(0, 1 - (tickAgeMs - GraceMs) / StaleFadeMs) : 0f;
                _hud = Math.Min(_opacity, limit);
                return _opacity = _hud;
            }

            _hud = Math.Min(1f, _hud + ms / 350f);
            if (!mapOpen)
            {
                // A close without a keypress (e.g. a map button) is already
                // complete when reported. Don't start a second, late fade.
                _onMap = _closing = false;
                return _opacity = _hud;
            }

            if (!_onMap)
            {
                _onMap = true;
                _mapTime = _opacity > 0f ? 0 : LeadMs + FadeMs;
            }
            else if (close && !_closing)
            {
                // Mirror the curve if the player reverses a transition.
                _mapTime = Math.Max(0f, LeadMs * 2 + FadeMs - _mapTime);
                _closing = true;
            }

            _mapTime += ms;
            if (_closing && _mapTime > ConfirmMs)
            {
                // Another UI element may have consumed Escape.
                _closing = false;
                _mapTime = LeadMs;
            }
            float progress = Math.Min(1f, Math.Max(0f, (_mapTime - LeadMs) / FadeMs));
            float visible = _closing ? progress : 1f - progress;
            return _opacity = _hud * visible * (.55f + .45f * visible);
        }
    }
}
