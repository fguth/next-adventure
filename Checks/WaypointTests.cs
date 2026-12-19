using System;
using static FieldUi.PackageTests;

namespace AdventureGuide
{
    internal static class WaypointTests
    {
        internal static void Run()
        {
            foreach (var activity in AdventureCatalog.All)
            {
                var point = AdventureWaypoints.For(activity);
                Require(point != null && point.MapId == activity.MapId && !string.IsNullOrWhiteSpace(point.Name),
                    activity.Id + " waypoint name and map");
                var bytes = Convert.FromBase64String(activity.Waypoint.Substring(2, activity.Waypoint.Length - 3));
                Require(bytes.Length == 5 && bytes[0] == 4 && bytes[4] == 0 &&
                    BitConverter.ToInt32(bytes, 1) == point.Id, activity.Id + " waypoint ID");
                Require(point.ContinentId == 1 && point.X > 0 && point.X < 81920 && point.Y > 0 && point.Y < 114688,
                    activity.Id + " coordinates within Tyria");
            }

            var vale = AdventureWaypoints.For(AdventureCatalog.ById["bandithaunt"]);
            Require(vale.Name == "Vale Waypoint" && vale.X == 42996.3f && vale.Y == 29695.9f,
                "Queensdale continent coordinates");
            var amnoon = AdventureWaypoints.For(AdventureCatalog.ById["bazaar"]);
            Require(amnoon == AdventureWaypoints.For(AdventureCatalog.ById["bounties"]) &&
                amnoon.Id == 2747 && amnoon.X == 58615.4f && amnoon.Y == 43742.9f,
                "shared Crystal Oasis waypoint on floor 49");
            var center = MapTarget.Project(vale, vale.X, vale.Y, 1, 1, 1920, 1080).Value;
            Require(center.X == 960 && center.Y == 540 && !center.Offscreen, "waypoint at map center");
            var offset = MapTarget.Project(vale, vale.X - 89.7, vale.Y + 179.4, 1, 1, 1920, 1080).Value;
            Require(Math.Abs(offset.X - 1060) < .001 && Math.Abs(offset.Y - 340) < .001,
                "east is right and north is up");
            var zoom = MapTarget.Project(vale, vale.X - 89.7, vale.Y + 179.4, 2, .81 / .897, 1920, 1080).Value;
            Require(Math.Abs(zoom.X - 960 - 50 * .81 / .897) < .001, "zoom and manual HUD scale");
            foreach (double ratio in new[] { .81 / 1.103, 1, 1.103 / .81 })
            {
                // Just above and below the flip threshold, including manual HUD scale overrides.
                foreach (int side in new[] { -1, 1 })
                {
                    double y = 37 * ratio + side;
                    var nearTop = MapTarget.Project(vale, vale.X, vale.Y + (450 - y) * .897 / ratio,
                        1, ratio, 1600, 900).Value;
                    var pointer = nearTop.Pointer(ratio);
                    Require(!pointer.Offscreen && pointer.X == 800 && pointer.Y >= 8 * ratio &&
                        Math.Abs(pointer.Y - (y - side * 29 * ratio)) < .001 &&
                        pointer.Angle == (side < 0 ? Math.PI : 0), "pointer clears the icon and stays on screen");
                }
            }
            foreach (int x in new[] { -1, 0, 1 })
            foreach (int y in new[] { -1, 0, 1 })
            {
                if (x == 0 && y == 0) continue;
                var arrow = MapTarget.Project(vale, vale.X - x * 2000, vale.Y - y * 4000, 1, 1, 1600, 900).Value;
                Require(arrow.Offscreen && arrow.X >= 67 && arrow.X <= 1533 && arrow.Y >= 81 && arrow.Y <= 819 &&
                    Math.Abs(arrow.Angle - Math.Atan2(y * 2, x)) < .001 &&
                    Math.Abs((arrow.X - 800) * y * 2 - (arrow.Y - 450) * x) < .001,
                    "offscreen arrow keeps bearing and stays inside the margin");
                var pointer = arrow.Pointer(1);
                double length = Math.Sqrt(x * x + 4 * y * y);
                Require(pointer.Offscreen && pointer.X == arrow.X && pointer.Y == arrow.Y &&
                    Math.Abs(-Math.Sin(pointer.Angle) - x / length) < .001 &&
                    Math.Abs(Math.Cos(pointer.Angle) - 2 * y / length) < .001,
                    "down-facing pointer rotates toward the offscreen waypoint");
            }
            Require(MapTarget.Project(vale, 0, 0, 1, 1, 1600, 900) == null &&
                MapTarget.Project(vale, 1, 1, 0, 1, 1600, 900) == null &&
                MapTarget.Project(vale, double.NaN, 1, 1, 1, 1600, 900) == null,
                "no stale marker during a map transition");
            var wrongMap = new Activity("test", "", "", 10, 15, "Queensdale", amnoon.ChatLink, "");
            Require(AdventureWaypoints.For(wrongMap) == null, "never display a waypoint from another map");
        }
    }
}
