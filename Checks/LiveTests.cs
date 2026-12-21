using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static FieldUi.PackageTests;

namespace AdventureGuide
{
    internal static class LiveTests
    {
        internal static void Run()
        {
            var date = new DateTime(2026, 12, 19, 0, 0, 0, DateTimeKind.Utc);
            var start = new DateTimeOffset(date);
            Require(Festivals.FromDailyCategories([79, 98, 162, 201, 213, 233]) == null &&
                Festivals.FromNames(["Wintersday"]) == "wintersday" &&
                Festivals.FromNames(["unknown", "wintersday", "halloween"]) == null,
                "seasonal activity must be unambiguous");
            var names = new System.Collections.Generic.Dictionary<int, string>();
            var selected = DailyRotation.Categories("""
                [{"id":221,"achievements":[{"id":4478},4478]},
                 {"id":98,"achievements":[{"id":1262}]},
                 {"id":79,"achievements":[{"id":771}]},
                 {"id":88,"name":"Daily Fractals","achievements":[{"id":19},{"id":21}]},
                 {"id":367,"achievements":[{"id":1840}]}]
                """, "wintersday", names);
            Require(selected.Keys.ToHashSet().SetEquals([221, 98, 88]), "only the active festival and public objectives");
            var daily = DailyRotation.Read(selected, """
                [{"id":4478,"name":"Daily Racer: Infernal Leap","requirement":"Complete laps in Mount Maelstrom."},
                 {"id":1262,"name":"Winter Wonderland Winner","requirement":"Complete the jumping puzzle."},
                 {"id":19,"name":"Daily Tier 1 Silent Surf","requirement":"Complete Silent Surf."},
                 {"id":21,"name":"Daily Tier 4 Silent Surf","requirement":"Complete Silent Surf."}]
                """, "wintersday", names);
            var fractal = daily.Single(a => a.Id == "daily-19");
            Require(AdventurePlanner.CardType(fractal) == "Fractals of the Mists" &&
                fractal.More == "Daily Fractals\nDaily Tier 1 Silent Surf\nComplete Silent Surf.",
                "the tooltip preserves the in-game achievement category, name and objective");
            Require(daily.Length == 3 && daily.All(a => AdventureWaypoints.For(a) != null), "race, festival and grouped fractal");
            Require(daily.Single(a => a.Id == "daily-4478").MapId == 39, "race waypoint");
            var more = AdventureRotation.DiscoverBosses("""
                [{"id":"drakkar"},{"id":"new_boss"},{"id":"new_boss"},{"id":"bad/../id"}]
                """, out int count);
            Require(count == 2 && more.Length == 1 && more[0].Waypoint == null && more[0].Starts == null, "new boss has no invented route");
            const string raw = """
                {"events":{"lws2-dt":{"name":"Dry Top","segments":{"0":{"name":"Crash Site"},"1":{"name":"Sandstorm"}},
                "sequences":{"partial":[],"pattern":[{"r":0,"d":41},{"r":1,"d":19}]}}}}
                """;
            var timers = AdventureTimers.Parse(raw);
            Require(timers["dry-top"][0] == 41 && timers["dry-top"].Length == 24, "changed start follows timer feed");
            Require(AdventureTimers.Parse(raw.Replace("Sandstorm","Unknown")).Count == 0 &&
                AdventureTimers.Parse(raw.Replace("41","-1")).Count == 0, "bad rows fall back");
            var live = new AdventureRotation(date, "wintersday", daily, timers, more, count);
            var activities = AdventurePlanner.Rank(null, 0, start, AdventureType.All, live);
            var festivals = AdventurePlanner.Rank(null, 0, start, AdventureType.Festivals, live);
            Require(activities[0].Scheduled <= start && activities[0].Badge == "Happening Now" &&
                activities.Single(t => t.Id == "wintersday").Scheduled == null &&
                activities.Single(t => t.Id == "boss-new_boss").Badge == "Schedule Unknown",
                "active encounters lead even during a festival and unknown schedules stay unknown");
            var changed = new AdventureRotation(date, timers: new System.Collections.Generic.Dictionary<string, int[]>
            {
                ["chak"] = [90, 1435, 1420],
                ["svanir_shaman_chief"] = [1438, 135]
            });
            var afterReset = start.AddMinutes(4).ToOffset(TimeSpan.FromHours(6));
            var running = AdventurePlanner.Rank(null, 0, afterReset, AdventureType.All, changed)
                .TakeWhile(t => t.Badge == "Happening Now")
                .Where(t => t.Id is "chak" or "svanir_shaman_chief").ToArray();
            Require(running.Length == 2 && running[0].Id == "svanir_shaman_chief" && running[0].Scheduled == start.AddMinutes(-2) &&
                running[1].Scheduled == start.AddMinutes(-5), "latest live starts survive UTC midnight, newest first");
            var expired = AdventurePlanner.Rank(null, 0, start.AddMinutes(20), AdventureType.Events, changed)
                .Single(t => t.Id == "chak");
            Require(expired.Badge == null && expired.Scheduled == start.AddMinutes(90),
                "a cross-midnight encounter expires into the next live start");
            Require(festivals.Count == 7 && festivals[0].Id == "wintersday" &&
                festivals[1].Id == "daily-1262", "current festival and its dailies lead the seasonal tab");
            Require(activities.Single(t => t.Id == "dry-top").Scheduled == start.AddMinutes(41) &&
                activities.Single(t => t.Id == "wintersday").Badge == "Happening Now" &&
                !activities.Any(t => t.Id == "halloween") && activities.Any(t => t.Id == "boss-new_boss"),
                "live timer, active season and API discovery");
            var expires = start.AddDays(1);
            Require(AdventurePlanner.Rank(null, 0, expires.AddSeconds(-1), AdventureType.Daily, live).Count == 3 &&
                AdventurePlanner.Rank(null, 0, expires, AdventureType.Daily, live).Count == 0, "UTC reset drops old cards");
            Require(live.Merge(new AdventureRotation(date, "wintersday")).Dailies.Length == 3 &&
                live.Merge(new AdventureRotation(expires.UtcDateTime, "wintersday")).Dailies.Length == 0 &&
                live.Merge(new AdventureRotation(date, "halloween")).Dailies.Length == 0, "reuse same-day results only");
            Require(AdventureCatalog.All.Count(a => a.Starts != null) == 68 && Festivals.All.Length == 6,
                "bundled schedules and festivals");
            foreach (var points in WorldBosses.Waypoints.Concat(ExpansionMetas.Waypoints)
                .Concat(Festivals.Waypoints).Concat(DailyRoutes.Waypoints).GroupBy(p => p.Id))
                Require(points.All(p => p.MapId == points.First().MapId &&
                    Math.Abs(p.X - points.First().X) < 1 && Math.Abs(p.Y - points.First().Y) < 1),
                    "shared waypoint " + points.Key);
        }

