using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace AdventureGuide
{
    internal static class AdventureTimers
    {
        internal const string Url = "https://wiki.guildwars2.com/wiki/Widget:Event_timer/data.json?action=raw";
        private const int Day = 1440;

        // Accept only timing data. Titles, descriptions and waypoint links stay local.
        // Missing keys leave the corresponding offline schedule in place.
        internal static Dictionary<string, int[]> Parse(string json)
        {
            var result = new Dictionary<string, int[]>(StringComparer.Ordinal);
            if (string.IsNullOrWhiteSpace(json)) return result;
            var settings = new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error };
            if (JObject.Parse(json, settings)["events"] is not JObject events) return result;

            void Add(string code, string title, params (int Ref, string Name, string Id)[] slots)
            {
                if (events[code] is not JObject group || group["name"]?.Type != JTokenType.String ||
                    (string)group["name"] != title ||
                    group["segments"] is not JObject segments || segments.Count != slots.Length ||
                    group["sequences"] is not JObject sequences) return;

                var labels = new Dictionary<int, string>();
                foreach (var slot in slots)
                {
                    if (segments[slot.Ref.ToString(CultureInfo.InvariantCulture)] is not JObject segment ||
                        segment["name"]?.Type != JTokenType.String) return;
                    string name = (string)segment["name"];
                    if (slot.Id == null && name != slot.Name) return;
                    labels.Add(slot.Ref, name);
                }
                var partial = Read(sequences["partial"], labels);
                var pattern = Read(sequences["pattern"], labels);
                if (partial == null || pattern == null) return;
                var timeline = Expand(code, partial, pattern);
                if (timeline == null) return;
                var used = new HashSet<int>(timeline.Select(step => step.Ref));
                // A continuation can appear only in the opening fragment.
                if (code == "hot-ds" && partial.Length == 1 && partial[0].Ref == 0) used.Add(0);
                if (!used.SetEquals(labels.Keys)) return;
                foreach (var slot in slots)
                {
                    if (slot.Id == null || labels[slot.Ref] != slot.Name) continue;
                    int[] starts = timeline.Where(step => step.Ref == slot.Ref).Select(step => step.Minute).ToArray();
                    result.Add(slot.Id, starts);
                }
            }

            // Each tuple pairs the wiki's segment number and name with a catalog ID.
            // Empty intervals, preparation phases and continuations have no card.
            Add("core-wb", "World bosses",
                (1, "Admiral Taidha Covington", "admiral_taidha_covington"),
                (2, "Svanir Shaman Chief", "svanir_shaman_chief"),
                (3, "Megadestroyer", "megadestroyer"),
                (4, "Fire Elemental", "fire_elemental"),
                (5, "The Shatterer", "the_shatterer"),
                (6, "Great Jungle Wurm", "great_jungle_wurm"),
                (7, "Modniir Ulgoth", "modniir_ulgoth"),
                (8, "Shadow Behemoth", "shadow_behemoth"),
                (9, "Claw of Jormag", "claw_of_jormag"),
                (10, "Golem Mark II", "inquest_golem_mark_ii"));
            Add("core-hwb", "Hard world bosses",
                (0, "", null),
                (1, "Triple Trouble", "triple_trouble_wurm"),
                (2, "Karka Queen", "karka_queen"),
                (3, "Tequatl the Sunless", "tequatl_the_sunless"));
            Add("lws5-bm", "Bjora Marches",
                (0, "", null),
                (1, "Drakkar and Spirits of the Wild", "drakkar"),
                (2, "Defend Jora's Keep", "storms-winter"),
                (3, "Shards and Construct", null),
                (4, "Icebrood Champions", null));
            Add("jw-js", "Janthir Syntri",
                (0, "", null),
                (1, "Of Mists and Monsters", "mists_and_monsters_titans"));
            Add("hot-td", "Tangled Depths",
                (0, "Advancing Across Tangled Roots (Outposts)", "tangled-outposts"),
                (1, "Prep", null),
                (2, "King of the Jungle (Chak Gerent)", "chak"));
            Add("hot-ab", "Auric Basin",
                (0, "Defending Tarir (Pylons)", "tarir-pylons"),
                (1, "Challenges", null),
                (2, "Battle in Tarir (Octovine)", "tarir"),
                (3, "Reset", null));
            Add("lws2-dt", "Dry Top",
                (0, "Crash Site", null),
                (1, "Sandstorm", "dry-top"));
            Add("eod-sp", "Seitung Province",
                (0, "", null),
                (1, "Aetherblade Assault", "aetherblades"));
            Add("hot-vb", "Verdant Brink",
                (0, "Day: Securing Verdant Brink", "verdant-day"),
                (1, "Night: Night and the Enemy", "verdant-night"),
                (2, "Night Bosses", "canopy"));
            Add("hot-ds", "Dragon's Stand",
                (0, "(continued)", null),
                (1, "Start advancing on the Blighting Towers", "dragons-stand"));
            Add("lws3-ld", "Lake Doric",
                (1, "Saidra's Haven", "saidra"),
                (2, "New Loamhurst", "loamhurst"),
                (3, "Noran's Homestead", "noran"));
            Add("pof-co", "Crystal Oasis",
                (0, "", null),
                (1, "Rounds 1 to 3", "casino"),
                (2, "Pinata/Reset", "pinata"));
            Add("pof-dh", "Desert Highlands",
                (0, "", null),
                (1, "Buried Treasure", "buried-treasure"));
            Add("pof-er", "Elon Riverlands",
                (0, "", null),
                (1, "The Path to Ascension: Augury Rock", "augury"),
                (2, "Doppelganger", "doppelganger"));
            Add("pof-td", "The Desolation",
                (0, "", null),
                (1, "Maws of Torment", "maws"),
                (2, "Junundu Rising", "junundu"));
            Add("pof-dv", "Domain of Vabbi",
                (0, "", null),
                (1, "Serpents' Ire", "serpents-ire"),
                (2, "Forged with Fire", "forged-fire"));
            Add("lws4-di", "Domain of Istan",
                (0, "", null),
                (1, "Palawadan", "palawadan"));
            Add("lws4-jb", "Jahai Bluffs",
                (0, "", null),
                (1, "Escorts", "jahai-escort"),
                (2, "Death-Branded Shatterer", "branded-shatterer"));
            Add("lws4-tp", "Thunderhead Peaks",
                (0, "", null),
                (1, "Thunderhead Keep", "thunderhead"),
                (2, "The Oil Floes", "oil-floes"));
            Add("lws5-gv", "Grothmar Valley",
                (0, "", null),
                (1, "Effigy", "sacred-flame"),
                (2, "Doomlore Shrine", "doomlore"),
                (3, "Ooze Pits", "ooze-pit"),
                (4, "Metal Concert", "metal-legion"));
            Add("eod-nkc", "New Kaineng City",
                (0, "", null),
                (1, "Kaineng Blackout", "blackout"));
            Add("eod-ew", "The Echovald Wilds",
                (0, "", null),
                (1, "Gang War", "gang-war"),
                (2, "Aspenwood", "aspenwood"));
            Add("eod-de", "Dragon's End",
                (1, "Preparations", null),
                (2, "Jade Maw", "jade-maw"),
                (3, "The Battle for the Jade Sea", "jade-sea"));
            Add("soto-sa", "Skywatch Archipelago",
                (0, "", null),
                (1, "Unlocking the Wizard's Tower", "wizard-tower"));
            Add("soto-wt", "Wizard's Tower",
                (0, "", null),
                (1, "Target Practice", "target-practice"),
                (2, "Fly by Night", null),
                (3, "Target Practice & Fly by Night", "fly-by-night"));
            Add("soto-am", "Amnytas",
                (0, "", null),
                (1, "Defense of Amnytas", "amnytas"));
            Add("jw-bn", "Bava Nisos",
                (0, "", null),
                (1, "A Titanic Voyage", "titanic-voyage"));
            Add("voe-ss", "Shipwreck Strand",
                (0, "", null),
                (1, "Hammerhart Rumble!", "hammerhart"));
            Add("voe-sw", "Starlit Weald",
                (0, "", null),
                (1, "Secrets of the Weald", "weald"));
            Add("voe-eg", "Eternity's Garden",
                (0, "", null),
                (1, "Shackles of the Ancients", "shackles"));
            Add("voe-lh", "Leyspring Hollows",
                (0, "", null),
                (1, "Depths of Cruelty", "cruelty"));
            Add("public-eotn", "Eye of the North",
                (0, "", null),
                (1, "Twisted Marionette", "marionette"),
                (2, "Battle For Lion's Arch", "lions-arch"),
                (3, "Dragonstorm", "dragonstorm"),
                (4, "Tower of Nightmares", "nightmares"));
            Add("public-con", "Convergence",
                (0, "", null),
                (1, "Mount Balrior", "convergence-balrior"),
                (2, "Outer Nayos", "convergence-nayos"),
                (3, "Nexus of Eternity", "convergence-nexus"));
            return result;
        }

        private static (int Ref, int Duration)[] Read(JToken token, Dictionary<int, string> labels)
        {
            if (token is not JArray rows || rows.Count > Day) return null;
            var steps = new (int Ref, int Duration)[rows.Count];
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i] is not JObject row || row.Count != 2 ||
                    !ReadNumber(row["r"], out int id) || !labels.ContainsKey(id) ||
                    !ReadNumber(row["d"], out int minutes) || minutes < 1 || minutes > Day)
                    return null;
                steps[i] = (id, minutes);
            }
            return steps;
        }

        private static bool ReadNumber(JToken token, out int value)
        {
            value = 0;
            return token?.Type == JTokenType.Integer &&
                int.TryParse(token.ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out value);
        }

        private static List<(int Ref, int Minute)> Expand(string code,
            (int Ref, int Duration)[] partial, (int Ref, int Duration)[] pattern)
        {
            var timeline = new List<(int Ref, int Minute)>();
            int minute = 0;
            if (code == "core-hwb")
            {
                // Hard bosses have one explicit day plus a short preview of tomorrow.
                if (pattern.Length != 0) return null;
                foreach (var step in partial)
                {
                    if (minute >= Day) break;
                    timeline.Add((step.Ref, minute));
                    minute += step.Duration;
                }
                return minute == Day ? timeline : null;
            }

            // A partial row is the tail of yesterday's cycle. The first segment
            // can be shortened at midnight without representing a new start.
            int period = pattern.Sum(step => step.Duration);
            if (period == 0 || Day % period != 0 || partial.Length > pattern.Length) return null;
            for (int i = 0; i < partial.Length; i++)
            {
                var expected = pattern[pattern.Length - partial.Length + i];
                var actual = partial[i];
                // Dragon's Stand uses a separate "(continued)" segment at midnight.
                bool continued = code == "hot-ds" && i == 0 && actual.Ref == 0;
                if ((!continued && actual.Ref != expected.Ref) || actual.Duration > expected.Duration ||
                    (i > 0 && actual.Duration != expected.Duration)) return null;
                minute += actual.Duration;
            }

            // Start one cycle early, retaining only starts in today's UTC window.
            minute -= period;
            while (minute < Day)
            {
                foreach (var step in pattern)
                {
                    if (minute >= Day) break;
                    if (minute >= 0) timeline.Add((step.Ref, minute));
                    minute += step.Duration;
                }
            }
            return timeline;
        }
    }
}
