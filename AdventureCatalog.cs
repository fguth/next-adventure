using System.Collections.Generic;
using System.Linq;

namespace AdventureGuide
{
    internal sealed class Activity
    {
        public const string Boss = "World Boss";
        public const string Race = "Roller Beetle Race";
        public const string Festival = "Festival";
        public const string Daily = "Daily";
        public readonly string Id, Title, Map, Waypoint, Category, Hint, Expansion, Mount;
        public readonly int MapId, Minutes, Achievement, Target;
        public readonly int[] Starts;
        public readonly string Cover;
        public readonly string Group;
        public readonly string More;
        public readonly string Progress, Detail;
        public string Duration => Minutes > 0 ? $"~{Minutes} min" : "Time varies";
        public string UnscheduledStart => Category == AdventureCatalog.Meta ? "Start Time Varies" : "Anytime";

        public Activity(string id, string title, string category, int minutes,
            int mapId, string map, string waypoint, string hint,
            int achievement = 0, int target = 1, string expansion = null, string mount = null, int[] starts = null,
            string cover = null, string group = null, string more = null, string progress = null, string detail = null)
        {
            Id = id;
            Cover = $"covers/{cover ?? id}.jpg";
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

        internal const string Jump = "Jumping Puzzle";
        internal const string Insight = "Mastery Insight";
        internal const string Meta = "Meta-Event";

        private static readonly Activity[] Original =
        {
            new Activity("admiral_taidha_covington", "Admiral Taidha Covington", Activity.Boss, 20,
                73, "Bloodtide Coast", "[&BKgBAAA=]",
                "Join the assault on Laughing Gull Island.\nDetonate powder kegs at the gate.\nStorm the stronghold and defeat Admiral Taidha Covington.",
                starts: Every(180, 0)),
            new Activity("svanir_shaman_chief", "Svanir Shaman Chief", Activity.Boss, 10,
                28, "Wayfarer Foothills", "[&BMIDAAA=]",
                "Drive the Sons of Svanir from Hunter's Lake.\nDefeat the shaman chief on the ice.",
                starts: Every(120, 15)),
            new Activity("megadestroyer", "Megadestroyer", Activity.Boss, 15,
                39, "Mount Maelstrom", "[&BM0CAAA=]",
                "Aid the asura inside Maelstrom's Bile.\nStay on solid rock as you fight the Megadestroyer.",
                starts: Every(180, 30)),
            new Activity("fire_elemental", "Fire Elemental", Activity.Boss, 12,
                35, "Metrica Province", "[&BEcAAAA=]",
                "Escort C.L.E.A.N. 5000 through Thaumanova Reactor.\nDestroy the Fire Elemental in the central chamber.",
                starts: Every(120, 45)),
            new Activity("the_shatterer", "The Shatterer", Activity.Boss, 15,
                20, "Blazeridge Steppes", "[&BE4DAAA=]",
                "Meet the Vigil at Lowland Burns.\nAttack the Shatterer when it lands north of camp.\nDestroy Crystal Prisons to free your allies.",
                starts: Every(180, 60)),
            new Activity("great_jungle_wurm", "Great Jungle Wurm", Activity.Boss, 10,
                34, "Caledon Forest", "[&BEEFAAA=]",
                "Enter Wychmire Swamp from Twilight Arbor.\nDestroy the avatars of blight to draw out the wurm.\nStop the ritual husks from healing it.",
                starts: Every(120, 75)),
            new Activity("modniir_ulgoth", "Modniir Ulgoth", Activity.Boss, 20,
                17, "Harathi Hinterlands", "[&BLAAAAA=]",
                "Advance with the Seraph into Modniir Gorge.\nHold the captured camps against the centaurs.\nDefeat Ulgoth and his minions.",
                starts: Every(180, 90)),
            new Activity("shadow_behemoth", "Shadow Behemoth", Activity.Boss, 10,
                15, "Queensdale", "[&BPcAAAA=]",
                "Confront the Shadow Behemoth in Godslost Swamp.\nDestroy the Underworld portals when it turns invulnerable.\nAttack the behemoth again once the portals close.",
                starts: Every(120, 105)),
            new Activity("inquest_golem_mark_ii", "Inquest Golem Mark II", Activity.Boss, 12,
                39, "Mount Maelstrom", "[&BNQCAAA=]",
                "Climb onto Observation Platform XKV.\nDodge the golem's punches and avoid electrified panels.",
                starts: Every(180, 120)),
            new Activity("claw_of_jormag", "Claw of Jormag", Activity.Boss, 20,
                30, "Frostgorge Sound", "[&BHoCAAA=]",
                "Shatter the dragon crystals near Earthshake Basin.\nUse a Pact Bazooka to break through the ice wall.\nClear a path for the Pact Bomb Golems.",
                starts: Every(180, 150)),
            new Activity("tequatl_the_sunless", "Tequatl the Sunless", Activity.Boss, 20,
                53, "Sparkfly Fen", "[&BNABAAA=]",
                "Join a squad on the Splintered Coast.\nJump over Tequatl's shock waves.\nDefend the Vigil Megalaser and batteries when he takes flight.",
                starts: new[] { 0, 180, 420, 690, 960, 1140 }),

            new Activity("chak", "King of the Jungle", Meta, 25,
                1045, "Tangled Depths", "[&BPUHAAA=]",
                "Join one of four lanes at Ley-Line Confluence.\nStop the Chak Gerent before it reaches the cannon.\nRegroup at the cannons once all four lanes are clear.",
                expansion: "HoT", starts: Every(120, 30)),
            new Activity("tarir", "Battle in Tarir", Meta, 20,
                1043, "Auric Basin", "[&BGwIAAA=]",
                "Join the assault at Tarir's east gate.\nGlide over the Octovine and drop Exalted Bombs on the slime.\nCoordinate with the other gates to defeat all four Octovines.",
                expansion: "HoT", starts: Every(120, 60)),
            new Activity("aetherblades", "Aetherblade Assault", Meta, 25,
                1442, "Seitung Province", "[&BGUNAAA=]",
                "Find the Jade Cannon northwest of Daigo Ward.\nLaunch to a besieged village and repel the Aetherblades.\nPursue the pirates to the shore.",
                expansion: "EoD", starts: Every(120, 90)),
            new Activity("silverwastes", "Mordrem Vinewrath", Meta, 45,
                1015, "The Silverwastes", "[&BH8HAAA=]",
                "Defend a Pact fort during Foothold.\nDescend into the Breach and fight Mordremoth's champions.\nEscort a siege carrier into Vinewrath Tangle."),
            new Activity("dry-top", "Sandstorm!", "Treasure Hunt", 15,
                988, "Dry Top", "[&BHoHAAA=]",
                "Look for Buried Locked Chests during the sandstorm.\nUse Zephyrite Lockpicks to open them.\nTrade your geodes with the local merchants.",
                starts: Every(60, 40)),

            new Activity("skyscale", "A New Friend", "Skyscale Collection", 30,
                1510, "Skywatch Archipelago", "[&BCsOAAA=]",
                "Train Who Rescues Whom? in the Flight Training mastery track.\nSearch Abandoned Skyscale Nests for an egg.\nBring the egg to Skyscale Trainer Dyanne at the Beacon of Ages.",
                7225, 7, "SotO"),
            new Activity("bounties", "Crystal Oasis Bounty Tour", "Bounty", 45,
                1210, "Crystal Oasis", "[&BLsKAAA=]",
                "Join a squad and complete a bounty from the Amnoon board.\nHunt a bounty from the Temple of Kormir board.\nFinish with a bounty from Destiny's Gorge.",
                3773, 3, "PoF"),
            new Activity("griffon", "Crystal Oasis Griffon Expert", "Griffon Race", 15,
                1210, "Crystal Oasis", "[&BEAKAAA=]",
                "Train Aerial Prowess to unlock the course.\nClimb the cliff east of the Temple of Kormir.\nFly through every ring in under a minute to earn silver.",
                3615, expansion: "PoF", mount: "griffon"),
            new Activity("lakeside", "Lakeside Loop", Activity.Race, 10,
                24, "Gendarran Fields", "[&BOQAAAA=]",
                "Head east from Provern Shore Waypoint to the race.\nMount your roller beetle or rent one at the course.\nRace through the checkpoints and boost on the straights.",
                4469),
            new Activity("ghostfire", "Ghostfire Run", Activity.Race, 15,
                32, "Diessa Plateau", "[&BN0AAAA=]",
                "Head southeast from Nageling to the race in Noxin Dells.\nMount your roller beetle or rent one at the course.\nDrift into the turns and boost as you straighten out.",
                4470),
            new Activity("infernal", "Infernal Leap", Activity.Race, 15,
                39, "Mount Maelstrom", "[&BM8CAAA=]",
                "Head southeast from Avernan Waypoint into The Stychs.\nMount your roller beetle or rent one at the course.\nLine up the jump before you boost.",
                4464),

            // Keep short options even after every tracked achievement and boss is complete.
            new Activity("provernic", "Provernic Crypt", "Mini-Dungeon", 15,
                24, "Gendarran Fields", "[&BOQAAAA=]",
                "Go west to the crypt by Hermit Guilland.\nDodge the fire jets and defeat the spider.\nWeigh down both pressure plates with boulders."),
            new Activity("palace", "Divinity's Reach Vistas", "Vista", 10,
                18, "Divinity's Reach", "[&BCkDAAA=]",
                "View the Upper City vista in the palace garden.\nCross to the Plaza of Lyssa.\nJump from the stair railing to the arches for the next vista."),
            new Activity("bandithaunt", "Bandithaunt Caverns", "Exploration", 10,
                15, "Queensdale", "[&BPQAAAA=]",
                "Enter Bandithaunt Caverns from Vale Waypoint.\nCross the eastern bridge and climb the spiral path to the vista.\nFree Mepi's moas if the bandits have captured them."),

            new Activity("urmaug", "Urmaug's Secret", Jump, 10,
                50, "Lion's Arch", "[&BA0EAAA=]",
                "Find Urmaug in the northeast corner of Lion's Arch.\nEnter the cave behind him and climb the ledges to the chest.",
                218),
            new Activity("weyandt", "Weyandt's Revenge", Jump, 30,
                50, "Lion's Arch", "[&BDMEAAA=]",
                "Enter Sharkmaw Caverns behind Tokk's Mill.\nFollow Captain Weyandt's voice and dodge his traps.",
                217),
            new Activity("demongrub", "Demongrub Pits", Jump, 15,
                15, "Queensdale", "[&BPwAAAA=]",
                "Enter the cave in southeastern Queensdale.\nCross the ledges and look for the chest among the oozes.",
                144),
            new Activity("morgan", "Morgan's Leap", Jump, 15,
                34, "Caledon Forest", "[&BDUBAAA=]",
                "Escort Brugh to Morgan's Spiral if the path is missing.\nClimb the leaves to reach the chest.\nContinue past the chest to start Dark Reverie.",
                161),
            new Activity("loreclaw", "Loreclaw Expanse", Jump, 15,
                19, "Plains of Ashford", "[&BMcDAAA=]",
                "Climb the cliffs southeast of Loreclaw Waypoint.\nEnter the cave and time your jumps to avoid the traps.",
                149),
            new Activity("wall-breach", "Wall Breach Blitz", Jump, 15,
                32, "Diessa Plateau", "[&BGEBAAA=]",
                "Climb the ruins southwest of Breached Wall Waypoint.\nStop at the vista along the wall.\nFollow the ramparts to the hero challenge.",
                143),
            new Activity("chaos", "Chaos Crystal Cavern", Jump, 20,
                25, "Iron Marches", "[&BOQBAAA=]",
                "Climb the cliff west of Old Piken Ruins.\nDrop through the opening tangled with roots.\nWait for your vision to clear between jumps.",
                205),
            new Activity("behem", "Behem Gauntlet", Jump, 15,
                20, "Blazeridge Steppes", "[&BP0BAAA=]",
                "Enter the cave east of Behem Waypoint.\nLook for the drop beyond the spiders.\nDescend one platform at a time.",
                156),
            new Activity("tengu", "Trials of the Tengu", Jump, 30,
                1442, "Seitung Province", "[&BL8MAAA=]",
                "Head east to the Shrine of Reverence.\nLight your torch near Groundskeeper Tora, west of the shrine.\nCarry the flame to each brazier along the cliffs.",
                6118, expansion: "EoD"),

            new Activity("bloody-bill", "Bloody Bill's Base", Insight, 10,
                73, "Bloodtide Coast", "[&BKcBAAA=]",
                "Head north from Remanda Waypoint and climb the pirate base.\nFollow the narrow plank around the green cabin at the top.",
                3501, expansion: "Expansion"),
            new Activity("ourobon", "Hidden Ourobon", Insight, 15,
                17, "Harathi Hinterlands", "[&BK0AAAA=]",
                "Travel north through Diremane Woods, then turn east.\nPass the small waterfall in Hidden Ourobon.\nCommune with the insight beside the larger falls.",
                3539, expansion: "Expansion"),
            new Activity("shattercleft", "Shattercleft Hills", Insight, 5,
                53, "Sparkfly Fen", "[&BLMDAAA=]",
                "Enter the cave southwest of Caer Brier Waypoint.\nCommune with the insight for a Central Tyria mastery point.",
                3543, expansion: "Expansion"),
            new Activity("clarent", "Sunken Halls of Clarent", Insight, 10,
                25, "Iron Marches", "[&BOMBAAA=]",
                "Swim northwest through the tunnel in Bloodfin Lake.\nClimb the stairs out of the water.\nTurn right at the Separatist camp and round the corner.",
                3526, expansion: "Expansion"),
            new Activity("copperhammer", "Copperhammer Mines", Insight, 15,
                29, "Timberline Falls", "[&BE8CAAA=]",
                "Head east and climb the cliff left of the mine entrance.\nDrop onto the highest dredge platform.\nTake the first tunnel on the left into the dredge quarters.",
                3504, expansion: "Expansion"),
            new Activity("bazaar", "Amnoon Bazaar", Insight, 10,
                1210, "Crystal Oasis", "[&BLsKAAA=]",
                "Head east into Amnoon Bazaar and take the stairs north.\nClimb to the rooftop west of the insight.\nLeap across the gap on your raptor.",
                3655, expansion: "PoF", mount: "raptor"),
            new Activity("sanctuary", "Skyscale Sanctuary", Insight, 10,
                1510, "Skywatch Archipelago", "[&BBUOAAA=]",
                "Travel from Garenhoff Refugee Camp to the Ruined Rampart.\nRide a skyscale to the insight atop the tower.",
                7093, expansion: "SotO"),
            new Activity("ruminant", "Ruminant Fields", Insight, 10,
                1550, "Lowland Shore", "[&BK4OAAA=]",
                "Follow the path past Harvest Den East Vista.\nLook for the insight among the longhorn sheep.",
                8235, expansion: "JW")
        };

        public static readonly Activity[] All = Original.Concat(WorldBosses.All)
            .Concat(ExpansionMetas.All).Concat(Festivals.All).ToArray();
        public static readonly IReadOnlyDictionary<string, Activity> ById = All.ToDictionary(a => a.Id);
    }
}
