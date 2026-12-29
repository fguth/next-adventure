using System;
using Blish_HUD;
using Blish_HUD.Content;
using Blish_HUD.Controls;
using Blish_HUD.Input;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Quoxdoo.UI
{
    // Let Blish own the menu, mouse events, tooltips, sounds and dynamic HUD.
    internal sealed class ToolbarIcon : CornerIcon
    {
        private const int Cell = ToolbarState.Cell;
        // Horizontal strips from Art/toolbar.mjs. Use a native-size cell when
        // possible and downsample the next larger cell at intermediate scales.
        private static readonly int[] Sides = { 24, 27, 30, 33, 36, 45, 48, 60, 72, 90 };
        private readonly ToolbarState _state = new ToolbarState();
        private readonly ToolbarTooltip _tip;
        private readonly Action _refreshHover;
        private int _hostLeft, _placedLeft = -1, _slotWidth = Cell, _lastChildCount;
        internal AsyncTexture2D AlertIcon { get; set; }
        internal bool HasUnreadAlert { get; set; }
        internal bool AlertInspected => _state.AlertInspected;
        internal void ResetAlertHover() => _state.ResetAlertHover();

        internal ToolbarIcon(AsyncTexture2D icon, AsyncTexture2D hover, string name, bool secondaryClick = false)
            : base(icon, hover, name)
        {
            SpriteBatchParameters = new SpriteBatchParameters(transformMatrix: Matrix.Identity);
            Tooltip = new Tooltip();
            _tip = new ToolbarTooltip { Parent = Tooltip };
            SetTooltip(null);
            // Blish 1.3.0 has no stationary-pointer refresh. Older hosts
            // pick up the restored tooltip on the next real mouse movement.
            _refreshHover = (Action)Delegate.CreateDelegate(typeof(Action), GameService.Input.Mouse,
                "RecalculateActiveControl", ignoreCase: false, throwOnBindFailure: false);
            // Put our wider slots at the end so they never move a third-party icon.
            Priority = int.MinValue;
            LeftMouseButtonPressed += (s, e) => Press();
            LeftMouseButtonReleased += (s, e) => _state.Release();
            MouseLeft += (s, e) => _state.Cancel();
            if (secondaryClick)
            {
                RightMouseButtonPressed += (s, e) => Press();
                RightMouseButtonReleased += (s, e) => _state.Release();
            }
        }

        internal void SetTooltip(string shortcut, string details = null) =>
            _tip.SetText(ToolbarState.Heading(IconName, shortcut), details);

        protected override void DisposeControl()
        {
            Tooltip?.Dispose();
            base.DisposeControl();
        }

        private void Press()
        {
            if (Enabled && (uint)RelativeMousePosition.Y < Cell) _state.Press();
        }

        protected override CaptureType CapturesInput() =>
            _state?.Interactive == true ? base.CapturesInput() : CaptureType.None;

        public override void RecalculateLayout()
        {
            base.RecalculateLayout();
            _size.X = _slotWidth;
        }

        private void AlignSlot()
        {
            // Blish reassigns every Left in 30-unit steps on load, unload and
            // festival changes. Only translate a fresh assignment, never add
            // to a previously adjusted position.
            var children = Parent?.Children;
            if (children == null || (Left == _placedLeft && children.Count == _lastChildCount)) return;
            _lastChildCount = children.Count;
            if (Left != _placedLeft) _hostLeft = Left;
            int start = GameService.Overlay.BlishMenuIcon?.Right ?? _hostLeft;
            foreach (var child in children)
            {
                if (!(child is CornerIcon icon)) continue;
                if (icon.Priority != int.MinValue)
                    start = Math.Max(start, icon.Right);
                // Each module compiles its own ToolbarIcon type. Fall back to
                // the original layout if another add-on shares our priority.
                else if (icon.GetType().FullName != typeof(ToolbarIcon).FullName)
                {
                    Left = _placedLeft = _hostLeft;
                    Width = _slotWidth = Cell;
                    return;
                }
            }
            if (start > _hostLeft) return;
            int index = (_hostLeft - start) / Cell;
            int offset = ToolbarVisibility.Boundary(index);
            _slotWidth = ToolbarVisibility.Boundary(index + 1) - offset;
            Left = _placedLeft = start + offset;
            Width = _slotWidth;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            base.DoUpdate(gameTime);
            AlignSlot();
            var mouse = GameService.Input.Mouse;
            var p = mouse.Position;
            // The golem follows the native menu, including seasonal slots.
            // ActiveControl covers any Blish module beyond it, in logical units.
            bool inArea = mouse.CursorIsVisible && ToolbarState.InToolbar(p.X, p.Y,
                GameService.Overlay.BlishMenuIcon?.Right ?? Left, mouse.ActiveControl is CornerIcon);
            bool over = mouse.CursorIsVisible && Enabled && MouseOver && (uint)RelativeMousePosition.Y < Cell;

            // DynamicHide is true when Blish wants this control shown. Mumble
            // stops ticking on loading screens. Arc can also identify cutscenes
            // where Mumble is still active, when the optional bridge is present.
            var arc = GameService.ArcDpsV2;
            bool shown = DynamicHide && !GameService.Overlay.InterfaceHidden &&
                GameService.GameIntegration.Gw2Instance.IsInGame && GameService.Gw2Mumble.IsAvailable &&
                (arc == null || !arc.Running || arc.HudIsActive);
            bool focused = GameService.GameIntegration.Gw2Instance.Gw2HasFocus;
            var keyboard = GameService.Input.Keyboard;
            bool closeKeyDown = focused && keyboard.ActiveModifiers == 0 && !keyboard.TextFieldIsActive() &&
                (keyboard.State.IsKeyDown(Keys.M) || keyboard.State.IsKeyDown(Keys.Escape));
            bool wasInteractive = _state.Interactive;
            _state.Update((float)gameTime.ElapsedGameTime.TotalMilliseconds, shown, inArea, over,
                HasUnreadAlert, focused, GameService.Gw2Mumble.UI.IsMapOpen, closeKeyDown,
                GameService.Gw2Mumble.TimeSinceTick.TotalMilliseconds);
            if (!_state.Interactive)
            {
                if (mouse.ActiveControl == this) mouse.UnsetActiveControl();
                // Opening the map under a stationary pointer never fires MouseLeft.
                if (_mouseOver)
                {
                    _mouseOver = false;
                    OnMouseLeft(new MouseEventArgs(MouseEventType.MouseLeft));
                }
            }
            else if (!wasInteractive && mouse.CursorIsVisible && AbsoluteBounds.Contains(p))
                _refreshHover?.Invoke();
        }

        private static Rectangle Source(int pixels)
        {
            int x = 0, i = 0;
            while (i + 1 < Sides.Length && Sides[i] < pixels)
                x += Sides[i++];
            return new Rectangle(x, 0, Sides[i], Sides[i]);
        }

        protected override void Paint(SpriteBatch batch, Rectangle bounds)
        {
            if (_state.Opacity <= 0) return;
            float scale = GameService.Graphics.UIScaleMultiplier;
            var texture = _state.Highlighted ? HoverIcon : Icon;
            // Snap the center independently of the width to avoid accumulating
            // rounding error across the row. DrawOnCtrl adds the logical origin.
            var origin = AbsoluteBounds.Location;
            int size = (int)Math.Round(Cell * scale);
            int x = (int)Math.Round((origin.X + Width * .5) * scale - size * .5);
            var dest = new Rectangle(x - origin.X, (int)Math.Floor(origin.Y * scale) - origin.Y, size, size);
            var tint = new Color(_state.Tint, _state.Tint, _state.Tint);
            if (texture != null && texture.HasTexture && texture.Texture != ContentService.Textures.Error)
            {
                var source = Source(dest.Width);
                if (_state.EdgeOpacity > 0 && texture.Texture.Height == 2 * Sides[Sides.Length - 1])
                {
                    var edge = source;
                    edge.Y = texture.Texture.Height / 2;
                    batch.DrawOnCtrl(this, texture.Texture, dest, edge, Color.White * _state.EdgeOpacity);
                }
                batch.DrawOnCtrl(this, texture.Texture, dest, source, tint * _state.Opacity);
                _state.MarkPainted();
            }

            if (HasUnreadAlert && AlertIcon?.HasTexture == true && AlertIcon.Texture != ContentService.Textures.Error)
            {
                // The native alert sits off the lower right, fixed as the glyph grows.
                int side = (int)Math.Round(17 * scale);
                var badge = new Rectangle(dest.X + (int)Math.Round(16 * scale),
                    dest.Y + (int)Math.Round(19 * scale), side, side);
                batch.DrawOnCtrl(this, AlertIcon.Texture, badge, AlertIcon.Texture.Bounds, Color.White * _state.Opacity);
            }

            if (_state.Interactive && !string.IsNullOrEmpty(LoadingMessage))
                LoadingSpinnerUtil.DrawLoadingSpinner(this, batch,
                    PixelText.Rect(this, new Rectangle(0, Cell, Cell, Cell), scale));
        }
    }
}
