using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;

namespace First180.Practice.Editor
{
    internal readonly struct VenueSlot
    {
        internal readonly string Name;
        internal readonly int Before, After;
        internal readonly Func<float, float, int> Route;

        internal VenueSlot(string name, int before, int after, Func<float, float, int> route)
        {
            Name = name;
            Before = before;
            After = after;
            Route = route;
        }
    }

    // One record per destination vertex. All lanes (including hard normals, both UV sets
    // and the finish stored in vertex alpha) use the identical permutation.
    internal sealed class VenueCell
    {
        readonly List<(int source, int index)> vertices = new();
        internal readonly int[] Indices;
        int cursor;

        internal VenueCell(int faces) => Indices = new int[checked(3 * faces)];

        internal int Add(int source, int index)
        {
            vertices.Add((source, index));
            return vertices.Count - 1;
        }

        internal void Triangle(int a, int b, int c)
        {
            if (cursor + 3 > Indices.Length) throw new InvalidDataException("Excess faces in cell.");
            Indices[cursor++] = a;
            Indices[cursor++] = b;
            Indices[cursor++] = c;
        }

        internal bool Complete => cursor == Indices.Length && vertices.Count > 0 && vertices.Count < 65535;

        internal T[] Copy<T>(T[][] channels)
        {
            var result = new T[vertices.Count];
            for (int i = 0; i < result.Length; ++i)
            {
                var (source, index) = vertices[i];
                result[i] = channels[source][index];
            }
            return result;
        }
    }

    // No engine dependencies. The offline test executes this same code against the FBX data.
    internal sealed class VenueCellPlan
    {
        internal readonly string Path;
        internal readonly int Renderers;
        internal readonly VenueSlot[] Slots;
        readonly string fingerprint;

        internal VenueCellPlan(string path, int renderers, string sha256, params VenueSlot[] slots)
        {
            Path = path;
            Renderers = renderers;
            fingerprint = sha256;
            Slots = slots;
        }

        internal bool Matches(Stream file)
        {
            using var hash = SHA256.Create();
            string digest = BitConverter.ToString(hash.ComputeHash(file)).Replace("-", "");
            return string.Equals(digest, fingerprint, StringComparison.OrdinalIgnoreCase);
        }

        internal VenueCell[] Arrange(int[] sizes, int[][] triangles,
            Func<int, int, (float east, float north)> survey)
        {
            if (sizes.Length != Slots.Length || triangles.Length != Slots.Length)
                throw new InvalidDataException("Missing source slots.");
            var cells = Array.ConvertAll(Slots, slot => new VenueCell(slot.After));
            for (int i = 0; i < Slots.Length; ++i)
            {
                var rule = Slots[i];
                int count = sizes[i];
                var faces = triangles[i];
                if (count <= 0 || count >= 65535 || faces.Length != 3 * rule.Before)
                    throw new InvalidDataException("Changed vertex range or triangle count in " + rule.Name);

                var destination = new int[count];
                var remap = new int[count];
                var used = new bool[count];
                for (int v = 0; v < count; ++v)
                {
                    var (x, z) = survey(i, v);
                    if (!(Math.Abs(x) < 200 && Math.Abs(z) < 200))
                        throw new InvalidDataException("Invalid survey coordinate in " + rule.Name);
                    int slot = rule.Route(x, z);
                    if ((uint)slot >= cells.Length) throw new InvalidDataException("Unknown destination slot.");
                    destination[v] = slot;
                    remap[v] = cells[slot].Add(i, v);
                }

                for (int k = 0; k < faces.Length; k += 3)
                {
                    int a = faces[k], b = faces[k+1], c = faces[k+2];
                    if ((uint)a >= count || (uint)b >= count || (uint)c >= count)
                        throw new InvalidDataException("Invalid triangle in " + rule.Name);
                    used[a] = used[b] = used[c] = true;
                    int slot = destination[a];
                    if (destination[b] != slot || destination[c] != slot)
                        throw new InvalidDataException("A triangle crosses a cell boundary in " + rule.Name);
                    cells[slot].Triangle(remap[a], remap[b], remap[c]);
                }
                if (Array.IndexOf(used, false) >= 0)
                    throw new InvalidDataException("Unreferenced vertex in " + rule.Name);
            }
            foreach (var cell in cells)
                if (!cell.Complete) throw new InvalidDataException("Incomplete or oversized cell.");
            return cells;
        }

        internal void Install(Action<int> write, Action<int> restore)
        {
            // Include the in-flight mesh if the engine rejects a channel partway through.
            int i = 0;
            try
            {
                for (; i < Slots.Length; ++i) write(i);
            }
            catch (Exception original)
            {
                Exception rollback = null;
                for (; i >= 0; --i)
                {
                    try { restore(i); }
                    catch (Exception failure) { rollback = failure; }
                }
                if (rollback != null)
                    throw new AggregateException("Unable to restore original venue data. Reject this import.",
                        original, rollback);
                throw;
            }
        }
    }
}
