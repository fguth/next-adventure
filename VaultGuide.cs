using System;
using System.IO;

namespace AdventureGuide
{
    internal static class VaultGuide
    {
        internal static Activity Card(int id, string title, string track, int current, int goal, int acclaim)
        {
            // Track and wording come from the account. A new objective can appear
            // before it has a custom tip, illustration or known starting point.
            string mode = track.ToUpperInvariant();
            bool inventory = Has(title, "Unidentified Gear") || Has(title, "Salvage");
            var route = mode == "PVE" && !inventory ? DailyRoutes.Destination(367, title, "", "") : null;
            var map = mode switch
            {
                "PVP" => "Heart of the Mists",
                "WVW" => "World vs. World",
                "PVE" => inventory ? "Inventory" : route?.Map ?? "Tyria",
                _ => "Wizard's Vault"
            };
            var (caption, cover, tip) = Guide(mode, title);
            if (cover == null && route != null && route.Cover != "covers/daily-quest.jpg")
                cover = Path.GetFileNameWithoutExtension(route.Cover);
            return new Activity("vault-" + id, DailyRotation.Short(caption), Activity.Daily, 0,
                route?.MapId ?? 0, map, route?.Waypoint, DailyRotation.Steps(title, tip),
                cover: cover ?? "daily-vault", group: "Wizard's Vault", more: title + "\n" + track,
                progress: $"{current}/{goal}", detail: $"{track}  •  {current}/{goal}  •  {acclaim} Astral Acclaim");
        }

        private static bool Has(string title, string text) =>
            title.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0;

