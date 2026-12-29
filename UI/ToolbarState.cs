using System;

namespace Quoxdoo.UI
{
    // Each package has its own assembly. All instances follow the same Blish
    // pointer and frame clock, without registering or retaining sibling icons.
    internal sealed class ToolbarState
    {
        internal const int Cell = 30;
        private readonly ToolbarVisibility _visibility = new ToolbarVisibility();
        private float _area, _alertHoverMs;
        private bool _held, _pending;

        internal bool Interactive { get; private set; }
        internal bool Highlighted { get; private set; }
        internal bool Pressed { get; private set; }
        internal float Opacity { get; private set; }
        internal float EdgeOpacity { get; private set; }
        internal int Tint { get; private set; }
        internal bool AlertInspected => _alertHoverMs >= 500;
        internal void ResetAlertHover() => _alertHoverMs = 0;

        internal static string Heading(string name, string shortcut) =>
            string.IsNullOrWhiteSpace(shortcut) ? name : $"{name} [{shortcut}]";

        internal static bool InToolbar(int x, int y, int menuRight, bool onCornerIcon) =>
            x >= 0 && (uint)y < Cell && (x < menuRight || onCornerIcon);

        internal void Press()
        {
            // Keep one frame of feedback even if release precedes the next update.
            _held = _pending = Interactive;
        }

        internal void Release() => _held = false;
        internal void Cancel()
        {
            _held = _pending = Pressed = Highlighted = false;
            _alertHoverMs = 0;
        }

        // Blish can run several updates between draws. A short tap is only
        // visible once the renderer has submitted the pressed icon.
        internal void MarkPainted()
        {
            if (Pressed) _pending = false;
        }

        internal void Update(float ms, bool shown, bool inArea, bool over, bool unread, bool focused = true,
            bool mapOpen = false, bool closeKeyDown = false, double tickAgeMs = 0)
        {
            float visibility = _visibility.Update(ms, shown, mapOpen, closeKeyDown, tickAgeMs);
            Interactive = _visibility.Interactive && visibility > 0;
            if (!Interactive || !over) Cancel();
            Pressed = _held || _pending;
            Highlighted = Interactive && over && !Pressed;
            // Don't acknowledge a pass across the row or a single stalled frame.
            _alertHoverMs = unread && Highlighted && focused ? _alertHoverMs + Math.Min(ms, 100f) : 0;

            // Warm all slots together. Direct hover snaps to the larger native
            // size, and returning to an adjacent slot keeps this one lit.
            if (unread || (Interactive && over)) _area = 1f;
            else if (Interactive && inArea) _area = Math.Min(1f, _area + ms / 180f);
            else if (!mapOpen) _area = Math.Max(0f, _area - ms / 450f);
            if (visibility == 0) _area = 0;
            const float idle = ToolbarVisibility.IdleOpacity;
            float strength = idle + (1f - idle) * _area;
            Tint = Pressed ? 215 : ToolbarVisibility.MenuTint(strength);
            EdgeOpacity = visibility * ToolbarVisibility.EdgeOpacity(strength);
            Opacity = visibility * strength;
        }
    }
}
