using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventureGuide
{
    internal static class Festivals
    {
        // IDs are the stable FestivalContext names. Each estimate covers a
        // single outing from a city waypoint, even for open-ended activities.
        internal static readonly Activity[] All =
        {
            new Activity("lunarnewyear", "Lunar New Year", Activity.Festival, 10,
                18, "Divinity's Reach", "[&BCwDAAA=]",
                "Find the Celestial Challenge Attendant in the Crown Pavilion.\n" +
                "Join a round and follow each animal's challenge as it appears.\n" +
                "Open the Chest of the New Year when the round ends."),
            new Activity("superadventurefestival", "Super Adventure Festival", Activity.Festival, 15,
                139, "Rata Sum", "[&BBQEAAA=]",
                "Enter Moto's Super Adventure Box beside Magustan Court.\n" +
                "Follow the pointing hands to the house marked 1.\n" +
                "Choose the smiling cloud and cross the rainbow bridges in Zone 1."),
            new Activity("dragonbash", "Dragon Bash", Activity.Festival, 15,
                326, "Hoelbrak", "[&BJADAAA=]",
                "Find Halstein near Hero's Compass and join the public Dragon Arena.\n" +
                "Fight alongside the other players to clear a wave of holograms.\n" +
                "Defeat the champion together and stay for another wave if you like."),
            new Activity("festivalofthefourwinds", "Festival of the Four Winds", Activity.Festival, 15,
                50, "Lion's Arch", "[&BC8EAAA=]",
                "Ask the Lionguard at Sanctum Harbor for passage to Labyrinthine Cliffs.\n" +
                "Climb through the bazaar and touch a blue Wind Crystal.\n" +
                "Use Assisted Leap to reach the rooftops and look for Sky Crystals."),
            new Activity("halloween", "Shadow of the Mad King", Activity.Festival, 20,
                50, "Lion's Arch", "[&BBAEAAA=]",
                "Take the Mad King's Labyrinth door in Trader's Forum.\n" +
                "Use the stone portal by the Lunatic Boatmaster to reach the maze.\n" +
                "Follow a group through the maze and fight at the Haunted Doors."),
            new Activity("wintersday", "Wintersday", Activity.Festival, 10,
                18, "Divinity's Reach", "[&BCwDAAA=]",
                "Look for the Bell Maestro by the Royal Terrace in the Crown Pavilion.\n" +
                "Join the Bell Choir Ensemble and pick a part to play.\n" +
                "Ring the matching bell as each note enters the inner blue circle.")
        };

        // ArenaNet continent 1, floor 1. Lunar New Year and Wintersday share a hub.
        internal static readonly Waypoint[] Waypoints =
        {
            new Waypoint(812, 18, "Crown Pavilion Waypoint", 43628.3f, 27229.6f),
            new Waypoint(912, 326, "Hero's Compass Waypoint", 53048.7f, 30340f),
            new Waypoint(1040, 50, "Trader's Forum Waypoint", 49063.6f, 30911f),
            new Waypoint(1044, 139, "Magustan Court Waypoint", 38775.1f, 36969.6f),
            new Waypoint(1071, 50, "Sanctum Harbor Waypoint", 48663.5f, 31395.1f)
        };

        // The Daily group can include all six festivals even when only one is live.
        // A missing or ambiguous signal must not light up a seasonal card.
        internal static string FromDailyCategories(IEnumerable<int> categories) =>
            FromNames(categories?.Select(id => id switch
            {
                79 => "halloween",
                98 => "wintersday",
                162 => "superadventurefestival",
                201 => "lunarnewyear",
                213 => "festivalofthefourwinds",
                233 => "dragonbash",
                _ => null
            }));

        internal static string FromNames(IEnumerable<string> names)
        {
            if (names == null) return null;
            var active = new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);
            string match = null;
            foreach (var festival in All)
            {
                if (!active.Contains(festival.Id)) continue;
                if (match != null) return null;
                match = festival.Id;
            }
            return match;
        }
    }
}