        private static (string caption, string cover, string tip) Guide(string mode, string title)
        {
            bool Match(string text) => Has(title, text);
            if (mode == "PVP")
            {
                if (Match("Team Battle")) return ("Join a PvP Team Battle", "brawlfields",
                    "Open the PvP panel and queue for a team match.");
                if (Match("Damage to Enemy Players")) return ("Damage Enemy Players", "hammerhart",
                    "Join a team fight and focus on the same target as your allies.");
                if (Match("Defeat") && Match("Players")) return ("Defeat Enemy Players", "daily-raid",
                    "Join a structured PvP match and fight alongside your team.");
                if (Match("Reward Track")) return ("PvP Reward Track", "daily-vault",
                    "Select a track in the PvP panel, then play until the next reward.");
                if (Match("Rank Points")) return ("Earn PvP Rank Points", "brawlfields",
                    "Play a match through to the end and check the results screen.");
                if (Match("Scoreboard")) return ("Top a Team Stat", "hammerhart",
                    "Pick a strength like damage or healing and check the final scores.");
                return (title, "brawlfields", null);
            }
            if (mode == "WVW")
            {
                if (Match("Camp Objective")) return ("Capture a Supply Camp", "silverwastes",
                    "Clear the guards and hold the capture circle with your allies.");
                if (Match("Ruin or Shrine")) return ("Capture a Ruin or Shrine", "loamhurst",
                    "Look for ruins in the Alpine Borderlands or shrines in the desert.");
                if (Match("Sentry")) return ("Capture a Sentry Point", "daily-hunt",
                    "Defeat an enemy sentry and stay inside the circle until it flips.");
                if (Match("Siege Equipment")) return ("Deal Siege Damage", "drizzlewood-south",
                    "Join an attack or defense and look for an unmanned siege weapon.");
                if (Match("Supply Caravan")) return Match("Escort")
                    ? ("Escort a Supply Caravan", "loamhurst",
                        "Follow a friendly dolyak from a camp to its destination.")
                    : ("Stop an Enemy Caravan", "daily-hunt",
                        "Watch the roads leading out of an enemy camp for a supply dolyak.");
                if (Match("Enemy Invaders")) return ("Defeat Enemy Invaders", "saidra",
                    "Find a friendly commander on the map and join the next fight.");
                if (Match("Enemy Guards")) return ("Defeat Enemy Guards", "silverwastes",
                    "Look for guards at the entrance to an enemy supply camp.");
                if (Match("WvW Experience")) return ("Earn WvW Experience", "drizzlewood-south",
                    "Join a squad capturing camps and towers.");
                if (Match("Defense Event")) return ("Defend an Objective", "saidra",
                    "Look for a contested friendly tower or keep and fight the attackers.");
                return (title, "drizzlewood-south", null);
            }
            if (mode != "PVE") return (title, null, null);

            if (Match("Unidentified Gear")) return ("Identify Gear", "daily-vault",
                "Make room in your bags, then double-click unidentified gear.");
            if (Match("Salvage")) return (title, "daily-crafting",
                "Use a salvage kit on spare equipment in your inventory.");
            if (Match("Fractal")) return ("Complete a Fractal", "daily-fractal",
                "Enter the Fractals of the Mists portal near Fort Marriner.");
            if (Match("Renown Heart")) return (title, "daily-quest",
                "Find an empty heart on the map and follow the local tasks.");
            if (Match("Rift Hunt")) return ("Join a Rift Hunt", "convergence-nexus",
                "Use the Heart of the Obscure to scan for a nearby rift.");
            if (Match("Defiance Bar")) return ("Break a Defiance Bar", "forged-fire",
                "Stun or daze an elite or champion while its blue bar is active.");
            if (Match("Dodge Roll")) return ("Dodge Enemy Attacks", "tengu",
                "Roll just before an attack lands and look for the evade message.");
            if (Match("Combo Skills")) return ("Perform Combat Combos", "hammerhart",
                "Place a combo field, then use a blast finisher inside it in combat.");
            if (Match("Nourishment")) return ("Fight with Nourishment", "daily-harvest",
                "Eat food and check for the Nourishment effect before fighting.");
            if (Match("Enhancement")) return ("Fight with an Enhancement", "daily-crafting",
                "Use a sharpening stone or other utility consumable before fighting.");
            if (Match("Veteran Enemies")) return (title, "brawlfields",
                "Look for enemies with Veteran in their name during events.");
            int region = title.IndexOf("Enemies in ", StringComparison.OrdinalIgnoreCase);
            if (region >= 0 && Match("Defeat"))
            {
                string area = title.Substring(region + "Enemies in ".Length);
                if (area.EndsWith(" Region", StringComparison.OrdinalIgnoreCase))
                {
                    area = area.Substring(0, area.Length - " Region".Length);
                    if (area.StartsWith("the ", StringComparison.OrdinalIgnoreCase)) area = area.Substring(4);
                }
                return ("Hunt in " + area, null, "Join a local event with waves of enemies.");
            }
            if (Match("Defeat") && Match("Enemies")) return (title, "daily-hunt",
                "Look for a nearby event where enemies attack in waves.");
            if (Match("Logging Axe")) return ("Log Trees", "verdant-day",
                "Equip a logging axe and look for saplings on the minimap.");
            if (Match("Mining Pick")) return ("Mine Ore", "copperhammer",
                "Equip a mining pick and follow ore icons on the minimap.");
            if (Match("Harvesting Sickle")) return ("Harvest Plants", "daily-harvest",
                "Equip a sickle and look for patches of crops near farms.");
            if (Match("Gather") && Match("Resources")) return (title, "daily-harvest",
                "Check your gathering tools, then collect ore, wood and plants.");
            if (Match("Fish")) return (title, "daily-fishing",
                "Equip bait and a lure, then cast from the shore or a skiff.");
            if (Match("Craft")) return (title, "daily-crafting",
                "Visit a crafting station and choose a recipe you can make in bulk.");
            if (Match("Complete") && Match("Events")) return (title, "daily-quest",
                "Follow orange markers on the map and stay for follow-up events.");
            if (Match("Log In")) return (title, "daily-vault",
                "Enter the world with any character and allow time for progress to sync.");
            return (title, null, null);
        }
    }
}
