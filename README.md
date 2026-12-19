# <img src="Listing/hero.png" alt="" width="48" height="48" align="center"> Quoxdoo's Next Adventure

Have time for a roller beetle race before The Shatterer arrives? Open the compass in [Blish HUD](https://blishhud.com/) to compare start times, check how long an adventure takes and find your starting waypoint in Guild Wars 2.

![Quoxdoo's Next Adventure open in Guild Wars 2](Listing/in-game.png)

*Window preview rendered over a gameplay screenshot with sample countdowns.* [See the Bosses cards up close](Listing/bosses.png)

## Choose an adventure

Click the compass or press **Ctrl+Shift+A**. **All** puts the next scheduled starts first. Browse **Bosses**, **Events**, **Daily**, **Festivals**, **Puzzles**, **Races**, **Mastery** or **Explore**, or search within a tab for a map, activity or goal.

Scroll over the cards, use the side arrows or select a cover. The countdown shows the wait. The estimate beside the map covers the activity itself. Allow extra time for travel and queues.

## What's in 1.2.0

**Daily** now puts unfinished [Wizard's Vault objectives](DAILY.md) first. Grant **Account** and **Progression** through Blish HUD to see your progress and the Astral Acclaim reward. Finished objectives disappear as soon as the API reports completion. Remember to claim the rewards in GW2.

The module bundles **126 illustrated activities**, including all [15 world bosses](BOSSES.md) on ArenaNet's roster. The 74 [event routes](METAS.md) cover expansion and Living World maps, public instances and Convergences. Of these, 49 have fixed starts and 25 depend on progress in your instance.

- **Daily** also shows [ArenaNet's public achievements](DAILY.md#public-achievements) as they rotate. Tiers of the same fractal share a card. **Resets in** counts down to 00:00 UTC. Hover over the map name for the full objective or **Daily** for the current status.
- **Festivals** offers [six seasonal guides](FESTIVALS.md) year-round. A confirmed festival appears in **All** with an **In season** label. Its dailies appear under both **Daily** and **Festivals**.
- **Scheduled now** marks the start minute. Countdowns tick every second. Every minute the module sorts upcoming starts again and keeps your selection in focus while it's available. Your instance may be at a different stage.

<details>
<summary>See the Daily tab</summary>

![Preview of rotating public achievements and time to daily reset](Listing/daily.png)

</details>

<details>
<summary>See the Races tab</summary>

![Preview of the Lakeside Loop race with its two steps and Provern Shore Waypoint](Listing/races.png)

</details>

## Get to the start

**Show on map** opens GW2's world map and marks the starting waypoint with a gold arrow. Click the waypoint in GW2 to travel. Click the **waypoint name** beside the button to copy a chat link. GW2 determines which waypoints are unlocked and uncontested. Dailies offer a suggested starting point when one is known.

- **GW2 world map shortcut** defaults to **M**. Match it to your in-game binding or clear it to open the map manually.
- **Center waypoint on Show on map** is on by default. The module reads the map position through Blish HUD and uses drag and scroll inputs to pan and zoom. Click, drag or scroll to take over. Turn this setting off to show only the marker on the map.

The locator never clicks a waypoint, confirms a fee or sends chat. A marker near the screen edge shows which direction to pan. Check your current map layer if you cannot see the icon.

## Public data and optional permissions

At startup, the module checks ArenaNet's public achievements and boss roster and refreshes [68 schedules](TIMERS.md) from the GW2 Wiki. While the window is open, it normally checks public dailies every 30 minutes and at UTC reset. It checks schedules and bosses every six hours. Pending refreshes run when you reopen the guide. Built-in schedules work offline. Yesterday's dailies expire at reset.

These features require no API key or extra permissions. You can grant permissions through Blish HUD to personalize suggestions.

| Permission | What it changes |
| --- | --- |
| Account | Matches suggestions to your expansions. |
| Account + Unlocks | Checks access to mounts used on routes. |
| Account + Progression | Shows unfinished Wizard's Vault dailies and tailors tips to achievement progress. |

The module checks the Vault once when authorized, then about every minute while open. ArenaNet's API can lag behind the game. Account details stay in memory and clear when your authorization changes. See [data sources and artwork](SOURCES.md) for the API requests, waypoint coordinates and all 142 AI-generated cover JPEGs.

## Build and install

Use Windows, Blish HUD 1.3.0 or later and the .NET 10 SDK. From the repository root, build the module and run the checks.

```powershell
dotnet build .\AdventureGuide.csproj -c Release
dotnet run --project .\Checks -c Release
```

The offline checks cover the package, all nine tabs across a UTC day, daily reset, seasonal filtering, carousel transitions, waypoint coordinates and simulated map movement. To check the current public data as well, run the optional network test.

```powershell
dotnet run --project .\Checks -c Release -- --live
```

1. Exit Blish HUD from its tray menu. Guild Wars 2 can stay open.
2. Copy `bin\Release\net472\AdventureGuide.bhm` to your Blish HUD modules folder. The default is `Documents\Guild Wars 2\addons\blishhud\modules`. Keep a single copy.
3. Start Blish HUD and enable **Quoxdoo's Next Adventure** under **Module Settings**.

Only `AdventureGuide.bhm` is needed to play. The module uses the existing Blish HUD installation and leaves the GW2 installation untouched.

To check your personal objectives, follow the [in-game Vault checks](DAILY.md#verify-the-vault-in-game).

## Feedback

[Report an issue](https://github.com/fguth/next-adventure/issues) with the activity, map and module version. For a schedule issue, include the time and time zone. Leave API keys and account details out of screenshots and reports.

[All tab preview](Listing/adventures.png) · [Module listing materials](Listing/) · [Release notes](Listing/ReleaseNotes.md)
