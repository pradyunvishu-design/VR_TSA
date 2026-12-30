using System;
using System.Collections.Generic;

namespace First180.Practice
{
    public readonly struct GroundPoint
    {
        public readonly float x, z;
        public GroundPoint(float x, float z) { this.x = x; this.z = z; }
        public float SquaredDistance(GroundPoint other)
        {
            float a = x - other.x, b = z - other.z;
            return a * a + b * b;
        }
    }

    // A small, lazily surveyed A* grid for unplanned errands. A scene owns one instance.
    // Authored ordinary walking lanes don't pay the cost of charting the entire venue.
    public sealed class WalkingMap
    {
        readonly Func<GroundPoint, bool> survey;
        readonly Func<GroundPoint, GroundPoint, bool> segment;
        readonly int width, height;
        readonly float interval, minX, minZ;
        readonly sbyte[] cells;
        readonly int[] parent, distance, key, heap, rank;
        readonly List<GroundPoint> trail = new List<GroundPoint>();
        int count;
        public int CellsSurveyed { get; private set; }

        public WalkingMap(float left, float back, int columns, int rows, float step,
            Func<GroundPoint, bool> canStand, Func<GroundPoint, GroundPoint, bool> canWalk)
        {
            if (columns < 2 || rows < 2 || !(step > 0f) || (long)columns * rows > 500000)
                throw new ArgumentOutOfRangeException(nameof(columns));
            survey = canStand ?? throw new ArgumentNullException(nameof(canStand));
            segment = canWalk ?? throw new ArgumentNullException(nameof(canWalk));
            minX = left; minZ = back; width = columns; height = rows; interval = step;
            int n = width * height;
            cells = new sbyte[n];
            parent = new int[n]; distance = new int[n]; key = new int[n];
            heap = new int[n]; rank = new int[n];
        }

        public void Invalidate()
        {
            CellsSurveyed = 0;
            Array.Clear(cells, 0, cells.Length);
        }

        bool Inside(int x, int z) => x >= 0 && x < width && z >= 0 && z < height;
        GroundPoint At(int index) => new GroundPoint(minX + index % width * interval, minZ + index / width * interval);
        bool Free(int x, int z)
        {
            if (!Inside(x, z)) return false;
            int index = z * width + x;
            if (cells[index] == 0)
            {
                cells[index] = survey(At(index)) ? (sbyte)1 : (sbyte)-1;
                ++CellsSurveyed;
            }
            return cells[index] > 0;
        }

        int Nearest(GroundPoint exact)
        {
            int x = (int)Math.Round((exact.x - minX) / interval);
            int z = (int)Math.Round((exact.z - minZ) / interval);
            if (!Inside(x, z)) return -1;
            if (Free(x, z) && segment(exact, At(z * width + x))) return z * width + x;
            int best = -1;
            float closest = float.MaxValue;
            for (int a = x - 2; a <= x + 2; ++a)
                for (int b = z - 2; b <= z + 2; ++b)
                {
                    if (!Free(a, b)) continue;
                    int candidate = b * width + a;
                    float delta = exact.SquaredDistance(At(candidate));
                    if (delta >= closest || !segment(exact, At(candidate))) continue;
                    best = candidate; closest = delta;
                }
            return best;
        }

        public bool Route(GroundPoint start, GroundPoint end, List<GroundPoint> output)
        {
            if (output == null) throw new ArgumentNullException(nameof(output));
            output.Clear();
            if (!survey(start) || !survey(end)) return false;
            int src = Nearest(start), dst = Nearest(end);
            if (src < 0 || dst < 0) return false;
            if (segment(start, end)) { output.Add(end); return true; }
            count = 0;
            for (int i = 0; i < rank.Length; ++i) rank[i] = -1; // -1 unseen, -2 closed
            distance[src] = key[src] = 0;
            parent[src] = -1;
            PushOrUpdate(src);
            int targetX = dst % width, targetZ = dst / width;
            while (count > 0)
            {
                int current = Pop();
                if (current == dst) return Reconstruct(start, dst, end, output);
                int x = current % width, z = current / width;
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        int a = x + dx, b = z + dz;
                        if (!Free(a, b)) continue;
                        int neighbor = b * width + a;
                        if (rank[neighbor] == -2) continue;
                        bool diagonal = dx != 0 && dz != 0;
                        if (diagonal && (!Free(x, b) || !Free(a, z))) continue;
                        int g = distance[current] + (diagonal ? 14 : 10);
                        if (rank[neighbor] >= 0 && distance[neighbor] <= g) continue;
                        if (!segment(At(current), At(neighbor))) continue; // narrow rail between cells
                        int sx = Math.Abs(a - targetX), sz = Math.Abs(b - targetZ);
                        parent[neighbor] = current;
                        distance[neighbor] = g;
                        key[neighbor] = g + Math.Max(sx, sz) * 10 + Math.Min(sx, sz) * 4;
                        PushOrUpdate(neighbor);
                    }
            }
            return false;
        }

        bool Reconstruct(GroundPoint start, int dst, GroundPoint end, List<GroundPoint> output)
        {
            trail.Clear();
            trail.Add(end);
            for (int cell = dst; cell >= 0; cell = parent[cell]) trail.Add(At(cell));
            // Take the longest currently visible stride from each turn. Never cut a
            // corner merely because the grid vertices to either side of it are clear.
            var current = start;
            int last = trail.Count;
            while (last > 0)
            {
                int next = 0;
                while (next < last && !segment(current, trail[next])) ++next;
                if (next == last) { output.Clear(); return false; }
                current = trail[next];
                output.Add(current);
                last = next;
            }
            return true;
        }

        void PushOrUpdate(int cell)
        {
            int i = rank[cell] >= 0 ? rank[cell] : count++;
            while (i > 0)
            {
                int up = (i - 1) / 2, before = heap[up];
                if (key[before] <= key[cell]) break;
                Put(i, before);
                i = up;
            }
            Put(i, cell);
        }

        int Pop()
        {
            int result = heap[0], cell = heap[--count];
            rank[result] = -2;
            if (count == 0) return result;
            int i = 0;
            while (i * 2 + 1 < count)
            {
                int down = i * 2 + 1;
                if (down + 1 < count && key[heap[down + 1]] < key[heap[down]]) ++down;
                if (key[heap[down]] >= key[cell]) break;
                Put(i, heap[down]);
                i = down;
            }
            Put(i, cell);
            return result;
        }

        void Put(int i, int cell) { heap[i] = cell; rank[cell] = i; }
    }
}
