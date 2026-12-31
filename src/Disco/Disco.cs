namespace RadiataTools;

// Lectura de la ISO (solo lectura). Base: sector donde empieza el archivo (0 para la ISO completa)
public class Disco : IDisposable
{
    readonly FileStream f;
    public readonly long BaseSector;
    public readonly string Ruta;

    public Disco(string ruta, long baseSector = 0)
    {
        Ruta = ruta;
        f = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1 << 20);
        BaseSector = baseSector;
    }

    public long Sectores => BaseSector + f.Length / 2048;
    public long Largo => f.Length;

    public byte[] Leer(long sector, int bytes)
    {
        long off = (sector - BaseSector) * 2048;
        if (off < 0)
            return new byte[0];
        bytes = (int)Math.Max(0, Math.Min(bytes, f.Length - off));
        var b = new byte[bytes];
        lock (f)
        {
            f.Seek(off, SeekOrigin.Begin);
            int r = 0;
            while (r < bytes)
            {
                int n = f.Read(b, r, bytes - r);
                if (n <= 0)
                    break;
                r += n;
            }
        }
        return b;
    }

    public void Dispose() => f.Dispose();
}
