# Event schedules

The [Guild Wars 2 Wiki event timer](https://wiki.guildwars2.com/wiki/Event_timers) provides a community schedule. The module reads the [widget's timing data](https://wiki.guildwars2.com/wiki/Widget:Event_timer/data.json?action=raw) to refresh the UTC starts of 15 [world bosses](https://api.guildwars2.com/v2/worldbosses?ids=all) and 53 other activities. A countdown estimates the start of a phase or event chain. An instance may already be full, delayed or on another phase.

Only recognized timers supply start times. Each event group has numbered segments with English labels. The parser checks the group, number and label before assigning times to an activity. Titles, directions, artwork and waypoint links come from the module. An unrecognized label leaves the affected card on its bundled schedule. Missing segments, unknown references and invalid durations invalidate the shared timeline for that group.

## Reading the day

The widget uses `r` for a segment number and `d` for its duration in minutes. Most timelines begin with a `partial` sequence at midnight UTC, followed by a repeating `pattern`. A clipped first segment may already be in progress when the day begins. The parser aligns the previous cycle to avoid inventing an extra midnight start.

- In Verdant Brink, night continues for ten minutes after reset. The canopy bosses start at 00:10 UTC and the next night starts at 01:45 UTC.
- At the Wizard's Tower, Fly by Night starts during its overlap with Target Practice. The following solo phase continues the same run.
- In Dragon's Stand, the opening segment explicitly marks the previous cycle's continuation.
- The hard world boss timeline spells out a complete day. The parser drops the preview of tomorrow's encounters.

The times above illustrate the current [widget data](https://wiki.guildwars2.com/wiki/Widget:Event_timer/data.json). The module does not send account information to the wiki.
