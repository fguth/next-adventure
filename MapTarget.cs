using System;

namespace AdventureGuide
{
    internal readonly struct MapTarget
    {
        public readonly double X, Y, Angle;
        public readonly bool Offscreen;

        private MapTarget(double x, double y, double angle, bool offscreen)
        {
            X = x;
            Y = y;
            Angle = angle;
            Offscreen = offscreen;
        }

        // The centered 24 x 16 sprite points down. Leave 21 units between its
        // tip and the waypoint, flipping below when it would clip the top.
        internal MapTarget Pointer(double uiRatio)
        {
            if (Offscreen) return new MapTarget(X, Y, Angle - Math.PI / 2, true);
            double offset = 29 * uiRatio;
            return Y < offset + 8 * uiRatio
                ? new MapTarget(X, Y + offset, Math.PI, false)
                : new MapTarget(X, Y - offset, 0, false);
        }

        // POIs and Mumble map center use continent coordinates, with north at
        // the top. Blish uses Large as its layout baseline, GW2 uses Normal.
        internal static MapTarget? Project(Waypoint waypoint, double centerX, double centerY,
            double mapScale, double uiRatio, int width, int height)
        {
            if (waypoint == null || width < 200 || height < 200 || centerX <= 0 || centerY <= 0 ||
                mapScale <= 0 || uiRatio <= 0 || double.IsInfinity(mapScale)) return null;
            double pixelsPerUnit = uiRatio / (.897 * mapScale);
            double dx = (waypoint.X - centerX) * pixelsPerUnit;
            double dy = (waypoint.Y - centerY) * pixelsPerUnit;
            if (double.IsNaN(dx) || double.IsInfinity(dx) || double.IsNaN(dy) || double.IsInfinity(dy))
                return null;

            double cx = width / 2d, cy = height / 2d;
            if (Math.Abs(dx) <= cx - 16 && Math.Abs(dy) <= cy - 16)
                return new MapTarget(cx + dx, cy + dy, 0, false);

            // Intersect the bearing with a safe rectangle. Clamping each axis
            // independently would steer the player toward the wrong corner.
            double factor = Math.Max(Math.Abs(dx) / (cx - 68), Math.Abs(dy) / (cy - 82));
            return new MapTarget(cx + dx / factor, cy + dy / factor, Math.Atan2(dy, dx), true);
        }
    }
}
