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
        internal static AdventureType TypeFor(Activity activity) => activity.Category switch
        {
            Activity.Boss => AdventureType.Bosses,
            Activity.Festival => AdventureType.Festivals,
            Activity.Daily => AdventureType.Daily,
            AdventureCatalog.Meta or "Buried chests" or "Group bounties" => AdventureType.Events,
            AdventureCatalog.Jump => AdventureType.Puzzles,
            Activity.Race or "Griffon race" => AdventureType.Races,
            AdventureCatalog.Insight => AdventureType.Mastery,
            _ => AdventureType.Explore
        };

        // Scheduled starts are exact minutes. Count the final fraction of a second as one.
        internal static string StartLabel(DateTimeOffset start, DateTimeOffset now)
        {
            long seconds = start.ToUnixTimeSeconds() - now.ToUnixTimeSeconds();
            if (seconds >= 3600) return $"{seconds / 3600}:{seconds / 60 % 60:D2}:{seconds % 60:D2}";
            if (seconds > 0) return $"{seconds / 60:D2}:{seconds % 60:D2}";
            return seconds > -60 ? "Due now" : $"At {start.ToLocalTime():HH:mm}";
        }

        internal static string ResetClock(DateTimeOffset now)
        {
            long left = 86400 - now.ToUnixTimeSeconds() % 86400;
            return $"{left / 3600:D2}:{left / 60 % 60:D2}:{left % 60:D2}";
        }

        public static IReadOnlyList<Recommendation> Rank(AdventureProfile profile, int mapId,
            DateTimeOffset now, AdventureType type = AdventureType.All, AdventureRotation rotation = null)
        {
            var player = profile ?? new AdventureProfile();
            var utc = now.UtcDateTime;
            int minute = utc.Hour * 60 + utc.Minute;
            var choices = new List<(Recommendation Trip, int Score)>();
            var live = rotation ?? AdventureRotation.Empty;
            foreach (var a in AdventureCatalog.All.Concat(live.Extras(utc.Date)))
            {
                bool festival = a.Category == Activity.Festival;
                bool active = festival && live.Festival == a.Id;
                if (type == AdventureType.All && festival && !active) continue;
                bool festivalDaily = a.Category == Activity.Daily && a.Group == "Festival daily";
                if (type != AdventureType.All && TypeFor(a) != type &&
                    !(type == AdventureType.Festivals && festivalDaily)) continue;
                if (a.Achievement != 0 && player.Done(a.Achievement)) continue;
                if (a.Achievement == 7225 && player.Mounts?.Contains("skyscale") == true) continue;
                if (a.Mount != null && player.Mounts?.Contains(a.Mount) == false) continue;
                if (player.Access != null && !HasAccess(player.Access, a.Expansion)) continue;

                // A scheduled minute is a start time, not a claim that the
                // event is running in this player's instance.
                var starts = live.StartsFor(a);
                int wait = starts == null ? 0 : starts.Min(start => (start + 1440 - minute) % 1440);

                var reasons = new List<string>();
                int score = active ? 400 : a.Category == Activity.Daily ? 200 : 0;
                if (a.MapId > 0 && a.MapId == mapId)
                {
                    if (a.Category != Activity.Daily) score += 80;
                    reasons.Add("Here");
                }
                reasons.Add(a.Group ?? a.Category);
                if (a.Group != null) reasons.Add(a.Category);
                if (starts != null)
                {
                    reasons.Add(wait == 0 ? "Scheduled now" : $"In {wait} min");
                    // A boss kill can earn an egg infusion too, if that objective is still open.
                    if (a.Category == Activity.Boss && player.Count(6984) > 0 && !player.Done(6984))
                    {
                        reasons.Add("Check egg list");
                        score += 12;
                    }
                }
                if (a.Expansion != null && player.Access == null)
                {
                    reasons.Add(a.Expansion);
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
                DateTimeOffset? scheduled = starts == null ? (DateTimeOffset?)null :
                    new DateTimeOffset(utc.Date.AddMinutes(minute + wait));
                string badge = festival ? (active ? "In season" : "Seasonal") :
                    a.Category == Activity.Boss && starts == null ? "Unscheduled" : null;
                if (a.More != null) reasons.Add(a.More);
                var trip = new Recommendation(a, hint, string.Join("  •  ", reasons), scheduled, badge);
                choices.Add((trip, score));
            }

            // Put live countdowns first. Break ties and rank open-ended
            // adventures by proximity, account progress and mount access.
            return choices.OrderBy(x => x.Trip.Scheduled ?? DateTimeOffset.MaxValue)
                .ThenByDescending(x => x.Score).Select(x => x.Trip).ToArray();
        }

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
                return "Check Rising Spirits in Flight Training.\nReturn to Dyanne at the Beacon of Ages with all three collections complete.";
            if (player.Count(6984) > 0 && !player.Done(6984))
                return "Check Egg Infusions for missing entries.\nDefeat world bosses or revive allies as the list requires.\nReturn the completed list to Dyanne.";
            if (player.Count(6993) > 0 && !player.Done(6993))
                return "Check Growing Comforts before buying supplies.\nIf you still need the treat, bring 12 Pieces of Skyscale Food to Dyanne.";
            if (player.Count(7134) > 0 && !player.Done(7134))
                return "Check Saddle Materials for missing parts.\nVisit provisioners at Wizard's Ascent, Droknar's Light or Rata Novus.";
            if (player.Count(7225) > 0)
                return "Review A New Friend in your achievements.\nBring an abandoned egg to Dyanne at the Beacon of Ages.\nTrain Rising Spirits while working on her three collections.";
            return start;
        }
    }
}
