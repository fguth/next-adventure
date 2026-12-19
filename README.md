# <img src="Listing/hero.png" alt="" width="48" height="48" align="center"> Quoxdoo's Next Adventure

Have time for a roller beetle race before The Shatterer arrives? Open the compass in [Blish HUD](https://blishhud.com/) to compare start times, check how long an adventure takes and find your starting waypoint in Guild Wars 2.

![Full window preview in Guild Wars 2 with The Shatterer selected between Fire Elemental and Great Jungle Wurm](Listing/in-game.png)

*The Bosses tab rendered over a gameplay screenshot with sample countdowns.* [See the cards up close](Listing/bosses.png)

## Choose an adventure

Click the compass or press **Ctrl+Shift+A**. **All** puts the next scheduled starts first. Browse **Bosses**, **Events**, **Puzzles**, **Races**, **Mastery** or **Explore**, or search for a map, activity or goal.

Scroll over the cards, use the side arrows or select a cover. The countdown shows the wait. The estimate beside the map covers the activity itself. Allow extra time for travel and queues.

## How the schedule works

The module includes **42 curated adventures**. Of these, **11 world bosses and 4 events** follow built-in schedules. Countdowns tick every second. Every minute the module sorts upcoming starts again, keeping your selected card in focus while it remains available.

During the start minute the card reads **Scheduled now**. A minute later it rolls forward to the next scheduled start. The module cannot see whether a boss is alive in your instance. The other 27 activities have no fixed countdown. For example, **Defend the Silverwastes** depends on progress in your map.

<details>
<summary>See the Races tab</summary>

![Preview of the Lakeside Loop race with its two steps and Provern Shore Waypoint](Listing/races.png)

</details>

## Get to the start

**Show on map** opens GW2's world map and marks the starting waypoint with a gold arrow. Click the waypoint in GW2 to travel. You can also click the **waypoint name** beside the button to copy a chat link. GW2 determines which waypoints are unlocked and uncontested.

- **GW2 world map shortcut** defaults to **M**. Match it to your in-game binding or clear it to open the map manually.
- **Center waypoint on Show on map** is on by default. The module reads the map position through Blish HUD and uses drag and scroll inputs to pan and zoom. Click, drag or scroll to take over. Turn this setting off to show only the marker on the map.

The locator never clicks a waypoint, confirms a fee or sends chat. A marker near the screen edge shows which direction to pan. Check your current map layer if you cannot see the icon.

## Optional permissions

Browsing, timers and waypoints work without an API key. You can grant permissions through Blish HUD to personalize suggestions.

| Permission | What it changes |
| --- | --- |
| Account | Matches suggestions to your expansions. |
| Account + Unlocks | Checks access to mounts used on routes. |
| Account + Progression | Tailors suggestions and tips to achievement progress. |

The module requests these details while the window is open and keeps them in memory. [Data sources and artwork](SOURCES.md) covers the schedule, waypoint coordinates and AI-generated illustrations.

## Build and install

Use Windows, Blish HUD 1.3.0 or later and the .NET 10 SDK. From the repository root, build the module and run the checks.

```powershell
dotnet build .\AdventureGuide.csproj -c Release
dotnet run --project .\Checks -c Release
```

The checks cover the package, activity schedules across a full UTC day, carousel transitions, waypoint coordinates and simulated map movement.

1. Exit Blish HUD from its tray menu. Guild Wars 2 can stay open.
2. Copy `bin\Release\net472\AdventureGuide.bhm` to your Blish HUD modules folder. The default is `Documents\Guild Wars 2\addons\blishhud\modules`. Keep a single copy.
3. Start Blish HUD and enable **Quoxdoo's Next Adventure** under **Module Settings**.

Only `AdventureGuide.bhm` is needed to play. The module uses the existing Blish HUD installation and leaves the GW2 installation untouched.

## Feedback

[Report an issue](https://github.com/fguth/next-adventure/issues) with the activity, map and module version. For a schedule issue, include the time and time zone. Leave API keys and account details out of screenshots and reports.

[All tab preview](Listing/adventures.png) · [Module listing materials](Listing/) · [Release notes](Listing/ReleaseNotes.md)
