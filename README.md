# <img src="Listing/hero.png" alt="" width="48" height="48" align="center"> Quoxdoo's Next Adventure

**What’s happening in Tyria?** Find an event to join now, compare upcoming starts and locate the starting waypoint in [Blish HUD](https://blishhud.com/).

![Quoxdoo's Next Adventure open in Guild Wars 2 with The Shatterer selected](Listing/in-game.png)

*Rendered preview over a gameplay screenshot. Times and progress are examples.*

[Blish HUD listing](https://blishhud.com/modules/?module=fguth.adventureguide) · [Build and install](#build-and-install) · [Release notes](Listing/ReleaseNotes.md)

## Pick your next adventure

Press **Ctrl+Shift+A** or click the compass. Use the mouse wheel or arrows to browse **126 illustrated adventures**. Choose a tab for the type of activity you want. Select a cover for directions.

| Battle The Shatterer | Finish today's objectives |
| --- | --- |
| ![The Shatterer marked Happening Now and the route to Lowland Burns](Listing/bosses.png) | ![Daily cards with sample Wizard's Vault progress](Listing/daily.png) |
| The Shatterer shows **Happening Now** for about 15 minutes. Hover over the map name for the estimated end time. | With **Account** and **Progression**, unfinished [Wizard's Vault objectives](DAILY.md) appear first with progress and Astral Acclaim. |

- [All](Listing/adventures.png) shows ongoing world bosses and meta-events first, followed by upcoming events. **World Bosses** and **Events** cover [15 world bosses](BOSSES.md) and [74 event routes](METAS.md) across expansions, Living World, public instances and Convergences.
- **Daily** shows [public achievements](DAILY.md#public-achievements) and Vault progress on the cards. Look beside the map name for the shared reset countdown. Hover over the map name for the full objective or the tab for Vault status.
- Browse [six festivals](FESTIVALS.md), jumping puzzles, [races](Listing/races.png), mastery insights and a skyscale route at your own pace.

![Rendered preview of the Races tab moving from Lakeside Loop through Ghostfire Run to Infernal Leap.](Listing/carousel.gif)

## Find the starting waypoint

Choose **Show on Map** and follow the gold arrow. Click the waypoint in GW2 to travel, or the **waypoint name** in the guide to copy its chat link. Daily cards suggest a starting point when available.

<details>
<summary>Map controls and shortcuts</summary>

- Match **World Map Key** to your binding (default **M**) or clear it to open the map manually.
- By default, the module reads the map position through Blish HUD and simulates drag and scroll inputs to pan and zoom. Click, drag or scroll to take over. Turn off **Center Map on Waypoint** for the marker alone.

An arrow at the screen edge points toward the waypoint. If the icon is missing, check your map layer. GW2 determines which waypoints are unlocked and uncontested. The guide never clicks a waypoint, confirms a fee or sends chat.

</details>

## Timers and account access

Timers, public achievements and waypoints work without an API key. Blish HUD offers these optional permissions.

| Permissions | What changes |
| --- | --- |
| Account | Matches suggestions to your expansions. |
| Account + Unlocks | Checks access to mounts used on routes. |
| Account + Progression | Shows unfinished Vault dailies and tailors achievement tips. |

The guide checks your Vault when authorized, then about once a minute while enabled. Other account filters normally refresh every three minutes. Completed objectives disappear when ArenaNet reports them, sometimes after a delay. Claim rewards in GW2. Account details stay in memory and clear when authorization changes. [Verify Vault progress](DAILY.md#verify-the-vault-in-game)

<details>
<summary>How schedules and public dailies update</summary>

Of 74 event routes, 49 have fixed starts and 25 show **Start Time Varies** because they depend on map progress. At the scheduled start, world bosses and meta-events show **Happening Now**, newest start first. Once the estimated duration passes, the card counts down to the next occurrence. If you had that card selected, you keep your place in the row. Timing can vary by map instance.

At startup and about every six hours, the guide checks ArenaNet's boss roster and [68 GW2 Wiki schedules](TIMERS.md). Built-in times work offline. Public dailies refresh at startup, at UTC reset and every 30 minutes. The guide keeps checking while closed and prepares the first covers in **All** and **Daily** for your next visit.

Tiers of the same fractal share a card. Active festivals appear in **All** as **Happening Now**, with their daily achievements in both **Festivals** and **Daily**.

See [data sources and artwork](SOURCES.md) for API requests, waypoint coordinates and all 142 AI-generated covers.

</details>

## Build and install

Open **Module Repo** in Blish HUD, install **Quoxdoo's Next Adventure** and enable it under **Manage Modules**. Click the compass to start.

### Build from source

On Windows, use Blish HUD 1.3.0 or later and the .NET 10 SDK. Run these commands from the repository root.

```powershell
dotnet build .\AdventureGuide.sln -c Release
dotnet run --project .\Checks -c Release
```

1. Exit Blish HUD from its tray menu. Guild Wars 2 can stay open.
2. Copy `bin\Release\net472\AdventureGuide.bhm` to your Blish HUD modules folder. The default is `Documents\Guild Wars 2\addons\blishhud\modules`. Keep a single copy.
3. Start Blish HUD and enable **Quoxdoo's Next Adventure** under **Module Settings**.

Only `AdventureGuide.bhm` is needed to play. The GW2 installation stays untouched.

<details>
<summary>Developer checks and public data tests</summary>

Offline checks cover the package, all nine tabs across a UTC day, reset, Vault completion, seasonal filtering, carousel transitions, waypoints and simulated map movement. This optional test checks public feeds, including Vault definitions with simulated progress.

```powershell
dotnet run --project .\Checks -c Release -- --live
```

</details>

## Feedback

[Report an issue](https://github.com/fguth/next-adventure/issues) with the activity, map and module version. For a schedule issue, include the time and time zone. Leave API keys and account details out of screenshots and reports.

[Module listing materials](Listing/)
