using System.Buffers.Binary;
using System.Collections.Immutable;
using SIC.Contracts.Unified;

namespace SIC.Format;

public static class Sic1Codec
{
    private sealed record Chunk(string Type, byte[] Payload);
    private readonly record struct LiteralEntry(SicValueType Type, LinearColor Value);
    public static byte[] Serialize(SicScene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        if (scene.Width is 0 or > 65535 || scene.Height is 0 or > 65535 ||
            (ulong)scene.Width * scene.Height > Sic1Limits.MaxPixels)
            throw new SicFormatException("Semantic.Canvas");
        var literals = CollectLiterals(scene);
        var chunks = new List<Chunk> { new("CAPS", Caps(scene)) };
        if (literals.Length > 0)
            chunks.Add(new("PARM", Literals(literals)));
        if (scene.Expressions.Length > 0)
            chunks.Add(new("EXPR", Expressions(scene.Expressions)));
        if (scene.Traditional.Length > 0)
            chunks.Add(new("TRAD", Traditional(scene.Traditional)));
        if (scene.Raster.Length > 0)
            chunks.Add(new("RAST", Raster(scene.Raster)));
        chunks.Add(new("APPL", Applications(scene.Applications, literals)));
        chunks.Add(new("FIDP", Fidelity(scene.Fidelity)));
        int directoryEnd = checked(32 + chunks.Count * 32), cursor = Align8(directoryEnd);
        var offsets = new int[chunks.Count];
        for (int i = 0; i < chunks.Count; i++)
        {
            offsets[i] = cursor;
            cursor = checked(Align8(cursor + chunks[i].Payload.Length));
        }
        var data = new byte[cursor];
        "SIC1"u8.CopyTo(data);
        data[4] = 1;
        data[6] = 1;
        data[7] = 8;
        W32(data, 8, scene.Width);
        W32(data, 12, scene.Height);
        W32(data, 20, (uint)chunks.Count);
        W64(data, 24, (ulong)data.Length);
        for (int i = 0; i < chunks.Count; i++)
        {
            int d = 32 + i * 32;
            System.Text.Encoding.ASCII.GetBytes(chunks[i].Type).CopyTo(data, d);
            W16(data, d + 4, 1);
            W16(data, d + 6, 1);
            W64(data, d + 8, (ulong)offsets[i]);
            W64(data, d + 16, (ulong)chunks[i].Payload.Length);
            W32(data, d + 24, Crc32C(chunks[i].Payload));
            chunks[i].Payload.CopyTo(data, offsets[i]);
        }
        if (data.LongLength > Sic1Limits.MaxBytes)
            throw new SicFormatException("Budget.ArtifactBytes");
        return data;
    }

