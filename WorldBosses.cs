namespace AdventureGuide
{
    internal static class WorldBosses
    {
        // These complete the /v2/worldbosses rotation alongside AdventureCatalog.
        // Times are UTC minutes from reset. The escort or preparation phase counts.
        internal static readonly Activity[] All =
        {
            new Activity("triple_trouble_wurm", "Triple Trouble", Activity.Boss, 30,
                73, "Bloodtide Coast", "[&BKoBAAA=]",
                "Join a squad at Firthside Vigil before the escorts leave.\nFollow one escort and wait for the commander's call.\nSever all three wurm heads within a minute, then kill them.",
                starts: new[] { 60, 240, 480, 750, 1020, 1200 }),
            new Activity("karka_queen", "Karka Queen", Activity.Boss, 15,
                873, "Southsun Cove", "[&BNUGAAA=]",
                "Help secure the four settlements on Southsun Cove.\nWatch map chat for the queen's location.\nThrow karka eggs at her to strip her armor.",
                starts: new[] { 120, 360, 630, 900, 1080, 1380 }),
            new Activity("drakkar", "Drakkar", Activity.Boss, 35,
                1343, "Bjora Marches", "[&BDkMAAA=]",
                "Unlock Bjora Marches in The Icebrood Saga.\nFollow Jhavi from Still Waters Speaking into Drakkar's lair.\nUse crowd control on the claws when the blue bar appears.",
                expansion: "PoF", starts: AdventureCatalog.Every(120, 65)),
            new Activity("mists_and_monsters_titans", "Of Mists and Monsters", Activity.Boss, 25,
                1554, "Janthir Syntri", "[&BCoPAAA=]",
                "Split the squad between the two bloodstones.\nFight Decima in the north or Greer in the south.\nFinish both titans within 30 seconds of each other.",
                expansion: "JW", starts: AdventureCatalog.Every(120, 30))
        };

        internal static readonly Waypoint[] Waypoints =
        {
            new Waypoint(426, 73, "Firthside Vigil Waypoint", 49401.4f, 34071.5f),
            new Waypoint(1749, 873, "Pearl Islet Waypoint", 46589.2f, 36791.8f),
            new Waypoint(3129, 1343, "Still Waters Speaking Waypoint", 56616.3f, 17814.7f),
            new Waypoint(3882, 1554, "Stricken Plains Waypoint", 40127.6f, 14659.2f)
        };
    }
}
