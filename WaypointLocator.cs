using System;
using System.Diagnostics;
using Blish_HUD;
using Blish_HUD.Controls;
using Blish_HUD.Input;
using Blish_HUD.Settings;
using Gw2Sharp.Models;
using Gw2Sharp.Mumble.Models;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Output = Blish_HUD.Controls.Intern.Keyboard;
using Vk = Blish_HUD.Controls.Extern.VirtualKeyShort;

namespace AdventureGuide
{
    // A single click-through pointer on the native world map.
    internal sealed class WaypointLocator : Control
    {
        private readonly SettingEntry<KeyBinding> _mapKey;
        private readonly SettingEntry<bool> _centerMap;
        private MapCamera _camera;
        private bool _startCamera;
        private readonly Texture2D _marks;
        private long _appeared;
        private float _pointerScale;
        private readonly Stopwatch _clock = new Stopwatch();
        private readonly Vk[] _held = new Vk[4];
        private int _heldCount, _startMap;
        private IntPtr _game;
        private Waypoint _waypoint;
        private string _prompt;
        private bool _opened, _prompted, _reported;
        private MapTarget _target;

        internal WaypointLocator(SettingEntry<KeyBinding> mapKey, AdventureArt art, SettingEntry<bool> centerMap)
        {
            _mapKey = mapKey;
            _centerMap = centerMap;
            _marks = art.Get("locator.png");
            SpriteBatchParameters = new SpriteBatchParameters(transformMatrix: Matrix.Identity);
            Visible = false;
            ZIndex = Screen.TOOLTIP_BASEZINDEX - 1;
            Parent = GameService.Graphics.SpriteScreen;
        }

        protected override CaptureType CapturesInput() => CaptureType.None;

        private static bool InTyria()
        {
            var map = GameService.Gw2Mumble.CurrentMap;
            return !map.IsCompetitiveMode && (map.Type == MapType.Public || map.Type == MapType.Instance ||
                map.Type == MapType.PublicMini || map.Type == MapType.Tutorial);
        }

        internal bool Locate(Activity activity)
        {
            Cancel();
            var client = GameService.GameIntegration.Gw2Instance;
            var link = GameService.Gw2Mumble;
            var waypoint = AdventureWaypoints.For(activity);
            if (waypoint == null || _marks == null || !client.IsInGame || !link.IsAvailable ||
                link.TimeSinceTick.TotalSeconds >= 1 || !InTyria()) return false;

            _game = client.Gw2WindowHandle;
            _startMap = link.CurrentMap.Id;
            _waypoint = waypoint;
            _prompt = "Open the world map to find " + waypoint.Name + ".";
            _prompted = _reported = false;
            _opened = link.UI.IsMapOpen;
            _clock.Restart();
            bool requested = _opened || TryOpenMap();
            _startCamera = requested && _centerMap.Value;
            if (!requested) Prompt();
            return true;
        }

        private bool SameGame => _game != IntPtr.Zero && GameService.GameIntegration.Gw2Instance.Gw2IsRunning &&
            GameService.GameIntegration.Gw2Instance.Gw2WindowHandle == _game;

        private bool TryOpenMap()
        {
            var keys = GameService.Input.Keyboard;
            var binding = _mapKey.Value;
            var key = binding.PrimaryKey;
            var modifiers = binding.ModifierKeys;
            if (!SameGame || !GameService.GameIntegration.Gw2Instance.Gw2HasFocus ||
                !GameService.Gw2Mumble.Info.IsGameFocused || GameService.Gw2Mumble.UI.IsMapOpen ||
                GameService.Overlay.InterfaceHidden || GameService.Input.Mouse.CameraDragging ||
                keys.TextFieldIsActive() || keys.ActiveModifiers != 0 || keys.State.IsKeyDown(key) ||
                keys.State.IsKeyDown(Keys.Escape) || keys.State.IsKeyDown(Keys.LeftWindows) ||
                keys.State.IsKeyDown(Keys.RightWindows)) return false;

            // An unbound key or an unsupported shortcut leaves the marker armed for
            // a manual map open. Never guess a different key or retry a toggle.
            if (!((key >= Keys.A && key <= Keys.Z) || (key >= Keys.D0 && key <= Keys.D9) ||
                (key >= Keys.F1 && key <= Keys.F12)) ||
                (modifiers & ~(ModifierKeys.Alt | ModifierKeys.Ctrl | ModifierKeys.Shift)) != 0 ||
                (key == Keys.F4 && (modifiers & ModifierKeys.Alt) != 0)) return false;
            if ((modifiers & ModifierKeys.Ctrl) != 0) Press(Vk.CONTROL);
            if ((modifiers & ModifierKeys.Alt) != 0) Press(Vk.MENU);
            if ((modifiers & ModifierKeys.Shift) != 0) Press(Vk.SHIFT);
            Press((Vk)key);
            return _heldCount > 0;
        }

