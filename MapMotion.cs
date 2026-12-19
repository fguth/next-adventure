using System;

namespace AdventureGuide
{
    internal enum GestureKind { None, Wheel, Stroke, Up }

    internal readonly struct MapGesture
    {
        internal readonly GestureKind Kind;
        internal readonly int X, Y, Delta, EndX, EndY;
        internal MapGesture(GestureKind kind, int x, int y, int delta = 0, int endX = 0, int endY = 0)
        {
            Kind = kind;
            X = x;
            Y = y;
            Delta = delta;
            EndX = endX;
            EndY = endY;
        }
    }

    // Follow the straight, constant-zoom flight of a native map link. Distances
    // are continent units until a drag is planned in GW2 client pixels.
    internal sealed class MapMotion
    {
        // Fit the measured chat-link path with a continuous speed curve.
        // Starting at rest removes the initial kick. At 240 and 500 ms
        // this covers 73% and 96% of the trip, then glides into the pin.
        private const double FlightMs = 952;
        private static readonly double Finish = Displacement(FlightMs);
        private static double Displacement(double ms) =>
            1 - (21 * Math.Exp(-.0072 * ms) - 7.2 * Math.Exp(-.021 * ms)) / 13.8;

        private enum Phase { Opening, Plan, Held, Settling, Detail, End }
        internal const double DetailScale = .72;
        internal const int Timeout = 5500;
        private readonly Waypoint _point;
        private readonly int _width, _height;
        private readonly double _density;
        private Phase _phase;
        private double _lastX, _lastY, _lastScale, _wheelScale;
        private double _startDistance, _before, _requested, _rate;
        private double _direct, _path;
        private long _firstStep = -1, _lastMotion;
        private long _changed, _flightStart, _pressed, _retry, _lastWheel = -1000;
        private int _endX, _endY, _misses;
        private bool _detail, _blocked, _pointerLanding;
        internal int Drags { get; private set; }
        internal int ZoomIn { get; private set; }
        internal double StartScale { get; private set; }
        internal double EndScale => _lastScale;
        internal double PathRatio => _direct > 0 ? _path / _direct : 0;
        internal long FirstMovementMs { get; private set; } = -1;
        internal int OpeningMisses { get; private set; }
        internal long MovementMs => FirstMovementMs >= 0 ? _lastMotion - FirstMovementMs : 0;
        internal bool Active => _phase != Phase.End;
        internal string Result { get; private set; }

        internal MapMotion(Waypoint waypoint, int width, int height, double pixelsPerUnit)
        {
            _point = waypoint;
            _width = width;
            _height = height;
            _density = pixelsPerUnit;
        }

        private MapGesture Stop(string reason)
        {
            bool held = _phase == Phase.Held;
            Result = reason;
            _phase = Phase.End;
            return held ? new MapGesture(GestureKind.Up, _endX, _endY) : default;
        }

        // The map can sample the real pointer between any two messages. Make
        // that sample agree with the endpoint, even on the first held frame.
        private static double Room(int cursor, int size, double delta) =>
            delta > 0 ? (cursor - size * .09) / delta :
            delta < 0 ? (size * .89 - cursor) / -delta : double.PositiveInfinity;

