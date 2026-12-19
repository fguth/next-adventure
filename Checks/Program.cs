using System;
using System.Linq;
using AdventureGuide;
using FieldUi;

PlannerTests.Run();
CarouselTests.Run();
WaypointTests.Run();
MapMotionTests.Run();
PackageTests.Run("AdventureGuide", "Next Adventure", ["account", "progression", "unlocks"],
    ["card.png", "locator.png", ..AdventureCatalog.All.Select(a => a.Cover)]);

// Exercise every start minute, including year rollover, from a non-UTC local clock.
var midnight = new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.Zero);
var types = Enum.GetValues<AdventureType>();
for (int minute = 0; minute < 1440; minute++)
{
    var now = midnight.AddMinutes(minute).AddSeconds(37).ToOffset(TimeSpan.FromHours(-5));
    var all = AdventurePlanner.Rank(null, 50, now);
    PackageTests.Require(all.Select(t => t.Id).ToHashSet().SetEquals(AdventureCatalog.ById.Keys) &&
        all.Count == AdventureCatalog.All.Length, $"Lost or duplicated an activity at minute {minute}");
    // Three events can share a start minute. Each opening card must
    // show a countdown or the scheduled-now label for that minute.
    foreach (var cover in all.Take(AdventureCarousel.Capacity))
        PackageTests.Require(cover.Scheduled is DateTimeOffset start &&
            (start > now || AdventurePlanner.StartLabel(start, now) == "Scheduled now"),
            $"Missing opening countdown on {cover.Id} at minute {minute}");
    foreach (var type in types)
    {
        var trips = type == AdventureType.All ? all : AdventurePlanner.Rank(null, 50, now, type);
        var expected = all.Where(t => type == AdventureType.All ||
            AdventurePlanner.TypeFor(AdventureCatalog.ById[t.Id]) == type);
        PackageTests.Require(trips.Count > 0 && trips.Select(t => t.Id).SequenceEqual(expected.Select(t => t.Id)),
            $"Wrong activity list for {type} at minute {minute}");
        var previous = DateTimeOffset.MinValue;
        foreach (var trip in trips)
        {
            var starts = AdventureCatalog.ById[trip.Id].Starts;
            DateTimeOffset? next = starts == null ? null :
                midnight.AddMinutes(starts.FirstOrDefault(value => value >= minute, 1440 + starts[0]));
            var current = trip.Scheduled ?? DateTimeOffset.MaxValue;
            PackageTests.Require(trip.Scheduled == next && current >= previous,
                $"Wrong start or order for {trip.Id} in {type} at minute {minute}");
            previous = current;
        }
    }
}
Console.WriteLine($"Passed waypoint, map projection and camera checks on three displays, carousel and step checks for {AdventureCatalog.All.Length} activities and {types.Length * 1440:N0} UTC tab scenarios.");