        private void Press(Vk key)
        {
            if (!SameGame) return;
            _held[_heldCount++] = key;
            Output.Press(key);
        }

        private void Release()
        {
            while (_heldCount > 0)
            {
                var key = _held[--_heldCount];
                if (SameGame) Output.Release(key);
            }
        }

        private void Prompt()
        {
            _prompted = true;
            ScreenNotification.ShowNotification(_prompt, ScreenNotification.NotificationType.Info, duration: 4);
        }

        internal void Cancel()
        {
            StopCamera();
            Release();
            _clock.Reset();
            _waypoint = null;
            Visible = false;
        }

        private void StopCamera()
        {
            _startCamera = false;
            _camera?.Cancel();
            _camera = null;
        }

        internal void Tick()
        {
            if (_waypoint == null) return;
            var link = GameService.Gw2Mumble;
            var ui = link.UI;
            var client = GameService.GameIntegration.Gw2Instance;
            long elapsed = _clock.ElapsedMilliseconds;
            if (!SameGame || !client.IsInGame || !link.IsAvailable || link.TimeSinceTick.TotalSeconds >= 1 ||
                link.CurrentMap.Id != _startMap || !InTyria() || GameService.Input.Keyboard.State.IsKeyDown(Keys.Escape))
            {
                Cancel();
                return;
            }

            // Let a full game frame see the shortcut, including at low frame rates.
            if (elapsed >= 65 || ui.IsMapOpen || !client.Gw2HasFocus) Release();
            if (!client.Gw2HasFocus || !_centerMap.Value) StopCamera();
            if (!ui.IsMapOpen)
            {
                if (_opened || elapsed >= 30000) Cancel();
                else if (!_prompted && elapsed > 1200)
                {
                    StopCamera();
                    Prompt();
                }
                return;
            }
            _opened = true;
            var graphics = GameService.Graphics;
            Size = graphics.SpriteScreen.Size;
            float gameRatio = ui.UISize switch
            {
                UiSize.Small => .810f, UiSize.Normal => .897f, UiSize.Larger => 1.103f, _ => 1f
            };
            double ratio = gameRatio / graphics.GetScaleRatio(ui.UISize);
            double density = graphics.UIScaleMultiplier * ratio / .897;
            var target = MapTarget.Project(_waypoint, ui.MapCenter.X, ui.MapCenter.Y, ui.MapScale, ratio, Width, Height);
            if (_startCamera && elapsed >= 1800) StopCamera();
            if (_startCamera && target.HasValue)
            {
                _startCamera = false;
                _camera = new MapCamera(_game, _waypoint, density, elapsed);
            }
            if (_camera != null && !_camera.Tick(density)) _camera = null;

            // Do not send a guide flying across the map as GW2 zooms. Wait
            // until the player has control, then ease in at the actual POI.
            bool show = _camera == null && target.HasValue && !GameService.Overlay.InterfaceHidden;
            if (show)
            {
                _target = target.Value.Pointer(ratio);
                _pointerScale = (float)ratio * (_target.Offscreen ? .86f : 1f);
                if (!Visible) _appeared = elapsed;
            }
            Visible = show;
        }

        protected override void Paint(SpriteBatch batch, Rectangle bounds)
        {
            if (_waypoint == null || _camera != null || !GameService.Gw2Mumble.UI.IsMapOpen) return;
            float ui = GameService.Graphics.UIScaleMultiplier;
            float t = Math.Min(1, Math.Max(0, (_clock.ElapsedMilliseconds - _appeared) / 110f));
            var at = new Vector2((float)Math.Round(_target.X * ui), (float)Math.Round(_target.Y * ui));
            batch.Draw(_marks, at, new Rectangle(0, 0, 72, 48), Color.White * (t * t * (3 - 2 * t)),
                (float)_target.Angle, new Vector2(36, 24), ui * _pointerScale / 3f, SpriteEffects.None, 0);
            if (!_reported && t >= 1)
            {
                _reported = true;
                Logger.GetLogger<WaypointLocator>().Info("Next Adventure rendered a waypoint on the open world map.");
            }
        }

        protected override void DisposeControl()
        {
            Cancel();
            base.DisposeControl();
        }
    }
}
