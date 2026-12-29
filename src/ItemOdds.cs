using System;
using System.Collections.Generic;

namespace TarkovOverlay
{
    // One place where an item can be
    public class FindSpot
    {
        public LootPlace Place;
        public string Where;       // "Loose loot" or the kind of container
        public double Odds = -1;   // From 0 to 1; -1 = it can be here, but how often is not known
    }

    public class FindResult
    {
        public List<FindSpot> Spots = new List<FindSpot>(); // Best odds first
        public double PerRaid;     // How many of its places have it in an average raid
        public bool HasOdds;       // False for a map without odds
    }

    // How often every item was found at each place, from the loot files of the SPT project (March 2025, before Tarkov 1.0).
    // Where containers are and the notable loose items come from tarkov.dev, which is current
    public static class ItemOdds
    {
        private static readonly Dictionary<string, byte[]> _files = new Dictionary<string, byte[]>();

        private static byte[] File(string map)
        {
            lock (_files)
            {
                byte[] data;
                if (_files.TryGetValue(map, out data)) return data;
                byte[] packed = LocalData.Read("odds-" + map + ".bin");
                return _files[map] = packed == null ? null : LocalData.Unpack(packed, 0, packed.Length);
            }
        }

        // Every item that has a known place on this map
        public static void AddItems(TarkovMapData map, HashSet<string> ids)
        {
            byte[] d = File(map.NormalizedName);
            if (d != null) for (int i = 0, n = BitConverter.ToInt32(d, 0); i < n; i++) ids.Add(Convert.ToHexString(d, 12 + i * 12, 12).ToLowerInvariant());
            foreach (MapLootGroup g in map.Loot) foreach (LootPlace p in g.Points) if (p.Items != null) ids.UnionWith(p.Items);
        }

        private static double Odds(byte b)
        {
            return Math.Pow(1e5, (b - 255) / 255.0);
        }

        public static FindResult Find(TarkovMapData map, string itemId)
        {
            FindResult result = new FindResult();
            Dictionary<string, double> kinds = new Dictionary<string, double>();
            byte[] d = File(map.NormalizedName);
            result.HasOdds = d != null;
            if (d != null)
            {
                int items = BitConverter.ToInt32(d, 0), spots = BitConverter.ToInt32(d, 4), containers = BitConverter.ToInt32(d, 8), at = 12, wanted = -1;
                byte[] id = itemId.Length == 24 ? Convert.FromHexString(itemId) : new byte[12];
                for (int i = 0; i < items; i++, at += 12)
                    if (wanted < 0 && d.AsSpan(at, 12).SequenceEqual(id)) wanted = i;
                for (int i = 0; i < spots; i++)
                {
                    int place = at, n = BitConverter.ToUInt16(d, at + 12);
                    at += 14;
                    double odds = Look(d, ref at, n, wanted);
                    if (odds <= 0) continue;
                    LootPlace p = new LootPlace { X = BitConverter.ToSingle(d, place), Y = BitConverter.ToSingle(d, place + 4), Z = BitConverter.ToSingle(d, place + 8) };
                    p.Floor = MapFloors.At(map.NormalizedName, p.X, p.Y, p.Z);
                    result.Spots.Add(new FindSpot { Place = p, Where = "Loose loot", Odds = odds });
                }
                for (int i = 0; i < containers; i++)
                {
                    string kind = Convert.ToHexString(d, at, 12).ToLowerInvariant();
                    double there = BitConverter.ToSingle(d, at + 12);
                    int n = BitConverter.ToUInt16(d, at + 16);
                    at += 18;
                    double odds = Look(d, ref at, n, wanted);
                    if (odds > 0) kinds[kind] = there * odds;
                }
            }
            int old = result.Spots.Count;
            foreach (MapLootGroup g in map.Loot)
            {
                foreach (LootPlace p in g.Points)
                {
                    double odds;
                    if (p.Container != null)
                    {
                        if (kinds.TryGetValue(p.Container, out odds)) result.Spots.Add(new FindSpot { Place = p, Where = g.Name, Odds = odds });
                        continue;
                    }
                    if (p.Items == null || Array.IndexOf(p.Items, itemId) < 0) continue;
                    bool known = false;
                    for (int i = 0; i < old && !known; i++)
                    {
                        LootPlace o = result.Spots[i].Place;
                        known = Math.Abs(o.X - p.X) < 1.5 && Math.Abs(o.Z - p.Z) < 1.5 && Math.Abs(o.Y - p.Y) < 1.5;
                    }
                    if (!known) result.Spots.Add(new FindSpot { Place = p, Where = "Loose loot" });
                }
            }
            result.Spots.Sort(delegate(FindSpot a, FindSpot b)
            {
                int c = b.Odds.CompareTo(a.Odds);
                return c != 0 ? c : string.CompareOrdinal(a.Where, b.Where);
            });
            foreach (FindSpot s in result.Spots) if (s.Odds > 0) result.PerRaid += s.Odds;
            return result;
        }

        private static double Look(byte[] d, ref int at, int n, int wanted)
        {
            double odds = 0;
            for (int i = 0; i < n; i++, at += 3) if (BitConverter.ToUInt16(d, at) == wanted) odds = Odds(d[at + 2]);
            return odds;
        }

        public static string Text(double odds)
        {
            if (odds < 0) return "odds unknown";
            double p = odds * 100;
            return p < 0.01 ? "<0.01%" : p.ToString(p < 0.1 ? "0.00" : p < 10 ? "0.0" : "0") + "%";
        }
    }
}