        internal static async Task CheckPublicFeeds()
        {
            var date = DateTime.UtcNow.Date;
            using var feed = new AdventureFeed();
            using var cancel = new CancellationTokenSource(TimeSpan.FromSeconds(45));
            var live = await feed.Fetch(date, null, true, cancel.Token);
            Console.WriteLine($"Live public data {date:yyyy-MM-dd} UTC • {live.BossCount} bosses, {live.Timers.Count} schedules, " +
                $"{live.Dailies.Length} public dailies, {live.Dailies.Count(a => a.Waypoint != null)} suggested starting points.");
            Require(live.BossCount >= 15 && live.Timers.Count > 0 && live.Dailies.Length > 0, "public feed response");
            foreach (var item in live.Timers)
                Require(AdventureCatalog.ById.ContainsKey(item.Key) && item.Value.Length > 0 &&
                    item.Value.All(t => t >= 0 && t < 1440), "valid live schedule " + item.Key);
            var artwork = AdventureCatalog.All.Select(a => a.Cover).Concat(AdventureRotation.ExtraCovers).ToHashSet();
            foreach (var a in live.Dailies)
            {
                Require(artwork.Contains(a.Cover) && a.Title.Length <= 36 && a.Hint.Split('\n').Length <= 3 &&
                    (a.Waypoint == null || AdventureWaypoints.For(a) != null), "invalid daily " + a.Id);
            }
            foreach (var g in live.Dailies.GroupBy(a => a.Group))
                Console.WriteLine($"{g.Key} • {string.Join(", ", g.Select(a => a.Title))}");
            var changed = live.Timers.Where(pair => !pair.Value.SequenceEqual(AdventureCatalog.ById[pair.Key].Starts))
                .Select(pair => pair.Key).ToArray();
            if (changed.Length > 0) Console.WriteLine("Changed schedules • " + string.Join(", ", changed));
        }
    }
}
