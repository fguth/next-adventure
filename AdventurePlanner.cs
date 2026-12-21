using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventureGuide
{
    internal enum AdventureType { All, Bosses, Events, Daily, Festivals, Puzzles, Races, Mastery, Explore }

    internal sealed class AdventureProfile
    {
        // Null means permission was missing or the read failed, never "nothing unlocked".
        public Guid AccountId { get; set; }
        public HashSet<string> Access { get; set; }
        public HashSet<string> Mounts { get; set; }
        public HashSet<int> Completed { get; set; }
        public Dictionary<int, int> Progress { get; set; }

        public bool Done(int id) => Completed?.Contains(id) == true;
        public int Count(int id) => Progress != null && Progress.TryGetValue(id, out int count) ? count : 0;
    }

    internal sealed class Recommendation
    {
        public string Id { get; }
        public string Title { get; }
        public int MapId { get; }
        public string Map { get; }
        public string Waypoint { get; }
        public string Hint { get; }
        public string Reason { get; }
        public string Badge { get; }
        public DateTimeOffset? Scheduled { get; }

        internal Recommendation(Activity activity, string hint, string reason, DateTimeOffset? scheduled, string badge)
        {
            Id = activity.Id;
            Title = activity.Title;
            MapId = activity.MapId;
            Map = activity.Map;
            Waypoint = activity.Waypoint;
            Hint = hint;
            Reason = reason;
            Badge = badge;
            Scheduled = scheduled;
        }
    }

    internal static class AdventurePlanner
    {
        internal const string StartingNow = "Starting Now";
        internal const string HappeningNow = "Happening Now";

        // The Events tab also contains encounters with a more specific name in GW2.
        internal static string CardType(Activity activity) => activity.Id switch
        {
            "convergence-balrior" or "convergence-nayos" or "convergence-nexus" => "Convergence",
            "marionette" or "lions-arch" or "nightmares" or "dragonstorm" => "Public Instance",
            "target-practice" or "fly-by-night" => "Adventure",
            "jade-maw" or "ember-bay" or "pinata" or "doppelganger" or "branded-shatterer" => "Group Event",
            _ => activity.Group ?? activity.Category
        };

        internal static AdventureType TypeFor(Activity activity) => activity.Category switch
        {
            Activity.Boss => AdventureType.Bosses,
            Activity.Festival => AdventureType.Festivals,
            Activity.Daily => AdventureType.Daily,
            AdventureCatalog.Meta or "Treasure Hunt" or "Bounty" => AdventureType.Events,
            AdventureCatalog.Jump => AdventureType.Puzzles,
            Activity.Race or "Griffon Race" => AdventureType.Races,
            AdventureCatalog.Insight => AdventureType.Mastery,
            _ => AdventureType.Explore
        };

        // Scheduled starts are exact minutes. Count the final fraction of a second as one.
        internal static string StartLabel(DateTimeOffset start, DateTimeOffset now)
        {
            long seconds = start.ToUnixTimeSeconds() - now.ToUnixTimeSeconds();
            if (seconds >= 3600) return $"{seconds / 3600}:{seconds / 60 % 60:D2}:{seconds % 60:D2}";
            if (seconds > 0) return $"{seconds / 60:D2}:{seconds % 60:D2}";
            return seconds > -60 ? StartingNow : $"Scheduled for {start.ToLocalTime():HH:mm}";
        }

        internal static string ResetClock(DateTimeOffset now)
        {
            long left = 86400 - now.ToUnixTimeSeconds() % 86400;
            return $"{left / 3600:D2}:{left / 60 % 60:D2}:{left % 60:D2}";
        }

        // A negative offset keeps the current occurrence, even if it began yesterday.
        // Public timers can arrive in any order, so find both neighbors in one pass.
        private static int StartOffset(int[] starts, int minute, int duration)
        {
            int next = 1440, elapsed = 1440;
            foreach (int start in starts)
            {
                next = Math.Min(next, (start + 1440 - minute) % 1440);
                elapsed = Math.Min(elapsed, (minute + 1440 - start) % 1440);
            }
            return elapsed < duration ? -elapsed : next;
        }

        public static IReadOnlyList<Recommendation> Rank(AdventureProfile profile, int mapId,
            DateTimeOffset now, AdventureType type = AdventureType.All, AdventureRotation rotation = null)
        {
            var player = profile ?? new AdventureProfile();
            var utc = now.UtcDateTime;
            int minute = utc.Hour * 60 + utc.Minute;
            var choices = new List<(Recommendation Trip, DateTimeOffset? OngoingStart, int Score)>();
            var live = rotation ?? AdventureRotation.Empty;
            foreach (var a in AdventureCatalog.All.Concat(live.Extras(utc.Date)))
            {
                bool festival = a.Category == Activity.Festival;
                bool active = festival && live.Festival == a.Id;
                if (type == AdventureType.All && festival && !active) continue;
                bool festivalDaily = a.Category == Activity.Daily && a.Group == DailyRotation.FestivalDaily;
                if (type != AdventureType.All && TypeFor(a) != type &&
                    !(type == AdventureType.Festivals && festivalDaily)) continue;
                if (a.Achievement != 0 && player.Done(a.Achievement)) continue;
                if (a.Achievement == 7225 && player.Mounts?.Contains("skyscale") == true) continue;
                if (a.Mount != null && player.Mounts?.Contains(a.Mount) == false) continue;
                if (player.Access != null && !HasAccess(player.Access, a.Expansion)) continue;

                var starts = live.StartsFor(a);
                int duration = a.Category is Activity.Boss or AdventureCatalog.Meta ? a.Minutes : 0;
                int offset = starts == null ? 0 : StartOffset(starts, minute, duration);
                bool ongoing = starts != null && duration > 0 && offset <= 0;

                var reasons = new List<string>();
                int score = active ? 400 : a.Category == Activity.Daily ? 200 : 0;
                if (a.MapId > 0 && a.MapId == mapId)
                {
                    if (a.Category != Activity.Daily) score += 80;
                    reasons.Add("Current Map");
                }
                reasons.Add(CardType(a));
                DateTimeOffset? scheduled = starts == null ? (DateTimeOffset?)null :
                    new DateTimeOffset(utc.Date.AddMinutes(minute + offset));
                if (scheduled.HasValue)
                {
                    reasons.Add(ongoing ? $"Estimated end at {scheduled.Value.AddMinutes(duration).ToLocalTime():HH:mm}" :
                        offset == 0 ? StartingNow : $"Starts at {scheduled.Value.ToLocalTime():HH:mm}");
                    // A boss kill can earn an egg infusion too, if that objective is still open.
                    if (a.Category == Activity.Boss && player.Count(6984) > 0 && !player.Done(6984))
                    {
                        reasons.Add("Skyscale Egg Infusions");
                        score += 12;
                    }
                }
                if (a.Expansion != null && player.Access == null)
                {
                    string expansion = ExpansionName(a.Expansion);
                    if (!reasons.Contains(expansion)) reasons.Add(expansion);
                    if (a.Category != Activity.Daily) score -= 25;
                }
                int current = player.Count(a.Achievement);
                if (current > 0 && current < a.Target)
                {
                    reasons.Add($"{current}/{a.Target}");
                    score += 30;
                }
                if (a.Achievement == 7225 && player.Mounts != null) score += 24;
                if (a.Mount != null && player.Mounts != null) score += 12;
                if (a.Category == Activity.Race && player.Mounts?.Contains("roller_beetle") == true)
                    score += 8;

                string hint = HintFor(a, player);
                string badge = ongoing || active ? HappeningNow : festival ? "Seasonal" :
                    a.Category == Activity.Boss && starts == null ? "Schedule Unknown" : null;
                var note = string.Join("  •  ", reasons);
                if (a.More != null) note += "\n" + a.More;
                var trip = new Recommendation(a, hint, note, scheduled, badge);
                choices.Add((trip, ongoing ? scheduled : null, score));
            }

            // Lead with encounters that just began, then count down to future starts.
            // Festivals share the badge but have no timed occurrence.
            return choices.OrderByDescending(x => x.OngoingStart)
                .ThenBy(x => x.Trip.Scheduled ?? DateTimeOffset.MaxValue)
                .ThenByDescending(x => x.Score).Select(x => x.Trip).ToArray();
        }

        private static string ExpansionName(string expansion) => expansion switch
        {
            "HoT" => "Heart of Thorns",
            "PoF" => "Path of Fire",
            "EoD" => "End of Dragons",
            "SotO" => "Secrets of the Obscure",
            "JW" => "Janthir Wilds",
            "VoE" => "Visions of Eternity",
            _ => "Expansion Required"
        };

        private static bool HasAccess(HashSet<string> access, string expansion)
        {
            switch (expansion)
            {
                case "Expansion": return access.Any(x => x != "GuildWars2" && x != "PlayForFree" && x != "None");
                case "HoT": return access.Contains("HeartOfThorns") || access.Contains("PathOfFire");
                case "PoF": return access.Contains("PathOfFire");
                case "EoD": return access.Contains("EndOfDragons");
                case "SotO": return access.Contains("SecretsOfTheObscure");
                case "JW": return access.Contains("JanthirWilds");
                case "VoE": return access.Contains("VisionsOfEternity");
                default: return expansion == null;
            }
        }

        internal static string HintFor(Activity activity, AdventureProfile profile) =>
            activity.Achievement == 7225 ? SkyscaleTip(profile, activity.Hint) : activity.Hint;

        // The aggregate count alone doesn't tell us *which* steps are done.
        private static string SkyscaleTip(AdventureProfile player, string start)
        {
            if (player.Done(6984) && player.Done(6993) && player.Done(7134))
                return "Train Rising Spirits in the Flight Training mastery track.\nReturn to Skyscale Trainer Dyanne at the Beacon of Ages.";
            if (player.Count(6984) > 0 && !player.Done(6984))
                return "Open Skyscale Egg Infusions in the Achievements panel.\nSelect a missing infusion and follow its hint.\nReturn to Dyanne when the collection is complete.";
            if (player.Count(6993) > 0 && !player.Done(6993))
                return "Check Skyscale Growing Comforts for missing items.\nFor the Skyscale Treat, bring Dyanne 12 Pieces of Skyscale Food.";
            if (player.Count(7134) > 0 && !player.Done(7134))
                return "Open Skyscale Saddle Materials in the Achievements panel.\nCheck each missing item for its Faction Provisioner.";
            if (player.Count(7225) > 0)
                return "Open A New Friend in the Achievements panel.\nCheck which of Dyanne's collections you still need.\nTrain Rising Spirits in the Flight Training mastery track.";
            return start;
        }
    }
}
