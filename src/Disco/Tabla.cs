namespace RadiataTools;

// Tabla maestra del disco USA: dice dónde está cada recurso. Son tres columnas de 4,608 números
// (sector, cantidad de sectores y posición acumulada), cada una con XOR y una clave de 64 números.
public class Tabla
{
    const long Sector = 494979;
    const int Recursos = 4608;
    const int Clave = 64;
    const int Personas = 304;
    const int PrimeraPersona = 1207; // Jack

    readonly uint[] sectores;
    readonly uint[] largos;

    Tabla(uint[] s, uint[] n)
    {
        sectores = s;
        largos = n;
    }

    // devuelve null si el disco no es el que se conoce
    public static Tabla Leer(Disco d)
    {
        var o = d.Leer(Sector, Recursos * 12);
        if (o.Length < Recursos * 12)
            return null;
        var t = new Tabla(Columna(o, 0), Columna(o, 1));
        t.sectores[0] = (uint)Sector; // la entrada 0 es la propia tabla
        uint antes = 0;
        for (int k = 1; k < Recursos; k++)
        {
            if (t.largos[k] == 0)
                continue;
            if (t.sectores[k] < antes || t.sectores[k] + (long)t.largos[k] > d.Sectores)
                return null;
            antes = t.sectores[k];
        }
        return antes > 0 ? t : null;
    }

    // los últimos recursos están vacíos, así que al final de la columna se ve la clave
    static uint[] Columna(byte[] o, int c)
    {
        var v = new uint[Recursos];
        Buffer.BlockCopy(o, c * Recursos * 4, v, 0, Recursos * 4);
        var clave = v[^Clave..];
        for (int k = 0; k < Recursos; k++)
            v[k] ^= clave[k % Clave];
        return v;
    }

    // número de la persona dueña de ese sector (Jack es la 1), o 0 si no es de nadie
    public int Persona(long sector)
    {
        for (int p = 0; p < Personas; p++)
        {
            int k = PrimeraPersona + p;
            if (sector >= sectores[k] && sector < sectores[k] + (long)largos[k])
                return p + 1;
        }
        return 0;
    }
}
