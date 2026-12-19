using System;
using static FieldUi.PackageTests;

namespace AdventureGuide
{
    internal static class MapMotionTests
    {
        private const int Frame = 5;
        private const int Deadline = 5500;
        private const double MaxScale = .720001; // Mumble reports the map scale as a float.
        private enum Scenario { Travel, NativeTrace, PanBlocked, ZoomBlocked }

        internal static void Run()
        {
            CheckDisplay(3840, 2160, 1.5 * .81); // 150% desktop, small game UI
            CheckDisplay(1920, 1080, .897);
            CheckDisplay(1280, 720, 1);
        }

        private static void CheckDisplay(int width, int height, double uiScale)
        {
            double density = uiScale / .897;
            var vale = AdventureWaypoints.For(AdventureCatalog.ById["bandithaunt"]);
            var palace = AdventureWaypoints.For(AdventureCatalog.ById["palace"]);
            foreach (var activity in AdventureCatalog.All)
            {
                var waypoint = AdventureWaypoints.For(activity);
                Simulate(waypoint, .58);
                Simulate(waypoint, 1);
            }
            if (width == 3840)
            {
                // Replay the measured chat-link displacement without storing the player's location.
                var reference = new Waypoint(0, 0, "Reference", vale.X + 8165, vale.Y - 10556);
                Simulate(reference, .58, Scenario.NativeTrace);
                Simulate(reference, .58, Scenario.NativeTrace, readyAt: 573);
                Simulate(reference, .58, Scenario.NativeTrace, readyAt: 620);
                CheckLanding(reference, false);
                CheckLanding(reference, true);
                // GW2 may still report the minimap scale on the first tick.
                var opening = new MapMotion(reference, width, height, density);
                Require(opening.Step(0, vale.X, vale.Y, 1).Kind == GestureKind.None &&
                    opening.Step(5, vale.X, vale.Y, .58).Kind == GestureKind.None &&
                    opening.Step(10, vale.X, vale.Y, .58).Kind == GestureKind.Stroke &&
                    opening.StartScale == .58, "did not use the first stable world-map sample");
            }
            Simulate(palace, .58, Scenario.PanBlocked);
            Simulate(vale, 1, Scenario.ZoomBlocked);
            Simulate(vale, .72f);
            Simulate(vale, .73);
            Simulate(AdventureWaypoints.For(AdventureCatalog.ById["tengu"]), 16);

            CheckInvalid(0, 0, 1);
            CheckInvalid(double.NaN, vale.Y, 1);
            CheckInvalid(vale.X, double.PositiveInfinity, 1);
            CheckInvalid(vale.X, vale.Y, 0);
            CheckInvalid(vale.X, vale.Y, double.PositiveInfinity);
            CheckInterruption(false);
            CheckInterruption(true);
            CheckPointer(width - 1, "pan limit");
            CheckPointer(width, "pointer outside");

            void CheckInvalid(double x, double y, double scale)
            {
                var motion = new MapMotion(vale, width, height, density);
                Require(motion.Step(0, x, y, scale).Kind == GestureKind.None &&
                    !motion.Active && motion.Result == "invalid view", "invalid view emitted input or remained active");
            }

            void CheckPointer(int mouseX, string result)
            {
                // Palace is east of Vale, so a press needs room to the right of the cursor.
                var motion = new MapMotion(palace, width, height, density);
                for (int ms = 0; ms <= Deadline && motion.Active; ms += Frame)
                    Require(motion.Step(ms, vale.X, vale.Y, .58, mouseX, height / 2).Kind == GestureKind.None,
                        "unsafe pointer position emitted input");
                Require(!motion.Active && motion.Result == result, "unsafe pointer position did not stop the pan");
            }

            void CheckInterruption(bool timeout)
            {
                var motion = new MapMotion(palace, width, height, density);
                for (int ms = 0; ms < Deadline && motion.Active; ms += Frame)
                {
                    var held = motion.Step(ms, vale.X, vale.Y, .58, width / 2, height / 2);
                    if (held.Kind != GestureKind.Stroke) continue;
                    Require(motion.Step(ms + Frame, vale.X, vale.Y, .58).Kind == GestureKind.None,
                        "stale center caused an extra press or immediate release");
                    int stop = timeout ? Deadline : ms + 2 * Frame;
                    var release = motion.Step(stop, vale.X, vale.Y, timeout ? .58 : 0);
                    Require(release.Kind == GestureKind.Up && release.X == held.EndX && release.Y == held.EndY &&
                        !motion.Active && motion.Result == (timeout ? "time limit" : "invalid view") &&
                        motion.Step(stop + Frame, vale.X, vale.Y, .58).Kind == GestureKind.None,
                        "interruption must release once at the stroke endpoint");
                    return;
                }
                throw new InvalidOperationException("Expected a stroke before interruption");
            }

            void CheckLanding(Waypoint target, bool jitter)
            {
                // The player starts aiming at the pin while a final drag is
                // in flight. The game samples that movement before reporting
                // the new center, which can cancel most of a small stroke.
                const double scale = .58;
                var motion = new MapMotion(target, width, height, density);
                double x = vale.X, y = vale.Y;
                double Distance() => Math.Sqrt(Math.Pow(x - target.X, 2) + Math.Pow(y - target.Y, 2)) * density / scale;
                int px = 1650, py = 1430, tail = 0;
                for (int ms = 0; ms < 1500 && motion.Active; ms += 8)
                {
                    var stroke = motion.Step(ms, x, y, scale, px, py);
                    if (stroke.Kind != GestureKind.Stroke) continue;
                    if (Distance() <= 120)
                    {
                        tail++;
                        int direction = jitter && tail % 2 == 0 ? -1 : 1;
                        px += 4 * direction;
                        py -= 6 * direction;
                        var up = motion.Step(ms + 4, x, y, scale, px, py);
                        Require(up.Kind == GestureKind.Up && up.X == stroke.EndX && up.Y == stroke.EndY,
                            "landing kept dragging against the moving pointer");
                        Require(motion.Step(ms + 8, x, y, scale, px, py).Kind == GestureKind.None,
                            "landing repeated a stroke on a stale center");
                        ms += 8;
                    }
                    x += (stroke.X - px) * scale / density;
                    y += (stroke.Y - py) * scale / density;
                }
                Require(tail > 0 && tail <= 16 && motion.Result == "centered" && Distance() <= 9 * density,
                    $"landing chased the pointer ({tail} strokes, {Distance():F1} px remaining, jitter={jitter})");
            }

            void Simulate(Waypoint target, double initialScale, Scenario scenario = Scenario.Travel, int readyAt = 0)
            {
                var motion = new MapMotion(target, width, height, density);
                string label = $"{width}x{height} {scenario} to {target.Name} at {initialScale}";
                bool trace = scenario == Scenario.NativeTrace;
                int frameMs = trace ? 8 : Frame;
                int mouseX = trace ? 1650 : width / 2, mouseY = trace ? 1430 : height / 2;
                double x = vale.X, y = vale.Y, scale = initialScale;
                double dx = target.X - x, dy = target.Y - y;
                double length = Math.Sqrt(dx * dx + dy * dy);
                double progress = 0, at240 = 0, at500 = 0, lastStroke = 0;
                bool held = false;
                int start = -1, accepted = -1, end = -1, pans = 0, wheels = 0, now = 0;

                bool Inside(int px, int py) => px >= 0 && px < width && py >= 0 && py < height;
                for (int ms = 0; ms <= Deadline && motion.Active; ms += frameMs)
                {
                    now = ms;
                    var g = motion.Step(ms, x, y, scale, mouseX, mouseY);
                    if (g.Kind != GestureKind.None)
                    {
                        Require(ms >= frameMs, $"{label} input before the first fresh map update");
                        Require(Inside(g.X, g.Y), $"{label} {g.Kind} outside the viewport");
                    }

                    switch (g.Kind)
                    {
                        case GestureKind.None:
                            break;
                        case GestureKind.Stroke:
                            Require(!held && Inside(g.EndX, g.EndY) && (g.X != g.EndX || g.Y != g.EndY),
                                $"{label} duplicate, clipped or empty stroke");
                            Require(g.EndX == mouseX && g.EndY == mouseY, $"{label} stroke missed physical cursor");
                            if (trace && accepted < 0)
                            {
                                double fraction = Math.Sqrt(Math.Pow(g.X - mouseX, 2) + Math.Pow(g.Y - mouseY, 2)) *
                                    scale / (density * length);
                                Require(fraction <= .0051, $"{label} accumulated a {fraction:P2} jump during opening");
                            }
                            if (start < 0) start = ms;
                            pans++;
                            held = true;
                            // GW2 samples the physical pointer while held, before the release.
                            if (scenario != Scenario.PanBlocked && ms >= readyAt)
                            {
                                if (accepted < 0) accepted = ms;
                                double before = Math.Pow(target.X - x, 2) + Math.Pow(target.Y - y, 2);
                                x += (g.X - mouseX) * scale / density;
                                y += (g.Y - mouseY) * scale / density;
                                Require(Math.Pow(target.X - x, 2) + Math.Pow(target.Y - y, 2) < before,
                                    $"{label} stroke moved away from the waypoint at {ms} ms");
                            }
                            break;
                        case GestureKind.Up:
                            Require(held && g.X == mouseX && g.Y == mouseY, $"{label} unbalanced or misplaced release");
                            held = false;
                            end = ms;
                            break;
                        case GestureKind.Wheel:
                            Require(!held && g.Delta == 120 && scale > MaxScale &&
                                g.X == width / 2 && g.Y == height / 2, $"{label} unnecessary zoom or wrong anchor");
                            wheels++;
                            if (scenario != Scenario.ZoomBlocked) scale = Math.Max(.5, scale / Math.Sqrt(2));
                            break;
                        default:
                            throw new InvalidOperationException($"{label} unexpected input {g.Kind}");
                    }

                    if (trace && start >= 0)
                    {
                        double previous = progress;
                        progress = ((x - vale.X) * dx + (y - vale.Y) * dy) / (length * length);
                        double crossTrack = Math.Abs((x - vale.X) * dy - (y - vale.Y) * dx) / length;
                        Require(crossTrack * density / scale <= 8 && progress <= 1.001 && progress >= previous,
                            $"{label} deviated or reversed at {ms - start} ms ({progress:P2}, offset {crossTrack:F2})");
                        if (ms - accepted <= 240) at240 = progress;
                        if (ms - accepted <= 500) at500 = progress;
                        if (progress > previous)
                        {
                            double stroke = progress - previous;
                            Require(stroke <= .051 && Math.Abs(stroke - lastStroke) < .0161,
                                $"{label} abrupt change from {lastStroke:P2} to {stroke:P2} at {ms} ms");
                            lastStroke = stroke;
                        }
                    }
                }

                Require(!motion.Active && !held, $"{label} did not finish or left the button down");
                if (scenario == Scenario.PanBlocked)
                    Require(motion.Result == "pan limit" && pans > 0, $"{label} failed to stop a blocked pan");
                else if (scenario == Scenario.ZoomBlocked)
                    Require(motion.Result == "zoom limit" && wheels > 0 && pans == 0, $"{label} ignored zoom limit");
                else if (motion.Result == "time limit")
                    Require(now == Deadline && width < 3840 && Math.Abs(dy) * density / initialScale > height * 100 &&
                        Math.Abs(target.Y - y) < Math.Abs(dy) / 2, $"{label} premature or stalled timeout");
                else
                {
                    double distance = Math.Sqrt(Math.Pow(x - target.X, 2) + Math.Pow(y - target.Y, 2)) / (.897 * scale);
                    Require(motion.Result == "centered" && distance <= 15 && scale <= Math.Min(MaxScale, initialScale),
                        $"{label} ended {distance:F1} logical pixels away at scale {scale:F2} ({motion.Result})");
                    if (length == 0) Require(pans == 0, $"{label} dragged while centered");
                    if (trace)
                    {
                        // Rejected opening gestures must not consume any of
                        // the easing curve or change visible travel speed.
                        bool timing = Math.Abs(end - accepted - 950) <= 32;
                        Require(pans > 1 && start <= 16 && accepted >= readyAt && accepted - readyAt <= 56 &&
                            motion.FirstMovementMs == accepted + frameMs && timing &&
                            (motion.OpeningMisses > 0) == (readyAt > 0),
                            $"{label} {pans} pans, opening {start} ms, drag {end - start} ms");
                        Require(at240 >= .71 && at240 <= .77 && at500 >= .94 && at500 <= .98,
                            $"{label} reached {at240:P1} at 240 ms and {at500:P1} by 500 ms");
                        Require(lastStroke * length * density / initialScale < 16, $"{label} abrupt final correction");
                    }
                }
                Require(motion.Step(12016, vale.X, vale.Y, 1).Kind == GestureKind.None && !motion.Active,
                    $"{label} resumed after stopping");
            }
        }
    }
}