    public static SicScene Parse(ReadOnlySpan<byte> data)
    {
        if (data.Length < 32)
            throw new SicFormatException("Format.Truncated: SIC1 header");
        if (!data[..4].SequenceEqual("SIC1"u8) || data[4] != 1 || data[5] != 0 || data[6] != 1 || data[7] != 8)
            throw new SicFormatException("Format.Version: invalid SIC1 header");
        uint width = R32(data, 8), height = R32(data, 12), headerFlags = R32(data, 16), count = R32(data, 20);
        ulong length = R64(data, 24);
        if (width is 0 or > 65535 || height is 0 or > 65535 || (ulong)width * height > Sic1Limits.MaxPixels ||
            headerFlags != 0)
            throw new SicFormatException("Format.Header: canvas/flags");
        if (length != (ulong)data.Length || length > (ulong)Sic1Limits.MaxBytes || count is 0 or > 1024 ||
            32UL + count * 32UL > (ulong)data.Length)
            throw new SicFormatException("Format.LengthOverflow: directory/file length");
        var map = new Dictionary<string, byte[]>();
        int directoryEnd = checked(32 + (int)count * 32);
        ulong expected = (ulong)Align8(directoryEnd);
        for (int z = directoryEnd; z < (int)expected; z++)
            if (data[z] != 0)
                throw new SicFormatException("Format.NonCanonical: directory padding");
        string[] order = { "CAPS", "PARM", "EXPR", "TRAD", "RAST", "APPL", "FIDP" };
        int last = -1;
        for (int i = 0; i < count; i++)
        {
            int d = 32 + i * 32;
            string type = System.Text.Encoding.ASCII.GetString(data.Slice(d, 4));
            ushort version = R16(data, d + 4), chunkFlags = R16(data, d + 6);
            ulong off = R64(data, d + 8), len = R64(data, d + 16);
            uint crc = R32(data, d + 24), reserved = R32(data, d + 28);
            if (version != 1 || reserved != 0 || (chunkFlags & ~1) != 0)
                throw new SicFormatException("Format.NonCanonical: directory fields");
            int oi = Array.IndexOf(order, type);
            if (oi < 0 && (chunkFlags & 1) != 0)
                throw new SicFormatException("Format.UnknownCritical");
            if (oi >= 0 && oi < last)
                throw new SicFormatException("Format.NonCanonical: chunk order");
            last = Math.Max(last, oi);
            if (off != expected || off % 8 != 0 || off > (ulong)data.Length || len > (ulong)data.Length - off ||
                len > int.MaxValue)
                throw new SicFormatException("Format.Truncated: chunk");
            var p = data.Slice(checked((int)off), checked((int)len)).ToArray();
            if (Crc32C(p) != crc)
                throw new SicFormatException("Format.Integrity: CRC32C");
            if (!map.TryAdd(type, p))
                throw new SicFormatException("Format.NonCanonical: duplicate chunk");
            ulong end = checked(off + len), aligned = checked((end + 7) & ~7UL);
            if (aligned > (ulong)data.Length)
                throw new SicFormatException("Format.Truncated: padding");
            for (ulong z = end; z < aligned; z++)
                if (data[checked((int)z)] != 0)
                    throw new SicFormatException("Format.NonCanonical: padding");
            expected = aligned;
        }
        if (expected != (ulong)data.Length || !map.ContainsKey("CAPS") || !map.ContainsKey("APPL") ||
            !map.ContainsKey("FIDP"))
            throw new SicFormatException("Format.NonCanonical: required chunks/padding");
        ValidateCaps(map["CAPS"]);
        var literals = map.TryGetValue("PARM", out var parameters) ? ReadLiterals(parameters) : [];
        return new SicScene(width, height, map.TryGetValue("TRAD", out var t) ? ReadTraditional(t) : [],
                            map.TryGetValue("RAST", out var r) ? ReadRaster(r) : [],
                            map.TryGetValue("EXPR", out var e) ? ReadExpressions(e) : [],
                            ReadApplications(map["APPL"], literals), ReadFidelity(map["FIDP"]));
    }
    private static byte[] Caps(SicScene s) => Write(w =>
                                                    {
                                                        w.Write((ushort)1);
                                                        w.Write((ushort)1);
                                                        w.Write((ushort)1);
                                                        w.Write((ushort)1);
                                                        w.Write(Sic1Limits.MaxNodes);
                                                        w.Write((ushort)64);
                                                        w.Write((ushort)16384);
                                                        w.Write((uint)65535);
                                                        w.Write(Sic1Limits.MaxApplications);
                                                        w.Write((uint)65536);
                                                        w.Write(Sic1Limits.MaxWork);
                                                        w.Write((ulong)(1L << 30));
                                                    });
    private static void ValidateCaps(byte[] p) =>
        Read(p, r =>
                {
                    if (r.ReadUInt16() != 1 || r.ReadUInt16() != 1 || r.ReadUInt16() != 1 || r.ReadUInt16() != 1)
                        throw new SicFormatException("Format.Profile: CAPS");
                    uint nodes = r.ReadUInt32();
                    ushort depth = r.ReadUInt16(), parameters = r.ReadUInt16();
                    uint resources = r.ReadUInt32(), applications = r.ReadUInt32(), pixelWork = r.ReadUInt32();
                    ulong imageWork = r.ReadUInt64(), memory = r.ReadUInt64();
                    if (nodes > Sic1Limits.MaxNodes || depth > Sic1Limits.MaxDepth || parameters > 16384 ||
                        resources > 65535 || applications > Sic1Limits.MaxApplications || pixelWork > 65536 ||
                        imageWork > Sic1Limits.MaxWork || memory > 1UL << 30)
                        throw new SicFormatException("Format.Limit: CAPS");
                    return true;
                });
    private static byte[] Traditional(ImmutableArray<TraditionalResource> a) =>
        Write(w =>
              {
                  w.Write((uint)a.Length);
                  foreach (var x in a)
                  {
                      w.Write((ushort)x.Kind);
                      w.Write((ushort)x.Values.Length);
                      foreach (long v in x.Values)
                          w.Write(v);
                      Color(w, x.Color);
                  }
              });
    private static ImmutableArray<TraditionalResource> ReadTraditional(byte[] p) =>
        Read(p, r =>
                {
                    var b = ImmutableArray.CreateBuilder<TraditionalResource>();
                    uint n = r.ReadUInt32();
                    for (uint i = 0; i < n; i++)
                    {
                        var k = (TraditionalKind)r.ReadUInt16();
                        int c = r.ReadUInt16();
                        var v = ImmutableArray.CreateBuilder<long>();
                        for (int j = 0; j < c; j++)
                            v.Add(r.ReadInt64());
                        b.Add(new(k, v.MoveToImmutable(), ReadColor(r)));
                    }
                    return b.MoveToImmutable();
                });
    private static ImmutableArray<LiteralEntry> CollectLiterals(SicScene scene) =>
        scene.Applications.SelectMany(a => new[] { a.Geometry, a.Paint, a.Alpha, a.Mask })
            .Where(s => s.Kind == SourceKind.Literal)
            .Select(s => s.Type == SicValueType.Color
                             ? s
                             : throw new SicFormatException("Semantic.Literal: SIC1 v1 only permits literal Color"))
            .Select(s => new LiteralEntry(s.Type, s.Literal))
            .Distinct()
            .OrderBy(x => x.Type)
            .ThenBy(x => x.Value.R)
            .ThenBy(x => x.Value.G)
            .ThenBy(x => x.Value.B)
            .ThenBy(x => x.Value.A)
            .ToImmutableArray();
    private static byte[] Literals(ImmutableArray<LiteralEntry> literals) => Write(w =>
                                                                                   {
                                                                                       w.Write((uint)literals.Length);
                                                                                       w.Write((uint)16);
                                                                                       for (int i = 0;
                                                                                            i < literals.Length; i++)
                                                                                       {
                                                                                           var literal = literals[i];
                                                                                           w.Write((byte)literal.Type);
                                                                                           w.Write((byte)4);
                                                                                           w.Write((ushort)0);
                                                                                           w.Write((uint)(i * 8));
                                                                                           w.Write((uint)8);
                                                                                           w.Write((uint)0);
                                                                                       }
                                                                                       foreach (var literal in literals)
                                                                                           Color(w, literal.Value);
                                                                                   });
    private static ImmutableArray<LiteralEntry> ReadLiterals(byte[] payload) =>
        Read(payload, r =>
                      {
                          uint count = r.ReadUInt32(), recordBytes = r.ReadUInt32();
                          if (recordBytes != 16 || count > 16_384)
                              throw new SicFormatException("Format.RecordSize: PARM");
                          var descriptors = new(SicValueType Type, uint Offset)[checked((int)count)];
                          for (uint i = 0; i < count; i++)
                          {
                              var type = (SicValueType)r.ReadByte();
                              byte lanes = r.ReadByte();
                              ushort flags = r.ReadUInt16();
                              uint offset = r.ReadUInt32(), length = r.ReadUInt32(), reserved = r.ReadUInt32();
                              if (lanes != 4 || flags != 0 || length != 8 || reserved != 0 || offset != i * 8 ||
                                  type != SicValueType.Color)
                                  throw new SicFormatException("Format.NonCanonical: PARM descriptor");
                              descriptors[i] = (type, offset);
                          }
                          var result = ImmutableArray.CreateBuilder<LiteralEntry>(checked((int)count));
                          LiteralEntry? previous = null;
                          for (uint i = 0; i < count; i++)
                          {
                              var current = new LiteralEntry(descriptors[i].Type, ReadColor(r));
                              if (previous is LiteralEntry p && CompareLiteral(p, current) >= 0)
                                  throw new SicFormatException("Format.NonCanonical: PARM order");
                              result.Add(current);
                              previous = current;
                          }
                          return result.MoveToImmutable();
                      });
    private static int CompareLiteral(LiteralEntry left, LiteralEntry right)
    {
        int value = left.Type.CompareTo(right.Type);
        if (value != 0)
            return value;
        value = left.Value.R.CompareTo(right.Value.R);
        if (value != 0)
            return value;
        value = left.Value.G.CompareTo(right.Value.G);
        if (value != 0)
            return value;
        value = left.Value.B.CompareTo(right.Value.B);
        return value != 0 ? value : left.Value.A.CompareTo(right.Value.A);
    }
    private static byte[] Raster(ImmutableArray<RasterResource> a) => Write(w =>
                                                                            {
                                                                                w.Write((uint)a.Length);
                                                                                foreach (var x in a)
                                                                                {
                                                                                    w.Write((byte)x.Kind);
                                                                                    w.Write(x.Width);
                                                                                    w.Write(x.Height);
                                                                                    w.Write((uint)x.Data.Length);
                                                                                    w.Write(x.Data.AsSpan());
                                                                                }
                                                                            });
    private static ImmutableArray<RasterResource> ReadRaster(byte[] p) =>
        Read(p, r =>
                {
                    var b = ImmutableArray.CreateBuilder<RasterResource>();
                    uint n = r.ReadUInt32();
                    for (uint i = 0; i < n; i++)
                    {
                        var k = (RasterKind)r.ReadByte();
                        uint w = r.ReadUInt32(), h = r.ReadUInt32(), l = r.ReadUInt32();
                        b.Add(new(k, w, h, r.ReadBytes(checked((int)l)).ToImmutableArray()));
                    }
                    return b.MoveToImmutable();
                });
    private static byte[] Expressions(ImmutableArray<SicExpression> a) =>
        Write(w =>
              {
                  w.Write((uint)a.Length);
                  foreach (var e in a)
                  {
                      w.Write((byte)e.OutputType);
                      w.Write(e.RootNode);
                      w.Write((uint)e.Nodes.Length);
                      foreach (var n in e.Nodes)
                      {
                          w.Write((ushort)n.Operation);
                          w.Write((byte)n.OutputType);
                          w.Write((byte)n.Inputs.Length);
                          foreach (uint x in n.Inputs)
                              w.Write(x);
                          w.Write((byte)n.Immediates.Length);
                          foreach (long x in n.Immediates)
                              w.Write(x);
                      }
                  }
              });
    private static ImmutableArray<SicExpression> ReadExpressions(byte[] p) =>
        Read(p, r =>
                {
                    var b = ImmutableArray.CreateBuilder<SicExpression>();
                    uint n = r.ReadUInt32();
                    for (uint i = 0; i < n; i++)
                    {
                        var ot = (SicValueType)r.ReadByte();
                        uint root = r.ReadUInt32(), nc = r.ReadUInt32();
                        var nodes = ImmutableArray.CreateBuilder<ExpressionNode>();
                        for (uint j = 0; j < nc; j++)
                        {
                            var op = (SicOperation)r.ReadUInt16();
                            var t = (SicValueType)r.ReadByte();
                            int ic = r.ReadByte();
                            var ins = ImmutableArray.CreateBuilder<uint>();
                            for (int z = 0; z < ic; z++)
                                ins.Add(r.ReadUInt32());
                            int mc = r.ReadByte();
                            var im = ImmutableArray.CreateBuilder<long>();
                            for (int z = 0; z < mc; z++)
                                im.Add(r.ReadInt64());
                            nodes.Add(new(op, t, ins.MoveToImmutable(), im.MoveToImmutable()));
                        }
                        b.Add(new(ot, nodes.MoveToImmutable(), root));
                    }
                    return b.MoveToImmutable();
                });
    private static byte[] Applications(ImmutableArray<Application> a, ImmutableArray<LiteralEntry> literals) =>
        Write(w =>
              {
                  w.Write((uint)a.Length);
                  w.Write((uint)128);
                  foreach (var x in a)
                  {
                      long[] q = { x.Bounds.X.Raw,      x.Bounds.Y.Raw,      x.Bounds.Width.Raw,  x.Bounds.Height.Raw,
                                   x.Transform.M11.Raw, x.Transform.M12.Raw, x.Transform.M21.Raw, x.Transform.M22.Raw,
                                   x.Transform.Dx.Raw,  x.Transform.Dy.Raw };
                      foreach (long v in q)
                          w.Write(v);
                      Src(w, x.Geometry, literals);
                      Src(w, x.Paint, literals);
                      Src(w, x.Alpha, literals);
                      Src(w, x.Mask, literals);
                      w.Write(x.ClipApplication ?? uint.MaxValue);
                      w.Write((byte)1);
                      w.Write((byte)1);
                      w.Write((byte)0);
                      w.Write((byte)0);
                      w.Write((uint)0);
                      w.Write((ushort)0);
                      w.Write(x.Subdivisions);
                  }
              });
    private static ImmutableArray<Application> ReadApplications(byte[] p, ImmutableArray<LiteralEntry> literals) =>
        Read(p, r =>
                {
                    uint n = r.ReadUInt32(), size = r.ReadUInt32();
                    if (size != 128)
                        throw new SicFormatException("Format.RecordSize: APPL");
                    var b = ImmutableArray.CreateBuilder<Application>();
                    for (uint i = 0; i < n; i++)
                    {
                        var q = new long[10];
                        for (int j = 0; j < 10; j++)
                            q[j] = r.ReadInt64();
                        var g = ReadSrc(r, literals);
                        var paint = ReadSrc(r, literals);
                        var alpha = ReadSrc(r, literals);
                        var mask = ReadSrc(r, literals);
                        uint clip = r.ReadUInt32();
                        byte coverageRule = r.ReadByte(), blend = r.ReadByte(), familyHint = r.ReadByte(),
                             flags = r.ReadByte();
                        uint parameterSetBase = r.ReadUInt32();
                        ushort parameterSetCount = r.ReadUInt16(), sub = r.ReadUInt16();
                        if (coverageRule != 1 || blend != 1 || familyHint != 0 || flags != 0 || parameterSetBase != 0 ||
                            parameterSetCount != 0)
                            throw new SicFormatException("Format.Unsupported: APPL semantics");
                        b.Add(new(new(q[0]), new(q[1]), new(q[2]), new(q[3])),
                                  new(new(q[4]), new(q[5]), new(q[6]), new(q[7]), new(q[8]), new(q[9])), g, paint,
                                  alpha, mask, clip == uint.MaxValue ? null : clip, sub));
                    }
                    return b.MoveToImmutable();
                });
    private static byte[] Fidelity(FidelityPolicy f) => Write(w =>
                                                              {
                                                                  w.Write((byte)f.Mode);
                                                                  w.Write((byte)1);
                                                                  w.Write((ushort)0);
                                                                  w.Write(f.MaxChannelError);
                                                                  w.Write(new byte[3]);
                                                                  w.Write(f.MaxDifferingPixels);
                                                                  w.Write(f.MaxSquaredError);
                                                                  var h = f.SourceSha256;
                                                                  if (h.Length == 32)
                                                                      w.Write(h.AsSpan());
                                                                  else
                                                                      w.Write(new byte[32]);
                                                              });
    private static FidelityPolicy ReadFidelity(byte[] p) => Read(p, r =>
                                                                    {
                                                                        var m = (FidelityMode)r.ReadByte();
                                                                        r.ReadBytes(3);
                                                                        byte c = r.ReadByte();
                                                                        r.ReadBytes(3);
                                                                        ulong d = r.ReadUInt64(), s = r.ReadUInt64();
                                                                        return new(m, c, d, s,
                                                                                   r.ReadBytes(32).ToImmutableArray());
                                                                    });
    private static void Src(BinaryWriter w, Source s, ImmutableArray<LiteralEntry> literals)
    {
        w.Write((byte)s.Kind);
        w.Write((byte)s.Type);
        w.Write((ushort)0);
        uint index = s.Index;
        if (s.Kind == SourceKind.Literal)
        {
            index = (uint)literals.IndexOf(new(s.Type, s.Literal));
            if (index == uint.MaxValue)
                throw new SicFormatException("Semantic.Literal: missing canonical literal");
        }
        w.Write(index);
    }
    private static Source ReadSrc(BinaryReader r, ImmutableArray<LiteralEntry> literals)
    {
        var k = (SourceKind)r.ReadByte();
        var t = (SicValueType)r.ReadByte();
        if (r.ReadUInt16() != 0)
            throw new SicFormatException("Format.Reserved");
        uint index = r.ReadUInt32();
        if (k != SourceKind.Literal)
            return new(k, t, index, default);
        if (index >= literals.Length || literals[(int)index].Type != t)
            throw new SicFormatException("Format.Reference: literal");
        return new(k, t, index, literals[(int)index].Value);
    }
    private static void Color(BinaryWriter w, LinearColor c)
    {
        w.Write(c.R);
        w.Write(c.G);
        w.Write(c.B);
        w.Write(c.A);
    }
    private static LinearColor ReadColor(BinaryReader r) => new(r.ReadUInt16(), r.ReadUInt16(), r.ReadUInt16(),
                                                                r.ReadUInt16());
    private static byte[] Write(Action<BinaryWriter> f)
    {
        using var m = new MemoryStream();
        using (var w = new BinaryWriter(m, System.Text.Encoding.UTF8, true)) f(w);
        return m.ToArray();
    }
    private static T Read<T>(byte[] p, Func<BinaryReader, T> f)
    {
        try
        {
            using var m = new MemoryStream(p, false);
            using var r = new BinaryReader(m);
            T x = f(r);
            if (m.Position != m.Length)
                throw new SicFormatException("Format.NonCanonical: trailing payload");
            return x;
        }
        catch (EndOfStreamException)
        {
            throw new SicFormatException("Format.Truncated: payload");
        }
    }
    private static uint Crc32C(ReadOnlySpan<byte> bytes)
    {
        uint crc = 0xffffffff;
        foreach (byte value in bytes)
        {
            crc ^= value;
            for (int bit = 0; bit < 8; bit++)
                crc = (crc >> 1) ^ (0x82f63b78u & (uint) - (int)(crc & 1));
        }
        return ~crc;
    }
    private static int Align8(int n) => (n + 7) & ~7;
    private static void W16(byte[] b, int o, ushort v) => BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(o), v);
    private static void W32(byte[] b, int o, uint v) => BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(o), v);
    private static void W64(byte[] b, int o, ulong v) => BinaryPrimitives.WriteUInt64LittleEndian(b.AsSpan(o), v);
    private static ushort R16(ReadOnlySpan<byte> b, int o) => BinaryPrimitives.ReadUInt16LittleEndian(b[o..]);
    private static uint R32(ReadOnlySpan<byte> b, int o) => BinaryPrimitives.ReadUInt32LittleEndian(b[o..]);
    private static ulong R64(ReadOnlySpan<byte> b, int o) => BinaryPrimitives.ReadUInt64LittleEndian(b[o..]);
}
