using System.Collections.Generic;
using System.Linq;

namespace AdventureGuide
{
    internal sealed class Activity
    {
        public const string Boss = "World boss";
        public const string Race = "Beetle race";
        public const string Festival = "Festival";
        public const string Daily = "Daily";
        public readonly string Id, Title, Map, Waypoint, Category, Hint, Expansion, Mount;
        public readonly int MapId, Minutes, Achievement, Target;
        public readonly int[] Starts;
        public readonly string Cover;
        public readonly string Group;
        public readonly string More;
        public readonly string Progress, Detail;
        // Center the portrait crop on the subject within each wide illustration.
        public int FocusPercent { get; }
        private static int FocusFor(string cover) => cover switch
        {
            "provernic" => 35,
            "bounties" => 40,
            "ruminant" => 45,
            "bloody-bill" => 55,
            "aetherblades" or "svanir_shaman_chief" => 60,
            "admiral_taidha_covington" or "chaos" or "clarent" or "demongrub" or
                "fire_elemental" or "great_jungle_wurm" or "inquest_golem_mark_ii" or "megadestroyer" or
                "modniir_ulgoth" or "ourobon" or "palace" or "skyscale" or
                "urmaug" or "wall-breach" => 65,
            "copperhammer" or "ghostfire" or "griffon" or "infernal" or
                "lakeside" or "shadow_behemoth" or "tengu" or "the_shatterer" or
                "weyandt" => 70,
            "behem" or "chak" or "claw_of_jormag" or "shattercleft" or
                "tarir" or "tequatl_the_sunless" => 75,
            _ => 50
        };
        public string Duration => Minutes > 0 ? $"~{Minutes} min" : "Time varies";
        public string UnscheduledStart => Category == AdventureCatalog.Meta ? "Map dependent" : "Anytime";

        public Activity(string id, string title, string category, int minutes,
            int mapId, string map, string waypoint, string hint,
            int achievement = 0, int target = 1, string expansion = null, string mount = null, int[] starts = null,
            string cover = null, string group = null, string more = null, string progress = null, string detail = null)
        {
            Id = id;
            Cover = $"covers/{cover ?? id}.jpg";
            FocusPercent = FocusFor(cover ?? id);
            Group = group;
            More = more;
            Progress = progress;
            Detail = detail;
            Title = title;
            Category = category;
            Minutes = minutes;
            MapId = mapId;
            Map = map;
            Waypoint = waypoint;
            Hint = hint;
            Achievement = achievement;
            Target = target;
            Expansion = expansion;
            Mount = mount;
            Starts = starts;
        }
    }

    internal static class AdventureCatalog
    {
        // UTC minutes since midnight. The public schedules time the chain or encounter,
        // not the instant an individual instance becomes attackable.
        internal static int[] Every(int interval, int first) =>
            Enumerable.Range(0, 1440 / interval).Select(i => first + i * interval).ToArray();

        internal const string Jump = "Jumping puzzle";
        internal const string Insight = "Mastery point";
        internal const string Meta = "Map meta";

