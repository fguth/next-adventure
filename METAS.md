# Quoxdoo's Next Adventure map event sources

[ExpansionMetas.cs](ExpansionMetas.cs) adds 74 cards spanning expansion maps, Living World and public instances. The original catalog already covers Octovine, Chak Gerent and Aetherblade Assault. [WorldBosses.cs](WorldBosses.cs) covers Drakkar and the Janthir Syntri titans.

## Reading the timers

The 49 timed cards use the [Guild Wars 2 Wiki event timer](https://wiki.guildwars2.com/wiki/Event_timers) and its [widget data](https://wiki.guildwars2.com/wiki/Widget:Event_timer/data.json?action=raw). The table gives the first UTC start after daily reset and the repeat interval for the bundled schedule. Jade Maw has two starts per cycle. The 25 entries marked **Map progress** depend on local events, instance state or a previous victory. A player joining an existing map may arrive partway through a chain.

- A timer marks the listed phase. For example, the [Choya Piñata](https://wiki.guildwars2.com/wiki/Choya_Pi%C3%B1ata) depends on a successful coin hunt. The Jahai escorts and Shatterer have separate entries so players can join at either stage.
- The [Shackles of the Ancients discussion](https://wiki.guildwars2.com/wiki/Talk%3AShackles_of_the_Ancients) reports occasional differences from the published schedule. Check the rally countdown at Pilgrim's Rest.
- The Eye of the North rotation includes promoted windows. [Lion's Arch](https://wiki.guildwars2.com/wiki/The_Battle_for_Lion%27s_Arch) and the [Tower of Nightmares](https://wiki.guildwars2.com/wiki/Tower_of_Nightmares_%28zone%29) also admit players outside those windows. The three public Convergence portals admit players for ten minutes each.
- Card durations estimate time to play. Long maps can take several sessions. The Gyala Delve route continues into [Escape the Deep!](https://wiki.guildwars2.com/wiki/Escape_the_Deep%21) on the same map.

## Access and navigation

Map names, waypoint names, chat links and coordinates come from ArenaNet's Tyria continent data on [floor 1](https://api.guildwars2.com/v2/continents/1/floors/1) and [floor 49](https://api.guildwars2.com/v2/continents/1/floors/49). For public instances the card uses a waypoint on the entrance map. Waypoints may be locked or contested, and some maps require story progress. Season 3 uses Heart of Thorns access. Season 4 and the Icebrood Saga use Path of Fire access. Matching the expansion alone cannot confirm individual episode unlocks.

## Event and route references

The activity links lead to the Guild Wars 2 Wiki pages used to check the objectives and approach for each card. The [Tower of Nightmares walkthrough](https://wiki.guildwars2.com/wiki/The_Tower_of_Nightmares_%28meta_event%29) covers the prisoner rescues inside the pods.

| Release | Activity | Entry map | UTC start |
| --- | --- | --- | --- |
| Heart of Thorns | [Securing Verdant Brink](https://wiki.guildwars2.com/wiki/Securing_Verdant_Brink) | Verdant Brink | 00:30 every 2h |
| Heart of Thorns | [Night and the Enemy](https://wiki.guildwars2.com/wiki/Night_and_the_Enemy) | Verdant Brink | 01:45 every 2h |
| Heart of Thorns | [Canopy Bosses](https://wiki.guildwars2.com/wiki/Night_and_the_Enemy) | Verdant Brink | 00:10 every 2h |
| Heart of Thorns | [Defending Tarir](https://wiki.guildwars2.com/wiki/Defending_Tarir) | Auric Basin | 01:30 every 2h |
| Heart of Thorns | [Advancing Across Tangled Roots](https://wiki.guildwars2.com/wiki/Advancing_Across_Tangled_Roots) | Tangled Depths | 00:50 every 2h |
| Heart of Thorns | [Advancing on the Blighting Towers](https://wiki.guildwars2.com/wiki/Advancing_on_the_Blighting_Towers) | Dragon's Stand | 01:30 every 2h |
| Living World Season 3 | [Bloodstone Maw](https://wiki.guildwars2.com/wiki/Bloodstone_Maw_%28meta_event%29) | Bloodstone Fen | Map progress |
| Living World Season 3 | [Fragmented Wastes](https://wiki.guildwars2.com/wiki/Fragmented_Wastes_%28meta_event%29) | Bloodstone Fen | Map progress |
| Living World Season 3 | [Haunted Canyons](https://wiki.guildwars2.com/wiki/The_spirits_mostly_come_out_at_night._Mostly...) | Bloodstone Fen | Map progress |
| Living World Season 3 | [Pyroclastic Jade Construct](https://wiki.guildwars2.com/wiki/Defeat_the_Pyroclastic_Jade_Construct) | Ember Bay | Map progress |
| Living World Season 3 | [Beacons of Koda](https://wiki.guildwars2.com/wiki/Beacons_of_Koda) | Bitterfrost Frontier | Map progress |
| Living World Season 3 | [Noran's Homestead](https://wiki.guildwars2.com/wiki/White_Mantle_Control%3A_Noran%27s_Homestead) | Lake Doric | 00:30 every 2h |
| Living World Season 3 | [Saidra's Haven](https://wiki.guildwars2.com/wiki/White_Mantle_Control%3A_Saidra%27s_Haven) | Lake Doric | 01:00 every 2h |
| Living World Season 3 | [New Loamhurst](https://wiki.guildwars2.com/wiki/White_Mantle_Control%3A_New_Loamhurst) | Lake Doric | 01:45 every 2h |
| Living World Season 3 | [Cull the Destroyers](https://wiki.guildwars2.com/wiki/Cull_the_destroyers) | Draconis Mons | Map progress |
| Living World Season 3 | [Orrian Shrine Power Grid](https://wiki.guildwars2.com/wiki/Orrian_Shrine_Power_Grid) | Siren's Landing | Map progress |
| Path of Fire | [Casino Blitz](https://wiki.guildwars2.com/wiki/Casino_Blitz) | Crystal Oasis | 00:05 every 2h |
| Path of Fire | [Choya Piñata](https://wiki.guildwars2.com/wiki/Choya_Pi%C3%B1ata) | Crystal Oasis | 00:21 every 2h |
| Path of Fire | [The Search for Buried Treasure](https://wiki.guildwars2.com/wiki/The_Search_for_Buried_Treasure) | Desert Highlands | 01:00 every 2h |
| Path of Fire | [The Path to Ascension](https://wiki.guildwars2.com/wiki/The_Path_to_Ascension) | Elon Riverlands | 01:30 every 2h |
| Path of Fire | [Legendary Doppelganger](https://wiki.guildwars2.com/wiki/Shift_beyond_reality_to_confront_the_crazed_doppelganger) | Elon Riverlands | 01:55 every 2h |
| Path of Fire | [Junundu Rising](https://wiki.guildwars2.com/wiki/Junundu_Rising) | The Desolation | 00:30 every 1h |
| Path of Fire | [Maws of Torment](https://wiki.guildwars2.com/wiki/Maws_of_Torment) | The Desolation | 01:00 every 2h |
| Path of Fire | [Forged with Fire](https://wiki.guildwars2.com/wiki/Forged_with_Fire) | Domain of Vabbi | 00:00 every 1h |
| Path of Fire | [Serpents' Ire](https://wiki.guildwars2.com/wiki/Serpents%27_Ire) | Domain of Vabbi | 00:30 every 2h |
| Living World Season 4 | [Palawadan, Jewel of Istan](https://wiki.guildwars2.com/wiki/Palawadan%2C_Jewel_of_Istan_%28meta_event%29) | Domain of Istan | 01:45 every 2h |
| Living World Season 4 | [Sunspear Uprising](https://wiki.guildwars2.com/wiki/Sunspear_Uprising) | Domain of Istan | Map progress |
| Living World Season 4 | [Gathering Storms](https://wiki.guildwars2.com/wiki/Gathering_Storms) | Sandswept Isles | Map progress |
| Living World Season 4 | [The Specimen Chamber](https://wiki.guildwars2.com/wiki/The_Specimen_Chamber) | Sandswept Isles | Map progress |
| Living World Season 4 | [Containing the Scarab Plague](https://wiki.guildwars2.com/wiki/Containing_the_Scarab_Plague) | Domain of Kourna | Map progress |
| Living World Season 4 | [Dangerous Prey](https://wiki.guildwars2.com/wiki/Dangerous_Prey) | Jahai Bluffs | 01:00 every 2h |
| Living World Season 4 | [Death-Branded Shatterer](https://wiki.guildwars2.com/wiki/Destroy_the_Death-Branded_Shatterer) | Jahai Bluffs | 01:15 every 2h |
| Living World Season 4 | [Hunt the Hunter](https://wiki.guildwars2.com/wiki/Hunt_the_Hunter) | Jahai Bluffs | Map progress |
| Living World Season 4 | [The Oil Floes](https://wiki.guildwars2.com/wiki/The_Oil_Floes) | Thunderhead Peaks | 00:45 every 2h |
| Living World Season 4 | [Thunderhead Keep](https://wiki.guildwars2.com/wiki/Thunderhead_Keep_%28meta_event%29) | Thunderhead Peaks | 01:45 every 2h |
| Living World Season 4 | [The Battle of Dragonfall](https://wiki.guildwars2.com/wiki/The_Battle_of_Dragonfall) | Dragonfall | Map progress |
| The Icebrood Saga | [Ceremony of the Sacred Flame](https://wiki.guildwars2.com/wiki/Ceremony_of_the_Sacred_Flame) | Grothmar Valley | 00:10 every 2h |
| The Icebrood Saga | [The Haunting of Doomlore Shrine](https://wiki.guildwars2.com/wiki/The_Haunting_of_Doomlore_Shrine) | Grothmar Valley | 00:38 every 2h |
| The Icebrood Saga | [The Ooze Pit Trials](https://wiki.guildwars2.com/wiki/The_Ooze_Pit_Trials) | Grothmar Valley | 01:05 every 2h |
| The Icebrood Saga | [A Concert for the Ages](https://wiki.guildwars2.com/wiki/A_Concert_for_the_Ages) | Grothmar Valley | 01:40 every 2h |
| The Icebrood Saga | [Storms of Winter](https://wiki.guildwars2.com/wiki/Storms_of_Winter) | Bjora Marches | 01:45 every 2h |
| The Icebrood Saga | [Battle Cry](https://wiki.guildwars2.com/wiki/Battle_Cry) | Drizzlewood Coast | Map progress |
| The Icebrood Saga | [Assault on the Frost Citadel](https://wiki.guildwars2.com/wiki/Assault_on_the_Frost_Citadel) | Drizzlewood Coast | Map progress |
| End of Dragons | [Kaineng Blackout](https://wiki.guildwars2.com/wiki/Kaineng_Blackout) | New Kaineng City | 00:00 every 2h |
| End of Dragons | [The Gang War of Echovald](https://wiki.guildwars2.com/wiki/The_Gang_War_of_Echovald) | The Echovald Wilds | 00:30 every 2h |
| End of Dragons | [Fort Aspenwood](https://wiki.guildwars2.com/wiki/Use_the_siege_turtles_to_destroy_the_shield_generators_as_you_fight_through_the_fort) | The Echovald Wilds | 01:40 every 2h |
| End of Dragons | [Void-Corrupted Jade Maw](https://wiki.guildwars2.com/wiki/Defeat_the_Void-corrupted_Jade_Maw) | Dragon's End | 00:05 and 00:45 every 2h |
| End of Dragons | [The Battle for the Jade Sea](https://wiki.guildwars2.com/wiki/The_Battle_for_the_Jade_Sea) | Dragon's End | 01:00 every 2h |
| End of Dragons | [The Jade Crisis](https://wiki.guildwars2.com/wiki/The_Jade_Crisis) | Gyala Delve | Map progress |
| Secrets of the Obscure | [Unlocking the Wizard's Tower](https://wiki.guildwars2.com/wiki/Unlocking_the_Wizard%27s_Tower) | Skywatch Archipelago | 01:00 every 2h |
| Secrets of the Obscure | [Skyscale Target Practice](https://wiki.guildwars2.com/wiki/Skyscale_Target_Practice_in_the_Wizard%27s_Tower) | The Wizard's Tower | 01:00 every 2h |
| Secrets of the Obscure | [Wizard's Tower: Fly by Night](https://wiki.guildwars2.com/wiki/Wizard%27s_Tower%3A_Fly_by_Night) | The Wizard's Tower | 01:40 every 2h |
| Secrets of the Obscure | [The Defense of Amnytas](https://wiki.guildwars2.com/wiki/Defense_of_Amnytas) | Amnytas | 00:00 every 2h |
| Secrets of the Obscure | [The Road to Heitor](https://wiki.guildwars2.com/wiki/The_Road_to_Heitor) | Inner Nayos | Map progress |
| Secrets of the Obscure | [The Fangs That Gnash](https://wiki.guildwars2.com/wiki/The_Fangs_That_Gnash) | Inner Nayos | Map progress |
| Secrets of the Obscure | [Into the Spider's Lair](https://wiki.guildwars2.com/wiki/Into_the_Spider%27s_Lair) | Inner Nayos | Map progress |
| Janthir Wilds | [Sleuth Brawlfields](https://wiki.guildwars2.com/wiki/Sleuth_Brawlfields) | Lowland Shore | Map progress |
| Janthir Wilds | [Survey: Into the Valley of Agony](https://wiki.guildwars2.com/wiki/Survey%3A_Into_the_Valley_of_Agony) | Mistburned Barrens | Map progress |
| Janthir Wilds | [Survey: Wraith's Pass](https://wiki.guildwars2.com/wiki/Survey%3A_Wraith%27s_Pass) | Mistburned Barrens | Map progress |
| Janthir Wilds | [Survey: The Blood Phenom's Corridor](https://wiki.guildwars2.com/wiki/Survey%3A_The_Blood_Phenom%27s_Corridor) | Mistburned Barrens | Map progress |
| Janthir Wilds | [A Titanic Voyage](https://wiki.guildwars2.com/wiki/A_Titanic_Voyage) | Bava Nisos | 01:20 every 2h |
| Visions of Eternity | [Hammerhart Rumble!](https://wiki.guildwars2.com/wiki/Hammerhart_Rumble) | Shipwreck Strand | 00:40 every 2h |
| Visions of Eternity | [Secrets of the Weald](https://wiki.guildwars2.com/wiki/Secrets_of_the_Weald) | Starlit Weald | 01:40 every 2h |
| Visions of Eternity | [The Basilica Vaults](https://wiki.guildwars2.com/wiki/The_Basilica_Vaults) | Starlit Weald | Map progress |
| Visions of Eternity | [Shackles of the Ancients](https://wiki.guildwars2.com/wiki/Shackles_of_the_Ancients) | Eternity's Garden | 01:15 every 2h |
| Visions of Eternity | [The Temple of Abnegation](https://wiki.guildwars2.com/wiki/The_Temple_of_Abnegation) | Eternity's Garden | Map progress |
| Visions of Eternity | [Depths of Cruelty](https://wiki.guildwars2.com/wiki/Depths_of_Cruelty) | Leyspring Hollows | 02:00 every 3h |
| Public instances and Convergences | [The Twisted Marionette](https://wiki.guildwars2.com/wiki/The_Twisted_Marionette) | Eye of the North | 00:00 every 2h |
| Public instances and Convergences | [The Battle for Lion's Arch](https://wiki.guildwars2.com/wiki/The_Battle_for_Lion%27s_Arch) | Eye of the North | 00:30 every 2h |
| Public instances and Convergences | [Dragonstorm](https://wiki.guildwars2.com/wiki/Dragonstorm) | Eye of the North | 01:00 every 2h |
| Public instances and Convergences | [Tower of Nightmares](https://wiki.guildwars2.com/wiki/Tower_of_Nightmares_%28zone%29) | Eye of the North | 01:30 every 2h |
| Public instances and Convergences | [Mount Balrior](https://wiki.guildwars2.com/wiki/Convergence%3A_Mount_Balrior) | Lowland Shore | 00:00 every 3h |
| Public instances and Convergences | [Outer Nayos](https://wiki.guildwars2.com/wiki/Convergence%3A_Outer_Nayos) | The Wizard's Tower | 01:30 every 3h |
| Public instances and Convergences | [Nexus of Eternity](https://wiki.guildwars2.com/wiki/Convergence%3A_Nexus_of_Eternity) | Leyspring Hollows | 01:00 every 3h |
