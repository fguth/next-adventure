using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventureGuide
{
    internal sealed class Waypoint
    {
        public readonly int Id, MapId;
        public readonly string Name;
        public readonly float X, Y;
        public int ContinentId => 1; // All catalog maps are in Tyria.

        internal Waypoint(int id, int mapId, string name, float x, float y)
        {
            Id = id;
            MapId = mapId;
            Name = name;
            X = x;
            Y = y;
        }

        // A map link contains 0x04, a 24-bit little-endian POI ID and a zero byte.
        internal string ChatLink => "[&" + Convert.ToBase64String(new byte[]
            { 4, (byte)Id, (byte)(Id >> 8), (byte)(Id >> 16), 0 }) + "]";
    }

    internal static class AdventureWaypoints
    {
        // ArenaNet /v2/continents/1, floors 1 and 49. Index the links once so
        // activities sharing a waypoint use the same marker without parsing on draw.
        private static readonly Dictionary<string, Waypoint> ByLink = new[]
        {
            new Waypoint(71, 35, "Muridian Waypoint", 40840.7f, 33722.1f),
            new Waypoint(173, 17, "Barricade Camp Waypoint", 48543.8f, 27299.1f),
            new Waypoint(176, 17, "Junction Camp Waypoint", 48031.8f, 26413.9f),
            new Waypoint(221, 32, "Nageling Waypoint", 57747.5f, 29572.9f),
            new Waypoint(228, 24, "Provern Shore Waypoint", 48551.5f, 28867.2f),
            new Waypoint(244, 15, "Vale Waypoint", 42996.3f, 29695.9f),
            new Waypoint(247, 15, "Swamplost Haven Waypoint", 44959.4f, 30336.3f),
            new Waypoint(252, 15, "Godslost Waypoint", 45274.7f, 29755f),
            new Waypoint(309, 34, "Spiral Waypoint", 43729.7f, 35620.3f),
            new Waypoint(353, 32, "Breached Wall Waypoint", 58484.2f, 29675.7f),
            new Waypoint(423, 73, "Remanda Waypoint", 49985.5f, 33404.8f),
            new Waypoint(424, 73, "Laughing Gull Waypoint", 48915.9f, 33772.2f),
            new Waypoint(464, 53, "Splintered Coast Waypoint", 48647.6f, 38360.6f),
            new Waypoint(483, 25, "Bloodfin Lake Waypoint", 61524f, 29597.6f),
            new Waypoint(484, 25, "Old Piken Ruins Waypoint", 60281.4f, 29394.2f),
            new Waypoint(509, 20, "Behem Waypoint", 63393.2f, 31557f),
            new Waypoint(591, 29, "White Paper Waypoint", 53082.4f, 35437.1f),
            new Waypoint(634, 30, "Earthshake Waypoint", 56297.6f, 25884.3f),
            new Waypoint(717, 39, "Maelstrom's Waypoint", 51987.3f, 39515.1f),
            new Waypoint(719, 39, "Avernan Waypoint", 52453.3f, 39564.9f),
            new Waypoint(724, 39, "Old Sledge Site Waypoint", 53917.5f, 39300.4f),
            new Waypoint(809, 18, "Palace Waypoint", 44036f, 27193.3f),
            new Waypoint(846, 20, "Lowland Burns Waypoint", 62591.4f, 29268.2f),
            new Waypoint(947, 53, "Caer Brier Waypoint", 49260.1f, 38212.2f),
            new Waypoint(962, 28, "Krennak's Homestead Waypoint", 55803.7f, 29098f),
            new Waypoint(967, 19, "Loreclaw Waypoint", 61161.7f, 31717.8f),
            new Waypoint(1037, 50, "Guild Bluff Waypoint", 49927.1f, 31138.4f),
            new Waypoint(1075, 50, "Farshore Waypoint", 49957.1f, 31690.5f),
            new Waypoint(1345, 34, "Twilight Arbor Waypoint", 42351.3f, 32964.6f),
            new Waypoint(1914, 988, "Prosperity Waypoint", 37988.4f, 32717.8f),
            new Waypoint(1919, 1015, "Camp Resolve Waypoint", 38451.1f, 31736.5f),
            new Waypoint(2037, 1045, "Ley-Line Confluence Waypoint", 37246.5f, 35515.6f),
            new Waypoint(2156, 1043, "Eastwatch Waypoint", 35047.7f, 33802.8f),
            new Waypoint(2624, 1210, "Temple of Kormir Waypoint", 60972.9f, 43251.6f),
            new Waypoint(2747, 1210, "Amnoon Waypoint", 58615.4f, 43742.9f),
            new Waypoint(3263, 1442, "Monastery Waypoint", 21672.7f, 102058f),
            new Waypoint(3429, 1442, "Daigo Ward Waypoint", 23191.2f, 101452f),
            new Waypoint(3605, 1510, "Garenhoff Refugee Camp Waypoint", 26976.9f, 23979.3f),
            new Waypoint(3627, 1510, "Beacon of Ages Waypoint", 26836.3f, 24387.4f),
            new Waypoint(3758, 1550, "Harvest Den Waypoint", 42924.4f, 22729.7f),
        }.Concat(WorldBosses.Waypoints).Concat(ExpansionMetas.Waypoints)
         .Concat(Festivals.Waypoints).Concat(DailyRoutes.Waypoints)
         .GroupBy(point => point.ChatLink).ToDictionary(group => group.Key, group => group.First());

        internal static Waypoint For(Activity activity) =>
            activity?.Waypoint != null && ByLink.TryGetValue(activity.Waypoint, out var point) &&
            point.MapId == activity.MapId ? point : null;
    }
}
