# Quoxdoo's Next Adventure data notes

Version **1.3.14** bundles 126 activities, their directions and starting waypoints. The module reads public data at startup and keeps it in memory. It refreshes public daily achievements at UTC reset and normally every 30 minutes. Boss and timer checks normally run every six hours. These checks continue in the background while the window is closed.

| Data | Source and behavior |
| --- | --- |
| [World bosses](BOSSES.md) | All 15 IDs on [ArenaNet's roster](https://api.guildwars2.com/v2/worldbosses?ids=all) have routes. New IDs can appear as **Schedule Unknown** until a route and schedule are available. |
| [Expansion and Living World routes](METAS.md) | 74 additions include 49 timed activities and 25 that depend on map progress. Public instances and Convergences use the entrance map. |
| [Start times](TIMERS.md) | The [GW2 Wiki timer data](https://wiki.guildwars2.com/wiki/Widget:Event_timer/data.json?action=raw) can refresh 68 schedules, covering 15 bosses and 53 other activities. Bundled times cover missing or unrecognized entries. |
| [Daily achievements](DAILY.md) | ArenaNet supplies the rotating public categories and English objectives. Daily cards expire at 00:00 UTC. Fractal tiers for one encounter share a card. |
| [Wizard's Vault](DAILY.md#personal-wizards-vault-objectives) | With Account and Progression, unfinished daily objectives lead the row. The guide checks once when authorized, then about every minute. |
| [Festivals](FESTIVALS.md) | The six festival guides stay available year-round. A confirmed festival also appears in **All**. Its public dailies appear in **Daily** and **Festivals**. |

[AdventureFeed.cs](AdventureFeed.cs) reads public data without an API key. [AdventureLive.cs](AdventureLive.cs) schedules requests and retries. [AdventureRotation.cs](AdventureRotation.cs) keeps same-day results through a failed refresh and discards expired dailies.

[AdventureRefresh.cs](AdventureRefresh.cs) refreshes authorized account filters every three minutes, retries incomplete reads after one minute and prepares the opening rows as maps, minutes or results change. While the guide is closed it prepares up to three covers each for **All** and **Daily**, one texture per update. Unused preloads expire when those covers leave the opening rows.

## Cover art

The 142 [cover JPEGs](ref/covers) are AI-generated illustrations inspired by the [Story Journal](https://wiki.guildwars2.com/wiki/Story_Journal). In 1.3.11, 14 illustrations were repainted with armored adventurers, racing mounts and festival scenes. Each bundled activity has a cover named for its ID. Daily cards use 16 additional illustrations or reuse a relevant activity cover. Follow the directions and waypoint for navigation.

The carousel uses each 512 × 768 portrait at its original aspect ratio. Keep the main subject large, with faces, highlights and crisp edges above or below the lettering. Allow about a quarter of the height for a quieter opening around the title. A soft ridge, a bend in a river or a branch at the edge can connect the scene across this space. Check the artwork with a two-line title and a countdown. The module draws the caption over a single soft shadow.

[CoverEdges.cs](CoverEdges.cs) gives each portrait a lightly brushed edge. The module uses the cover path to keep the strokes consistent when an illustration reappears. It applies them once while loading the texture, so they move and scale with the artwork. The source JPEGs stay unchanged.

The title bar uses a [compass](ref/emblem.png). **Show on Map** uses the standard Blish HUD button. The text shadow, panel background, clock, arrows, location pin and copy icon share [one texture](ref/card.png).

## Identifiers

- Match map IDs, map names and waypoint chat links against ArenaNet's Tyria [floor 1](https://api.guildwars2.com/v2/continents/1/floors/1), [floor 38](https://api.guildwars2.com/v2/continents/1/floors/38), [floor 46](https://api.guildwars2.com/v2/continents/1/floors/46) and [floor 49](https://api.guildwars2.com/v2/continents/1/floors/49). Check each map's `points_of_interest` entries with `type` equal to `waypoint`. The game determines whether the character can travel there.
- Check the [activity achievements](https://api.guildwars2.com/v2/achievements?ids=7225,6984,6993,7134,3773,3615,4469,4470,4464,218,217,144,161,149,143,205,156,6118,3501,3539,3543,3526,3504,3655,7093,8235) and [world boss IDs](https://api.guildwars2.com/v2/worldbosses?ids=all) before changing goals. Each boss activity shares its ID with the corresponding API entry.
- For [expansion access](https://wiki.guildwars2.com/wiki/API:2/account), Path of Fire also grants Heart of Thorns. Central Tyria [masteries](https://wiki.guildwars2.com/wiki/Mastery) require an expansion. When permissions are unknown, suggestions still include these activities and indicate the requirement.

## World map locator

[AdventureWaypoints.cs](AdventureWaypoints.cs) combines the offline waypoint tables by chat link and checks the map ID. Multiple activities can share a destination. Coordinates are the API's `coord` pair in [Tyria](https://api.guildwars2.com/v2/continents/1) units, increasing east and south from the northwest corner.

To verify a waypoint, decode the [map chat link](https://wiki.guildwars2.com/wiki/Chat_link#Map_link). Its five bytes contain `0x04`, the three-byte little-endian point ID and a trailing zero. Check the map ID and `continent_id` with [ArenaNet's map data](https://api.guildwars2.com/v2/maps?ids=15,39,53,1210&lang=en). Find the map by ID across all regions on [floor 1](https://api.guildwars2.com/v2/continents/1/floors/1?lang=en), or on [floor 49 for Crystal Oasis](https://api.guildwars2.com/v2/continents/1/floors/49/regions/12/maps/1210?lang=en). Mount Maelstrom and Sparkfly Fen appear under region 8 on floor 1 even though the maps endpoint reports region 5. Match the waypoint ID, type and exact `chat_link` before copying its name and coordinates. Check that the point lies inside the map's `continent_rect`.

The [projection](MapTarget.cs) uses [MumbleLink](https://wiki.guildwars2.com/wiki/API%3AMumble) map center and scale. It follows the same conversion between GW2 normal UI units and Blish logical units as [Pathing](https://github.com/dlamkins/Pathing/blob/9808b0d960a7a3c363e9da2a84c1513784e61557/UI/Controls/FlatMap.cs). The locator uses a single [gold pointer](ref/locator.png). It flips below waypoints near the top of the screen and rotates to show the bearing of offscreen waypoints.

[Blish HUD's map properties](https://github.com/blish-hud/Blish-HUD/blob/8aa65ba1a6da6e42e2ecc79dcd4c353816029aca/Blish%20HUD/GameServices/Gw2Mumble/UI.cs#L71-L78) expose read-only center and scale values. [MapMotion.cs](MapMotion.cs) fits a continuous curve to two native waypoint link openings at a map scale of 0.58. The controller retries a small opening step until GW2 responds, then follows a 952 ms curve for longer trips. Near the destination, moving the pointer can pull the map back during a drag. The controller releases a stalled drag early and waits for a fresh map position before making another correction. Actual arrival time depends on the frame rate, distance and when GW2 accepts input.

[MapCamera.cs](MapCamera.cs) reads [MumbleLink](https://wiki.guildwars2.com/wiki/API%3AMumble) during positioning to follow the game's frame rate. It checks the game process, focus, map and input state before sending a right drag to the foreground GW2 window. Each drag stays within the window and ends at the physical cursor so that a hardware mouse update agrees with the intended endpoint. The controller checks the resulting map center before planning the next step along the same curve. It releases the button on interruption and stops after repeated missed steps or 5.5 seconds. The opening log separates the time from click to map detection, the first pan sent after detection and the first observed movement after detection. The positioning log reports visible motion time and distance traveled relative to a straight line. Neither log stores player coordinates.

Zoom stays fixed during the pan. If the starting view is wider than 0.72, [wheel](https://learn.microsoft.com/en-us/windows/win32/inputdev/wm-mousewheel) input at the center of the map brings nearby landmarks into view after arrival, subject to GW2's zoom limits. [WaypointLocator.cs](WaypointLocator.cs) fades in the click-through pointer over the native map after positioning ends.

## Account personalization

[Account achievements](https://wiki.guildwars2.com/wiki/API:2/account/achievements) supply achievement flags and progress counts for one-time goals and collection tips. The module keeps the current snapshot in memory. Repeatable events use the published schedule.

For [Wizard's Vault dailies](https://wiki.guildwars2.com/wiki/API%3A2/account/wizardsvault/daily), the module uses [Blish HUD's managed client](https://blishhud.com/docs/modules/guides/gw2api/) to request a [short-lived subtoken](https://wiki.guildwars2.com/wiki/API%3A2/createsubtoken) with Account and Progression restricted to `/v2/account/wizardsvault/daily`. It sends the subtoken only to ArenaNet. The module never requests the player's original key or writes personal objectives to disk.

[WizardVault.cs](WizardVault.cs) filters each objective by its own progress and claim state. An objective is complete when `progress_current` reaches `progress_complete` or `claimed` is true. The daily chest has a separate target. Vault completion leaves the public rotation unchanged.

## Times and routes

All starts use UTC. The planner shows **Happening Now** for scheduled world bosses and meta-events from the most recent start until the estimated duration elapses, even across midnight. These cards appear first, newest start first. Upcoming starts follow in chronological order. Proximity and account progress break ties and help rank unscheduled activities. The cover shows the countdown. The map name and duration appear together above the steps. Travel time, map queues, instance progress and group success can vary. For a longer collection, the estimate covers one session of work.

- The [east gate assault](https://wiki.guildwars2.com/wiki/Slay_the_octovine%21_%28eastgate%29) describes the bomb mechanic in Tarir.

- The [world boss rotation](https://wiki.guildwars2.com/wiki/World_boss) and [waypoint table](https://wiki.guildwars2.com/wiki/Template:World_boss_table) cover core events. Tequatl uses a separate six-start schedule.
- [Event times](https://gw2market.com/events) were checked for [Chak Gerent](https://wiki.guildwars2.com/wiki/King_of_the_Jungle), [Battle in Tarir](https://wiki.guildwars2.com/wiki/Battle_in_Tarir), [Aetherblade Assault](https://wiki.guildwars2.com/wiki/Aetherblade_Assault) and [Dry Top](https://wiki.guildwars2.com/wiki/Zephyrite_Lockpick). [The Silverwastes](https://wiki.guildwars2.com/wiki/Foothold) is map-driven and has no fixed start in the planner.
- [A New Friend](https://wiki.guildwars2.com/wiki/A_New_Friend) and [Skyscale Egg Infusions](https://wiki.guildwars2.com/wiki/Skyscale_Egg_Infusions) inform the collection tips. The account's total progress does not identify the individual objectives still needed.
- Other routes draw on [bounty boards](https://wiki.guildwars2.com/wiki/Bounty_Board), [Griffon Expert](https://wiki.guildwars2.com/wiki/Crystal_Oasis_Griffon_Expert), [mount races](https://wiki.guildwars2.com/wiki/Mount_race), [beetle rentals](https://wiki.guildwars2.com/wiki/Roller_Beetle_Rental), [jumping puzzles](https://wiki.guildwars2.com/wiki/Jumping_puzzle) and [Trials of the Tengu](https://wiki.guildwars2.com/wiki/Trials_of_the_Tengu).
- Three short routes always remain eligible regardless of achievement history. They revisit [Provernic Crypt](https://wiki.guildwars2.com/wiki/Provernic_Crypt), the [vistas in Divinity's Reach](https://wiki.guildwars2.com/wiki/List_of_vistas_in_Divinity%27s_Reach) and [Bandithaunt Caverns](https://wiki.guildwars2.com/wiki/Bandithaunt_Caverns). Visiting a vista again does not grant map completion twice.
- Insight locations include [Central Tyria](https://wiki.guildwars2.com/wiki/Mastery_Insights_(Central_Tyria)), [Amnoon Bazaar](https://wiki.guildwars2.com/wiki/Crystal_Oasis_Insight:_Amnoon_Bazaar), [Skyscale Sanctuary](https://wiki.guildwars2.com/wiki/Skywatch_Archipelago_Insight:_Skyscale_Sanctuary) and [Ruminant Fields](https://wiki.guildwars2.com/wiki/Lowland_Shore_Insight:_Ruminant_Fields).
