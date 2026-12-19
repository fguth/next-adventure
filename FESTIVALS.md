# Annual festivals

Each festival has one suggested outing. The time estimate covers a short visit, such as one round of the Celestial Challenge or a group run through part of the labyrinth. Queues and travel can add time.

## Recognizing a live festival

The card IDs match the internal names in Blish HUD's [FestivalContext](https://github.com/blish-hud/Blish-HUD/blob/8aa65ba1a6da6e42e2ecc79dcd4c353816029aca/Blish%20HUD/GameServices/Contexts/FestivalContext.cs). Blish checks the [Daily achievement group](https://api.guildwars2.com/v2/achievements/groups/18DB115A-8637-4290-A636-821362A3C4A8) when its API service loads. If that request fails or lists all six festivals, Blish checks its [active festival feed](https://l.blishhud.com/general/getactivefestivals).

The Daily group can contain every festival at once. The [category definitions](https://api.guildwars2.com/v2/achievements/categories?ids=79,98,162,201,213,233&lang=en) can also list achievements for inactive festivals. The old [daily achievements endpoint](https://wiki.guildwars2.com/wiki/API%3A2/achievements/daily) has been retired.

The matching code accepts exactly one distinct, recognized festival. Duplicate names or category IDs count once. Missing, unknown or contradictory results leave the active festival unconfirmed. The cards contain no assumed dates. Blish can retain its startup result across a festival change, and a live festival signal cannot confirm the state of a particular instance.

## Routes and waypoints

The links in the waypoint column lead to ArenaNet's continent 1, floor 1 map records. Look up the numbered entry under `points_of_interest` to check the waypoint type, English name, chat link and coordinates. Each route begins in a city so players can reach the festival without unlocking a seasonal map first.

| Festival | Daily category | City waypoint and point ID | Outing |
| --- | ---: | --- | --- |
| Lunar New Year | 201 | [Crown Pavilion 812](https://api.guildwars2.com/v2/continents/1/floors/1/regions/4/maps/18?lang=en) | [Celestial Challenge](https://wiki.guildwars2.com/wiki/Celestial_Challenge) |
| Super Adventure Festival | 162 | [Magustan Court 1044](https://api.guildwars2.com/v2/continents/1/floors/1/regions/5/maps/139?lang=en) | [Super Adventure Box, World 1](https://www.guildwars2.com/en/news/super-adventure-festival-2022-is-live/) |
| Dragon Bash | 233 | [Hero's Compass 912](https://api.guildwars2.com/v2/continents/1/floors/1/regions/1/maps/326?lang=en) | [Public Dragon Arena](https://wiki.guildwars2.com/wiki/Dragon_Arena) |
| Festival of the Four Winds | 213 | [Sanctum Harbor 1071](https://api.guildwars2.com/v2/continents/1/floors/1/regions/4/maps/50?lang=en) | [Ship to Labyrinthine Cliffs](https://wiki.guildwars2.com/wiki/Lionguard_%28Labyrinthine_Cliffs_Transport_Facilitator%29) and [aspect crystals](https://wiki.guildwars2.com/wiki/Aspect) |
| Shadow of the Mad King | 79 | [Trader's Forum 1040](https://api.guildwars2.com/v2/continents/1/floors/1/regions/4/maps/50?lang=en) | [Haunted Door](https://wiki.guildwars2.com/wiki/Mad_King%27s_Labyrinth_%28Haunted_Door%29) and [Mad King's Labyrinth](https://wiki.guildwars2.com/wiki/Mad_King%27s_Labyrinth) |
| Wintersday | 98 | [Crown Pavilion 812](https://api.guildwars2.com/v2/continents/1/floors/1/regions/4/maps/18?lang=en) | [Bell Maestro](https://wiki.guildwars2.com/wiki/Bell_Maestro) and [Bell Choir Ensemble](https://wiki.guildwars2.com/wiki/Bell_Choir_Ensemble) |
