# Quoxdoo's Next Adventure world bosses

[AdventureCatalog.cs](AdventureCatalog.cs) and [WorldBosses.cs](WorldBosses.cs) cover all 15 IDs returned by [ArenaNet's world boss API](https://api.guildwars2.com/v2/worldbosses?ids=all). These include all 13 encounters on the [Core Tyria world boss schedule](https://wiki.guildwars2.com/wiki/World_boss#Global_schedule), plus Drakkar and the two Janthir Syntri titans. The titans share one event and one ID.

## Reading the timer

Each start is a public event time in UTC. The countdown includes the start of an escort or preparation phase when the boss appears later. The duration is a planning estimate. A map instance can fail a prerequisite, and guilds can [trigger some bosses outside the schedule](https://wiki.guildwars2.com/wiki/Guild_World_Event).

| Encounter | UTC starts |
| --- | --- |
| Svanir Shaman Chief, Fire Elemental, Great Jungle Wurm, Shadow Behemoth | Every two hours from 00:15, 00:45, 01:15 and 01:45 respectively |
| Admiral Taidha Covington, Megadestroyer, The Shatterer, Modniir Ulgoth, Inquest Golem Mark II, Claw of Jormag | Every three hours from 00:00, 00:30, 01:00, 01:30, 02:00 and 02:30 respectively |
| Tequatl the Sunless | 00:00, 03:00, 07:00, 11:30, 16:00, 19:00 |
| [Triple Trouble](https://wiki.guildwars2.com/wiki/Triple_Trouble) | 01:00, 04:00, 08:00, 12:30, 17:00, 20:00 |
| [Karka Queen](https://wiki.guildwars2.com/wiki/Defeat_the_Karka_Queen_threatening_the_settlements) | 02:00, 06:00, 10:30, 15:00, 18:00, 23:00 |
| [Drakkar](https://wiki.guildwars2.com/wiki/Champion_of_the_Ice_Dragon) | Every two hours from 01:05 |
| [Of Mists and Monsters](https://wiki.guildwars2.com/wiki/Of_Mists_and_Monsters) | Every two hours from 00:30 |

## Waypoints and access

- [Firthside Vigil](https://api.guildwars2.com/v2/continents/1/floors/1/regions/4/maps/73) is the meeting point for all three Triple Trouble escort groups.
- [Pearl Islet](https://api.guildwars2.com/v2/continents/1/floors/1/regions/4/maps/873) gives access to Southsun Cove. Once players hold all four settlements, the Karka Queen can appear near any of them.
- [Still Waters Speaking](https://api.guildwars2.com/v2/continents/1/floors/1/regions/1/maps/1343) is where players meet Jhavi for [Drakkar](https://wiki.guildwars2.com/wiki/Defeat_Drakkar). The expansion filter checks Path of Fire. [Bjora Marches](https://wiki.guildwars2.com/wiki/Bjora_Marches) also requires access through episode 1 or 2 of The Icebrood Saga.
- [Stricken Plains](https://api.guildwars2.com/v2/continents/1/floors/1/regions/18/maps/1554) serves both Janthir Wilds groups. The northern group fights Decima and the southern group fights Greer.

## Updating the catalog

Compare the activity IDs with the public API, then check the [wiki timer data](https://wiki.guildwars2.com/wiki/Widget:Event_timer/data.json) for the Core Tyria, Bjora Marches and Janthir Syntri rotations. Apply each initial partial sequence once, then repeat the pattern until the next UTC reset. Match the timer's chat links to waypoint entries on [Tyria floor 1](https://api.guildwars2.com/v2/continents/1/floors/1?lang=en), including map ID, point ID, English name and continent coordinates.
