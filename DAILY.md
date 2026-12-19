# Daily achievements and starting points

**Daily** uses ArenaNet's public achievement rotation. The module reads the [Daily group](https://api.guildwars2.com/v2/achievements/groups/18DB115A-8637-4290-A636-821362A3C4A8), the current [achievement categories](https://api.guildwars2.com/v2/achievements/categories?ids=88,221,238,243,321,330,475&v=latest&lang=en) and the English [achievement details](https://api.guildwars2.com/v2/achievements?ids=4478,1262&lang=en). It needs no API key and skips the Wizard's Vault category. Personal objectives and completion checks stay in the game.

[AdventureRotation.cs](AdventureRotation.cs) mixes categories across the row. Multiple tiers of the same fractal share one card. Recommended fractal scales stay separate. When a [festival](FESTIVALS.md) is confirmed, its dailies appear in **Daily** and **Festivals**. Hover over the map name to read a longer objective.

**Resets in** counts down to 00:00 UTC. The module reads the public rotation at startup and normally checks every 30 minutes while open. If a refresh fails, matching results for the same day and festival remain available. At reset the old cards expire. The next refresh runs while the window is open or when you reopen it.

## How a destination is chosen

[DailyRoutes.cs](DailyRoutes.cs) suggests a starting waypoint from the English objective text. A pin can lead to a festival hub, an instance entrance or one of several eligible maps. Players still need access to the map and waypoint. Conditions such as a contested waypoint can change during play.

- A [fractal](https://wiki.guildwars2.com/wiki/Fractals_of_the_Mists) starts at Fort Marriner in Lion's Arch. [Raid bounties](https://wiki.guildwars2.com/wiki/Lion%27s_Arch_Aerodrome) use the Aerodrome. [Dragon Response Missions](https://wiki.guildwars2.com/wiki/Dragon_Response_Mission) start at the Eye of the North even when the objective names a different map.
- [Roller beetle courses](https://wiki.guildwars2.com/wiki/Adventure#Roller_Beetle), [jumping puzzles](https://wiki.guildwars2.com/wiki/Jumping_puzzle) and world bosses can have their own starting points. Each of the eight [daily fishing regions](https://wiki.guildwars2.com/wiki/Daily_End_of_Dragons) gets one suggested map.
- [Season 3](https://wiki.guildwars2.com/wiki/Daily_Living_World_Season_3), [Season 4](https://wiki.guildwars2.com/wiki/Daily_Living_World_Season_4) and [Icebrood Saga](https://wiki.guildwars2.com/wiki/Daily_Icebrood_Saga) objectives sometimes omit their location. The other tasks in that day's category can identify the map. End of Dragons objectives can span several maps, so the guide matches each separately.
- If no useful starting point is known, the guide hides **Show on map** and the copy link.

## Updating the data

Use the optional `--live` check to list today's cards by category. Compare each new destination against the [English map directory](https://api.guildwars2.com/v2/maps?lang=en).

The offline table uses ArenaNet's Tyria [floor 1](https://api.guildwars2.com/v2/continents/1/floors/1), [floor 38](https://api.guildwars2.com/v2/continents/1/floors/38), [floor 46](https://api.guildwars2.com/v2/continents/1/floors/46) and [floor 49](https://api.guildwars2.com/v2/continents/1/floors/49). Check the point type, ID, English name and coordinates within the correct map. The shared waypoint code derives a chat link from the point ID. The first entry for each map is its default.
