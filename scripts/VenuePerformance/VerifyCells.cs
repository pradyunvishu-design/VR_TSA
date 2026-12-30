using System;
using System.IO;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using First180.Practice.Editor;

// Portable Roslyn fixture. Inputs and outputs are transient buffers on standard streams.
// The executable links the same catalog, route and index code the opt-in importer uses.
internal static class VerifyCells
{
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    struct Vertex
    {
        public Vector3 Position, Normal;
        public Vector2 Finish, Bounce;
        public Vector4 Tint;
    }

    static void Assert(bool condition)
    {
        if (!condition) throw new InvalidDataException("Unexpected venue cell test result.");
    }

    static void MustReject(Action operation)
    {
        try { operation(); }
        catch (InvalidDataException) { return; }
        throw new InvalidDataException("Malformed cell input was accepted.");
    }

    static void FailureCases()
    {
        Assert(VenueCellCatalog.Lookup("Assets/Other/Switchback.fbx") == null);
        Assert(VenueCellCatalog.Lookup(VenueCellCatalog.Folder + "Fabrication.fbx") == null);
        Assert(VenueCellCatalog.Lookup(VenueCellCatalog.Folder + "switchback.fbx") == null);
        var sample = new VenueCellPlan("test", 2, "none",
            new VenueSlot("first", 1, 1, (x, z) => x < 0 ? 1 : 0),
            new VenueSlot("second", 1, 1, (x, z) => x < 0 ? 1 : 0));
        var count = new[] { 3, 3 };
        int[] tri = { 0, 1, 2 };
        var faces = new[] { tri, tri };
        (float, float) Point(int slot, int v) => (slot - .5f, 1);
        var cells = sample.Arrange(count, faces, Point);
        Assert(cells[0].Copy(new[] { tri, new[] { 4, 5, 6 } })[1] == 5);
        Assert(cells[1].Indices[2] == 2);
        MustReject(() => sample.Arrange(new[] { 3 }, faces, Point));
        MustReject(() => sample.Arrange(new[] { 4, 3 }, faces, Point));
        MustReject(() => sample.Arrange(new[] { 65535, 3 }, faces, Point));
        MustReject(() => sample.Arrange(count, new[] { tri, new[] { 0, 1 } }, Point));
        MustReject(() => sample.Arrange(count, new[] { new[] { 3, 1, 2 }, tri }, Point));
        MustReject(() => sample.Arrange(count, new[] { tri, new[] { 0, -1, 2 } }, Point));
        MustReject(() => sample.Arrange(count, faces, (s, v) => (v - .5f, 1)));
        MustReject(() => sample.Arrange(count, faces, (s, v) => (s, 1)));
        MustReject(() => sample.Arrange(count, faces, (s, v) => (float.NaN, 1)));
        MustReject(() => sample.Arrange(count, faces, (s, v) => (0, float.PositiveInfinity)));
        MustReject(() => sample.Arrange(count, faces, (s, v) => (s*300, 1)));

        int[] state = { 0, 0 };
        void Fail(int i)
        {
            state[i] = 1;
            if (i == 1) throw new InvalidDataException("Injected partial write.");
        }
        MustReject(() => sample.Install(Fail, i => state[i] = 0));
        Assert(state[0] == 0 && state[1] == 0);
        bool signaled = false;
        try
        {
            sample.Install(Fail, i =>
            {
                if (i == 1) throw new InvalidOperationException("Injected rollback failure.");
                state[i] = 0;
            });
        }
        catch (AggregateException) { signaled = true; }
        Assert(signaled && state[0] == 0);
        Console.Error.WriteLine("PASS negative paths, geometry, capacity, assignment and rollback cases");
    }

    static T[] Read<T>(BinaryReader input) where T : unmanaged
    {
        var data = new T[input.ReadInt32()];
        input.BaseStream.ReadExactly(MemoryMarshal.AsBytes(data.AsSpan()));
        return data;
    }

    static void Write<T>(BinaryWriter output, T[] data) where T : unmanaged
    {
        output.Write(data.Length);
        output.Write(MemoryMarshal.AsBytes(data.AsSpan()));
    }

    static void Replay(VenueCellPlan plan, BinaryReader input, BinaryWriter output)
    {
        int n = input.ReadInt32();
        Assert(n == plan.Slots.Length);
        var points = new Vertex[n][];
        var faces = new int[n][];
        for (int i = 0; i < n; ++i)
        {
            string name = Encoding.UTF8.GetString(Read<byte>(input));
            Assert(name == plan.Slots[i].Name);
            points[i] = Read<Vertex>(input);
            faces[i] = Read<int>(input);
        }
        var result = plan.Arrange(Array.ConvertAll(points, p => p.Length), faces, (i, v) =>
        {
            var route = plan.Slots[i].Route;
            float x = points[i][v].Position.X, z = points[i][v].Position.Z;
            int expected = route(x, z);
            const float delta = .008f;
            Assert(expected == route(x+delta, z+delta) && expected == route(x+delta, z-delta) &&
                   expected == route(x-delta, z+delta) && expected == route(x-delta, z-delta));
            return (x, z);
        });
        plan.Install(i =>
        {
            Write(output, result[i].Copy(points));
            Write(output, result[i].Indices);
        }, i => { });
    }

    public static void Main(string[] args)
    {
        Assert(BitConverter.IsLittleEndian && Marshal.SizeOf<Vertex>() == 56);
        FailureCases();
        using var input = new BinaryReader(Console.OpenStandardInput());
        using var output = new BinaryWriter(Console.OpenStandardOutput());
        foreach (string path in VenueCellCatalog.Files)
        {
            var plan = VenueCellCatalog.Lookup(path);
            using var source = File.OpenRead(Path.Combine(args[0], path));
            Assert(plan.Matches(source) && !plan.Matches(new MemoryStream(new byte[] { 123 })));
            Replay(plan, input, output);
            Replay(plan, input, output);
            Console.Error.WriteLine("PASS pinned FBX, raw and rewelded layouts, 8 mm margin • " + path);
        }
        Assert(input.BaseStream.ReadByte() == -1);
    }
}
