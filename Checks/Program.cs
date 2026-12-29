using System;
using System.Linq;
using AdventureGuide;
using FieldUi;

PlannerTests.Run();
LiveTests.Run();
VaultTests.Run();
RefreshTests.Run();
if (args.Contains("--live"))
{
    await LiveTests.CheckPublicFeeds();
    await VaultTests.CheckPublicDefinitions();
}
CarouselTests.Run();
WaypointTests.Run();
MapMotionTests.Run();
PackageTests.Run("AdventureGuide", "Next Adventure", ["account", "progression", "unlocks"],
    ["card.png", "locator.png", "emblem.png", ..AdventureCatalog.All.Select(a => a.Cover).Concat(AdventureRotation.ExtraCovers).Distinct()]);

// Exercise every start minute, including year rollover, from a non-UTC local clock.
var midnight = new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.Zero);
var types = Enum.GetValues<AdventureType>();
var festivals = Festivals.All.Select(a => a.Id).ToHashSet();
var offline = AdventureCatalog.ById.Keys.Except(festivals).ToHashSet();
for (int minute = 0; minute < 1440; minute++)
{
    var now = midnight.AddMinutes(minute).AddSeconds(37).ToOffset(TimeSpan.FromHours(-5));
    var all = AdventurePlanner.Rank(null, 50, now);
    PackageTests.Require(all.Count == offline.Count && offline.SetEquals(all.Select(t => t.Id)),
        $"Wrong offline activities at minute {minute}");
    // All ongoing encounters must form a single group ahead of countdowns.
    PackageTests.Require(!all.SkipWhile(t => t.Badge == "Happening Now").Any(t => t.Badge == "Happening Now"),
        $"Ongoing encounter behind a future start at minute {minute}");
    foreach (var cover in all.Take(AdventureCarousel.Capacity))
        PackageTests.Require(cover.Scheduled is DateTimeOffset start &&
            (start > now || cover.Badge == "Happening Now" || AdventurePlanner.StartLabel(start, now) == "Starting Now"),
            $"Missing opening status on {cover.Id} at minute {minute}");
    foreach (var type in types)
    {
        var trips = type == AdventureType.All ? all : AdventurePlanner.Rank(null, 50, now, type);
        if (type == AdventureType.Daily)
        {
            PackageTests.Require(trips.Count == 0, $"Unexpected offline dailies at minute {minute}");
            continue;
        }
        if (type == AdventureType.Festivals)
        {
            PackageTests.Require(trips.Count == festivals.Count && festivals.SetEquals(trips.Select(t => t.Id)) &&
                trips.All(t => t.Badge == "Seasonal" && !t.Scheduled.HasValue),
                $"Wrong offline festival list at minute {minute}");
        }
        else
        {
            var expected = all.Where(t => type == AdventureType.All ||
                AdventurePlanner.TypeFor(AdventureCatalog.ById[t.Id]) == type);
            PackageTests.Require(trips.Count > 0 && trips.Select(t => t.Id).SequenceEqual(expected.Select(t => t.Id)),
                $"Wrong activity list for {type} at minute {minute}");
        }
        var previousOngoing = DateTimeOffset.MaxValue;
        var previousUpcoming = DateTimeOffset.MinValue;
        foreach (var trip in trips)
        {
            var activity = AdventureCatalog.ById[trip.Id];
            var starts = activity.Starts;
            DateTimeOffset? next = starts == null ? null :
                midnight.AddMinutes(starts.FirstOrDefault(value => value >= minute, 1440 + starts[0]));
            bool ongoing = false;
            if (starts != null && activity.Category is Activity.Boss or AdventureCatalog.Meta)
            {
                var previousStart = midnight.AddMinutes(starts.LastOrDefault(t => t <= minute, starts[^1] - 1440));
                ongoing = now < previousStart.AddMinutes(activity.Minutes);
                if (ongoing) next = previousStart;
            }
            var current = trip.Scheduled ?? DateTimeOffset.MaxValue;
            bool inOrder = ongoing ? current <= previousOngoing : current >= previousUpcoming;
            PackageTests.Require((trip.Badge == "Happening Now") == ongoing && trip.Scheduled == next && inOrder,
                $"Wrong start or order for {trip.Id} in {type} at minute {minute}");
            if (ongoing) previousOngoing = current;
            else previousUpcoming = current;
        }
    }
}
Console.WriteLine($"Passed waypoint, map projection and camera checks on three displays, carousel and step checks for {AdventureCatalog.All.Length} activities and {types.Length * 1440:N0} UTC tab scenarios.");
