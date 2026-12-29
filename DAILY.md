# Daily achievements and starting points

**Daily** puts your unfinished Wizard's Vault objectives at the start of the row, followed by ArenaNet's rotating public achievements. The shared **Resets in** clock beside the map name counts down to 00:00 UTC.

## Personal Wizard's Vault objectives

Grant **Account** and **Progression** to Quoxdoo's Next Adventure in Blish HUD. Hover over **Daily** to see how many objectives you’ve completed. The number on each Vault card shows your progress. Select a card to see how much Astral Acclaim it awards.

[WizardVault.cs](WizardVault.cs) uses [your daily objectives](https://wiki.guildwars2.com/wiki/API%3A2/account/wizardsvault/daily). A card disappears when you reach its target or claim its reward. Even after you unlock the daily chest, any unfinished objectives remain visible. Claim rewards in GW2. Weekly and special objectives stay in the game.

The guide checks once when authorized, then about every minute while the module is enabled, even with the window closed. ArenaNet's data can lag behind the game. During an outage, the guide keeps the last successful results in memory and retries after two minutes. It clears those results at UTC reset and when your Blish HUD authorization changes.

## Public achievements

The module reads the [Daily group](https://api.guildwars2.com/v2/achievements/groups/18DB115A-8637-4290-A636-821362A3C4A8), the current [achievement categories](https://api.guildwars2.com/v2/achievements/categories?ids=88,221,238,243,321,330,475&v=latest&lang=en) and the English [achievement details](https://api.guildwars2.com/v2/achievements?ids=4478,1262&lang=en). These cards require no API key and remain available regardless of your Vault progress.

[AdventureRotation.cs](AdventureRotation.cs) mixes categories across the row. Multiple tiers of the same fractal share one card. Recommended fractal scales stay separate. When a [festival](FESTIVALS.md) is confirmed, its dailies appear in **Daily** and **Festivals**. Hover over the map name to see the achievement category, full name and requirement from the Hero panel.

The module reads the public rotation at startup and normally checks every 30 minutes in the background. If a refresh fails, matching results for the same day and festival remain available. At reset the old cards expire and a new request starts immediately.

## How a destination is chosen

[DailyRoutes.cs](DailyRoutes.cs) suggests a starting waypoint from the English objective text. A pin can lead to a festival hub, an instance entrance or one of several eligible maps. Players still need access to the map and waypoint. Conditions such as a contested waypoint can change during play.

- A [fractal](https://wiki.guildwars2.com/wiki/Fractals_of_the_Mists) starts at Fort Marriner in Lion's Arch. [Raid bounties](https://wiki.guildwars2.com/wiki/Lion%27s_Arch_Aerodrome) use the Aerodrome. [Dragon Response Missions](https://wiki.guildwars2.com/wiki/Dragon_Response_Mission) start at the Eye of the North even when the objective names a different map.
- [Roller beetle courses](https://wiki.guildwars2.com/wiki/Adventure#Roller_Beetle), [jumping puzzles](https://wiki.guildwars2.com/wiki/Jumping_puzzle) and world bosses can have their own starting points. Each of the eight [daily fishing regions](https://wiki.guildwars2.com/wiki/Daily_End_of_Dragons) gets one suggested map.
- [Season 3](https://wiki.guildwars2.com/wiki/Daily_Living_World_Season_3), [Season 4](https://wiki.guildwars2.com/wiki/Daily_Living_World_Season_4) and [Icebrood Saga](https://wiki.guildwars2.com/wiki/Daily_Icebrood_Saga) objectives sometimes omit their location. The other tasks in that day's category can identify the map. End of Dragons objectives can span several maps, so the guide matches each separately.
- If no useful starting point is known, the guide hides **Show on Map** and the copy link.

## Verify the Vault in game

1. Compare **Daily** with the in-game Vault. Check a partially finished objective's count and Astral Acclaim.
2. Close the guide, finish an objective and leave its reward unclaimed. After the API updates and the next background check, reopen **Daily**. Verify the card has disappeared and you can still claim the reward in GW2.
3. Check that the remaining objectives stay visible after you earn the daily chest. Once all are complete, the row should start with public achievements.
4. With either permission unavailable, check that only public cards appear. When switching accounts, verify the previous account's cards disappear.

## Updating the data

Use the optional `--live` check to list today's public cards by category. It also checks the [Vault objective definitions](https://api.guildwars2.com/v2/wizardsvault/objectives?ids=all&lang=en) using simulated progress. It never needs an account key. Compare each new destination against the [English map directory](https://api.guildwars2.com/v2/maps?lang=en).

The offline table uses ArenaNet's Tyria [floor 1](https://api.guildwars2.com/v2/continents/1/floors/1), [floor 38](https://api.guildwars2.com/v2/continents/1/floors/38), [floor 46](https://api.guildwars2.com/v2/continents/1/floors/46) and [floor 49](https://api.guildwars2.com/v2/continents/1/floors/49). Check the point type, ID, English name and coordinates within the correct map. The shared waypoint code derives a chat link from the point ID. The first entry for each map is its default.