        internal MapGesture Step(long elapsedMs, double centerX, double centerY, double scale,
            int mouseX = -1, int mouseY = -1)
        {
            if (!Active) return default;
            if (elapsedMs >= Timeout) return Stop("time limit");
            if (_point == null || _width < 640 || _height < 400 || _width > short.MaxValue || _height > short.MaxValue ||
                !(_density > 0 && _density < 10 && scale > 0 && scale < 200 &&
                  centerX > 0 && centerX < 82000 && centerY > 0 && centerY < 115000))
                return Stop("invalid view");

            double unit = _density / scale;
            double dx = (centerX - _point.X) * unit, dy = (centerY - _point.Y) * unit;
            double distance = Math.Sqrt(dx * dx + dy * dy);
            double tolerance = Math.Max(7, 5 * _density);
            // Keep aggregate movement quality in the log without recording
            // the player's position or a history of cursor coordinates.
            if (_firstStep >= 0 && !_detail)
            {
                double mx = centerX - _lastX, my = centerY - _lastY;
                double length = Math.Sqrt(mx * mx + my * my);
                _path += length;
                if (length * unit > .6)
                {
                    if (FirstMovementMs < 0) FirstMovementMs = elapsedMs;
                    _lastMotion = elapsedMs;
                }
            }
            if (Math.Abs(centerX - _lastX) * unit > .6 || Math.Abs(centerY - _lastY) * unit > .6 ||
                Math.Abs(scale - _lastScale) > scale * .002) _changed = elapsedMs;
            _lastX = centerX;
            _lastY = centerY;
            _lastScale = scale;
            long stable = elapsedMs - _changed;

            if (_phase == Phase.Opening || (_firstStep < 0 && !_detail && scale != StartScale))
            {
                // Check a fresh sample before the first stroke in case the
                // first tick still carried the minimap's scale.
                StartScale = scale;
                _startDistance = 0;
                _phase = Phase.Plan;
            }

            // A player may already be aiming at the pin. A small amount of
            // pointer movement can cancel the last few pixels of a drag.
            // Keep a consistent arrival radius even if the pointer stops.
            bool arriving = !_detail && scale <= DetailScale + .000001 &&
                FirstMovementMs >= 0 && _before <= 150 * _density;
            bool pointerMoved = arriving && mouseX >= 0 && mouseY >= 0 &&
                Math.Abs(mouseX - _endX) + Math.Abs(mouseY - _endY) >= 3;
            if (pointerMoved) _pointerLanding = true;
            double stopRadius = arriving && _pointerLanding ? Math.Max(tolerance, 8 * _density) : tolerance;

            if (_phase == Phase.Held)
            {
                double progress = _before - distance;
                if (progress < _requested * .45 && distance > stopRadius)
                {
                    // Continuing to hold here lets the physical mouse pull
                    // the map back. Release now and wait for the map update
                    // with the button up before considering another stroke.
                    if (pointerMoved)
                    {
                        _phase = Phase.Settling;
                        return new MapGesture(GestureKind.Up, _endX, _endY);
                    }
                    // The world map can report open before it responds to
                    // dragging. Retry the first sample without accumulating
                    // movement while the center is stationary.
                    bool opening = FirstMovementMs < 0 && elapsedMs < 850;
                    if (elapsedMs - _pressed < (opening ? 40 : 72)) return default;
                    if (FirstMovementMs < 0)
                    {
                        OpeningMisses++;
                        _startDistance = 0;
                    }
                    if (!opening)
                    {
                        _misses++;
                        _retry = elapsedMs + 55;
                    }
                }
                else _misses = 0;
                _phase = Phase.Plan;
                return new MapGesture(GestureKind.Up, _endX, _endY);
            }

            if (_phase == Phase.Settling)
            {
                // The drag and the hardware sample can arrive on different
                // frames. Give both time to register, with the usual limit
                // for a stroke that never reaches the game.
                long sincePress = elapsedMs - _pressed;
                bool pending = _lastMotion <= _pressed || stable < 6 || sincePress < 18;
                if (pending && sincePress < 72) return default;
                if (_lastMotion <= _pressed) _misses++;
                _phase = Phase.Plan;
            }

            if (_phase == Phase.Detail)
            {
                // Only a map that started wide needs a closer view. Let GW2's
                // own animated zoom catch up instead of chasing every frame.
                long since = elapsedMs - _lastWheel;
                bool waiting = _wheelScale > 0 && scale >= _wheelScale * .995;
                if (waiting && since < 260) return default;
                if (scale > DetailScale + .000001 && ZoomIn < 22 && (!waiting || ZoomIn < 2))
                {
                    if (since < 92) return default;
                    _lastWheel = elapsedMs;
                    _wheelScale = scale;
                    ZoomIn++;
                    return new MapGesture(GestureKind.Wheel, _width / 2, _height / 2, 120);
                }
                if (stable < 50 || since < 100) return default;
                _blocked = scale > DetailScale + .000001;
                _phase = Phase.Plan;
            }

            if (elapsedMs < _retry) return default;
            if (distance <= stopRadius)
            {
                if (stable < 36) return default;
                if (!_detail && scale > DetailScale + .000001)
                {
                    _detail = true;
                    _phase = Phase.Detail;
                    return default;
                }
                return Stop(_blocked ? "zoom limit" : "centered");
            }
            if (_misses > 0 && _before - distance >= _requested * .45) _misses = 0;
            if (_misses >= 4 || Drags >= 512) return Stop("pan limit");
            if (mouseX == -1 && mouseY == -1) { mouseX = _width / 2; mouseY = _height / 2; }
            if (mouseX < 0 || mouseX >= _width || mouseY < 0 || mouseY >= _height) return Stop("pointer outside");

            if (_startDistance == 0)
            {
                _startDistance = distance;
                _flightStart = elapsedMs;
                _rate = Math.Max(1, Math.Min(2.5, 1800 / distance));
                return default;
            }

            // Only the first responsive stroke starts the visible trajectory.
            double time = (elapsedMs - _flightStart) * _rate;
            double progressTarget = time >= FlightMs ? 1 : Displacement(time) / Finish;
            double remaining = (1 - progressTarget) * _startDistance;
            double step = distance - remaining;
            if (!_detail && FirstMovementMs < 0)
            {
                // A late first frame should still give a small lead-in.
                step = Math.Min(step, Math.Max(tolerance, .005 * distance));
            }
            else if (!_detail && distance > 2 * tolerance)
            {
                // Vary stroke length gradually even if a center update is late
                // or the cursor used to constrain travel to a short stroke.
                double interval = Math.Min(16, elapsedMs - _pressed);
                double change = Math.Max(tolerance, .001 * interval * _startDistance);
                if (distance > 80) step = .65 * step + .35 * _requested;
                step = Math.Max(_requested - change, Math.Min(_requested + change, step));
                // Relax the braking limit gradually when a low frame rate or
                // tight viewport prevents following the nominal timeline.
                double limit = .15 + Math.Min(.17, Math.Max(0, time - FlightMs + 180) / 1800);
                step = Math.Min(step, Math.Max(tolerance, distance * limit));
            }
            // Combine tiny corrections when the mouse is moving. Keep the
            // final stroke short and never aim beyond the waypoint.
            if (arriving && _pointerLanding)
                step = Math.Min(distance, Math.Max(step, 11 * _density));
            if (step < tolerance && remaining > 0) return default;

            // GW2 discards movement outside the client. Constrain the press
            // along the travel line so the endpoint is always the real cursor.
            double room = Math.Min(Room(mouseX, _width, dx), Room(mouseY, _height, dy));
            if (room * distance < tolerance) return Stop("pan limit");
            double fraction = Math.Min(room, step / distance);
            int x = mouseX - (int)Math.Round(dx * fraction);
            int y = mouseY - (int)Math.Round(dy * fraction);
            _pressed = elapsedMs;
            if (_firstStep < 0)
            {
                _firstStep = elapsedMs;
                _direct = distance / unit;
            }
            _endX = mouseX;
            _endY = mouseY;
            _before = distance;
            _requested = distance * fraction;
            Drags++;
            _phase = Phase.Held;
            return new MapGesture(GestureKind.Stroke, x, y, endX: mouseX, endY: mouseY);
        }
    }
}
