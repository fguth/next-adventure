using System;

namespace Quoxdoo.UI
{
    internal sealed class ToolbarVisibility
    {
        // GW2 sets the map bit before fading the menu out, but only clears
        // it after fading back in. Keep the visual lead separate from input.
        private const float LeadMs = 30f;
        private const float FadeMs = 530f;
        private const float ConfirmMs = 750f;
        private float _hud, _mapTime, _opacity;
        private bool _onMap, _keyDown, _closing;

        internal float Update(float ms, bool shown, bool mapOpen, bool closeKeyDown)
        {
            bool close = closeKeyDown && !_keyDown;
            _keyDown = closeKeyDown;
            if (!shown)
            {
                // A waypoint can take us straight from the map to loading.
                // Fade only what was visible, never flash the toolbar back on.
                _onMap = _closing = false;
                _hud = Math.Max(0f, _opacity - ms / 220f);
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
