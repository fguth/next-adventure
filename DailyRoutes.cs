using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventureGuide
{
    // Daily achievement IDs rotate. Match the English objective to a useful
    // starting point without claiming the objective itself is at the waypoint.
    internal static class DailyRoutes
    {
        private sealed class Route
        {
            internal readonly Waypoint Point;
            internal readonly string Map, Cover;

            internal Route(int id, int mapId, string map, string name, float x, float y, string cover = "daily-quest")
            {
                Point = new Waypoint(id, mapId, name, x, y);
                Map = map;
                Cover = cover;
            }
        }

        // English waypoint records from /v2/continents/1, floors 1, 38, 46 and 49.
        // The first waypoint per map is its general starting point.
        private static readonly Route[] Routes =
        {
            // Core Tyria
            new Route(239, 15, "Queensdale", "Shaemoor Waypoint", 43728.4f, 28589.9f),
            new Route(167, 17, "Harathi Hinterlands", "Seraph's Landing Waypoint", 46569.9f, 26596.1f),
            new Route(812, 18, "Divinity's Reach", "Crown Pavilion Waypoint", 43628.3f, 27229.6f),
            new Route(384, 19, "Plains of Ashford", "Smokestead Waypoint", 58138.5f, 30589.8f),
            new Route(846, 20, "Blazeridge Steppes", "Lowland Burns Waypoint", 62591.4f, 29268.2f, "the_shatterer"),
            new Route(337, 21, "Fields of Ruin", "Fallen Angels Garrison Waypoint", 61782.8f, 35261.6f),
            new Route(537, 22, "Fireheart Rise", "Severed Breach Waypoint", 58629.5f, 27336.5f),
            new Route(19, 23, "Kessex Hills", "Overlake Haven Waypoint", 44742.9f, 32051.8f),
            new Route(228, 24, "Gendarran Fields", "Provern Shore Waypoint", 48551.5f, 28867.2f, "lakeside"),
            new Route(483, 25, "Iron Marches", "Bloodfin Lake Waypoint", 61524f, 29597.6f),
            new Route(1343, 26, "Dredgehaunt Cliffs", "Sorrow's Embrace Waypoint", 52536.4f, 34075.8f),
            new Route(233, 27, "Lornar's Pass", "Durmand Priory Waypoint", 50639.8f, 31314.6f),
            new Route(962, 28, "Wayfarer Foothills", "Krennak's Homestead Waypoint", 55803.7f, 29098f, "svanir_shaman_chief"),
            new Route(582, 29, "Timberline Falls", "Okarinoo Waypoint", 53427.3f, 37497.4f),
            new Route(634, 30, "Frostgorge Sound", "Earthshake Waypoint", 56297.6f, 25884.3f, "claw_of_jormag"),
            new Route(187, 31, "Snowden Drifts", "Torstvedt Homestead Waypoint", 52847.1f, 28438.8f),
            new Route(221, 32, "Diessa Plateau", "Nageling Waypoint", 57747.5f, 29572.9f, "ghostfire"),
            new Route(311, 34, "Caledon Forest", "Gleaner's Cove Waypoint", 42534.7f, 35459.8f),
            new Route(71, 35, "Metrica Province", "Muridian Waypoint", 40840.7f, 33722.1f, "fire_elemental"),
            new Route(719, 39, "Mount Maelstrom", "Avernan Waypoint", 52453.3f, 39564.9f, "infernal"),
            new Route(1040, 50, "Lion's Arch", "Trader's Forum Waypoint", 49063.6f, 30911f),
            new Route(750, 51, "Straits of Devastation", "Fort Trinity Waypoint", 50061.3f, 40004.1f),
            new Route(464, 53, "Sparkfly Fen", "Splintered Coast Waypoint", 48647.6f, 38360.6f, "tequatl_the_sunless"),
            new Route(99, 54, "Brisban Wildlands", "Gallowfields Waypoint", 39175.1f, 31346.1f),
            new Route(801, 62, "Cursed Shore", "Caer Shadowfain Waypoint", 44087.2f, 42138.6f),
            new Route(682, 65, "Malchor's Leap", "Valley of Lyss Waypoint", 46178.6f, 41237.6f),
            new Route(420, 73, "Bloodtide Coast", "Sorrowful Waypoint", 48753.2f, 32780f),
            new Route(1210, 91, "The Grove", "Upper Commons Waypoint", 43161.8f, 37494.4f),
            new Route(1044, 139, "Rata Sum", "Magustan Court Waypoint", 38775.1f, 36969.6f),
            new Route(933, 218, "Black Citadel", "Mustering Ground Waypoint", 57733.4f, 30623.3f),
            new Route(912, 326, "Hoelbrak", "Hero's Compass Waypoint", 53048.7f, 30340f),
            new Route(1749, 873, "Southsun Cove", "Pearl Islet Waypoint", 46589.2f, 36791.8f),
            new Route(1820, 922, "Labyrinthine Cliffs", "Bazaar Docks Waypoint", 55717.5f, 39109.2f),
            new Route(1823, 929, "The Crown Pavilion", "Crown Pavilion Waypoint", 43418.7f, 27271.4f),
            new Route(1914, 988, "Dry Top", "Prosperity Waypoint", 37988.4f, 32717.8f, "dry-top"),
            new Route(1919, 1015, "The Silverwastes", "Camp Resolve Waypoint", 38451.1f, 31736.5f, "silverwastes"),

            // Heart of Thorns and Living World Season 3
            new Route(1984, 1042, "Verdant Brink", "Shipwreck Peak Waypoint", 35130.5f, 31740.6f, "verdant-day"),
            new Route(2156, 1043, "Auric Basin", "Eastwatch Waypoint", 35047.7f, 33802.8f, "tarir"),
            new Route(1996, 1045, "Tangled Depths", "Ogre Camp Waypoint", 36673.7f, 35237.7f, "tangled-outposts"),
            new Route(2064, 1041, "Dragon's Stand", "Pact Base Camp Waypoint", 36648.9f, 36231.5f, "dragons-stand"),
            new Route(2379, 1165, "Bloodstone Fen", "Soulkeeper's Airship Waypoint", 35212.1f, 30583.8f),
            new Route(2399, 1175, "Ember Bay", "Promontory Waypoint", 38980.3f, 46425.7f),
            new Route(2429, 1178, "Bitterfrost Frontier", "Sorrow's Eclipse Waypoint", 54983.6f, 23969.6f),
            new Route(2477, 1185, "Lake Doric", "Doric's Landing Waypoint", 45004.7f, 27001.9f, "noran"),
            new Route(2493, 1195, "Draconis Mons", "Mariner Landing Waypoint", 36016.2f, 41919.2f),
            new Route(2543, 1203, "Siren's Landing", "Camp Reclamation Waypoint", 49392.5f, 42605f),

            // Path of Fire and Living World Season 4
            new Route(2747, 1210, "Crystal Oasis", "Amnoon Waypoint", 58615.4f, 43742.9f, "bounties"),
            new Route(2667, 1211, "Desert Highlands", "Makali Outpost Waypoint", 60676.5f, 42149.4f),
            new Route(2600, 1228, "Elon Riverlands", "Olishar's Oasis Camp Waypoint", 60363.6f, 46367.2f),
            new Route(2753, 1226, "The Desolation", "Lair of the Forgotten Waypoint", 61423.3f, 51140.4f),
            new Route(2797, 1248, "Domain of Vabbi", "Vehjin Palace Waypoint", 64290.5f, 53303.7f),
            new Route(2825, 1263, "Domain of Istan", "Chalon Docks Waypoint", 57792.9f, 61028.3f, "palawadan"),
            new Route(2883, 1271, "Sandswept Isles", "Atholma Waypoint", 53327f, 56442.8f),
            new Route(2903, 1288, "Domain of Kourna", "Allied Encampment Waypoint", 64765.1f, 61579.3f),
            new Route(2963, 1301, "Jahai Bluffs", "Venta Pass Waypoint", 63986.3f, 57861f, "jahai-escort"),
            new Route(2982, 1310, "Thunderhead Peaks", "Revolution's Heart Waypoint", 56733f, 37407.9f, "thunderhead"),
            new Route(3038, 1317, "Dragonfall", "Pact Command Waypoint", 46814f, 48720f),

            // The Icebrood Saga and Cantha
            new Route(3099, 1330, "Grothmar Valley", "Blood Keep Waypoint", 60426.8f, 18848.4f, "metal-legion"),
            new Route(3111, 1343, "Bjora Marches", "Jora's Keep Waypoint", 58936.7f, 18318.8f, "storms-winter"),
            new Route(3172, 1371, "Drizzlewood Coast", "Base Camp Waypoint", 50992.2f, 21878.1f),
            new Route(3081, 1370, "Eye of the North", "Eye of the North Waypoint", 57864.6f, 21794.7f),
            new Route(3263, 1442, "Seitung Province", "Monastery Waypoint", 21672.7f, 102058f, "tengu"),
            new Route(3270, 1438, "New Kaineng City", "Promenade Waypoint", 25472.8f, 99591.6f, "blackout"),
            new Route(3271, 1452, "The Echovald Wilds", "Mori Village Waypoint", 32842f, 103030f, "gang-war"),
            new Route(3232, 1422, "Dragon's End", "Harvest Complex Waypoint", 34181f, 103953f, "jade-sea"),
            new Route(3427, 1428, "Arborstone", "Arborstone Waypoint", 29844.8f, 101425f),
            new Route(3498, 1490, "Gyala Delve", "Park Mining Ops Waypoint", 37631.4f, 100871f),

            // Secrets of the Obscure, Janthir Wilds and Visions of Eternity
            new Route(3615, 1509, "The Wizard's Tower", "Tower Courtyard Waypoint", 24102.9f, 22231.4f),
            new Route(3627, 1510, "Skywatch Archipelago", "Beacon of Ages Waypoint", 26836.3f, 24387.4f, "skyscale"),
            new Route(3645, 1517, "Amnytas", "Bastion of Balance Waypoint", 23750.8f, 19530.4f),
            new Route(3686, 1526, "Inner Nayos", "Astral Ward Camp Waypoint", 22367.2f, 23760.7f),
            new Route(3758, 1550, "Lowland Shore", "Harvest Den Waypoint", 42924.4f, 22729.7f, "ruminant"),
            new Route(3767, 1554, "Janthir Syntri", "Forager's Hunt Waypoint", 40824.6f, 16638.4f),
            new Route(3920, 1575, "Mistburned Barrens", "Alliance Staging Ground", 34312.3f, 11578f),
            new Route(3937, 1574, "Bava Nisos", "Mantle's Arrival Waypoint", 36051.3f, 11654.2f),
            new Route(4044, 1595, "Shipwreck Strand", "Hullgarden Pier Waypoint", 11661.4f, 59029.4f, "hammerhart"),
            new Route(4032, 1593, "Starlit Weald", "Foothold Bivouac Waypoint", 8698.36f, 59533.1f, "weald"),
            new Route(4080, 1622, "Eternity's Garden", "Sanctum Exterior Waypoint", 4867.48f, 61003.2f, "shackles"),
            new Route(4118, 1633, "Leyspring Hollows", "Sealed Vestibule Waypoint", 5819.77f, 59557.2f, "cruelty"),

            // Individual races, encounters, puzzles and portals
            new Route(247, 15, "Queensdale", "Swamplost Haven Waypoint", 44959.4f, 30336.3f, "shadow_behemoth"),
            new Route(195, 17, "Harathi Hinterlands", "Arcallion Waypoint", 47559.2f, 26139.4f),
            new Route(967, 19, "Plains of Ashford", "Loreclaw Waypoint", 61161.7f, 31717.8f, "loreclaw"),
            new Route(509, 20, "Blazeridge Steppes", "Behem Waypoint", 63393.2f, 31557f, "behem"),
            new Route(215, 21, "Fields of Ruin", "Tenaebron Waypoint", 62073.2f, 32995.4f),
            new Route(18, 23, "Kessex Hills", "Cereboth Waypoint", 45528.3f, 31950.6f),
            new Route(225, 24, "Gendarran Fields", "Broadhollow Waypoint", 48027f, 30390f),
            new Route(484, 25, "Iron Marches", "Old Piken Ruins Waypoint", 60281.4f, 29394.2f, "chaos"),
            new Route(638, 30, "Frostgorge Sound", "Ice Floe Waypoint", 54544.7f, 25299.3f),
            new Route(218, 32, "Diessa Plateau", "Blasted Moors Waypoint", 57831f, 28790.4f),
            new Route(966, 32, "Diessa Plateau", "Redreave Mill Waypoint", 58937.2f, 29193.2f),
            new Route(309, 34, "Caledon Forest", "Spiral Waypoint", 43729.7f, 35620.3f, "morgan"),
            new Route(1345, 34, "Caledon Forest", "Twilight Arbor Waypoint", 42351.3f, 32964.6f, "great_jungle_wurm"),
            new Route(717, 39, "Mount Maelstrom", "Maelstrom's Waypoint", 51987.3f, 39515.1f, "megadestroyer"),
            new Route(724, 39, "Mount Maelstrom", "Old Sledge Site Waypoint", 53917.5f, 39300.4f, "inquest_golem_mark_ii"),
            new Route(1072, 50, "Lion's Arch", "Fort Marriner Waypoint", 49457.3f, 31700f),
            new Route(1075, 50, "Lion's Arch", "Farshore Waypoint", 49957.1f, 31690.5f, "weyandt"),
            new Route(908, 326, "Hoelbrak", "Legends Waypoint", 54262.6f, 30542.2f),
            new Route(2336, 1155, "Lion's Arch Aerodrome", "Aerodrome Waypoint", 49331.4f, 32136.9f),
            new Route(1744, 873, "Southsun Cove", "Lion Point Waypoint", 45546f, 35647.4f),
            new Route(3086, 1330, "Grothmar Valley", "Dalada Forest Waypoint", 61726.3f, 18513.4f),
            new Route(3129, 1343, "Bjora Marches", "Still Waters Speaking Waypoint", 56616.3f, 17814.7f, "drakkar"),
            new Route(3428, 1442, "Seitung Province", "Haiju Docks Waypoint", 23637.6f, 100727f),
        };

        internal static readonly Waypoint[] Waypoints = Routes.Select(r => r.Point).ToArray();
        private static readonly Dictionary<int, Route> ByPoint = Routes.ToDictionary(r => r.Point.Id);
        private static readonly Route[] Maps = Routes.GroupBy(r => r.Map).Select(g => g.First())
            .OrderByDescending(r => r.Map.Length).ToArray();

        // Specific destinations take precedence over a parent map or a list
        // of several eligible maps in the achievement requirement.
        private static readonly (string Name, int Point)[] Objectives =
        {
            ("Ghostfire Run", 221), ("Infernal Leap", 719), ("Jormag's Fang", 187),
            ("Lakeside Loop", 228), ("Shoreside Sprint", 1749), ("Tropic Valley Raceway", 99),
            ("Kessex Corner", 19), ("Grothmar Valley Racer", 3086), ("Grothmar Grand Tour", 3086),

            ("Ascalon Fisher", 483), ("Desert Fisher", 2747), ("End of Dragons Fisher", 3428),
            ("Heart of Maguuma Fisher", 1996), ("Kryta Fisher", 228), ("Maguuma Jungle Fisher", 311),
            ("Orr Fisher", 750), ("Shiverpeaks Fisher", 638),

            ("Chaos Crystal Cavern", 484), ("Shattered Ice Ruins", 638), ("Collapsed Observatory", 18),
            ("Loreclaw Expanse", 967), ("Dark Reverie", 309), ("Not So Secret", 225),
            ("Branded Mine", 215), ("Retrospective Runaround", 1919), ("Coddler's Cove", 582),
            ("Tribulation Caverns", 1343), ("Grendich Gamble", 218), ("Spekk's Laboratory", 311),
            ("Spekks's Laboratory", 311), ("Crimson Plateau", 966), ("Pig Iron Quarry", 537),
            ("Weyandt's Revenge", 1075), ("Skipping Stones", 1744), ("Behem Gauntlet", 509),
            ("Antre of Adjournment", 682), ("Portmatt's Lab", 420), ("Fawcett's Bounty", 195),

            ("Great Jungle Wurm", 1345), ("Shadow Behemoth", 247), ("Megadestroyer", 717),
            ("Golem Mark II", 724), ("Claw of Jormag", 634), ("Fire Elemental", 71),
            ("Svanir Shaman Chief", 962), ("The Shatterer", 846), ("Tequatl the Sunless", 464),
            ("Drakkar", 3129), ("Trial of Koda", 3129), ("Kodan Helping Paw", 3129),
            ("Raven Sanctum", 3111), ("Mistborn Mote", 3038), ("Kourna", 2903),
            ("New Kaineng", 3270), ("Grothmar", 3099)
        };

        private static readonly (string Name, int Point)[] Regions =
        {
            ("Heart of Maguuma", 1984), ("Horn of Maguuma", 3627), ("Crystal Desert", 2747),
            ("Cantha", 3263), ("Janthir", 3758), ("Castora", 4044),
            ("Maguuma Jungle", 311), ("Shiverpeak Mountains", 962), ("Kryta", 239),
            ("Ascalon", 384), ("in Orr", 750)
        };

        private static bool Has(string text, string name) =>
            text.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0;

        private static string Clean(string value) => (value ?? string.Empty).Replace('’', '\'');

        private static int MapPoint(string text)
        {
            // Use the first eligible map listed. The longer name wins ties
            // such as Lion's Arch Aerodrome and Lion's Arch.
            int first = int.MaxValue, point = 0;
            foreach (var route in Maps)
            {
                string name = route.Map;
                if (name.StartsWith("The ", StringComparison.Ordinal) && name != "The Grove")
                    name = name.Substring(4);
                int index = text.IndexOf(name, StringComparison.OrdinalIgnoreCase);
                if (index >= 0 && index < first)
                {
                    first = index;
                    point = route.Point.Id;
                }
            }
            return point;
        }

        private static int Choose(int categoryId, string title, string requirement, string groupText)
        {
            // Portals and festival hubs can be on a different map from the
            // one named in the objective. Never send instance tasks outdoors.
            switch (categoryId)
            {
                case 79: return 1040; // Halloween
                case 88: return 1072; // Fractals
                case 98: case 102: case 201: return 812; // Wintersday and Lunar New Year
                case 162: return 1044; // Super Adventure Festival
                case 213: return Has(title, "Pavilion") || Has(title, "Gauntlet") || Has(title, "Boss Blitz")
                    ? 812 : 1820;
                case 233: return Has(title, "Moa Race") ? 908 : 912;
                case 475: return 2336; // Raid bounties
            }

            if (Has(title, "Raid Encounter") || Has(title, "Cold War Strike")) return 2336;
            if (Has(title, "Convergence")) return 3615;
            if (Has(title, "Fractal")) return 1072;
            if (categoryId == 330 && (Has(title, "Dragon Response") || Has(title, "Dragon Responder") ||
                Has(title, "Destroyer Hunter") || Has(title, "Icebrood Hunter") ||
                Has(requirement, "Dragon Response"))) return 3081;

            foreach (var objective in Objectives)
                if (Has(title, objective.Name)) return objective.Point;

            int point = MapPoint(title);
            if (point != 0) return point;
            point = MapPoint(requirement);
            if (point != 0) return point;

            // These categories share a single map per daily rotation. Other
            // categories mix unrelated destinations, so don't infer a map.
            if (categoryId == 238 || categoryId == 243 || categoryId == 330)
            {
                if (categoryId == 330 && (Has(groupText, "Dragon Response") ||
                    Has(groupText, "Dragon Responder"))) return 3081;
                point = MapPoint(groupText);
                if (point != 0) return point;
                if (categoryId == 330 && (Has(title, "Fallen Hunter") || Has(title, "Aberrant Hunter") ||
                    Has(title, "Corrupted Spirit") || Has(title, "Idols of Jormag") ||
                    Has(title, "Legendary Hunter") || Has(title, "Puzzle Completer") ||
                    Has(title, "Sons of Svanir") || Has(title, "Storms of Winter") ||
                    Has(title, "Essence Chest"))) return 3111;
            }

            if (categoryId == 321) return Has(title, "End of Dragons") ? 3263 : 0;
            foreach (var region in Regions)
                if (Has(title, region.Name)) return region.Point;
            return 0;
        }

        internal static Activity Destination(int categoryId, string title, string requirement, string groupText)
        {
            int id = Choose(categoryId, Clean(title), Clean(requirement), Clean(groupText));
            if (!ByPoint.TryGetValue(id, out var route)) return null;
            return new Activity("daily-route-" + id, title, "Daily", 10, route.Point.MapId, route.Map,
                route.Point.ChatLink, requirement, cover: route.Cover);
        }
    }
}
