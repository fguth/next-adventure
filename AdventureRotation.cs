using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace AdventureGuide
{
    // A read-only snapshot. The rendering thread only swaps complete responses.
    internal sealed class AdventureRotation
    {
        internal static readonly AdventureRotation Empty = new AdventureRotation();
        internal static readonly string[] ExtraCovers =
        {
            "covers/daily-quest.jpg", "covers/daily-fractal.jpg", "covers/daily-raid.jpg",
            "covers/daily-hunt.jpg", "covers/daily-harvest.jpg", "covers/daily-vista.jpg",
            "covers/daily-racing.jpg", "covers/daily-eod.jpg", "covers/daily-ibs.jpg",
            "covers/daily-lw3.jpg", "covers/daily-lw4.jpg", "covers/daily-vault.jpg",
            "covers/daily-ice.jpg", "covers/daily-gifts.jpg", "covers/daily-fishing.jpg", "covers/daily-crafting.jpg"
        };

        internal readonly DateTime Day;
        internal readonly string Festival;
        internal readonly Activity[] Dailies, NewBosses;
        internal readonly int BossCount;
        internal readonly IReadOnlyDictionary<string, int[]> Timers;
        private readonly Dictionary<string, Activity> _extras;

        internal AdventureRotation(DateTime day = default, string festival = null, Activity[] dailies = null,
            IReadOnlyDictionary<string, int[]> timers = null, Activity[] newBosses = null, int bossCount = 0)
        {
            Day = day;
            Festival = festival;
            Dailies = dailies ?? Array.Empty<Activity>();
            Timers = timers ?? new Dictionary<string, int[]>();
            NewBosses = newBosses ?? Array.Empty<Activity>();
            BossCount = bossCount;
            _extras = Dailies.Concat(NewBosses).ToDictionary(a => a.Id);
        }

        internal IEnumerable<Activity> Extras(DateTime date) =>
            date == Day ? NewBosses.Concat(Dailies) : NewBosses;

        internal AdventureRotation Merge(AdventureRotation next)
        {
            bool same = next.Day == Day && next.Festival == Festival;
            return new AdventureRotation(next.Day, next.Festival,
                same && next.Dailies.Length == 0 ? Dailies : next.Dailies,
                next.Timers.Count == 0 ? Timers : next.Timers,
                next.BossCount == 0 ? NewBosses : next.NewBosses,
                next.BossCount == 0 ? BossCount : next.BossCount);
        }

        internal Activity Get(string id) =>
            _extras.TryGetValue(id, out var extra) ? extra : AdventureCatalog.ById[id];

        internal int[] StartsFor(Activity a) =>
            Timers.TryGetValue(a.Id, out var times) && times.Length > 0 ? times : a.Starts;

        // The worldbosses API is a roster, not a source of coordinates or spawn times.
        internal static Activity[] DiscoverBosses(string json, out int count)
        {
            var ids = JArray.Parse(json).OfType<JObject>().Select(obj => (string)obj["id"])
                .Where(id => id != null && Regex.IsMatch(id, "^[a-z0-9_]{2,64}$"))
                .Distinct().Take(100).ToArray();
            count = ids.Length;
            return ids.Where(id => !AdventureCatalog.ById.ContainsKey(id)).Select(id =>
            {
                var title = string.Join(" ", id.Split('_').Where(s => s.Length > 0)
                    .Select(s => char.ToUpperInvariant(s[0]) + s.Substring(1)));
                return new Activity("boss-" + id, DailyRotation.Short(title), Activity.Boss, 0,
                    0, "Tyria", null, "New entry in the world boss roster.\nCheck the in-game map for a start location.",
                    cover: "daily-hunt", more: title);
            }).ToArray();
        }
    }

    internal static class DailyRotation
    {
        internal const string GroupPath = "achievements/groups/18DB115A-8637-4290-A636-821362A3C4A8";
        internal static readonly int[] Defaults = { 88, 221, 238, 243, 321, 330, 475 };

        internal static int[] CategoryIds(string group) =>
            ((JArray)JObject.Parse(group)["categories"]).Values<int>()
                .Where(id => id > 0).Distinct().Take(40).ToArray();

        // Request the current schema. Legacy responses contain plain integer IDs.
        internal static Dictionary<int, int[]> Categories(string json, string festival)
        {
            var result = new Dictionary<int, int[]>();
            foreach (var item in JArray.Parse(json).OfType<JObject>())
            {
                var id = (int?)item["id"] ?? 0;
                if (id <= 0 || id == 367 || id == 102) continue; // Vault aggregate and legacy Lunar New Year.
                var seasonal = Festivals.FromDailyCategories(new[] { id });
                if (seasonal != null && seasonal != festival) continue;
                if (seasonal == null && !Defaults.Contains(id) &&
                    !Clean(item["name"]).StartsWith("Daily ", StringComparison.OrdinalIgnoreCase)) continue;
                if (!(item["achievements"] is JArray rows)) continue;
                var ids = rows.Select(row => row.Type == JTokenType.Integer ? (int)row : (int?)row["id"] ?? 0)
                    .Where(n => n > 0).Distinct().Take(40).ToArray();
                if (ids.Length > 0) result[id] = ids;
            }
            return result;
        }

        internal static string Clean(JToken token)
        {
            var text = (string)token ?? "";
            if (text.Length > 1500) return "";
            return Regex.Replace(Regex.Replace(text, "<[^>]*>", ""), @"\s+", " ").Trim()
                .Replace('’', '\'').Replace('—', '-').Replace('–', '-');
        }

        internal static string Short(string text)
        {
            if (text.Length <= 36) return text;
            int end = text.LastIndexOf(' ', 35);
            return text.Substring(0, end < 20 ? 35 : end).TrimEnd() + "…";
        }

        // The footer has room for three short rows. Keep long text in the tooltip.
        internal static string Steps(string text, string second)
        {
            var lines = new List<string>();
            foreach (var paragraph in new[] { text, second })
            {
                if (string.IsNullOrEmpty(paragraph)) continue;
                string rest = paragraph;
                while (rest.Length > 72 && lines.Count < 2)
                {
                    int split = rest.LastIndexOf(' ', 72);
                    if (split < 12) split = 71;
                    lines.Add(rest.Substring(0, split));
                    rest = rest.Substring(split).TrimStart();
                }
                if (lines.Count < 3) lines.Add(rest.Length <= 72 ? rest : rest.Substring(0, 70) + "…");
            }
            return string.Join("\n", lines);
        }

        private static (string group, string art, string expansion) Info(int category, string festival)
        {
            if (Festivals.FromDailyCategories(new[] { category }) == festival && festival != null)
                return ("Festival daily", festival, null);
            switch (category)
            {
                case 88: return ("Fractal", "daily-fractal", null);
                case 221: return ("Beetle race", "daily-racing", null);
                case 238: return ("Living World 3", "daily-lw3", "HoT");
                case 243: return ("Living World 4", "daily-lw4", "PoF");
                case 321: return ("Cantha", "daily-eod", "EoD");
                case 330: return ("Icebrood Saga", "daily-ibs", "PoF");
                case 475: return ("Raid bounty", "daily-raid", null);
                default: return ("Daily", "daily-quest", null);
            }
        }

        internal static Activity[] Read(Dictionary<int, int[]> groups, string achievements, string festival)
        {
            var items = JArray.Parse(achievements).OfType<JObject>()
                .Where(item => item["id"]?.Type == JTokenType.Integer).ToDictionary(item => (int)item["id"]);
            var rows = new List<(Activity activity, int row, int group)>();
            var seen = new HashSet<int>();
            foreach (var pair in groups)
            {
                int category = pair.Key;
                var (label, art, expansion) = Info(category, festival);
                var entries = pair.Value.Where(items.ContainsKey).Select(id => items[id]).ToArray();
                string context = string.Join(" ", entries.Select(item => Clean(item["name"]) + " " + Clean(item["requirement"])));
                var distinct = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                int index = 0;
                foreach (var item in entries)
                {
                    int id = (int)item["id"];
                    string name = Clean(item["name"]);
                    if (!seen.Add(id) || name.Length < 2 || id == 4482 || id == 6328) continue;
                    string requirement = Clean(item["requirement"]);
                    int goal = (int?)item["tiers"]?.First?["count"] ?? 0;
                    string title = Regex.Replace(name, @"^(?:Daily (?:Bonus Rewards: |Racer: |Tier [1-4] )?|Raid Bounty: )", "");
                    var route = DailyRoutes.Destination(category, name, requirement, context);
                    var map = route?.Map ?? "Tyria";
                    string tip = null;
                    if (category == 88)
                    {
                        if (title.StartsWith("Recommended Fractal-"))
                        {
                            title = title.Replace("Recommended Fractal-", "Recommended ");
                            requirement = "Choose " + title.Substring(12).ToLowerInvariant() + " at the fractal console.";
                        }
                        else requirement = "Select " + title + " at a tier your party can complete.";
                        tip = requirement;
                        requirement = "Enter the Fractals of the Mists portal near Fort Marriner.";
                    }
                    else if (category == 475) tip = "Find a squad and check its selected encounter before joining.";
                    else if (category == 221)
                    {
                        tip = "Bring a roller beetle or rent one at the course.";
                        if (requirement.Contains(" (")) requirement = requirement.Split('(')[0].TrimEnd();
                    }
                    else if (category == 238 && title.Contains(": ")) title = title.Substring(title.IndexOf(": ", StringComparison.Ordinal) + 2);
                    else if (category == 98 && title.Contains("Winter Wonderland"))
                    {
                        tip = requirement;
                        requirement = "Enter Winter Wonderland from the Crown Pavilion.";
                    }
                    if (title.Length < 2 || !distinct.Add(category == 88 ? title : requirement.Length > 0 ? requirement : title)) continue;
                    if (requirement.Length == 0) requirement = "Check " + name + " in the Achievements panel.";
                    if (goal > 1 && !Regex.IsMatch(requirement, @"\b" + goal + @"\b")) tip = "Target for this daily • " + goal;
                    string cover = art;
                    if (Regex.IsMatch(title, "Wonderland|Snowfall|Snowball|Snowmen")) cover = "daily-ice";
                    else if (Regex.IsMatch(title, "Gift|Present|Donation")) cover = "daily-gifts";
                    else if (title.Contains("Fisher")) cover = "daily-fishing";
                    else if (Regex.IsMatch(title, "Craft|Smith|Artisan")) cover = "daily-crafting";
                    else if (Regex.IsMatch(title, "Lumberer|Miner|Farmer|Gatherer|Forager|Harvester")) cover = "daily-harvest";
                    else if (Regex.IsMatch(title, "Slayer|Hunter|Killer")) cover = "daily-hunt";
                    else if (title.Contains("Vista")) cover = "daily-vista";
                    else if (title.Contains("Drakkar")) cover = "drakkar";
                    else if (title.Contains("Chest") || title.Contains("Looter")) cover = "daily-vault";
                    else if (category == 221 && route != null && route.Cover != "covers/daily-quest.jpg")
                        cover = route.Cover.Substring(7, route.Cover.Length - 11);
                    var activity = new Activity("daily-" + id, Short(title), Activity.Daily, 0,
                        route?.MapId ?? 0, map, route?.Waypoint, Steps(requirement, tip),
                        expansion: expansion, cover: cover, group: label, more: name + "\n" + requirement);
                    // Interleave categories so that the first page offers different kinds of play.
                    rows.Add((activity, index++, category));
                }
            }
            return rows.OrderBy(x => x.row).ThenBy(x => x.group).Select(x => x.activity).ToArray();
        }
    }
}
