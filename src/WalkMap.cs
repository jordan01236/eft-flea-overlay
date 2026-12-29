using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace TarkovOverlay
{
    // A way on foot, with what is in the way
    public class WalkPath
    {
        public List<WorldPoint2D> Points = new List<WorldPoint2D>();
        public double Meters;
        public bool Fence, Water, Building, Mines;
    }

    // What the ground of a map is, in a grid: land, road, water, buildings, rocks, fences and mines.
    // From tarkov.dev's map drawings, which show neither doors nor gates, so those can be crossed at a high cost instead of not at all
    public sealed class WalkMap
    {
        private const byte Out = 0, Land = 1, Road = 2, Water = 3, Building = 4, Rock = 5, Fence = 6, Trees = 7, Danger = 8;
        private const int KeptFields = 48;

        private double _minX, _maxY, _cos, _sin, _cell;
        private int _w, _h;
        private byte[] _grid;
        private float[] _fast, _safe; // Cost of a cell

        // Every place reached from one start
        private sealed class Field
        {
            public ushort[] Quarters; // Way to walk, in quarters of a metre
            public byte[] From;       // Direction it was reached from, 255 = the start or never
        }

        private readonly Dictionary<long, Field> _fields = new Dictionary<long, Field>();
        private readonly LinkedList<long> _used = new LinkedList<long>();
        private readonly HashSet<long> _busy = new HashSet<long>();
        private static Dictionary<string, WalkMap> _maps;
        private static readonly object _load = new object();

        // Eight neighbours and eight knight's moves, which makes slanted ways straighter
        private static readonly int[] Dx = { 1, 1, 0, -1, -1, -1, 0, 1, 2, 1, -1, -2, -2, -1, 1, 2 };
        private static readonly int[] Dy = { 0, 1, 1, 1, 0, -1, -1, -1, 1, 2, 2, 1, -1, -2, -2, -1 };

        // Null for a map without a drawing: The Lab, The Labyrinth and Icebreaker
        public static WalkMap For(TarkovMapData map)
        {
            if (map == null) return null;
            lock (_load)
            {
                if (_maps == null) _maps = LoadAll();
                WalkMap w;
                if (!_maps.TryGetValue(map.NormalizedName, out w)) return null;
                if (w._fast == null) w.Prepare(map);
                return w;
            }
        }

        private static Dictionary<string, WalkMap> LoadAll()
        {
            Dictionary<string, WalkMap> maps = new Dictionary<string, WalkMap>(StringComparer.OrdinalIgnoreCase);
            byte[] all = LocalData.Read("walk.bin");
            if (all == null) return maps;
            using (BinaryReader r = new BinaryReader(new MemoryStream(all)))
            {
                int count = r.ReadInt32();
                for (int i = 0; i < count; i++)
                {
                    string name = Encoding.UTF8.GetString(r.ReadBytes(r.ReadByte()));
                    double x0 = r.ReadDouble(), z0 = r.ReadDouble(), x1 = r.ReadDouble(), z1 = r.ReadDouble(), rot = r.ReadDouble() * Math.PI / 180.0;
                    WalkMap m = new WalkMap { _cell = r.ReadDouble(), _w = r.ReadInt32(), _h = r.ReadInt32(), _cos = Math.Cos(rot), _sin = Math.Sin(rot) };
                    m._minX = Math.Min(x0 * m._cos - z0 * m._sin, x1 * m._cos - z1 * m._sin);
                    m._maxY = Math.Max(x0 * m._sin + z0 * m._cos, x1 * m._sin + z1 * m._cos);
                    byte[] packed = r.ReadBytes(r.ReadInt32());
                    m._grid = LocalData.Unpack(packed, 0, packed.Length);
                    maps[name] = m;
                }
            }
            return maps;
        }

        private void Prepare(TarkovMapData map)
        {
            OpenGates();
            foreach (MapHazardZone hz in map.Hazards) Fill(hz.Outline, Danger);
            float[] fast = new float[_grid.Length], safe = new float[_grid.Length];
            float[] cover = DistanceToCover();
            for (int i = 0; i < _grid.Length; i++)
            {
                byte k = _grid[i];
                fast[i] = k == Road ? 0.95f : k == Land ? 1f : k == Trees ? 1.1f : k == Rock ? 3f : k == Water ? 5f : k == Building ? 6f : k == Fence ? 12f : k == Danger ? 60f : 15f;
                // Out in the open costs up to two and a half times as much as beside trees, rocks and walls
                safe[i] = k == Land || k == Road || k == Trees ? 1f + 1.5f * Math.Min(1f, cover[i] / 25f) + (k == Road ? 0.6f : 0f) : fast[i] * 1.4f;
            }
            // And places where bosses stay cost more still
            foreach (MapBossZone b in map.BossZones)
            {
                int x, y;
                ToCell(b.X, b.Z, out x, out y);
                int r = (int)(60 / _cell);
                for (int cy = Math.Max(0, y - r); cy <= Math.Min(_h - 1, y + r); cy++)
                    for (int cx = Math.Max(0, x - r); cx <= Math.Min(_w - 1, x + r); cx++)
                        if ((cx - x) * (cx - x) + (cy - y) * (cy - y) <= r * r) safe[cy * _w + cx] = Math.Min(80f, safe[cy * _w + cx] * 1.5f);
            }
            _safe = safe;
            _fast = fast;
        }

        // A road that goes on at the other side of a fence has a gate there
        private void OpenGates()
        {
            List<int> gates = new List<int>();
            for (int i = 0; i < _grid.Length; i++)
            {
                if (_grid[i] != Fence) continue;
                for (int d = 0; d < 4; d++) if (RoadBehind(i, Dx[d], Dy[d]) && RoadBehind(i, -Dx[d], -Dy[d])) { gates.Add(i); break; }
            }
            foreach (int i in gates) _grid[i] = Road;
        }

        private bool RoadBehind(int cell, int dx, int dy)
        {
            int x = cell % _w, y = cell / _w;
            for (int s = 0; s < 3; s++)
            {
                x += dx;
                y += dy;
                if (x < 0 || y < 0 || x >= _w || y >= _h) return false;
                byte k = _grid[y * _w + x];
                if (k != Fence) return k == Road;
            }
            return false;
        }

        // Metres to the closest tree, rock, building or edge
        private float[] DistanceToCover()
        {
            float[] d = new float[_grid.Length];
            float a = (float)_cell, b = a * 1.414f;
            for (int i = 0; i < d.Length; i++) d[i] = _grid[i] == Trees || _grid[i] == Rock || _grid[i] == Building || _grid[i] == Out ? 0 : 1e6f;
            for (int y = 0; y < _h; y++) for (int x = 0; x < _w; x++)
            {
                int i = y * _w + x;
                if (x > 0) d[i] = Math.Min(d[i], d[i - 1] + a);
                if (y > 0) d[i] = Math.Min(d[i], d[i - _w] + a);
                if (x > 0 && y > 0) d[i] = Math.Min(d[i], d[i - _w - 1] + b);
                if (x < _w - 1 && y > 0) d[i] = Math.Min(d[i], d[i - _w + 1] + b);
            }
            for (int y = _h - 1; y >= 0; y--) for (int x = _w - 1; x >= 0; x--)
            {
                int i = y * _w + x;
                if (x < _w - 1) d[i] = Math.Min(d[i], d[i + 1] + a);
                if (y < _h - 1) d[i] = Math.Min(d[i], d[i + _w] + a);
                if (x < _w - 1 && y < _h - 1) d[i] = Math.Min(d[i], d[i + _w + 1] + b);
                if (x > 0 && y < _h - 1) d[i] = Math.Min(d[i], d[i + _w - 1] + b);
            }
            return d;
        }

        private void Fill(List<WorldPoint2D> outline, byte kind)
        {
            if (outline.Count < 3) return;
            double[] xs = new double[outline.Count], ys = new double[outline.Count];
            double top = double.MaxValue, bottom = double.MinValue;
            for (int i = 0; i < xs.Length; i++)
            {
                ToGrid(outline[i].X, outline[i].Z, out xs[i], out ys[i]);
                top = Math.Min(top, ys[i]);
                bottom = Math.Max(bottom, ys[i]);
            }
            for (int y = Math.Max(0, (int)top); y <= Math.Min(_h - 1, (int)bottom); y++)
            {
                List<double> cuts = new List<double>();
                for (int i = 0, j = xs.Length - 1; i < xs.Length; j = i++)
                    if ((ys[i] > y + 0.5) != (ys[j] > y + 0.5)) cuts.Add(xs[i] + (y + 0.5 - ys[i]) / (ys[j] - ys[i]) * (xs[j] - xs[i]));
                cuts.Sort();
                for (int c = 0; c + 1 < cuts.Count; c += 2)
                    for (int x = Math.Max(0, (int)Math.Round(cuts[c])); x < Math.Min(_w, (int)Math.Round(cuts[c + 1])); x++) _grid[y * _w + x] = kind;
            }
        }

        private void ToGrid(double x, double z, out double gx, out double gy)
        {
            gx = (x * _cos - z * _sin - _minX) / _cell;
            gy = (_maxY - (x * _sin + z * _cos)) / _cell;
        }

        private int ToCell(double x, double z, out int cx, out int cy)
        {
            double gx, gy;
            ToGrid(x, z, out gx, out gy);
            cx = Math.Max(0, Math.Min(_w - 1, (int)Math.Floor(gx)));
            cy = Math.Max(0, Math.Min(_h - 1, (int)Math.Floor(gy)));
            return cy * _w + cx;
        }

        private WorldPoint2D ToWorld(int cell)
        {
            double rx = _minX + (cell % _w + 0.5) * _cell, ry = _maxY - (cell / _w + 0.5) * _cell;
            return new WorldPoint2D(rx * _cos + ry * _sin, -rx * _sin + ry * _cos);
        }

        // ==================== ASKING ====================

        // Null while it is being worked out; ready is called on another thread once it is there
        private Field Get(WorldPoint2D from, bool safe, Action ready)
        {
            int cx, cy, cell = ToCell(from.X, from.Z, out cx, out cy);
            long key = cell * 2L + (safe ? 1 : 0);
            lock (_fields)
            {
                Field f;
                if (_fields.TryGetValue(key, out f))
                {
                    _used.Remove(key);
                    _used.AddLast(key);
                    return f;
                }
                if (ready == null || !_busy.Add(key)) return null;
            }
            Task.Run(delegate
            {
                Field f = null;
                try { f = Work(cell, safe ? _safe : _fast); }
                finally
                {
                    lock (_fields)
                    {
                        _busy.Remove(key);
                        if (f != null)
                        {
                            _fields[key] = f;
                            _used.AddLast(key);
                            while (_used.Count > KeptFields) { _fields.Remove(_used.First.Value); _used.RemoveFirst(); }
                        }
                    }
                }
                ready();
            });
            return null;
        }

        public bool Has(WorldPoint2D from, bool safe, Action ready)
        {
            return Get(from, safe, ready) != null;
        }

        // -1 while it is not known yet
        public double Meters(WorldPoint2D from, WorldPoint2D to, bool safe, Action ready)
        {
            Field f = Get(from, safe, ready);
            if (f == null) return -1;
            int x, y, cell = ToCell(to.X, to.Z, out x, out y);
            return f.Quarters[cell] / 4.0 + Beyond(from) + Beyond(to);
        }

        // A few extracts lie just outside the drawing: the last bit is a straight line
        private double Beyond(WorldPoint2D p)
        {
            double gx, gy;
            ToGrid(p.X, p.Z, out gx, out gy);
            double dx = Math.Max(0, Math.Max(-gx, gx - _w)), dy = Math.Max(0, Math.Max(-gy, gy - _h));
            return Math.Sqrt(dx * dx + dy * dy) * _cell;
        }

        public WalkPath Path(WorldPoint2D from, WorldPoint2D to, bool safe, Action ready)
        {
            Field f = Get(from, safe, ready);
            if (f == null) return null;
            int x, y, cell = ToCell(to.X, to.Z, out x, out y);
            List<int> cells = new List<int> { cell };
            while (f.From[cell] != 255 && cells.Count < _grid.Length)
            {
                int d = f.From[cell];
                cell -= Dy[d] * _w + Dx[d];
                cells.Add(cell);
            }
            cells.Reverse();
            WalkPath path = new WalkPath { Meters = Meters(from, to, safe, null) };
            // The buildings you start and end in are not in the way
            int first = 0, last = cells.Count - 1;
            while (first < cells.Count && _grid[cells[first]] == Building) first++;
            while (last >= 0 && _grid[cells[last]] == Building) last--;
            for (int i = first; i <= last; i++)
            {
                byte k = _grid[cells[i]];
                path.Fence |= k == Fence;
                path.Water |= k == Water;
                path.Building |= k == Building;
                path.Mines |= k == Danger;
            }
            path.Points.Add(from);
            List<WorldPoint2D> all = cells.ConvertAll(ToWorld);
            Straighten(all, 0, all.Count - 1, _cell * 0.8, path.Points);
            path.Points.Add(to);
            return path;
        }

        // Leaves out points that lie on the line between others (Douglas-Peucker)
        private static void Straighten(List<WorldPoint2D> p, int a, int b, double most, List<WorldPoint2D> into)
        {
            if (b - a < 2) return;
            double far = 0, dx = p[b].X - p[a].X, dz = p[b].Z - p[a].Z, length = Math.Max(0.001, Math.Sqrt(dx * dx + dz * dz));
            int at = -1;
            for (int i = a + 1; i < b; i++)
            {
                double off = Math.Abs((p[i].X - p[a].X) * dz - (p[i].Z - p[a].Z) * dx) / length;
                if (off <= far) continue;
                far = off;
                at = i;
            }
            if (far <= most) return;
            Straighten(p, a, at, most, into);
            into.Add(p[at]);
            Straighten(p, at, b, most, into);
        }

        private Field Work(int start, float[] cost)
        {
            int n = _grid.Length;
            float[] best = new float[n], length = new float[n];
            byte[] from = new byte[n];
            Array.Fill(best, float.MaxValue);
            Array.Fill(from, (byte)255);
            best[start] = 0;
            float[] step = new float[16];
            for (int d = 0; d < 16; d++) step[d] = (float)(Math.Sqrt(Dx[d] * Dx[d] + Dy[d] * Dy[d]) * _cell);
            PriorityQueue<int, float> open = new PriorityQueue<int, float>();
            open.Enqueue(start, 0);
            int cell;
            float at;
            while (open.TryDequeue(out cell, out at))
            {
                if (at > best[cell]) continue;
                int x = cell % _w, y = cell / _w;
                for (int d = 0; d < 16; d++)
                {
                    int nx = x + Dx[d], ny = y + Dy[d];
                    if (nx < 0 || ny < 0 || nx >= _w || ny >= _h) continue;
                    int to = ny * _w + nx;
                    float c = (cost[cell] + cost[to]) * 0.5f;
                    // A long or slanted step must not jump over a fence between its ends
                    if (d >= 8) c = Math.Max(c, Math.Max(cost[(y + Dy[d] / 2) * _w + x + Dx[d] / 2], cost[(ny - Dy[d] / 2) * _w + nx - Dx[d] / 2]));
                    else if ((d & 1) == 1) c = Math.Max(c, Math.Min(cost[y * _w + nx], cost[ny * _w + x]));
                    float next = at + c * step[d];
                    if (next >= best[to]) continue;
                    best[to] = next;
                    length[to] = length[cell] + step[d];
                    from[to] = (byte)d;
                    open.Enqueue(to, next);
                }
            }
            Field f = new Field { From = from, Quarters = new ushort[n] };
            for (int i = 0; i < n; i++) f.Quarters[i] = (ushort)Math.Min(65535, length[i] * 4);
            return f;
        }
    }
}
