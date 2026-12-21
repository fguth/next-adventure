using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventureGuide
{
    internal static class PlannerTests
    {
        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("Quoxdoo's Next Adventure: " + message);
        }

        public static void Run()
        {
            var all = AdventureCatalog.All;
            Require(all.Select(a => a.Id).Distinct().Count() == all.Length, "duplicate activity IDs");
            CheckTypes();
            foreach (var a in all)
            {
                Require(a.Title.Length <= 36 && a.MapId > 0, a.Id + " card");
                CheckSteps(a.Id, a.Hint);
                Require(a.Minutes > 0 && a.Minutes <= 60, a.Id + " duration");
                Require(a.Waypoint.StartsWith("[&") && a.Waypoint.EndsWith("]"), a.Id + " link");
                var bytes = Convert.FromBase64String(a.Waypoint.Substring(2, a.Waypoint.Length - 3));
                Require(bytes.Length == 5 && bytes[0] == 4, a.Id + " map link type");
                if (a.Starts != null)
                    Require(a.Starts.Length > 0 && a.Starts.All(t => t >= 0 && t < 1440) &&
                        a.Starts.SequenceEqual(a.Starts.Distinct().OrderBy(t => t)), a.Id + " UTC schedule");
            }

            var now = new DateTimeOffset(2026, 12, 17, 0, 10, 0, TimeSpan.Zero);
            var local = AdventurePlanner.Rank(null, 50, now);
            var ongoing = local.TakeWhile(t => t.Badge == "Happening Now").Select(t => t.Id).ToHashSet();
            Require(ongoing.Contains("admiral_taidha_covington") && ongoing.Contains("tequatl_the_sunless") &&
                !ongoing.Contains("silverwastes"), "simultaneous bosses lead without guessing map progress");
            Require(local.First(t => !t.Scheduled.HasValue).Id == "urmaug" &&
                AdventurePlanner.Rank(null, 50, now, AdventureType.Puzzles).First().Id == "urmaug",
                "nearby adventures lead the unscheduled choices");
            var nearby = AdventurePlanner.Rank(null, 1045, now)
                .Where(t => t.Id is "svanir_shaman_chief" or "megadestroyer" or "chak");
            Require(nearby.Select(t => t.Id).SequenceEqual(new[] { "svanir_shaman_chief", "chak", "megadestroyer" }),
                "proximity only breaks schedule ties");
            var shaman = local.Single(t => t.Id == "svanir_shaman_chief");
            var start = shaman.Scheduled.Value;
            Require(start == now.AddMinutes(5) && AdventureCatalog.ById[shaman.Id].Duration == "~10 min",
                "card duration excludes wait");
            Require(AdventurePlanner.StartLabel(start, now) == "05:00" &&
                AdventurePlanner.StartLabel(start, now.AddSeconds(1)) == "04:59" &&
                AdventurePlanner.StartLabel(start, start.AddMilliseconds(-1)) == "00:01",
                "live countdown and final second");
            Require(AdventurePlanner.StartLabel(start, start.AddSeconds(-3723)) == "1:02:03" &&
                AdventurePlanner.StartLabel(start, start.AddHours(-1)) == "1:00:00" &&
                AdventurePlanner.StartLabel(start, start.AddSeconds(-3599)) == "59:59",
                "hour countdown and transition to minutes");
            Require(AdventurePlanner.StartLabel(start, start) == "Starting Now" &&
                AdventurePlanner.StartLabel(start, start.AddSeconds(59)) == "Starting Now" &&
                AdventurePlanner.StartLabel(start, start.AddMinutes(1)) == $"Scheduled for {start.ToLocalTime():HH:mm}",
                "scheduled minute and elapsed start time");
            var reset = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero).ToOffset(TimeSpan.FromHours(-5));
            Require(AdventurePlanner.ResetClock(reset.AddMilliseconds(-1)) == "00:00:01" &&
                AdventurePlanner.ResetClock(reset) == "24:00:00" &&
                AdventurePlanner.ResetClock(reset.AddSeconds(1)) == "23:59:59", "daily reset uses UTC");
            Require(AdventureCatalog.ById["silverwastes"].UnscheduledStart == "Start Time Varies" &&
                AdventureCatalog.ById["bandithaunt"].UnscheduledStart == "Anytime", "untimed card labels");
            var end = start.AddMinutes(10);
            foreach (var instant in new[] { start, start.AddMinutes(1), end.AddMilliseconds(-1) })
            {
                var boss = AdventurePlanner.Rank(null, 0, instant, AdventureType.Bosses)
                    .TakeWhile(t => t.Badge == "Happening Now").Single(t => t.Id == shaman.Id);
                Require(boss.Scheduled == start && boss.Reason.Contains($"Estimated end at {end.ToLocalTime():HH:mm}"),
                    "keep the original start and estimated end throughout the encounter");
            }
            var next = AdventurePlanner.Rank(null, 0, end, AdventureType.Bosses).Single(t => t.Id == shaman.Id);
            Require(next.Scheduled == start.AddHours(2) && next.Badge == null,
                "restore the countdown exactly at the estimated end");

            var profile = new AdventureProfile
            {
                Access = new HashSet<string> { "GuildWars2" },
                Completed = new HashSet<int> { 218 }
            };
            var core = AdventurePlanner.Rank(profile, 50, now);
            Require(core.Any(a => a.Id == shaman.Id) && !core.Any(a => a.Id == "urmaug" ||
                a.Id == "skyscale" || a.Id == "shattercleft"), "core bosses, achievements and expansion access");
            Require(core.Any(t => t.Id == "triple_trouble_wurm") && core.Any(t => t.Id == "karka_queen") &&
                !core.Any(t => t.Id is "drakkar" or "mists_and_monsters_titans"), "core world boss access");
            var late = now.AddMinutes(-20).ToOffset(TimeSpan.FromHours(-5));
            Require(AdventurePlanner.StartLabel(now.AddMinutes(-10), late) == "10:00",
                "countdown across UTC midnight");
            Require(AdventurePlanner.Rank(profile, 0, late, AdventureType.Bosses)
                .Single(a => a.Id == "tequatl_the_sunless").Scheduled == now.AddMinutes(-10),
                "next boss at UTC midnight");
            Require(AdventurePlanner.Rank(null, 0, late, AdventureType.Events)
                .Single(a => a.Id == "chak").Scheduled == now.AddMinutes(20),
                "next day's 00:30 UTC Chak Gerent");

            profile.Access.Add("PathOfFire");
            profile.Access.Add("SecretsOfTheObscure");
            profile.Mounts = new HashSet<string> { "raptor" };
            profile.Progress = new Dictionary<int, int> { [7225] = 3, [6984] = 2 };
            var progress = AdventurePlanner.Rank(profile, 1510, now);
            var collection = AdventurePlanner.Rank(profile, 1510, now, AdventureType.Explore).First();
            Require(collection.Id == "skyscale" && collection.Hint.Contains("Egg Infusions")
                && collection.Reason.Contains("3/7"), "active collection");
            var skyscale = all.Single(a => a.Id == "skyscale");
            Require(AdventurePlanner.HintFor(skyscale, new AdventureProfile()) == skyscale.Hint,
                "restore generic hint after account change");
            foreach (int id in new[] { 6984, 6993, 7134, 7225 })
            {
                var partial = new AdventureProfile { Progress = new Dictionary<int, int> { [id] = 1 } };
                string hint = AdventurePlanner.HintFor(skyscale, partial);
                Require(hint != skyscale.Hint, $"personalized collection {id}");
                CheckSteps($"collection {id}", hint);
            }
            Require(progress.Any(a => a.Id == "chak") && progress.Any(a => a.Id == "bazaar"),
                "Path of Fire includes Heart of Thorns");
            Require(progress.Any(a => a.Id == "drakkar") && !progress.Any(a => a.Id == "mists_and_monsters_titans"),
                "Path of Fire boss access is separate from Janthir Wilds");
            Require(!progress.Any(a => a.Id == "griffon"), "missing mount");
            Require(progress.Single(a => a.Id == "megadestroyer").Reason.Contains("Skyscale Egg Infusions"),
                "boss and collection crossover");
            profile.Completed.UnionWith(new[] { 6984, 6993, 7134 });
            var final = AdventurePlanner.Rank(profile, 1510, now, AdventureType.Explore).First();
            Require(final.Hint.Contains("Rising Spirits"), "final collection step");
            CheckSteps("final collection", final.Hint);
            profile.Mounts.UnionWith(new[] { "skyscale", "griffon" });
            var mounts = AdventurePlanner.Rank(profile, 0, now);
            Require(mounts.Any(a => a.Id == "griffon") && !mounts.Any(a => a.Id == "skyscale"),
                "available and already unlocked mounts");
            var races = AdventurePlanner.Rank(profile, 0, now, AdventureType.Races);
            Require(races.Select(t => t.Id).ToHashSet().SetEquals(new[] { "griffon", "lakeside", "ghostfire", "infernal" }),
                "griffon and rentable beetle races share a tab");

            var ids = mounts.Select(a => a.Id).ToArray();
            Require(ids.SequenceEqual(AdventurePlanner.Rank(profile, 0, now.AddDays(1)).Select(a => a.Id)),
                "stable ranking at the same time on different days");
            Require(ids.Where(id => id == "palace" || id == "bandithaunt")
                .SequenceEqual(new[] { "palace", "bandithaunt" }), "catalog order breaks ties");

            CheckRepeatableActivities(now);
            CheckOfflineRotation(now);
        }

        private static void CheckSteps(string id, string hint)
        {
            var steps = hint.Split('\n');
            Require(steps.Length is 2 or 3 && steps.All(line => line.Length is > 0 and <= 80 && line == line.Trim()),
                id + " should fit two or three instruction lines");
        }

        private static void CheckTypes()
        {
            foreach (var (id, label) in new[] {
                ("the_shatterer", "World Boss"), ("chak", "Meta-Event"), ("pinata", "Group Event"),
                ("convergence-nayos", "Convergence"), ("dragonstorm", "Public Instance"),
                ("fly-by-night", "Adventure"), ("clarent", "Mastery Insight"), ("tengu", "Jumping Puzzle"),
                ("lakeside", "Roller Beetle Race"), ("griffon", "Griffon Race") })
                Require(AdventurePlanner.CardType(AdventureCatalog.ById[id]) == label, "Card type for " + id);

            var categories = new Dictionary<AdventureType, string[]>
            {
                [AdventureType.Bosses] = [Activity.Boss],
                [AdventureType.Events] = [AdventureCatalog.Meta, "Treasure Hunt", "Bounty"],
                [AdventureType.Festivals] = [Activity.Festival],
                [AdventureType.Puzzles] = [AdventureCatalog.Jump],
                [AdventureType.Races] = ["Roller Beetle Race", "Griffon Race"],
                [AdventureType.Mastery] = [AdventureCatalog.Insight],
                [AdventureType.Explore] = ["Skyscale Collection", "Mini-Dungeon", "Vista", "Exploration"]
            };
            foreach (var a in AdventureCatalog.All)
                Require(categories[AdventurePlanner.TypeFor(a)].Contains(a.Category), a.Id + " in wrong tab");
            foreach (var (type, expected) in categories)
                Require(AdventureCatalog.All.Where(a => AdventurePlanner.TypeFor(a) == type)
                    .Select(a => a.Category).ToHashSet().SetEquals(expected), type + " categories");
        }

        private static void CheckOfflineRotation(DateTimeOffset now)
        {
            string[] bosses =
            [
                "admiral_taidha_covington", "claw_of_jormag", "drakkar", "fire_elemental",
                "great_jungle_wurm", "inquest_golem_mark_ii", "karka_queen", "megadestroyer",
                "mists_and_monsters_titans", "modniir_ulgoth", "shadow_behemoth", "svanir_shaman_chief",
                "tequatl_the_sunless", "the_shatterer", "triple_trouble_wurm"
            ];
            var scheduled = AdventurePlanner.Rank(null, 0, now, AdventureType.Bosses);
            Require(scheduled.Select(t => t.Id).ToHashSet().SetEquals(bosses) && scheduled.All(t => t.Scheduled.HasValue),
                "public world boss roster and offline schedules");
            Require(AdventureCatalog.ById["triple_trouble_wurm"].Starts.SequenceEqual(new[] { 60, 240, 480, 750, 1020, 1200 })
                && AdventureCatalog.ById["karka_queen"].Starts.SequenceEqual(new[] { 120, 360, 630, 900, 1080, 1380 }),
                "irregular hard world boss starts");
            Require(scheduled.Single(t => t.Id == "drakkar").Scheduled == now.AddMinutes(55) &&
                scheduled.Single(t => t.Id == "mists_and_monsters_titans").Scheduled == now.AddMinutes(20),
                "Bjora Marches and Janthir Syntri starts");

            var festivals = AdventurePlanner.Rank(null, 0, now, AdventureType.Festivals);
            Require(festivals.Count == 6 && festivals.Select(t => t.Id).ToHashSet().SetEquals(Festivals.All.Select(a => a.Id))
                && festivals.All(t => t.Badge == "Seasonal"), "all six festivals remain browsable offline");
            Require(AdventurePlanner.Rank(null, 0, now, AdventureType.Daily).Count == 0 &&
                !AdventurePlanner.Rank(null, 0, now).Any(t => AdventureCatalog.ById[t.Id].Category is Activity.Festival or Activity.Daily),
                "no live-only activities in offline recommendations");
            var events = AdventurePlanner.Rank(null, 0, now, AdventureType.Events);
            Require(events.Select(t => t.Id).ToHashSet().SetEquals(ExpansionMetas.All.Select(a => a.Id).Concat(
                new[] { "chak", "tarir", "aetherblades", "silverwastes", "dry-top", "bounties" })),
                "expansion events plus original timed, map-dependent and bounty events");
        }

        private static void CheckRepeatableActivities(DateTimeOffset now)
        {
            var profile = new AdventureProfile
            {
                Completed = AdventureCatalog.All.Where(a => a.Achievement > 0).Select(a => a.Achievement).ToHashSet()
            };
            var repeats = AdventurePlanner.Rank(profile, 18, now, AdventureType.Explore);
            Require(repeats.Select(t => t.Id).SequenceEqual(new[] { "palace", "provernic", "bandithaunt" }),
                "repeatable routes remain after completing achievements");
            Require(AdventurePlanner.Rank(profile, 18, now, AdventureType.Mastery).Count == 0,
                "one-time objectives can all be complete");

            var bosses = AdventurePlanner.Rank(profile, 0, now, AdventureType.Bosses);
            Require(bosses.Select(t => t.Id).ToHashSet().SetEquals(AdventureCatalog.All
                .Where(a => a.Category == Activity.Boss).Select(a => a.Id)), "all bosses remain available");
            var events = AdventurePlanner.Rank(profile, 0, now, AdventureType.Events);
            Require(events.Select(t => t.Id).ToHashSet().SetEquals(ExpansionMetas.All.Select(a => a.Id).Concat(
                new[] { "chak", "tarir", "aetherblades", "silverwastes", "dry-top" })),
                "repeatable map events remain after completing the bounty achievement");
            Require(AdventurePlanner.Rank(profile, 0, now.AddMinutes(21), AdventureType.Events)
                .TakeWhile(t => t.Badge == "Happening Now").Single(t => t.Id == "chak").Scheduled == now.AddMinutes(20),
                "repeatable meta-event stays at the front while underway");
            Require(AdventurePlanner.Rank(profile, 0, now.AddMinutes(45), AdventureType.Events)
                .Single(t => t.Id == "chak").Scheduled == now.AddMinutes(140),
                "repeatable meta-event rolls to the next start after 25 minutes");
        }
    }
}
