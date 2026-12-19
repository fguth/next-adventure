using System;
using System.Diagnostics;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Blish_HUD;
using Microsoft.Xna.Framework.Input;

namespace AdventureGuide
{
    // Send only map gestures to the game window that opened this map. Never
    // reposition the Windows pointer, simulate a left click, or confirm travel.
    internal sealed class MapCamera
    {
        private readonly IntPtr _window;
        private readonly MapMotion _motion;
        private readonly int _width, _height, _scroll;
        private readonly double _density;
        private readonly uint _process;
        private readonly int _map;
        private readonly object _gate = new object();
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private readonly long _openMs;
        private long _firstPanMs = -1;
        private bool _held, _running;
        private volatile bool _finished;
        private int _lastX, _lastY;
        private long _lastUpdate, _lastFrame;
        private uint? _tick;

        internal MapCamera(IntPtr window, Waypoint waypoint, double density, long openMs)
        {
            _window = window;
            _openMs = openMs;
            GetWindowThreadProcessId(window, out _process);
            _map = GameService.Gw2Mumble.CurrentMap.Id;
            _density = density;
            _scroll = GameService.Input.Mouse.State.ScrollWheelValue;
            if (!GetClientRect(window, out var rect)) return;
            _width = rect.Right;
            _height = rect.Bottom;
            _motion = new MapMotion(waypoint, _width, _height, density);
        }

        private bool SameGame => _window != IntPtr.Zero && _process != 0 &&
            GetWindowThreadProcessId(_window, out uint pid) != 0 && _process == pid;

        private string Interruption(double density)
        {
            var game = GameService.GameIntegration.Gw2Instance;
            var link = GameService.Gw2Mumble;
            var keys = GameService.Input.Keyboard;
            var mouse = GameService.Input.Mouse.State;
            if (!SameGame || !game.Gw2IsRunning || game.Gw2WindowHandle != _window || !game.Gw2HasFocus || !game.IsInGame || GetForegroundWindow() != _window ||
                !link.Info.IsGameFocused) return "focus changed";
            if (!link.IsAvailable || link.TimeSinceTick.TotalSeconds >= .25) return "stale view";
            if (!link.UI.IsMapOpen || GameService.Overlay.InterfaceHidden) return "map hidden";
            if (keys.TextFieldIsActive() || keys.ActiveModifiers != 0 || keys.State.IsKeyDown(Keys.Escape))
                return "keyboard input";
            // A player moving toward the waypoint with no buttons down is
            // still waiting for it. A real click, drag or scroll takes over.
            if (GameService.Input.Mouse.CameraDragging || mouse.LeftButton != ButtonState.Released || mouse.MiddleButton != ButtonState.Released ||
                mouse.RightButton != ButtonState.Released) return "mouse button";
            if (mouse.ScrollWheelValue != _scroll) return "wheel input";
            if (_motion == null || Math.Abs(_density - density) > .001 ||
                !GetClientRect(_window, out var rect) || rect.Right != _width || rect.Bottom != _height)
                return "window changed";
            return null;
        }

        internal bool Tick(double density)
        {
            if (_finished) return false;
            string reason = Interruption(density);
            lock (_gate)
            {
                if (_finished) return false;
                if (reason != null) return Finish(reason);
                _lastUpdate = _clock.ElapsedMilliseconds;
                if (!_running)
                {
                    _running = true;
                    _lastFrame = _lastUpdate;
                    _ = Task.Run(FollowMap);
                }
                return true;
            }
        }

        // Blish can update much less often than GW2. While a requested pan
        // is active, sample only the official MumbleLink map fields on each
        // game tick. Never update the shared Blish client from this thread.
        private const int Context = 1108;
        private void FollowMap()
        {
            try
            {
                using var link = MemoryMappedFile.OpenExisting("MumbleLink", MemoryMappedFileRights.Read);
                using var frame = link.CreateViewAccessor(0, Context + 84, MemoryMappedFileAccess.Read);
                while (!_finished)
                {
                    lock (_gate)
                    {
                        if (_finished || !Advance(frame)) return;
                    }
                    Thread.Sleep(1);
                }
            }
            catch (Exception ex)
            {
                lock (_gate) Finish("map feed unavailable (" + ex.GetType().Name + ")");
            }
        }

