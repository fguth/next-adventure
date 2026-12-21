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
            // Use the Vault's own title whenever it fits. Only repeat the full
            // objective below the card if the short caption leaves something out.
            string heading = title.Length <= 36 ? title : DailyRotation.Short(caption);
            string steps = heading == title && tip != null
                ? DailyRotation.Steps(tip, null) : DailyRotation.Steps(title, tip);
            return new Activity("vault-" + id, heading, Activity.Daily, 0,
                route?.MapId ?? 0, map, route?.Waypoint, steps,
                cover: cover ?? "daily-vault", group: "Wizard's Vault", more: title + "\n" + track,
                progress: $"{current}/{goal}", detail: $"{track}  •  {acclaim} Astral Acclaim");
        }

        private static bool Has(string title, string text) =>
            title.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0;

        private static (string caption, string cover, string tip) Guide(string mode, string title)
        {
            bool Match(string text) => Has(title, text);
            if (mode == "PVP")
            {
                if (Match("Team Battle")) return ("Compete in a PvP Team Battle", "brawlfields",
                    "Open the PvP panel and queue for Unranked Arena.");
                if (Match("Damage to Enemy Players")) return ("Damage Enemy Players", "hammerhart",
                    "Attack enemy players in PvP or World vs. World.");
                if (Match("Defeat") && Match("Players")) return ("Defeat Enemy Players", "daily-raid",
                    "Focus your attacks on the same target as your teammates.");
                if (Match("Reward Track")) return ("PvP Reward Track", "daily-vault",
                    "Choose a reward track in the PvP panel and complete matches.");
                if (Match("Rank Points")) return ("Earn PvP Rank Points", "brawlfields",
                    "Complete a PvP match to earn rank points.");
                if (Match("Scoreboard")) return ("Earn a Top Scoreboard Stat", "hammerhart",
                    "Lead your team in a category such as damage or healing.");
                return (title, "brawlfields", null);
            }
            if (mode == "WVW")
            {
                if (Match("Camp Objective")) return ("Capture a Supply Camp", "silverwastes",
                    "Defeat the camp supervisor and guards, then hold the circle.");
                if (Match("Ruin or Shrine")) return ("Capture a Ruin or Shrine", "loamhurst",
                    "Capture a Ruin of Power or a shrine in the Desert Borderlands.");
                if (Match("Sentry")) return ("Capture a Sentry Point", "daily-hunt",
                    "Defeat the sentry and stand in the circle to claim the point.");
                if (Match("Siege Equipment")) return ("Deal Damage with Siege Equipment", "drizzlewood-south",
                    "Use a flame ram against a gate or a catapult against a wall.");
                if (Match("Supply Caravan")) return Match("Escort")
                    ? ("Escort a Supply Caravan", "loamhurst",
                        "Protect a supply dolyak as it travels from camp to an objective.")
                    : ("Defeat an Enemy Supply Caravan", "daily-hunt",
                        "Intercept a supply dolyak on the road out of an enemy camp.");
                if (Match("Enemy Invaders")) return ("Defeat Enemy Invaders", "saidra",
                    "Join a commander's squad and defeat enemy players.");
                if (Match("Enemy Guards")) return ("Defeat Enemy Guards", "silverwastes",
                    "Attack the guards at an enemy supply camp.");
                if (Match("WvW Experience")) return (title, "drizzlewood-south",
                    "Capture camps and towers with your squad.");
                if (Match("Defense Event")) return ("Defend an Objective", "saidra",
                    "Repel attackers at a tower or keep your team controls.");
                return (title, "drizzlewood-south", null);
            }
            if (mode != "PVE") return (title, null, null);

            if (Match("Unidentified Gear")) return ("Identify Gear", "daily-vault",
                "Make room in your inventory, then double-click the gear.");
            if (Match("Salvage")) return (title, "daily-crafting",
                "Use a salvage kit on spare equipment in your inventory.");
            if (Match("Fractal")) return ("Complete a Fractal", "daily-fractal",
                "Take the asura gate at Fort Marriner in Lion's Arch.");
            if (Match("Renown Heart")) return (title, "daily-quest",
                "Find an empty heart on the map and complete the nearby tasks.");
            if (Match("Rift Hunt")) return ("Join a Rift Hunt", "convergence-nexus",
                "Use Scan for Rift or join a rift hunt already in progress.");
            if (Match("Defiance Bar")) return (title, "forged-fire",
                "Stun or daze an elite or champion when its bar turns blue.");
            if (Match("Dodge Roll")) return ("Dodge Enemy Attacks", "tengu",
                "Dodge just before an enemy's attack lands.");
            if (Match("Combo Skills")) return (title, "hammerhart",
                "Use a combo finisher inside a combo field while in combat.");
            if (Match("Nourishment")) return ("Defeat Foes with Nourishment", "daily-harvest",
                "Eat food to gain Nourishment before attacking.");
            if (Match("Enhancement")) return ("Defeat Foes with an Enhancement", "daily-crafting",
                "Use a sharpening stone to gain an Enhancement before attacking.");
            if (Match("Veteran Enemies")) return (title, "brawlfields",
                "Look for foes with Veteran in their name.");
            int region = title.IndexOf("Enemies in ", StringComparison.OrdinalIgnoreCase);
            if (region >= 0 && Match("Defeat"))
            {
                string area = title.Substring(region + "Enemies in ".Length);
                if (area.EndsWith(" Region", StringComparison.OrdinalIgnoreCase))
                {
                    area = area.Substring(0, area.Length - " Region".Length);
                    if (area.StartsWith("the ", StringComparison.OrdinalIgnoreCase)) area = area.Substring(4);
                }
                return ("Defeat Foes in " + area, null, "Join an event marked in orange and defeat the attacking foes.");
            }
            if (Match("Defeat") && Match("Enemies")) return (title, "daily-hunt",
                "Join a defense event and fight off waves of attackers.");
            if (Match("Logging Axe")) return ("Gather Wood", "verdant-day",
                "Equip a logging axe and chop down saplings.");
            if (Match("Mining Pick")) return ("Mine Ore", "copperhammer",
                "Equip a mining pick and mine ore veins.");
            if (Match("Harvesting Sickle")) return ("Harvest Plants", "daily-harvest",
                "Equip a harvesting sickle and gather plants near a farm.");
            if (Match("Gather") && Match("Resources")) return (title, "daily-harvest",
                "Mine ore, chop down saplings or harvest plants.");
            if (Match("Fish")) return (title, "daily-fishing",
                "Equip bait or a lure. Cast from shore or an anchored skiff.");
            if (Match("Craft")) return (title, "daily-crafting",
                "Refine ore into ingots or logs into planks at a crafting station.");
            if (Match("Complete") && Match("Events")) return (title, "daily-quest",
                "Follow orange map markers and join the next event in the chain.");
            if (Match("Log In")) return (title, "daily-vault",
                "Enter Tyria with any character.");
            return (title, null, null);
        }
    }
}
