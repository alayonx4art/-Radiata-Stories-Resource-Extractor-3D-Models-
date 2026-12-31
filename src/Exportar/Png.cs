using System.IO.Compression;

namespace RadiataTools;

static class Png
{
    static readonly uint[] Tabla = Enumerable
        .Range(0, 256)
        .Select(n =>
        {
            uint c = (uint)n;
            for (int k = 0; k < 8; k++)
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            return c;
        })
        .ToArray();

    static uint Crc(byte[] b, int o, int n, uint c = 0xffffffff)
    {
        for (int i = 0; i < n; i++)
            c = Tabla[(c ^ b[o + i]) & 0xff] ^ (c >> 8);
        return c;
    }

    static void Trozo(Stream s, string tipo, byte[] datos)
    {
        var t = System.Text.Encoding.ASCII.GetBytes(tipo);
        var buf = new byte[4 + datos.Length];
        t.CopyTo(buf, 0);
        datos.CopyTo(buf, 4);
        void U32(uint v)
        {
            s.WriteByte((byte)(v >> 24));
            s.WriteByte((byte)(v >> 16));
            s.WriteByte((byte)(v >> 8));
            s.WriteByte((byte)v);
        }
        U32((uint)datos.Length);
        s.Write(buf, 0, buf.Length);
        U32(Crc(buf, 0, buf.Length) ^ 0xffffffff);
    }

    public static void Guardar(byte[] rgba, int w, int h, string ruta)
    {
        using var f = File.Create(ruta);
        Escribir(f, rgba, w, h);
    }

    public static void Escribir(Stream f, byte[] rgba, int w, int h)
    {
        f.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        var ih = new byte[13];
        ih[0] = (byte)(w >> 24);
        ih[1] = (byte)(w >> 16);
        ih[2] = (byte)(w >> 8);
        ih[3] = (byte)w;
        ih[4] = (byte)(h >> 24);
        ih[5] = (byte)(h >> 16);
        ih[6] = (byte)(h >> 8);
        ih[7] = (byte)h;
        ih[8] = 8;
        ih[9] = 6;
        Trozo(f, "IHDR", ih);
        using var ms = new MemoryStream();
        using (var z = new ZLibStream(ms, CompressionLevel.Optimal, true))
            for (int y = 0; y < h; y++)
            {
                z.WriteByte(0);
                z.Write(rgba, y * w * 4, w * 4);
            }
        Trozo(f, "IDAT", ms.ToArray());
        Trozo(f, "IEND", Array.Empty<byte>());
    }
}