        private static readonly Activity[] Original =
        {
            new Activity("admiral_taidha_covington", "Admiral Taidha Covington", Activity.Boss, 20,
                73, "Bloodtide Coast", "[&BKgBAAA=]",
                "Join the assault on Laughing Gull Island.\nCarry powder kegs to the gate to break it down.\nFollow the group inside and defeat Admiral Taidha.",
                starts: Every(180, 0)),
            new Activity("svanir_shaman_chief", "Svanir Shaman Chief", Activity.Boss, 10,
                28, "Wayfarer Foothills", "[&BMIDAAA=]",
                "Head to Hunter's Lake and clear out the Svanir.\nJoin the fight against the shaman on the ice.",
                starts: Every(120, 15)),
            new Activity("megadestroyer", "Megadestroyer", Activity.Boss, 15,
                39, "Mount Maelstrom", "[&BM0CAAA=]",
                "Enter the volcano at Maelstrom's Bile and help the asura.\nFight the Megadestroyer from solid rock to stay out of the lava.",
                starts: Every(180, 30)),
            new Activity("fire_elemental", "Fire Elemental", Activity.Boss, 12,
                35, "Metrica Province", "[&BEcAAAA=]",
                "Protect the cleanup golem inside Thaumanova Reactor.\nMove to the central chamber to fight the Fire Elemental.",
                starts: Every(120, 45)),
            new Activity("the_shatterer", "The Shatterer", Activity.Boss, 15,
                20, "Blazeridge Steppes", "[&BE4DAAA=]",
                "Gather at Lowland Burns and watch for the dragon north of camp.\nBreak the crystals that trap other players during the fight.",
                starts: Every(180, 60)),
            new Activity("great_jungle_wurm", "Great Jungle Wurm", Activity.Boss, 10,
                34, "Caledon Forest", "[&BEEFAAA=]",
                "Enter Wychmire Swamp from Twilight Arbor.\nComplete the events around the swamp.\nJoin the group to take down the wurm.",
                starts: Every(120, 75)),
            new Activity("modniir_ulgoth", "Modniir Ulgoth", Activity.Boss, 20,
                17, "Harathi Hinterlands", "[&BLAAAAA=]",
                "Follow the Seraph into Modniir Gorge.\nDefend the positions you capture along the way.\nFight through Ulgoth's minions to reach him.",
                starts: Every(180, 90)),
            new Activity("shadow_behemoth", "Shadow Behemoth", Activity.Boss, 10,
                15, "Queensdale", "[&BPcAAAA=]",
                "Find the Behemoth in Godslost Swamp.\nWhen it becomes invulnerable, destroy the portals around it.\nReturn to the boss once the portals close.",
                starts: Every(120, 105)),
            new Activity("inquest_golem_mark_ii", "Inquest Golem Mark II", Activity.Boss, 12,
                39, "Mount Maelstrom", "[&BNQCAAA=]",
                "Climb onto the platform at the old test site.\nMove off the electrified floor panels.\nAttack from range to stay clear of the golem's punches.",
                starts: Every(180, 120)),
            new Activity("claw_of_jormag", "Claw of Jormag", Activity.Boss, 20,
                30, "Frostgorge Sound", "[&BHoCAAA=]",
                "Shatter the ice crystals in Earthshake Basin.\nUse Pact weapons to break through the ice wall.\nProtect the golems in the second phase.",
                starts: Every(180, 150)),
            new Activity("tequatl_the_sunless", "Tequatl the Sunless", Activity.Boss, 20,
                53, "Sparkfly Fen", "[&BNABAAA=]",
                "Join a squad on the Splintered Coast.\nJump over the waves as you fight Tequatl.\nWhen Tequatl takes flight, defend the batteries and the laser.",
                starts: new[] { 0, 180, 420, 690, 960, 1140 }),

            new Activity("chak", "Chak Gerent", Meta, 25,
                1045, "Tangled Depths", "[&BPUHAAA=]",
                "Choose a lane at Ley-Line Confluence.\nFollow your squad to lure out and defeat the gerent.\nReturn to the cannons once all four lanes are clear.",
                expansion: "HoT", starts: Every(120, 30)),
            new Activity("tarir", "Battle in Tarir", Meta, 20,
                1043, "Auric Basin", "[&BGwIAAA=]",
                "Approach Tarir from the east gate.\nUse bombs to clear the slime from the Octovine.\nCoordinate the four kills in map chat.",
                expansion: "HoT", starts: Every(120, 60)),
            new Activity("aetherblades", "Aetherblade Assault", Meta, 25,
                1442, "Seitung Province", "[&BGUNAAA=]",
                "Find the jade cannon northwest of Daigo Ward.\nLaunch to a village under attack and repel the pirates.\nFollow the battle to the shore.",
                expansion: "EoD", starts: Every(120, 90)),
            new Activity("silverwastes", "Defend the Silverwastes", Meta, 45,
                1015, "The Silverwastes", "[&BH8HAAA=]",
                "Find an active map in LFG and defend a fort.\nDrop underground to fight during the Breach.\nEscort a siege carrier toward the Vinewrath."),
            new Activity("dry-top", "Sandstorm Treasure Run", "Buried chests", 15,
                988, "Dry Top", "[&BHoHAAA=]",
                "Bring Zephyrite Lockpicks to Prosperity.\nSearch the dunes for buried chests during the sandstorm.\nSpend your geodes at the local merchants.",
                starts: Every(60, 40)),

            new Activity("skyscale", "A New Friend", "Skyscale unlock", 30,
                1510, "Skywatch Archipelago", "[&BCsOAAA=]",
                "Train Who Rescues Whom? to reveal abandoned nests.\nSearch the nests in Skywatch for an egg.\nTake the egg to Dyanne at the Beacon of Ages.",
                7225, 7, "SotO"),
            new Activity("bounties", "Crystal Oasis Bounty Tour", "Group bounties", 45,
                1210, "Crystal Oasis", "[&BLsKAAA=]",
                "Join a squad and complete one bounty from the Amnoon board.\nComplete one from the Temple of Kormir board.\nFinish with one from Destiny's Gorge.",
                3773, 3, "PoF"),
            new Activity("griffon", "Crystal Oasis Griffon Expert", "Griffon race", 15,
                1210, "Crystal Oasis", "[&BEAKAAA=]",
                "Train the Aerial Prowess mastery.\nClimb the cliff east of the Temple of Kormir.\nFly through every ring in under a minute for silver.",
                3615, expansion: "PoF", mount: "griffon"),
            new Activity("lakeside", "Lakeside Loop", Activity.Race, 10,
                24, "Gendarran Fields", "[&BOQAAAA=]",
                "Bring or rent a roller beetle on Provern Shore.\nStart the timed race and save your boost for the straights.",
                4469),
            new Activity("ghostfire", "Ghostfire Run", Activity.Race, 15,
                32, "Diessa Plateau", "[&BN0AAAA=]",
                "Find the race start in Noxin Dells near Nageling.\nMount your roller beetle or rent one for the run.\nStart drifting just before each turn.",
                4470),
            new Activity("infernal", "Infernal Leap", Activity.Race, 15,
                39, "Mount Maelstrom", "[&BM8CAAA=]",
                "Find the race start in The Stychs.\nBring your own roller beetle or rent one.\nLine up the jump before you boost.",
                4464),

            // Keep short options even after every tracked achievement and boss is complete.
            new Activity("provernic", "Provernic Crypt", "Mini-dungeon", 15,
                24, "Gendarran Fields", "[&BOQAAAA=]",
                "Go west to the crypt near Hermit Guilland.\nDodge the fire jets and get past the spider.\nWeigh down both plates with boulders, north first."),
            new Activity("palace", "Palace to Plaza", "Vista sprint", 10,
                18, "Divinity's Reach", "[&BCkDAAA=]",
                "Start on foot at the palace garden vista.\nRun to the Plaza of Lyssa.\nJump from the stair railing onto the arches for the second vista."),
            new Activity("bandithaunt", "Bandithaunt Caverns", "Cave exploration", 10,
                15, "Queensdale", "[&BPQAAAA=]",
                "Enter the caves from Vale and follow the path uphill.\nCross the bridge to reach the vista.\nIf the event is active, free the captive moas."),

            new Activity("urmaug", "Urmaug's Secret", Jump, 10,
                50, "Lion's Arch", "[&BA0EAAA=]",
                "Find Urmaug in the northeast corner of Lion's Arch.\nEnter the cave behind him and follow the ledges to the chest.",
                218),
            new Activity("weyandt", "Weyandt's Revenge", Jump, 30,
                50, "Lion's Arch", "[&BDMEAAA=]",
                "Look behind Tokk's Mill for the entrance to Sharkmaw Caverns.\nFollow the pirate's clues and watch for traps as you go.",
                217),
            new Activity("demongrub", "Demongrub Pits", Jump, 15,
                15, "Queensdale", "[&BPwAAAA=]",
                "Enter the cave at the southeastern edge of Queensdale.\nFollow the ledges into the ooze chamber to find the chest.",
                144),
            new Activity("morgan", "Morgan's Leap", Jump, 15,
                34, "Caledon Forest", "[&BDUBAAA=]",
                "At Morgan's Spiral, escort Brugh if the path is missing.\nClimb the leaves to reach the chest.\nContinue past the chest for Dark Reverie.",
                161),
            new Activity("loreclaw", "Loreclaw Expanse", Jump, 15,
                19, "Plains of Ashford", "[&BMcDAAA=]",
                "Swim east from Loreclaw to the underwater entrance or climb the southeast cliff.\nWatch the traps and time your jumps between them.",
                149),
            new Activity("wall-breach", "Wall Breach Blitz", Jump, 15,
                32, "Diessa Plateau", "[&BGEBAAA=]",
                "Climb the ruins southwest of the waypoint.\nStop at the vista along the wall.\nFollow the wall to the hero challenge at the end.",
                143),
            new Activity("chaos", "Chaos Crystal Cavern", Jump, 20,
                25, "Iron Marches", "[&BOQBAAA=]",
                "Drop into the deep pit west of Old Piken Ruins.\nIf the crystals distort your view, pause before the next jump.",
                205),
            new Activity("behem", "Behem Gauntlet", Jump, 15,
                20, "Blazeridge Steppes", "[&BP0BAAA=]",
                "Head east into the cave and look for the drop beyond the spiders.\nCheck each landing and descend one platform at a time.",
                156),
            new Activity("tengu", "Trials of the Tengu", Jump, 30,
                1442, "Seitung Province", "[&BL8MAAA=]",
                "Head east to the Shrine of Reverence.\nFind Groundskeeper Tora just west of the shrine.\nCarry the torch between the cliffside braziers.",
                6118, expansion: "EoD"),

            new Activity("bloody-bill", "Bloody Bill's Base", Insight, 10,
                73, "Bloodtide Coast", "[&BKcBAAA=]",
                "Head north from Remanda and climb the pirate base.\nOn the top platform, edge around the green cabin to reach the insight.",
                3501, expansion: "Expansion"),
            new Activity("ourobon", "Hidden Ourobon", Insight, 15,
                17, "Harathi Hinterlands", "[&BK0AAAA=]",
                "Head north through Diremane Woods and turn east.\nPass the small waterfall.\nLook for the insight beside the larger falls at the back.",
                3539, expansion: "Expansion"),
            new Activity("shattercleft", "Shattercleft Hills", Insight, 5,
                53, "Sparkfly Fen", "[&BLMDAAA=]",
                "Enter the cave southwest of Caer Brier.\nCommune with the insight to earn a Central Tyria mastery point.",
                3543, expansion: "Expansion"),
            new Activity("clarent", "Sunken Halls of Clarent", Insight, 10,
                25, "Iron Marches", "[&BOMBAAA=]",
                "Swim northwest through the underwater passage in Bloodfin Lake.\nClimb the stairs out of the water.\nGo past the separatists and turn right.",
                3526, expansion: "Expansion"),
            new Activity("copperhammer", "Copperhammer Mines", Insight, 15,
                29, "Timberline Falls", "[&BE8CAAA=]",
                "Head east and climb to the left of the rock entrance.\nDrop onto the highest platform.\nTake the left tunnel into the dredge quarters.",
                3504, expansion: "Expansion"),
            new Activity("bazaar", "Amnoon Bazaar", Insight, 10,
                1210, "Crystal Oasis", "[&BLsKAAA=]",
                "Go east into the bazaar and take the stairs north.\nClimb onto the rooftop west of the insight.\nLeap across the gap on your raptor.",
                3655, expansion: "PoF", mount: "raptor"),
            new Activity("sanctuary", "Skyscale Sanctuary", Insight, 10,
                1510, "Skywatch Archipelago", "[&BBUOAAA=]",
                "Head from Garenhoff Refugee Camp to the Ruined Rampart.\nRide a local skyscale up to the insight on the tower.",
                7093, expansion: "SotO"),
            new Activity("ruminant", "Ruminant Fields", Insight, 10,
                1550, "Lowland Shore", "[&BK4OAAA=]",
                "Follow the path past Harvest Den East Vista.\nWhen you reach the field of longhorn sheep, look for the insight.",
                8235, expansion: "JW")
        };

        public static readonly Activity[] All = Original.Concat(WorldBosses.All)
            .Concat(ExpansionMetas.All).Concat(Festivals.All).ToArray();
        public static readonly IReadOnlyDictionary<string, Activity> ById = All.ToDictionary(a => a.Id);
    }
}