        private bool Advance(MemoryMappedViewAccessor view)
        {
            long now = _clock.ElapsedMilliseconds;
            if (now >= MapMotion.Timeout) return Finish("time limit");
            if (now - _lastUpdate >= 160 || now - _lastFrame >= 160) return Finish("stale view");
            if (!SameGame || GetForegroundWindow() != _window) return Finish("focus changed");
            if (Pressed(1) || Pressed(2) || Pressed(4) || Pressed(0x1B) ||
                Pressed(0x10) || Pressed(0x11) || Pressed(0x12)) return Finish("manual input");

            uint tick = view.ReadUInt32(4);
            if (_tick == tick) return true;
            uint flags = view.ReadUInt32(Context + 48);
            float x = view.ReadSingle(Context + 68);
            float y = view.ReadSingle(Context + 72);
            float scale = view.ReadSingle(Context + 76);
            if (view.ReadUInt32(Context + 80) != _process || view.ReadUInt32(Context + 28) != _map)
                return Finish("map changed");
            // World map open and focused, textbox and competitive flags clear.
            if ((flags & (1 | 8 | 16 | 32)) != (1 | 8)) return Finish("map hidden");
            if (tick != view.ReadUInt32(4)) return true;
            _tick = tick;
            _lastFrame = now;
            if (!GetCursorPos(out var cursor) || !ScreenToClient(_window, ref cursor) ||
                !GetClientRect(_window, out var rect) || _width != rect.Right || _height != rect.Bottom)
                return Finish("window changed");
            var gesture = _motion.Step(now, x, y, scale, cursor.X, cursor.Y);
            if (gesture.Kind != GestureKind.None && !Send(gesture)) return Finish("input unavailable");
            if (gesture.Kind == GestureKind.Stroke && _firstPanMs < 0) _firstPanMs = _clock.ElapsedMilliseconds;
            return _motion.Active || Finish(_motion.Result);
        }

        private static bool Pressed(int key) => GetAsyncKeyState(key) < 0;

        internal void Cancel()
        {
            lock (_gate) Finish("cancelled");
        }

        private bool Finish(string reason)
        {
            if (_finished) return false;
            _finished = true;
            Release();
            // Open is measured from the click. Pan and response times share
            // the same origin, when Blish first sees the open map.
            Logger.GetLogger<MapCamera>().Info($"Next Adventure map opening: click to map {_openMs} ms, " +
                $"map to first pan {_firstPanMs} ms, map to movement {_motion?.FirstMovementMs} ms, " +
                $"unanswered pans {_motion?.OpeningMisses}.");
            Logger.GetLogger<MapCamera>().Info($"Next Adventure map positioning: {reason} ({_clock.ElapsedMilliseconds} ms, " +
                $"first move {_motion?.FirstMovementMs} ms, motion {_motion?.MovementMs} ms, path {_motion?.PathRatio:F3}x, " +
                $"scale {_motion?.StartScale:F2} to {_motion?.EndScale:F2}, steps {_motion?.Drags}, in {_motion?.ZoomIn}).");
            return false;
        }

        // WM_MOUSEMOVE and button events use client pixels, whereas WM_MOUSEWHEEL
        // uses screen pixels. Blish 1.3's wheel helper drops whole 120-unit detents.
        private const uint Move = 0x0200, RightDown = 0x0204, RightUp = 0x0205, Wheel = 0x020A;
        private const int RightHeld = 2;

        private bool Send(MapGesture gesture)
        {
            int x = gesture.X, y = gesture.Y;
            switch (gesture.Kind)
            {
                case GestureKind.Wheel:
                    var screen = new Pixel { X = x, Y = y };
                    return !_held && ClientToScreen(_window, ref screen) &&
                        Post(Move, 0, x, y) && Post(Wheel, gesture.Delta << 16, screen.X, screen.Y);
                case GestureKind.Stroke:
                    // Land the held motion at the real cursor immediately.
                    // The next native frame sees the full intended offset.
                    if (_held || !Post(Move, 0, x, y) || !Post(RightDown, RightHeld, x, y)) return false;
                    _held = true;
                    _lastX = gesture.EndX;
                    _lastY = gesture.EndY;
                    return Post(Move, RightHeld, _lastX, _lastY);
                case GestureKind.Up:
                    return Release();
                default:
                    return false;
            }
        }

        private bool Release()
        {
            if (!_held) return true;
            // Balance the down even if the user switches away during a pan.
            _held = false;
            for (int attempt = 0; attempt < 2 && SameGame; attempt++)
                if (Post(RightUp, 0, _lastX, _lastY)) return true;
            if (SameGame) Logger.GetLogger<MapCamera>().Warn("Next Adventure could not release the map drag.");
            return false;
        }

        private bool Post(uint message, int flags, int x, int y) =>
            SameGame && (message == RightUp || GetForegroundWindow() == _window) &&
            PostMessage(_window, message, new IntPtr(flags), new IntPtr((x & 0xffff) | (y << 16)));

        [StructLayout(LayoutKind.Sequential)]
        private struct Pixel { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)]
        private struct ClientRect { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out Pixel point);

        [DllImport("user32.dll")]
        private static extern bool ScreenToClient(IntPtr handle, ref Pixel point);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int key);

        [DllImport("user32.dll", EntryPoint = "PostMessageW")]
        private static extern bool PostMessage(IntPtr handle, uint message, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr handle, out ClientRect rect);

        [DllImport("user32.dll")]
        private static extern bool ClientToScreen(IntPtr handle, ref Pixel point);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();
    }
}
